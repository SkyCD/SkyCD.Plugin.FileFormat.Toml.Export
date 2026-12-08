using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using SkyCD.Plugin.FileFormat.Toml.Export.Models;

namespace SkyCD.Plugin.FileFormat.Toml.Export.Export;

internal static class CatalogExportRows
{
    public static IReadOnlyList<CatalogExportRow> Prepare(
        IEnumerable<IReadOnlyDictionary<string, object?>> rows,
        bool preserveInputOrder,
        CancellationToken cancellationToken)
    {
        var prepared = rows.Select(row =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return new CatalogExportRow
            {
                NodeId = ReadField(row, "nodeId"),
                ParentId = ReadField(row, "parentId"),
                Kind = ReadField(row, "kind"),
                Name = ReadField(row, "name"),
                SizeBytes = ReadField(row, "sizeBytes"),
                ContentsState = ReadField(row, "contentsState")
            };
        });

        return preserveInputOrder
            ? prepared.ToList()
            : prepared.OrderBy(static row => row.NodeId, StringComparer.Ordinal).ToList();
    }

    private static string? ReadField(IReadOnlyDictionary<string, object?> row, string name) =>
        row.TryGetValue(name, out var value) ? value?.ToString() : null;
}
