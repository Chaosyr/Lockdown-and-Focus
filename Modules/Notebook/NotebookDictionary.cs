using System.Text;
using System.Text.RegularExpressions;

namespace Lockdown_and_Focus.Notebook;

/// <summary>Local supplementary English vocabulary and personal word-list operations.</summary>
internal static class NotebookDictionary
{
    private static readonly Regex Word = new(@"^['’]?\p{L}[\p{L}\p{M}]*(?:['’\-][\p{L}\p{M}]+)*['’]?$", RegexOptions.NonBacktracking);

    // Starter vocabulary, not an exhaustive dictionary of historical or regional English.
    private static readonly HashSet<string> Supplement = new(
        ("mandation mandations amongst whilst amidst betwixt athwart afore aforetime anon ere erst erstwhile eftsoons " +
         "e'er ne'er o'er e'en 'twas 'tis 'twere 'twill 'twould 'twixt thou thee thy thine ye yonder hither thither whither whence " +
         "forsooth prithee methinks meseems perchance mayhap peradventure verily certes nay yea sooth alack belike behoove behove " +
         "hath doth dost hast art shalt wilt canst couldst wouldst shouldst didst hadst mayst mightst goeth cometh saith maketh taketh " +
         "giveth knoweth knowest seeketh findeth loveth lovest seeth heareth speaketh speakest thinketh deemeth bringeth telleth " +
         "unto nigh nought aught twain twixt withal yclept ycleped quoth wot wist wight whilom haply hied hie harken hearken " +
         "forswear forsworn forfend forbear forborne leman morrow eventide evenfall gloaming gloam gloze rede ruth troth dight " +
         "bairn bairns wee bonnie bonny canny ken dinnae cannae hae haud hoose oot aboot aye nae muckle mickle kirk lassie laddie blether dreich outwith fankle " +
         "craic eejit grandad granddad y'all yall fixin' ain't colour colours coloured colouring colourless colourful color colors colored coloring " +
         "honour honourable honours honoured honouring favour favours favoured favouring favourite favourites humour humours humourless labour labours labourer labouring neighbour neighbours neighbouring " +
         "centre centred centres centring theatre theatres metre metres litre litres fibre fibres spectre spectres defence defences offence offences pretence licence licences practise practises practised practising " +
         "organise organised organising organisation organisations recognise recognised recognising realise realised realising analyse analysed analysing catalyse synthesise synthesised " +
         "prioritise prioritised emphasise emphasised apologise apologised authorise authorised normalise normalised optimise optimised minimisation mobilisation " +
         "travelling traveller travellers travelled labelled labelling cancelled cancelling modelling modelled signalling signalled jewellery jeweller skilful fulfil fulfilled fulfilment enrol enrolment " +
         "aeroplane aeroplanes aluminium programme programmes manoeuvre manoeuvres manoeuvring cheque cheques tyre tyres kerb kerbs grey greyer greyest mould moulded moulding " +
         "plough ploughs ploughed draught draughts gaol gaoler gaols cosy cosier cosiest pyjamas pyjama encyclopaedia anaemia anaemic anaesthesia anaesthetic paediatric paediatrics " +
         "haemoglobin haemorrhage haemorrhagic oestrogen oesophagus foetus foetal orthopaedic doughnut doughnuts donut donuts smoulder smouldering smouldered ageing judgement judgements " +
         "speciality specialities sceptical scepticism sceptic connexion connexions shew shews shewed shewing publick musick magick magickal physick fantastick authentick antient antients chuse chuses chusing chused compleat compleatly surprize surprized surprizes surprizing " +
         "olde englishe þe þou þat þis þese þose þy þine ðe ðat ðis æfter þæt þonne þanc þegn æþeling æsc æfre eald ealdor cyning cniht scip hūs wīf wīsdōm wē wæs wǣre hē hēo hit geong gōd dæg dǣl þū þē þīn ic eom sindon " +
         "kaumātua whānau kōrero pākehā mokopuna kōwhai tūī arvo brekkie barbie bikkie mozzie servo ute tradie bogan roo joey chook jandals togs bach " +
         "lah lor shiok kiasu lekker braai bakkie boerewors veld veldt rooibos ubuntu prepone preponed preponing lakh lakhs crore crores outstation outstations tiffin tiffins godown godowns desi desis")
        .Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Normalize), StringComparer.OrdinalIgnoreCase);

    /// <summary>Normalizes Unicode and apostrophes without modifying manuscript source.</summary>
    internal static string Normalize(string word) => word.Trim().Replace('’', '\'').Normalize(NormalizationForm.FormC);

    /// <summary>Accepts plain individual words and compounds, including historical Unicode letters.</summary>
    internal static bool IsWord(string? word) => !string.IsNullOrWhiteSpace(word) && Word.IsMatch(Normalize(word));

    /// <summary>Reads a plain-text word list; skips comments and reports rejected entries.</summary>
    internal static HashSet<string> ReadWords(IEnumerable<string> lines, out int rejected)
    {
        var words = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        rejected = 0;
        foreach (string line in lines)
        {
            string value = line.Trim().TrimStart('\uFEFF');
            if (value.Length == 0 || value.StartsWith('#')) continue;
            if (IsWord(value)) words.Add(Normalize(value));
            else rejected++;
        }
        return words;
    }

    /// <summary>Identifies a draft line that cannot be saved or repeats an earlier normalized word.</summary>
    /// <param name="Index">Zero-based position in the original line sequence.</param>
    /// <param name="Duplicate">True for repeated words, false for invalid non-comment entries.</param>
    internal sealed record DraftIssue(int Index, bool Duplicate);

    /// <summary>Inspects lines without changing their original order, comments or whitespace.</summary>
    /// <param name="lines">Unmodified draft lines.</param>
    /// <returns>Invalid and duplicate line identities in original order.</returns>
    internal static DraftIssue[] InspectDraft(IEnumerable<string> lines)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var issues = new List<DraftIssue>();
        int index = 0;
        foreach (string line in lines)
        {
            string value = line.Trim().TrimStart('\uFEFF');
            if (value.Length != 0 && !value.StartsWith('#'))
            {
                if (!IsWord(value)) issues.Add(new(index, false));
                else if (!seen.Add(Normalize(value))) issues.Add(new(index, true));
            }
            index++;
        }
        return issues.ToArray();
    }

    /// <summary>Finds matching original line identities using explicit case and exact-match choices.</summary>
    /// <param name="lines">Unmodified draft lines.</param>
    /// <param name="query">Literal search text; empty matches no lines.</param>
    /// <param name="exact">Match the entire trimmed line rather than a substring.</param>
    /// <param name="caseSensitive">Use ordinal case-sensitive comparison.</param>
    /// <returns>Zero-based matching lines in source order, without altering the draft.</returns>
    internal static int[] FindDraftLines(IEnumerable<string> lines, string query, bool exact, bool caseSensitive)
    {
        if (query.Length == 0) return Array.Empty<int>();
        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return lines.Select((line, index) => (line, index))
            .Where(item => exact ? item.line.Trim().Equals(query.Trim(), comparison) : item.line.Contains(query, comparison))
            .Select(item => item.index).ToArray();
    }

    /// <summary>Accepts a recognized supplemental or explicitly added word.</summary>
    internal static bool Accepts(string word, ISet<string> personal) =>
        Supplement.Contains(Normalize(word)) || personal.Contains(Normalize(word));

    /// <summary>Finds the full word surrounding an error range in the equal-offset prose projection.</summary>
    internal static string WordAt(string text, int start, int length)
    {
        if (start < 0 || length <= 0 || start > text.Length - length) return "";
        bool Part(char value) => char.IsLetter(value) ||
            char.GetUnicodeCategory(value) is System.Globalization.UnicodeCategory.NonSpacingMark or System.Globalization.UnicodeCategory.SpacingCombiningMark ||
            value is '\'' or '’' or '-';
        int left = start, right = start + length;
        while (left > 0 && Part(text[left - 1])) left--;
        while (right < text.Length && Part(text[right])) right++;
        string word = text[left..right];
        return IsWord(word) ? word : text.Substring(start, length);
    }
}
