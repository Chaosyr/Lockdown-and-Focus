namespace Lockdown_and_Focus.Web;

/// <summary>Explicit local advertising preferences, independent of browsing activity and session restrictions.</summary>
internal sealed record BrowserAdPreferences(bool Enabled, bool Cosmetic, string[] Exceptions, string[] CustomDomains, string[] AllowedDomains)
{
    internal static BrowserAdPreferences Default { get; } = new(true, true, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());

    internal bool IsValid => Exceptions is not null && CustomDomains is not null && AllowedDomains is not null &&
        Exceptions.Concat(CustomDomains).Concat(AllowedDomains).All(domain => domain is not null && BrowserAdRules.NormalizeDomain(domain) == domain);
}

/// <summary>Conservative DNS suffix matching and a deliberately limited subset of uBO filter syntax.</summary>
internal sealed class BrowserAdRules
{
    private static readonly string[] BuiltIn =
    {
        "doubleclick.net", "googlesyndication.com", "googleadservices.com", "adservice.google.com",
        "pubmatic.com", "rubiconproject.com", "openx.net", "openx.com", "adnxs.com",
        "adsrvr.org", "casalemedia.com", "indexexchange.com", "contextweb.com", "criteo.com",
        "criteo.net", "adform.net", "advertising.com", "adtechus.com", "adroll.com",
        "smartadserver.com", "smaato.net", "yieldmo.com", "yieldlab.net", "sharethrough.com",
        "33across.com", "lijit.com", "sovrn.com", "bidswitch.net", "triplelift.com",
        "gumgum.com", "media.net", "adkernel.com", "adcolony.com", "inmobi.com", "moatads.com",
        "teads.tv", "adzerk.net", "adsafeprotected.com", "2mdn.net", "serving-sys.com",
        "adition.com", "adscale.de", "adgrx.com", "adblade.com", "adbutler.com",
        "adlightning.com", "adnami.io", "adspirit.de", "adpushup.com", "adthrive.com",
        "mediavine.com", "ad-delivery.net", "advertserve.com", "adserver.com", "revcontent.com",
        "mgid.com", "outbrain.com", "taboola.com", "trafficjunky.net", "exoclick.com",
        "popads.net", "propellerads.com", "undertone.com", "sonobi.com", "spotxchange.com",
        "spotx.tv", "freewheel.tv"
    };

    private readonly HashSet<string> blocked;
    private readonly HashSet<string> exceptions;
    private readonly HashSet<string> allowed;
    internal BrowserAdPreferences Preferences { get; }
    internal int DomainCount => blocked.Count;

    internal BrowserAdRules(BrowserAdPreferences preferences)
    {
        Preferences = preferences;
        blocked = new(BuiltIn.Concat(preferences.CustomDomains), StringComparer.OrdinalIgnoreCase);
        exceptions = new(preferences.Exceptions, StringComparer.OrdinalIgnoreCase);
        allowed = new(preferences.AllowedDomains, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Accepts a bare DNS name, not a URL, IP address, wildcard or executable filter expression.</summary>
    internal static string? NormalizeDomain(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        string name = value.Trim().TrimEnd('.').ToLowerInvariant();
        if (!name.Contains('.') || Uri.CheckHostName(name) != UriHostNameType.Dns)
            return null;
        try
        {
            name = new System.Globalization.IdnMapping().GetAscii(name);
            return name.Split('.').All(label => label.Length is > 0 and <= 63 &&
                !label.StartsWith('-') && !label.EndsWith('-') &&
                label.All(character => char.IsAsciiLetterOrDigit(character) || character == '-')) ? name : null;
        }
        catch (ArgumentException) { return null; }
    }

    /// <summary>Canonicalizes the host of an HTTP(S) address.</summary>
    internal static string? Host(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? NormalizeDomain(uri.IdnHost) : null;

    private static bool Matches(HashSet<string> domains, string host)
    {
        while (true)
        {
            if (domains.Contains(host)) return true;
            int dot = host.IndexOf('.');
            if (dot < 0) return false;
            host = host[(dot + 1)..];
        }
    }

    internal bool IsExcepted(string? pageHost) => pageHost is not null && Matches(exceptions, pageHost);
    internal bool Active(string? pageHost) => Preferences.Enabled && pageHost is not null && !IsExcepted(pageHost);

    /// <summary>Never filters document requests, same-host assets or non-web addresses.</summary>
    internal bool ShouldBlock(string? pageHost, string? address, bool document)
    {
        if (document || !Active(pageHost)) return false;
        string? host = Host(address);
        return host is not null && !string.Equals(host, pageHost, StringComparison.OrdinalIgnoreCase) &&
            !Matches(allowed, host) && Matches(blocked, host);
    }

    /// <summary>Imports plain domains, hosts-file entries and exact hostname anchors. Unsupported rules are counted, never broadened.</summary>
    internal static (string[] Blocked, string[] Allowed, int Rejected) Parse(IEnumerable<string> lines)
    {
        var block = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var allow = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int rejected = 0;
        foreach (string line in lines)
        {
            string entry = line.Trim().TrimStart('\uFEFF');
            if (entry.Length == 0 || entry.StartsWith('!') || entry.StartsWith('#') || entry == "[Adblock Plus 2.0]")
                continue;
            if (entry.StartsWith("||") || entry.StartsWith("@@||"))
            {
                bool exception = entry.StartsWith("@@");
                int prefix = exception ? 4 : 2;
                if (entry.EndsWith('^') && NormalizeDomain(entry[prefix..^1]) is { } anchor)
                    (exception ? allow : block).Add(anchor);
                else rejected++;
                continue;
            }
            // Do not accidentally interpret cosmetic syntax as a domain with a trailing comment.
            if (entry.Contains("##") || entry.Contains("#@#") || entry.Contains("#?#") || entry.Contains("#$#"))
            {
                rejected++;
                continue;
            }
            entry = entry.Split('#', 2)[0].Trim();
            string[] fields = entry.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length >= 2 && System.Net.IPAddress.TryParse(fields[0], out var ip) &&
                (System.Net.IPAddress.IsLoopback(ip) || ip.Equals(System.Net.IPAddress.Any) || ip.Equals(System.Net.IPAddress.IPv6Any)))
            {
                foreach (string field in fields.Skip(1))
                {
                    if (NormalizeDomain(field) is { } domain) block.Add(domain);
                    else if (field != "localhost") rejected++;
                }
            }
            else if (fields.Length == 1 && NormalizeDomain(fields[0]) is { } domain)
                block.Add(domain);
            else rejected++;
        }
        return (block.Order(StringComparer.Ordinal).ToArray(), allow.Order(StringComparer.Ordinal).ToArray(), rejected);
    }
}
