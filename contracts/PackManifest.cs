using System.Text.Json.Serialization;

namespace MyDictionary.LanguagePacks;

/// <summary>
/// manifest.json, published next to the pack files (e.g. on a GitHub release).
/// The app downloads it to learn which packs exist, how big they are and their checksums.
/// </summary>
public sealed record PackManifest(
    int SchemaVersion,
    string DataVersion,
    string Source,
    string License,
    IReadOnlyList<PackFileInfo> Packs);

/// <param name="File">File name relative to the manifest URL, e.g. "de.db.gz".</param>
/// <param name="DownloadBytes">Size of the .gz file.</param>
/// <param name="InstalledBytes">Size of the unpacked .db file on the phone.</param>
/// <param name="Sha256">Hex SHA-256 of the .gz file, checked after download.</param>
public sealed record PackFileInfo(
    string Code,
    string Name,
    string File,
    long DownloadBytes,
    long InstalledBytes,
    string Sha256,
    int Words,
    int Senses);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(PackManifest))]
public sealed partial class PackJsonContext : JsonSerializerContext;
