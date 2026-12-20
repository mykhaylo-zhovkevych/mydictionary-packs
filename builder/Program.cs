// Builds one SQLite language pack per supported language from the kaikki.org
// Wiktionary extract, plus manifest.json. The release workflow (.github/workflows/release.yml)
// runs it and publishes the output folder's *.db.gz and manifest.json as a GitHub release.
// Locally, e.g. to try a change to PackRules.cs:
//
//   dotnet run -c Release -- --output ../packs
//   dotnet run -c Release -- --input sample.jsonl --languages de,fr --output ../packs
//   dotnet run -c Release -- --languages de --max-lines 200000 --output ../packs   (a quick try)
using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using MyDictionary.LanguagePacks;
using MyDictionary.PackBuilder;

const string DefaultInput = "https://kaikki.org/dictionary/raw-wiktextract-data.jsonl.gz";

var options = ParseArgs(args);
var input = options.GetValueOrDefault("input", DefaultInput);
var outputDirectory = Path.GetFullPath(options.GetValueOrDefault("output", "packs"));
var dataVersion = options.GetValueOrDefault("version", DateTime.UtcNow.ToString("yyyy-MM-dd"));
var maxLines = options.TryGetValue("max-lines", out var max) ? long.Parse(max) : long.MaxValue;
var buildLanguages = options.TryGetValue("languages", out var list)
    ? list.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToHashSet()
    : SupportedLanguages.All.Select(l => l.Code).ToHashSet();

var unsupported = buildLanguages.Where(c => !SupportedLanguages.IsSupported(c)).ToList();
if (unsupported.Count > 0)
{
    Console.Error.WriteLine($"Not in SupportedLanguages: {string.Join(", ", unsupported)}");
    return 1;
}

Directory.CreateDirectory(outputDirectory);
Console.WriteLine($"Input:     {input}");
Console.WriteLine($"Output:    {outputDirectory}");
Console.WriteLine($"Languages: {string.Join(", ", buildLanguages.Order())}");

var writers = new Dictionary<string, PackWriter>();
var stopwatch = Stopwatch.StartNew();
long lines = 0, badLines = 0;

await using (var counting = await OpenInputAsync(input))
using (var reader = new StreamReader(
           input.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
               ? new GZipStream(counting, CompressionMode.Decompress)
               : counting,
           bufferSize: 1 << 20))
{
    while (lines < maxLines && await reader.ReadLineAsync() is { } line)
    {
        lines++;
        KaikkiEntry? entry;
        try
        {
            entry = JsonSerializer.Deserialize(line, KaikkiJsonContext.Default.KaikkiEntry);
        }
        catch (JsonException)
        {
            badLines++;
            continue;
        }

        if (lines % 500_000 == 0)
        {
            var percent = counting.Length > 0 ? $" {100.0 * counting.BytesRead / counting.Length:F1}%" : "";
            Console.WriteLine($"  {lines:N0} lines{percent}, {stopwatch.Elapsed:hh\\:mm\\:ss}");
        }

        if (entry is null || !PackRules.IsWantedLanguage(entry.LangCode, buildLanguages))
            continue;

        if (!writers.TryGetValue(entry.LangCode!, out var writer))
            writers[entry.LangCode!] = writer = new PackWriter(entry.LangCode!, outputDirectory);
        writer.Add(entry);
    }
}

Console.WriteLine($"Read {lines:N0} lines ({badLines} unreadable) in {stopwatch.Elapsed:hh\\:mm\\:ss}. Writing packs...");

var packs = new List<PackFileInfo>();
foreach (var writer in writers.Values.OrderBy(w => w.Code))
{
    var pack = writer.Finish(dataVersion);
    var s = writer.Stats;
    Console.WriteLine(
        $"{pack.Code,-3} {pack.Words,9:N0} words {pack.Senses,10:N0} senses {s.ExamplesKept,9:N0} examples | " +
        $"skipped: {s.SensesSkipped,9:N0} reference-only senses, {s.EntriesOnlyReferences,8:N0} entries with nothing left, {s.EntriesNotAWord,6:N0} non-words | " +
        $"{pack.InstalledBytes / 1048576.0,7:F1} MB db, {pack.DownloadBytes / 1048576.0,6:F1} MB download");
    writer.Dispose();
    packs.Add(pack);
}

var manifest = new PackManifest(
    SchemaVersion: PackSchema.Version,
    DataVersion: dataVersion,
    Source: "Wiktionary (en.wiktionary.org), extracted by wiktextract / kaikki.org",
    License: "CC BY-SA 4.0",
    Packs: packs);
await File.WriteAllTextAsync(
    Path.Combine(outputDirectory, "manifest.json"),
    JsonSerializer.Serialize(manifest, PackJsonContext.Default.PackManifest));

Console.WriteLine($"Done in {stopwatch.Elapsed:hh\\:mm\\:ss}. Upload *.db.gz and manifest.json from {outputDirectory}");
return 0;

static async Task<CountingStream> OpenInputAsync(string input)
{
    if (!input.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        return new CountingStream(File.OpenRead(input), new FileInfo(input).Length);

    var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
    http.DefaultRequestHeaders.UserAgent.ParseAdd("MyDictionaryPackBuilder/1.0");
    var response = await http.GetAsync(input, HttpCompletionOption.ResponseHeadersRead);
    response.EnsureSuccessStatusCode();
    return new CountingStream(await response.Content.ReadAsStreamAsync(), response.Content.Headers.ContentLength ?? 0);
}

static Dictionary<string, string> ParseArgs(string[] args)
{
    var result = new Dictionary<string, string>();
    for (var i = 0; i + 1 < args.Length; i += 2)
        result[args[i].TrimStart('-')] = args[i + 1];
    return result;
}

/// <summary>Counts bytes read, so progress can be shown as a percentage of the download.</summary>
sealed class CountingStream(Stream inner, long length) : Stream
{
    public long BytesRead { get; private set; }
    public override long Length { get; } = length;

    public override int Read(byte[] buffer, int offset, int count)
    {
        var read = inner.Read(buffer, offset, count);
        BytesRead += read;
        return read;
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var read = await inner.ReadAsync(buffer, cancellationToken);
        BytesRead += read;
        return read;
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Position { get => BytesRead; set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing) inner.Dispose();
        base.Dispose(disposing);
    }
}
