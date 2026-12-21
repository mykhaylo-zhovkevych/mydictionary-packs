# MyDictionary language packs

Offline dictionary data for the Library (PRO) tab of the MyDictionary app: one SQLite file per language,
downloaded once by the app and kept on the phone. The files are attached to this repository's
[releases](../../releases); the app reads

```
https://github.com/mykhaylo-zhovkevych/mydictionary-packs/releases/latest/download/manifest.json
```

and downloads the `*.db.gz` files next to it. A new release replaces every pack at once.
This repository is public on purpose: release files of a private repository can't be downloaded without a login.

## Publishing new packs

**Actions** tab → **Build language packs** → **Run workflow** (`.github/workflows/release.yml`).

It streams kaikki.org's Wiktionary extract (about 3 GB), builds every pack with `builder/`, checks them
(every file present, checksums match, English has its ~750,000 words) and publishes a release named after the
date of kaikki.org's file, e.g. `2026-10-30`, with a table of every language's size in its notes.
Type a version in the form to name it yourself. If that release exists already, kaikki.org has nothing newer
and the workflow stops. The workflow never runs by itself: every new release reaches the phones.

kaikki.org publishes a new extract about once a month.

## The projects

Open `mydictionary-packs.slnx` in Rider or Visual Studio.

| Project | What it is |
|---|---|
| `contracts/` (MyDictionary.LanguagePacks.Contracts) | Class library with what the builder and the app must agree on: the language list (`SupportedLanguages`), `manifest.json` (`PackManifest`), the tables of a pack (`PackSchema`) and the search key (`SearchKey`). |
| `builder/` (PackBuilder) | .NET 10 console app that writes the packs. References `contracts/`. |

The MyDictionary app has this repository as a git submodule (`external/mydictionary-packs`) and references
`contracts/` from there, so both use the same files. After changing `contracts/`, push here, then move the
submodule in MyDictionary to the new commit (see its `tools/LanguagePacks/README.md`).
A new `PackSchema.Version` makes the app ignore older manifests.

To try a change to the builder's rules locally:

```bash
cd builder
dotnet run -c Release -- --languages de --max-lines 200000 --output ../packs
```

## Rules used by the builder

| Your rule | What the builder does |
|---|---|
| Only supported languages | Builds only the codes in `contracts/SupportedLanguages.cs`. The app also hides anything else the server lists. |
| Etymology | Uses Wiktionary's own number ("Etymology 1/2"), missing = 1, plus the first paragraph of the etymology text. It does **not** add 1 per part of speech: in "test", Noun and Verb are both Etymology 1. |
| Indexed definitions | Definitions that survive the filter are numbered 1, 2, 3… inside each entry. |
| Skip "indexed terminology" | Definitions that only point to another word ("plural of watch", "alternative spelling of color") are dropped, then entries and words with nothing left. To change this, edit `IsReferenceOnly` in `builder/PackRules.cs`. |
| Examples | Short usage examples only (max 3 per definition, max 250 characters), with their English translation; long book quotations are dropped. |
| Not words | Romanizations (pinyin, romaji), redirects, and entries without any letter ("!", "42"). |

## License

The dictionary text comes from [Wiktionary](https://en.wiktionary.org/) and is licensed under
[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). The packs are shared under the same license;
the app shows this credit on every word page.
