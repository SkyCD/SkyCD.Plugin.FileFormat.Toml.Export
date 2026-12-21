using SkyCD.SDK.FileFormats.DataLoss;

using SkyCD.SDK.Database.Catalog;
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

using SkyCD.SDK.FileFormats;
using SkyCD.SDK.FileFormats.Writing;
using Tomlyn;

namespace SkyCD.Plugin.FileFormat.Toml.Export;

public sealed class TomlCatalogPlugin : IFileExporterCapability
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

    public async Task<FileFormatDataLossCollection> AssessDataLossAsync(string fileName,
        ICatalog catalog,
        CancellationToken cancellationToken = default)
    {
        var loss = new FileFormatDataLossCollection();
        loss.Add(FileFormatDataLossCategories.CatalogMetadata, catalog.Properties.Count);
        await foreach (var record in catalog.Items.GetAll(cancellationToken).WithCancellation(cancellationToken))
        {
            if (!string.IsNullOrWhiteSpace(record.Status)) loss.Add(FileFormatDataLossCategories.EntryStatuses);
            if (record.Properties.Count > 0) loss.Add(FileFormatDataLossCategories.EntryProperties, record.Properties.Count);
        }

        return loss;
    }

    public async Task<long> WriteAsync(string destinationPath, ICatalog catalog,
        CancellationToken cancellationToken = default)
    {
        var records = catalog.Items.GetAll(cancellationToken);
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
