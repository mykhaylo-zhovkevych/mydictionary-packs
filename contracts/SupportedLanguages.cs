namespace MyDictionary.LanguagePacks;

/// <summary>
/// The one list of languages the app supports. The pack builder only builds these,
/// and the app only shows these, even if the server's manifest lists more.
/// Codes are Wiktionary language codes (the "lang_code" field in the kaikki data).
/// </summary>
public static class SupportedLanguages
{
    public sealed record Language(string Code, string Name, string NativeName, bool IsDefault = false);

    public static readonly IReadOnlyList<Language> All =
    [
        // Downloaded automatically on first start (no double-tap). Too big to ship inside the app:
        // about 110 MB to download, 260 MB installed.
        new("en", "English", "English", IsDefault: true),
        new("de", "German", "Deutsch"),
        new("fr", "French", "Français"),
        new("es", "Spanish", "Español"),
        new("it", "Italian", "Italiano"),
        new("ru", "Russian", "Русский"),
        new("uk", "Ukrainian", "Українська"),
        new("pl", "Polish", "Polski"),
        new("zh", "Chinese", "中文"),
        new("ja", "Japanese", "日本語"),

        // Other European languages
        new("pt", "Portuguese", "Português"),
        new("nl", "Dutch", "Nederlands"),
        new("sv", "Swedish", "Svenska"),
        new("da", "Danish", "Dansk"),
        new("nb", "Norwegian Bokmål", "Norsk bokmål"),
        new("fi", "Finnish", "Suomi"),
        new("cs", "Czech", "Čeština"),
        new("sk", "Slovak", "Slovenčina"),
        new("hu", "Hungarian", "Magyar"),
        new("ro", "Romanian", "Română"),
        new("el", "Greek", "Ελληνικά"),
        new("bg", "Bulgarian", "Български"),
        // Wiktionary keeps Croatian, Serbian and Bosnian under one heading.
        new("sh", "Serbo-Croatian", "Srpskohrvatski"),
        new("sl", "Slovene", "Slovenščina"),
        new("lt", "Lithuanian", "Lietuvių"),
        new("lv", "Latvian", "Latviešu"),
        new("et", "Estonian", "Eesti"),
        new("ca", "Catalan", "Català"),
    ];

    static readonly Dictionary<string, Language> ByCode =
        All.ToDictionary(l => l.Code, StringComparer.OrdinalIgnoreCase);

    public static bool IsSupported(string? code) => code is not null && ByCode.ContainsKey(code);

    public static Language? Find(string? code) =>
        code is not null && ByCode.TryGetValue(code, out var language) ? language : null;
}
