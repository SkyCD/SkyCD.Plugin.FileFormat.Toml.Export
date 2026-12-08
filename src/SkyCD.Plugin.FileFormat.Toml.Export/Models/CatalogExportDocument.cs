using System.Collections.Generic;

namespace SkyCD.Plugin.FileFormat.Toml.Export.Models;

internal sealed record CatalogExportDocument(CatalogExportSchema Schema, IReadOnlyList<CatalogExportRow>? Nodes);
