namespace MyDictionary.LanguagePacks;

/// <summary>
/// Layout of one language pack (one SQLite file per language, e.g. "de.db").
/// The app opens packs read-only; only the pack builder writes them.
/// </summary>
public static class PackSchema
{
    /// <summary>Bump when the layout changes, so old packs are re-downloaded.</summary>
    public const int Version = 1;

    public const string CreateTables = """
        CREATE TABLE PackInfo  (Key TEXT PRIMARY KEY, Value TEXT NOT NULL);

        -- One row per written word. Summary/PartsOfSpeech feed the list rows,
        -- so the list never needs joins.
        CREATE TABLE Word (
            Id            INTEGER PRIMARY KEY,
            Text          TEXT NOT NULL,
            SortKey       TEXT NOT NULL,
            Summary       TEXT NOT NULL,
            PartsOfSpeech TEXT NOT NULL
        );

        -- One row per (word, etymology, part of speech), e.g. "watch" / 1 / Noun.
        CREATE TABLE Entry (
            Id           INTEGER PRIMARY KEY,
            WordId       INTEGER NOT NULL,
            Etymology    INTEGER NOT NULL,
            PartOfSpeech TEXT NOT NULL
        );

        -- Where the word comes from; shared by all entries of the same etymology.
        CREATE TABLE Etymology (
            WordId INTEGER NOT NULL,
            Number INTEGER NOT NULL,
            Text   TEXT NOT NULL,
            PRIMARY KEY (WordId, Number)
        ) WITHOUT ROWID;

        -- The numbered definitions: SenseIndex is 1, 2, 3... inside its entry.
        CREATE TABLE Sense (
            Id         INTEGER PRIMARY KEY,
            EntryId    INTEGER NOT NULL,
            SenseIndex INTEGER NOT NULL,
            Definition TEXT NOT NULL
        );

        CREATE TABLE Example (
            Id          INTEGER PRIMARY KEY,
            SenseId     INTEGER NOT NULL,
            Text        TEXT NOT NULL,
            Translation TEXT
        );

        -- Lets the list page through one part of speech in alphabetical order.
        CREATE TABLE WordIndex (
            PartOfSpeech TEXT NOT NULL,
            SortKey      TEXT NOT NULL,
            WordId       INTEGER NOT NULL,
            PRIMARY KEY (PartOfSpeech, SortKey, WordId)
        ) WITHOUT ROWID;
        """;

    /// <summary>Created after all rows are inserted (much faster than before).</summary>
    public const string CreateIndexes = """
        CREATE INDEX IX_Word_SortKey   ON Word (SortKey, Id);
        CREATE INDEX IX_Entry_WordId   ON Entry (WordId);
        CREATE INDEX IX_Sense_EntryId  ON Sense (EntryId);
        CREATE INDEX IX_Example_Sense  ON Example (SenseId);
        """;
}
