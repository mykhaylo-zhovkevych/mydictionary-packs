namespace MyDictionary.PackBuilder;

/// <summary>
/// Every decision about what goes into a pack, in one place.
/// </summary>
public static class PackRules
{
    public const int MaxExamplesPerSense = 3;
    public const int MaxExampleLength = 250;
    public const int MaxSummaryLength = 140;

    /// <summary>Entries that are not real words: pinyin/romaji spellings and redirects.</summary>
    static readonly HashSet<string> SkippedPartsOfSpeech = ["romanization", "soft-redirect", "hard-redirect"];

    /// <summary>kaikki "pos" code to the heading Wiktionary shows.</summary>
    static readonly Dictionary<string, string> PartOfSpeechNames = new()
    {
        ["noun"] = "Noun", ["verb"] = "Verb", ["adj"] = "Adjective", ["adv"] = "Adverb",
        ["name"] = "Proper noun", ["pron"] = "Pronoun", ["prep"] = "Preposition",
        ["postp"] = "Postposition", ["conj"] = "Conjunction", ["intj"] = "Interjection",
        ["num"] = "Numeral", ["det"] = "Determiner", ["article"] = "Article",
        ["particle"] = "Particle", ["phrase"] = "Phrase", ["prep_phrase"] = "Prepositional phrase",
        ["adv_phrase"] = "Adverbial phrase", ["proverb"] = "Proverb", ["prefix"] = "Prefix",
        ["suffix"] = "Suffix", ["infix"] = "Infix", ["interfix"] = "Interfix",
        ["circumfix"] = "Circumfix", ["affix"] = "Affix", ["combining_form"] = "Combining form",
        ["abbrev"] = "Abbreviation", ["contraction"] = "Contraction", ["symbol"] = "Symbol",
        ["character"] = "Character", ["classifier"] = "Classifier", ["counter"] = "Counter",
        ["adnominal"] = "Adnominal", ["root"] = "Root", ["syllable"] = "Syllable",
        ["punct"] = "Punctuation mark", ["clause"] = "Clause", ["adj_noun"] = "Adjectival noun",
        ["adj_verb"] = "Adjectival verb", ["converb"] = "Converb", ["preverb"] = "Preverb",
        ["ambiposition"] = "Ambiposition", ["circumpos"] = "Circumposition",
    };

    /// <summary>Rule 1: languages outside the supported list are never built.</summary>
    public static bool IsWantedLanguage(string? langCode, ISet<string> buildLanguages) =>
        langCode is not null && buildLanguages.Contains(langCode);

    /// <summary>"!", "&amp;", "42" are Wiktionary entries too, but not words to learn. 水 and Ж count as letters.</summary>
    public static bool HasLetter(string text) => text.Any(char.IsLetter);

    /// <summary>Display name, or null when the entry is not a real word.</summary>
    public static string? PartOfSpeechName(string? pos)
    {
        if (string.IsNullOrWhiteSpace(pos) || SkippedPartsOfSpeech.Contains(pos))
            return null;
        return PartOfSpeechNames.TryGetValue(pos, out var name)
            ? name
            : char.ToUpperInvariant(pos[0]) + pos[1..].Replace('_', ' ');
    }

    /// <summary>
    /// Rule 2: Wiktionary numbers etymologies itself ("Etymology 1", "Etymology 2").
    /// A word with a single origin has no number, which means 1.
    /// We do NOT count parts of speech: in "test", Noun and Verb both belong to Etymology 1.
    /// </summary>
    public static int Etymology(KaikkiEntry entry) => entry.EtymologyNumber is > 0 ? entry.EtymologyNumber.Value : 1;

    public const int MaxEtymologyLength = 500;

    /// <summary>
    /// The first paragraph of the etymology. Many texts start with an "Etymology tree"
    /// box (one ancestor word per line) that ends with "{Language} {word}"; that part is cut.
    /// </summary>
    public static string? EtymologyText(KaikkiEntry entry)
    {
        var text = entry.EtymologyText?.Trim();
        if (string.IsNullOrEmpty(text))
            return null;

        var lines = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var start = 0;
        if (lines[0] == "Etymology tree")
        {
            var treeEnd = Array.LastIndexOf(lines, $"{entry.Lang} {entry.Word}");
            start = treeEnd >= 0
                ? treeEnd + 1
                : Array.FindIndex(lines, l => l.Contains(". ") || l.Length > 80); // fallback: first sentence-like line
        }
        if (start < 0 || start >= lines.Length)
            return null;

        return Shorten(lines[start], MaxEtymologyLength);
    }

    /// <summary>
    /// Rule 3: skip definitions that only point at another word
    /// ("plural of watch", "alternative spelling of color") or have no text.
    /// </summary>
    public static bool IsReferenceOnly(KaikkiSense sense)
    {
        if (sense.FormOf is { Count: > 0 } || sense.AltOf is { Count: > 0 })
            return true;
        if (sense.Tags is { } tags && (tags.Contains("form-of") || tags.Contains("alt-of") || tags.Contains("no-gloss")))
            return true;
        return string.IsNullOrWhiteSpace(Definition(sense));
    }

    /// <summary>The sense's own gloss (the last one; earlier ones belong to parent senses).</summary>
    public static string? Definition(KaikkiSense sense) =>
        sense.Glosses is { Count: > 0 } glosses ? glosses[^1].Trim() : null;

    /// <summary>Rule 4: short usage examples only; long book quotations are left out.</summary>
    public static IEnumerable<(string Text, string? Translation)> Examples(KaikkiSense sense) =>
        (sense.Examples ?? [])
            .Where(e => e.Type != "quotation" && !string.IsNullOrWhiteSpace(e.Text))
            .Select(e => (Text: e.Text!.Trim(), Translation: (e.Translation ?? e.English)?.Trim()))
            .Where(e => e.Text.Length <= MaxExampleLength)
            .Take(MaxExamplesPerSense);

    public static string Shorten(string text, int max) =>
        text.Length <= max ? text : text[..(max - 1)].TrimEnd() + "…";
}
