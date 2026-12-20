using System.IO.Compression;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using MyDictionary.LanguagePacks;

namespace MyDictionary.PackBuilder;

public sealed class PackStats
{
    public long EntriesSeen, EntriesKept, EntriesNotAWord, EntriesOnlyReferences;
    public long SensesKept, SensesSkipped, ExamplesKept;
    public int Words;
}

/// <summary>Writes one language's entries into "{code}.db".</summary>
public sealed class PackWriter : IDisposable
{
    sealed class WordAggregate(long id, string text)
    {
        public long Id { get; } = id;
        public string Text { get; } = text;
        public string? Summary { get; set; }
        public List<string> PartsOfSpeech { get; } = [];
    }

    readonly SqliteConnection _db;
    readonly SqliteTransaction _tx;
    readonly SqliteCommand _insertEntry, _insertEtymology, _insertSense, _insertExample;
    readonly Dictionary<string, WordAggregate> _words = new(StringComparer.Ordinal);
    long _nextWordId = 1, _nextEntryId = 1, _nextSenseId = 1, _nextExampleId = 1;

    public string Code { get; }
    public string DbPath { get; }
    public PackStats Stats { get; } = new();

    public PackWriter(string code, string outputDirectory)
    {
        Code = code;
        DbPath = Path.Combine(outputDirectory, $"{code}.db");
        File.Delete(DbPath);

        _db = new SqliteConnection($"Data Source={DbPath};Pooling=False");
        _db.Open();
        Execute("PRAGMA journal_mode=OFF; PRAGMA synchronous=OFF; PRAGMA temp_store=MEMORY; PRAGMA cache_size=-65536;");
        Execute(PackSchema.CreateTables);
        _tx = _db.BeginTransaction();

        _insertEntry = Prepare("INSERT INTO Entry (Id, WordId, Etymology, PartOfSpeech) VALUES ($id, $word, $etym, $pos)",
            "$id", "$word", "$etym", "$pos");
        _insertEtymology = Prepare("INSERT OR IGNORE INTO Etymology (WordId, Number, Text) VALUES ($word, $num, $text)",
            "$word", "$num", "$text");
        _insertSense = Prepare("INSERT INTO Sense (Id, EntryId, SenseIndex, Definition) VALUES ($id, $entry, $index, $def)",
            "$id", "$entry", "$index", "$def");
        _insertExample = Prepare("INSERT INTO Example (Id, SenseId, Text, Translation) VALUES ($id, $sense, $text, $tr)",
            "$id", "$sense", "$text", "$tr");
    }

    public void Add(KaikkiEntry entry)
    {
        Stats.EntriesSeen++;

        var partOfSpeech = PackRules.PartOfSpeechName(entry.Pos);
        var text = entry.Word?.Trim();
        if (partOfSpeech is null || string.IsNullOrEmpty(text) || !PackRules.HasLetter(text))
        {
            Stats.EntriesNotAWord++;
            return;
        }

        // Rule 3: drop definitions that only point at another word, then number the rest.
        var senses = new List<(string Definition, List<(string Text, string? Translation)> Examples)>();
        foreach (var sense in entry.Senses ?? [])
        {
            if (PackRules.IsReferenceOnly(sense))
            {
                Stats.SensesSkipped++;
                continue;
            }
            senses.Add((PackRules.Definition(sense)!, PackRules.Examples(sense).ToList()));
        }
        if (senses.Count == 0)
        {
            Stats.EntriesOnlyReferences++;
            return;
        }

        if (!_words.TryGetValue(text, out var word))
        {
            word = new WordAggregate(_nextWordId++, text);
            _words.Add(text, word);
        }

        var etymology = PackRules.Etymology(entry);
        var entryId = _nextEntryId++;
        Run(_insertEntry, entryId, word.Id, etymology, partOfSpeech);

        if (PackRules.EtymologyText(entry) is { } etymologyText)
            Run(_insertEtymology, word.Id, etymology, etymologyText);

        var index = 1;
        foreach (var (definition, examples) in senses)
        {
            var senseId = _nextSenseId++;
            Run(_insertSense, senseId, entryId, index++, definition);
            foreach (var (exampleText, translation) in examples)
            {
                Run(_insertExample, _nextExampleId++, senseId, exampleText, (object?)translation ?? DBNull.Value);
                Stats.ExamplesKept++;
            }
        }

        word.Summary ??= PackRules.Shorten(senses[0].Definition, PackRules.MaxSummaryLength);
        if (!word.PartsOfSpeech.Contains(partOfSpeech))
            word.PartsOfSpeech.Add(partOfSpeech);

        Stats.EntriesKept++;
        Stats.SensesKept += senses.Count;
    }

