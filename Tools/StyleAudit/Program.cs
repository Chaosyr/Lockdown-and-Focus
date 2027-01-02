using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lockdown_and_Focus.StyleAudit;

/// <summary>
/// Read-only repository documentation audit using the selected .NET SDK's C# syntax parser.
/// Reports missing contracts at their source locations without inventing documentation or rewriting files.
/// </summary>
internal static class Program
{
    /// <summary>Directories containing generated output or repository metadata, not authored C#.</summary>
    private static readonly HashSet<string> ExcludedDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".vs", "bin", "obj", "TestResults"
    };

    /// <summary>Runs the documentation audit for public, internal and private authored declarations.</summary>
    /// <param name="args">Optional repository root; defaults to the current directory.</param>
    /// <returns>Zero for no findings, one for findings, or two for an invalid or unreadable input.</returns>
    private static int Main(string[] args)
    {
        bool namespacesOnly = args.Contains("--namespaces", StringComparer.Ordinal);
        args = args.Where(arg => arg != "--namespaces").ToArray();
        if (args.Length > 1)
        {
            Console.Error.WriteLine("Usage: StyleAudit [repository-root] [--namespaces]");
            return 2;
        }

        try
        {
            string root = Path.GetFullPath(args.Length == 0 ? Directory.GetCurrentDirectory() : args[0]);
            if (!Directory.Exists(root))
            {
                Console.Error.WriteLine("Repository directory does not exist: " + root);
                return 2;
            }

            int files = 0;
            int declarations = 0;
            int findings = 0;
            foreach (string path in EnumerateSources(root).OrderBy(path => path, StringComparer.Ordinal))
            {
                files++;
                SyntaxTree tree = CSharpSyntaxTree.ParseText(
                    File.ReadAllText(path),
                    new CSharpParseOptions(LanguageVersion.Latest, DocumentationMode.Diagnose),
                    path);

                foreach (Diagnostic diagnostic in tree.GetDiagnostics().Where(item =>
                    item.Severity == DiagnosticSeverity.Error || item.Id == "CS1570"))
                {
                    findings++;
                    Console.WriteLine(diagnostic.ToString());
                }

                if (NamespaceIssue(Path.GetRelativePath(root, path), tree.GetCompilationUnitRoot()) is string issue)
                {
                    Console.WriteLine($"{Path.GetRelativePath(root, path)}: {issue}");
                    findings++;
                }
                if (namespacesOnly) continue;

                foreach (MemberDeclarationSyntax member in tree.GetRoot().DescendantNodes().OfType<MemberDeclarationSyntax>())
                {
                    string? name = MemberName(member);
                    if (name is null)
                    {
                        continue;
                    }

                    declarations++;
                    foreach (string finding in InspectDocumentation(member))
                    {
                        int line = member.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                        Console.WriteLine($"{Path.GetRelativePath(root, path)}:{line}: {name}: {finding}");
                        findings++;
                    }
                }
            }

            Console.WriteLine($"C# source files: {files}; declarations: {declarations}; findings: {findings}.");
            if (files == 0)
            {
                Console.Error.WriteLine("No authored C# sources were found.");
                return 2;
            }

            return findings == 0 ? 0 : 1;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine(exception.Message);
            return 2;
        }
    }

    /// <summary>Checks feature ownership while keeping WPF partial declarations with their generated classes.</summary>
    /// <param name="relativePath">Path from the repository root.</param>
    /// <param name="unit">Parsed source file.</param>
    /// <returns>A diagnostic for a mismatched module or an unexpected root source file.</returns>
    private static string? NamespaceIssue(string relativePath, CompilationUnitSyntax unit)
    {
        const string root = "Lockdown_and_Focus";
        string[] parts = relativePath.Split(Path.DirectorySeparatorChar);
        if (parts.Length == 1)
            return relativePath == "AssemblyInfo.cs" || relativePath.EndsWith(".xaml.cs", StringComparison.Ordinal)
                ? null : "Place application code under Modules in its feature folder.";
        if (parts[0] != "Modules") return null;
        if (parts.Length < 3) return "Missing feature folder.";
        if (unit.Members.Count != 1 || unit.Members[0] is not FileScopedNamespaceDeclarationSyntax scope)
            return "Use one file-scoped namespace.";
        string expected = root + "." + parts[1];
        if (scope.Members.Count == 1 && scope.Members[0] is ClassDeclarationSyntax declaration &&
            declaration.Identifier.ValueText is "MainWindow" or "Browser" &&
            declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
            expected = root;
        return scope.Name.ToString() == expected ? null : $"Expected namespace {expected}.";
    }

    /// <summary>Enumerates authored C# files while avoiding generated directories and reparse points.</summary>
    /// <param name="directory">Directory to examine.</param>
    /// <returns>Source files beneath the directory.</returns>
    private static IEnumerable<string> EnumerateSources(string directory)
    {
        foreach (string path in Directory.EnumerateFiles(directory, "*.cs"))
        {
            string name = Path.GetFileName(path);
            if (!name.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase) &&
                !name.EndsWith(".g.i.cs", StringComparison.OrdinalIgnoreCase) &&
                !name.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase))
            {
                yield return path;
            }
        }

        foreach (string child in Directory.EnumerateDirectories(directory))
        {
            if (ExcludedDirectories.Contains(Path.GetFileName(child)) ||
                File.GetAttributes(child).HasFlag(FileAttributes.ReparsePoint))
            {
                continue;
            }

            foreach (string path in EnumerateSources(child))
            {
                yield return path;
            }
        }
    }

    /// <summary>Identifies declarations with independently reviewable documentation contracts.</summary>
    /// <param name="member">Candidate syntax declaration.</param>
    /// <returns>A stable diagnostic label, or null for namespaces and top-level statements.</returns>
    private static string? MemberName(MemberDeclarationSyntax member) => member switch
    {
        BaseTypeDeclarationSyntax type => type.Identifier.ValueText,
        DelegateDeclarationSyntax declaration => declaration.Identifier.ValueText,
        MethodDeclarationSyntax method => method.Identifier.ValueText,
        ConstructorDeclarationSyntax constructor => constructor.Identifier.ValueText,
        DestructorDeclarationSyntax destructor => "~" + destructor.Identifier.ValueText,
        PropertyDeclarationSyntax property => property.Identifier.ValueText,
        IndexerDeclarationSyntax => "this[]",
        EventDeclarationSyntax declaration => declaration.Identifier.ValueText,
        EventFieldDeclarationSyntax declaration => string.Join(", ", declaration.Declaration.Variables.Select(item => item.Identifier.ValueText)),
        FieldDeclarationSyntax declaration => string.Join(", ", declaration.Declaration.Variables.Select(item => item.Identifier.ValueText)),
        EnumMemberDeclarationSyntax declaration => declaration.Identifier.ValueText,
        OperatorDeclarationSyntax declaration => "operator " + declaration.OperatorToken.ValueText,
        ConversionOperatorDeclarationSyntax declaration => declaration.ImplicitOrExplicitKeyword.ValueText + " operator",
        _ => null
    };

    /// <summary>Finds missing summaries, parameters, generic parameters and return documentation.</summary>
    /// <param name="member">The authored declaration, independent of its accessibility.</param>
    /// <returns>Actionable findings; explicit inheritdoc is accepted for inherited contracts.</returns>
    private static IEnumerable<string> InspectDocumentation(MemberDeclarationSyntax member)
    {
        DocumentationCommentTriviaSyntax[] documents = member.GetLeadingTrivia()
            .Select(trivia => trivia.GetStructure())
            .OfType<DocumentationCommentTriviaSyntax>()
            .ToArray();

        XmlNodeSyntax[] content = documents.SelectMany(document => document.Content).ToArray();
        if (content.Any(node => TagName(node) == "inheritdoc"))
        {
            yield break;
        }

        if (!content.Any(node => TagName(node) == "summary" && HasContent(node)))
        {
            yield return "Missing or empty XML summary.";
        }

        foreach (string parameter in ParameterNames(member))
        {
            if (!content.Any(node => TagName(node) == "param" && TagAttribute(node) == parameter && HasContent(node)))
            {
                yield return $"Missing or empty <param name=\"{parameter}\">.";
            }
        }

        foreach (string parameter in TypeParameterNames(member))
        {
            if (!content.Any(node => TagName(node) == "typeparam" && TagAttribute(node) == parameter && HasContent(node)))
            {
                yield return $"Missing or empty <typeparam name=\"{parameter}\">.";
            }
        }

        if (RequiresReturns(member) && !content.Any(node => TagName(node) == "returns" && HasContent(node)))
        {
            yield return "Missing or empty XML returns contract.";
        }
    }

    /// <summary>Reads the XML element name from Roslyn's structured documentation syntax.</summary>
    /// <param name="node">Documentation content node.</param>
    /// <returns>Element name, or null for non-element content.</returns>
    private static string? TagName(XmlNodeSyntax node) => node switch
    {
        XmlElementSyntax element => element.StartTag.Name.LocalName.ValueText,
        XmlEmptyElementSyntax element => element.Name.LocalName.ValueText,
        _ => null
    };

    /// <summary>Reads a documentation element's parameter name attribute.</summary>
    /// <param name="node">Documentation element.</param>
    /// <returns>The documented parameter name, or null if absent.</returns>
    private static string? TagAttribute(XmlNodeSyntax node) =>
        node switch
        {
            XmlElementSyntax element => element.StartTag.Attributes.OfType<XmlNameAttributeSyntax>()
                .FirstOrDefault(attribute => attribute.Name.LocalName.ValueText == "name")?.Identifier.Identifier.ValueText,
            XmlEmptyElementSyntax element => element.Attributes.OfType<XmlNameAttributeSyntax>()
                .FirstOrDefault(attribute => attribute.Name.LocalName.ValueText == "name")?.Identifier.Identifier.ValueText,
            _ => null
        };

    /// <summary>Checks whether an XML contract contains text or an explicit reference.</summary>
    /// <param name="node">Contract element to inspect.</param>
    /// <returns>True for substantive content; semantic accuracy remains a human review responsibility.</returns>
    private static bool HasContent(XmlNodeSyntax node) =>
        node is XmlElementSyntax element && element.Content.Any(child => child switch
        {
            XmlTextSyntax text => text.TextTokens.Any(token => !string.IsNullOrWhiteSpace(token.ValueText)),
            XmlEmptyElementSyntax reference => reference.Name.LocalName.ValueText is "see" or "paramref" or "typeparamref",
            XmlElementSyntax nested => HasContent(nested),
            _ => false
        });

    /// <summary>Lists parameters requiring individual XML contracts, including primary constructors.</summary>
    /// <param name="member">Declaration to inspect.</param>
    /// <returns>Parameter names in their original declaration order.</returns>
    private static IEnumerable<string> ParameterNames(MemberDeclarationSyntax member)
    {
        IEnumerable<ParameterSyntax> parameters = member switch
        {
            BaseMethodDeclarationSyntax method => method.ParameterList.Parameters,
            DelegateDeclarationSyntax declaration => declaration.ParameterList.Parameters,
            IndexerDeclarationSyntax declaration => declaration.ParameterList.Parameters,
            TypeDeclarationSyntax declaration when declaration.ParameterList is not null => declaration.ParameterList.Parameters,
            _ => Array.Empty<ParameterSyntax>()
        };

        return parameters.Select(parameter => parameter.Identifier.ValueText);
    }

    /// <summary>Lists generic parameters requiring individual XML contracts.</summary>
    /// <param name="member">Declaration to inspect.</param>
    /// <returns>Generic parameter names in their original order.</returns>
    private static IEnumerable<string> TypeParameterNames(MemberDeclarationSyntax member)
    {
        TypeParameterListSyntax? parameters = member switch
        {
            TypeDeclarationSyntax type => type.TypeParameterList,
            DelegateDeclarationSyntax declaration => declaration.TypeParameterList,
            MethodDeclarationSyntax method => method.TypeParameterList,
            _ => null
        };

        return parameters is null ? Array.Empty<string>() : parameters.Parameters.Select(parameter => parameter.Identifier.ValueText);
    }

    /// <summary>Identifies declarations that return a result and require a returns contract.</summary>
    /// <param name="member">Declaration to inspect.</param>
    /// <returns>True for non-void methods, delegates and operators.</returns>
    private static bool RequiresReturns(MemberDeclarationSyntax member)
    {
        TypeSyntax? type = member switch
        {
            MethodDeclarationSyntax method => method.ReturnType,
            DelegateDeclarationSyntax declaration => declaration.ReturnType,
            OperatorDeclarationSyntax declaration => declaration.ReturnType,
            ConversionOperatorDeclarationSyntax declaration => declaration.Type,
            _ => null
        };

        return type is not null && type is not PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.VoidKeyword };
    }
}
