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

    private static List<Dictionary<string, string?>> ParseRows(Stream output)
    {
        using var reader = new StreamReader(output);
        var model = TomlSerializer.Deserialize<TomlTable>(reader.ReadToEnd())!;
        return ((TomlTableArray)model["nodes"]).Select(row =>
            row.ToDictionary(field => field.Key, field => field.Value?.ToString())).ToList();
    }
}
