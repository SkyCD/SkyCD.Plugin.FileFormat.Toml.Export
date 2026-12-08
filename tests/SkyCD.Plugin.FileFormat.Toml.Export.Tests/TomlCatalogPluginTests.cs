using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.Toml.Export;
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
        var format = new TomlCatalogPlugin().SupportedFormat;

        Assert.Equal("skycd-toml", format.FormatId);
        Assert.Contains(".toml", format.Extensions);
        Assert.False(format.CanRead);
        Assert.True(format.CanWrite);
    }

    [Theory]
    [InlineData(false, "alpha", "beta")]
    [InlineData(true, "beta", "alpha")]
    public async Task WriteAsync_OrdersRowsByNodeIdUnlessInputOrderIsPreserved(
        bool preserveInputOrder, string firstNodeId, string secondNodeId)
    {
        var rows = new List<Dictionary<string, object?>>
        {
            new() { ["nodeId"] = "beta", ["kind"] = "file", ["name"] = "B.txt" },
            new() { ["nodeId"] = "alpha", ["kind"] = "file", ["name"] = "A.txt" }
        };
        var plugin = new TomlCatalogPlugin();
        await using var target = new MemoryStream();

        var write = await plugin.WriteAsync(new FileFormatWriteRequest
        {
            FormatId = "skycd-toml",
            Target = target,
            Payload = rows,
            PreserveInputOrder = preserveInputOrder
        });
        Assert.True(write.Success, write.Error);

        target.Position = 0;
        var written = ParseRows(target);
        Assert.Equal(new[] { firstNodeId, secondNodeId }, written.Select(row => row["nodeId"]).ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WriteAsync_PreservesDocumentSchemaAndOptionalFields(bool includeRow)
    {
        var rows = new List<Dictionary<string, object?>>();
        if (includeRow)
        {
            rows.Add(new() { ["nodeId"] = "file", ["sizeBytes"] = 42, ["parentId"] = null });
        }

        await using var target = new MemoryStream();
        var result = await new TomlCatalogPlugin().WriteAsync(new FileFormatWriteRequest
        {
            FormatId = "skycd-toml",
            Target = target,
            Payload = rows
        });

        Assert.True(result.Success, result.Error);
        var expected = new[] { "[schema]", "version = \"skycd.catalog.v1\"", "hierarchy = \"adjacency-list\"" };
        if (includeRow)
        {
            expected = [.. expected, "[[nodes]]", "nodeId = \"file\"", "sizeBytes = \"42\""];
        }

        var content = System.Text.Encoding.UTF8.GetString(target.ToArray()).ReplaceLineEndings("\n");
        Assert.Equal(string.Join("\n", expected) + "\n", content);
    }

    private static List<Dictionary<string, string?>> ParseRows(Stream output)
    {
        using var reader = new StreamReader(output);
        var model = TomlSerializer.Deserialize<TomlTable>(reader.ReadToEnd())!;
        return ((TomlTableArray)model["nodes"]).Select(row =>
            row.ToDictionary(field => field.Key, field => field.Value?.ToString())).ToList();
    }
}
