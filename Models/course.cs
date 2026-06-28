using System.Text.Json.Serialization;

namespace PdfSorter.Models;

public record Course(
    [property: JsonPropertyName("keyword")] string Keyword,
    [property: JsonPropertyName("folder")] string Folder);