    /// <summary>Writes the word rows, indexes, compacts the file and gzips it.</summary>
    public PackFileInfo Finish(string dataVersion)
    {
        using (var insertWord = Prepare(
                   "INSERT INTO Word (Id, Text, SortKey, Summary, PartsOfSpeech) VALUES ($id, $text, $key, $summary, $pos)",
                   "$id", "$text", "$key", "$summary", "$pos"))
        using (var insertIndex = Prepare(
                   "INSERT OR IGNORE INTO WordIndex (PartOfSpeech, SortKey, WordId) VALUES ($pos, $key, $id)",
                   "$pos", "$key", "$id"))
        {
            foreach (var word in _words.Values)
            {
                var sortKey = SearchKey.Normalize(word.Text);
                Run(insertWord, word.Id, word.Text, sortKey, word.Summary!, string.Join(" · ", word.PartsOfSpeech));
                foreach (var pos in word.PartsOfSpeech)
                    Run(insertIndex, pos, sortKey, word.Id);
            }
        }
        Stats.Words = _words.Count;

        var language = SupportedLanguages.Find(Code);
        using (var info = Prepare("INSERT INTO PackInfo (Key, Value) VALUES ($k, $v)", "$k", "$v"))
        {
            Run(info, "language", Code);
            Run(info, "name", language?.Name ?? Code);
            Run(info, "schemaVersion", PackSchema.Version.ToString());
            Run(info, "dataVersion", dataVersion);
            Run(info, "source", "Wiktionary (en.wiktionary.org), extracted by wiktextract / kaikki.org");
            Run(info, "license", "CC BY-SA 4.0");
            Run(info, "words", Stats.Words.ToString());
            Run(info, "senses", Stats.SensesKept.ToString());
        }

        _tx.Commit();
        Execute(PackSchema.CreateIndexes);
        Execute("ANALYZE; VACUUM;");
        _db.Close();

        var gzPath = DbPath + ".gz";
        using (var source = File.OpenRead(DbPath))
        using (var target = File.Create(gzPath))
        using (var gzip = new GZipStream(target, CompressionLevel.SmallestSize))
            source.CopyTo(gzip);

        string sha256;
        using (var gz = File.OpenRead(gzPath))
            sha256 = Convert.ToHexStringLower(SHA256.HashData(gz));

        return new PackFileInfo(
            Code: Code,
            Name: language?.Name ?? Code,
            File: Path.GetFileName(gzPath),
            DownloadBytes: new FileInfo(gzPath).Length,
            InstalledBytes: new FileInfo(DbPath).Length,
            Sha256: sha256,
            Words: Stats.Words,
            Senses: (int)Stats.SensesKept);
    }

    public void Dispose()
    {
        _insertEntry.Dispose();
        _insertEtymology.Dispose();
        _insertSense.Dispose();
        _insertExample.Dispose();
        _tx.Dispose();
        _db.Dispose();
    }

    void Execute(string sql)
    {
        using var command = _db.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    SqliteCommand Prepare(string sql, params string[] parameterNames)
    {
        var command = _db.CreateCommand();
        command.Transaction = _tx;
        command.CommandText = sql;
        foreach (var name in parameterNames)
            command.Parameters.Add(new SqliteParameter { ParameterName = name });
        command.Prepare();
        return command;
    }

    static void Run(SqliteCommand command, params object[] values)
    {
        for (var i = 0; i < values.Length; i++)
            command.Parameters[i].Value = values[i];
        command.ExecuteNonQuery();
    }
}
