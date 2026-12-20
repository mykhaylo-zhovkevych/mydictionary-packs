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

## The builder

`builder/` is a .NET 10 console app. To try a change to the rules locally:

```bash
cd builder
dotnet run -c Release -- --languages de --max-lines 200000 --output ../packs
```

`builder/Shared/` holds copies of four files of the app (`src/MyDictionary.App/LanguagePacks` in the MyDictionary
repository): the language list, the manifest, the pack schema and the search key. Change them in both
repositories, or the app and the packs won't match. A new `PackSchema.Version` makes the app ignore older manifests.

## Rules used by the builder

| Your rule | What the builder does |
|---|---|
| Only supported languages | Builds only the codes in `builder/Shared/SupportedLanguages.cs`. The app also hides anything else the server lists. |
| Etymology | Uses Wiktionary's own number ("Etymology 1/2"), missing = 1, plus the first paragraph of the etymology text. It does **not** add 1 per part of speech: in "test", Noun and Verb are both Etymology 1. |
| Indexed definitions | Definitions that survive the filter are numbered 1, 2, 3… inside each entry. |
| Skip "indexed terminology" | Definitions that only point to another word ("plural of watch", "alternative spelling of color") are dropped, then entries and words with nothing left. To change this, edit `IsReferenceOnly` in `builder/PackRules.cs`. |
| Examples | Short usage examples only (max 3 per definition, max 250 characters), with their English translation; long book quotations are dropped. |
| Not words | Romanizations (pinyin, romaji), redirects, and entries without any letter ("!", "42"). |

## License

The dictionary text comes from [Wiktionary](https://en.wiktionary.org/) and is licensed under
[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). The packs are shared under the same license;
the app shows this credit on every word page.
