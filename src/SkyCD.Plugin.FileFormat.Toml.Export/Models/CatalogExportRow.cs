using Tomlyn.Serialization;

namespace SkyCD.Plugin.FileFormat.Toml.Export.Models;

internal sealed class CatalogExportRow
{
    [TomlPropertyOrder(0)]
    public string? NodeId { get; init; }

    [TomlPropertyOrder(1)]
    public string? ParentId { get; init; }

    [TomlPropertyOrder(2)]
    public string? Kind { get; init; }

    [TomlPropertyOrder(3)]
    public string? Name { get; init; }

    [TomlPropertyOrder(4)]
    public string? SizeBytes { get; init; }

    [TomlPropertyOrder(5)]
    public string? ContentsState { get; init; }
}
