using System.Text.Json.Serialization;

namespace PdfSorter.Models;

public record AppConfig(
    [property: JsonPropertyName("path")] string Path,
    [property: JsonPropertyName("courses")] List<Course> Courses);
