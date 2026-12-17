using SkyCD.SDK.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.Toml.Export.Export;
using SkyCD.Plugin.FileFormat.Toml.Export.Models;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Capabilities.FileFormats;
using Tomlyn;

namespace SkyCD.Plugin.FileFormat.Toml.Export;

public sealed class TomlCatalogPlugin : IFileExporter
{
    private static readonly TomlSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = TomlIgnoreCondition.WhenWritingNull
    };

    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "skycd-toml",
            DisplayName: "SkyCD TOML catalog export",
            Extensions: [".toml"],
            MimeTypes: ["application/toml"],
            CanRead: false,
            CanWrite: true);

    public async Task<IReadOnlyList<FileFormatDataLossItem>> AssessDataLossAsync(string fileName,
        ICatalogReadRepository catalog,
        CancellationToken cancellationToken = default)
    {
        var records = catalog.ReadDocumentsAsync(cancellationToken);
        var entries = await records.Select(static record => new FileFormatDataLossEntry(record.Id, record.ParentId,
                record.Name, record.Kind.ToString(), record.Size, record.Status,
                record.Properties.ToDictionary(static pair => pair.Key, static _ => (string?)null)))
            .ToArrayAsync(cancellationToken);
        var request = new FileFormatDataLossRequest(SupportedFormat.FormatId, fileName, entries, [], "en");
        var items = FileFormatDataLossAssessmentBuilder.AssessEntries(request,
            FileFormatEntryFieldSupport.Id | FileFormatEntryFieldSupport.ParentId |
            FileFormatEntryFieldSupport.Kind | FileFormatEntryFieldSupport.Size);
        return items;
    }

    public async Task<long> WriteAsync(string destinationPath, ICatalogReadRepository catalog,
        IReadOnlyDictionary<string, object?>? metadata = null, CancellationToken cancellationToken = default)
    {
        var records = catalog.ReadDocumentsAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var preparedRows = await CatalogExportRows.PrepareAsync(records, cancellationToken);
        var document = new CatalogExportDocument(
            new CatalogExportSchema("skycd.catalog.v1", "adjacency-list"),
            preparedRows.Count == 0 ? null : preparedRows);

        // Tomlyn 2.11.1 rejects a literal U+FFFD when parsing its own output.
        var text = TomlSerializer.Serialize(document, SerializerOptions)
            .Replace("\uFFFD", "\\uFFFD", StringComparison.Ordinal);
        await using var target = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write,
            FileShare.None, bufferSize: 4096, useAsync: true);
        await using var writer = new StreamWriter(target, new UTF8Encoding(false), leaveOpen: true);
        await writer.WriteAsync(text.AsMemory(), cancellationToken);
        await writer.FlushAsync(cancellationToken);
        return target.Length;
    }
}
