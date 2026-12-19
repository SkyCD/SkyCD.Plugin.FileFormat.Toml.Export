using SkyCD.Testing;
using SkyCD.SDK.Models;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.Toml.Export;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Capabilities.FileFormats;
using Tomlyn;
using Tomlyn.Model;
using Xunit;

namespace SkyCD.Plugin.FileFormat.Toml.Export.Tests;

public class TomlCatalogPluginTests
{
    [Fact]
    public void SupportedFormat_ExposesTomlExportMetadata()
    {
        var exporter = Assert.IsAssignableFrom<IFileExporter>(new TomlCatalogPlugin());
        var format = exporter.SupportedFormat;

        Assert.Equal("skycd-toml", format.FormatId);
        Assert.Contains(".toml", format.Extensions);
        Assert.False(format.CanRead);
        Assert.True(format.CanWrite);
    }

    [Fact]
    public async Task WriteAsync_OrdersRowsByNodeId()
    {
        var records = new[]
        {
            new CatalogItem("beta", "B.txt", CatalogItemKind.File) { ParentId = "alpha", Size = 24 },
            new CatalogItem("alpha", "A.txt", CatalogItemKind.File)
        };
        var plugin = new TomlCatalogPlugin();
        var directory = Directory.CreateTempSubdirectory("skycd-toml-tests-");
        try
        {
            var target = Path.Combine(directory.FullName, "catalog.toml");
            var bytes = await plugin.WriteAsync(target, new InMemoryCatalogRepository(records));

            Assert.Equal(new FileInfo(target).Length, bytes);
            await using var output = File.OpenRead(target);
            var written = ParseRows(output);
            Assert.Equal(new[] { "alpha", "beta" }, written.Select(row => row["nodeId"]));
            var beta = Assert.Single(written, row => row["nodeId"] == "beta");
            Assert.Equal("alpha", beta["parentId"]);
            Assert.Equal("file", beta["kind"]);
            Assert.Equal("B.txt", beta["name"]);
            Assert.Equal("24", beta["sizeBytes"]);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WriteAsync_PreservesDocumentSchemaAndOptionalFields(bool includeRow)
    {
        CatalogItem[] records = includeRow
            ? [new("file", "Test\uFFFD.txt", CatalogItemKind.File) { Size = 42 }]
            : [];
        var directory = Directory.CreateTempSubdirectory("skycd-toml-tests-");
        try
        {
            var target = Path.Combine(directory.FullName, "catalog.toml");
            await new TomlCatalogPlugin().WriteAsync(target, new InMemoryCatalogRepository(records));
            var toml = await File.ReadAllTextAsync(target);
            var model = TomlSerializer.Deserialize<TomlTable>(toml)!;
            var schema = Assert.IsType<TomlTable>(model["schema"]);
            Assert.Equal("skycd.catalog.v1", schema["version"]);
            Assert.Equal("adjacency-list", schema["hierarchy"]);
            if (includeRow)
            {
                var node = Assert.Single(Assert.IsType<TomlTableArray>(model["nodes"]));
                Assert.Equal("42", node["sizeBytes"]);
                Assert.Equal("Test\uFFFD.txt", node["name"]);
                Assert.False(node.ContainsKey("parentId"));
            }
            else
            {
                Assert.False(model.ContainsKey("nodes"));
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static List<Dictionary<string, string?>> ParseRows(Stream output)
    {
        using var reader = new StreamReader(output);
        var model = TomlSerializer.Deserialize<TomlTable>(reader.ReadToEnd())!;
        return ((TomlTableArray)model["nodes"]).Select(row =>
            row.ToDictionary(field => field.Key, field => field.Value?.ToString())).ToList();
    }
}
