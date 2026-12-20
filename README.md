# MyDictionary language packs

Offline dictionary data for the Library (PRO) tab of the MyDictionary app: one SQLite file per language,
downloaded once by the app and kept on the phone. The files are attached to this repository's
[releases](../../releases); the app reads

```
https://github.com/mykhaylo-zhovkevych/mydictionary-packs/releases/latest/download/manifest.json
```

and downloads the `*.db.gz` files next to it. A new release replaces every pack at once.
This repository is public on purpose: release files of a private repository can't be downloaded without a login.

The packs are built from the Wiktionary extract of [kaikki.org](https://kaikki.org/) (wiktextract) by
`tools/LanguagePacks/PackBuilder` in the app's repository, which also describes how to build and publish them.

## Current data (2026-10-01)

| Language | Words | Download | On the phone |
|---|---:|---:|---:|
| Bulgarian (bg) | 21,251 | 3.6 MB | 9.1 MB |
| Catalan (ca) | 31,582 | 3.5 MB | 7.7 MB |
| Czech (cs) | 46,903 | 4.6 MB | 10.2 MB |
| Danish (da) | 24,438 | 2.9 MB | 6.3 MB |
| German (de) | 90,496 | 11.4 MB | 25.7 MB |
| Greek (el) | 29,165 | 4.0 MB | 9.7 MB |
| English (en) | 753,885 | 110.6 MB | 260.3 MB |
| Spanish (es) | 107,868 | 11.6 MB | 25.9 MB |
| Estonian (et) | 8,182 | 1.0 MB | 2.3 MB |
| Finnish (fi) | 173,446 | 20.3 MB | 46.4 MB |
| French (fr) | 93,018 | 10.5 MB | 23.7 MB |
| Hungarian (hu) | 37,796 | 5.3 MB | 12.4 MB |
| Italian (it) | 154,801 | 14.5 MB | 37.1 MB |
| Japanese (ja) | 86,572 | 11.4 MB | 25.5 MB |
| Lithuanian (lt) | 9,060 | 1.1 MB | 2.6 MB |
| Latvian (lv) | 16,539 | 2.7 MB | 7.1 MB |
| Norwegian Bokmål (nb) | 22,788 | 3.0 MB | 6.8 MB |
| Dutch (nl) | 67,391 | 8.6 MB | 20.9 MB |
| Polish (pl) | 90,384 | 11.7 MB | 28.2 MB |
| Portuguese (pt) | 72,996 | 8.9 MB | 21.4 MB |
| Romanian (ro) | 97,811 | 9.0 MB | 22.8 MB |
| Russian (ru) | 57,366 | 8.1 MB | 19.9 MB |
| Serbo-Croatian (sh) | 56,711 | 5.3 MB | 13.0 MB |
| Slovak (sk) | 11,804 | 1.2 MB | 2.8 MB |
| Slovene (sl) | 5,784 | 0.6 MB | 1.3 MB |
| Swedish (sv) | 58,129 | 7.6 MB | 16.7 MB |
| Ukrainian (uk) | 29,493 | 4.5 MB | 11.5 MB |
| Chinese (zh) | 171,623 | 19.8 MB | 43.6 MB |

## License

The dictionary text comes from [Wiktionary](https://en.wiktionary.org/) and is licensed under
[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). The packs are shared under the same license;
the app shows this credit on every word page.
