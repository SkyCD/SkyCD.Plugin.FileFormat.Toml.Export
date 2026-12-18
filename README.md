[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.Toml.Export?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.Toml.Export?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Toml.Export/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.Toml.Export/plugin-tests.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Toml.Export/actions/workflows/plugin-tests.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.Toml.Export/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Toml.Export/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# TOML Catalog Export

This plugin adds a [TOML](https://toml.io) export format to SkyCD: it saves your catalog as a
`.toml` file. TOML is a plain-text format that stores data as key-value pairs in sections and
lists, so the file opens in any text editor and many other tools can read it. Keep the export as
a backup of your catalog, share it, or process it in your own scripts. The plugin only writes
files; SkyCD does not open TOML catalogs through it.

## What the export contains

The file has two parts:

- A `[schema]` table that identifies the format: `version = "skycd.catalog.v1"` and
  `hierarchy = "adjacency-list"`. The hierarchy is a flat list of entries; the folder tree is
  preserved through `parentId` references instead of nested tables.
- A `[[nodes]]` list with one table per catalog entry, sorted by entry id. SkyCD writes every
  entry of the open catalog, so browser filters and selections do not change the file.

Each entry table carries these fields:

- `nodeId`: the entry identifier.
- `parentId`: the identifier of the parent entry. Root-level entries have no `parentId` field.
- `kind`: the entry kind in lowercase: `file`, `folder`, `media`, `networkfolder` or
  `networkresource`.
- `name`: the entry name.
- `sizeBytes`: the size in bytes as text, without thousands separators.
- `contentsState`: how completely the entry contents were scanned: `Known`, `NotScanned` or
  `Incomplete`.

Text values are written as quoted TOML strings, so characters that need escaping are escaped.
The file is UTF-8 text without a byte order mark. An empty catalog writes only the `[schema]`
table; the `nodes` list is left out.

A short excerpt:

```toml
[schema]
version = "skycd.catalog.v1"
hierarchy = "adjacency-list"

[[nodes]]
nodeId = "disc-1"
kind = "media"
name = "Greatest Hits"
sizeBytes = "0"
contentsState = "Known"
```

## Not supported

- SkyCD cannot open `.toml` files through this plugin. It is an export-only format.
- The file holds only the fields listed above. Statuses and custom properties assigned to
  entries are not written.
- The schema version is fixed at `skycd.catalog.v1` and the export has no options; the
  structure cannot be changed.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "TOML Catalog Export" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.FileFormat.Toml.Export.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Toml.Export/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the files under `lib/net10.0` into a
   new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Usage

1. Open SkyCD and load a catalog.
2. Choose **File → Export...**.
3. In the save dialog, pick the **SkyCD TOML catalog export** file type and choose a location,
   for example `catalog.toml`. SkyCD writes the file and remembers the format you used last.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses:

- [Tomlyn](third-party-licenses/Tomlyn) (BSD-2-Clause)

## Contributing

- Report bugs and request features through
  [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Toml.Export/issues).
- To add a feature or fix a bug, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK and access to the SkyCD GitHub Packages feed. This
  repository builds from published packages only, so no SkyCD host checkout is needed.
- Build and test:
  ```sh
  dotnet build src/SkyCD.Plugin.FileFormat.Toml.Export/SkyCD.Plugin.FileFormat.Toml.Export.csproj -c Release
  dotnet test tests/SkyCD.Plugin.FileFormat.Toml.Export.Tests/SkyCD.Plugin.FileFormat.Toml.Export.Tests.csproj -c Release
  ```