using System;
using SkyCD.SDK.Models;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.Toml.Export.Models;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.Toml.Export.Export;

internal static class CatalogExportRows
{
    public static async Task<IReadOnlyList<CatalogExportRow>> PrepareAsync(
        IAsyncEnumerable<CatalogItem> records, CancellationToken cancellationToken)
    {
        var rows = new List<CatalogExportRow>();
        await foreach (var record in records.WithCancellation(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            rows.Add(new CatalogExportRow
            {
                NodeId = record.Id,
                ParentId = record.ParentId,
                Kind = record.Kind.ToString().ToLowerInvariant(),
                Name = record.Name,
                SizeBytes = record.Size.ToString(CultureInfo.InvariantCulture),
                ContentsState = record.ContentsState.ToString()
            });
        }

        return rows.OrderBy(static row => row.NodeId, StringComparer.Ordinal).ToList();
    }
}
