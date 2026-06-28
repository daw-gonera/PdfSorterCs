using System.Text.Json;
using PdfSorter.Models;
using PdfSorter.Services;

// Load configuration from config.json for the path of the university folder and the courses
var configPath = Path.Combine(AppContext.BaseDirectory, "config.json");
if (!File.Exists(configPath))
{
    Console.Error.WriteLine($"config.json nicht gefunden: {configPath}");
    return 1;
}

// Deserialize the configuration from the config.json file into a C# object
var config = JsonSerializer.Deserialize<AppConfig>(
    // Read the configuration from the config.json file
    File.ReadAllText(configPath),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

// Check if the configuration is valid
if (config is null || string.IsNullOrWhiteSpace(config.Path) || config.Courses.Count == 0)
{
    Console.Error.WriteLine("Ungültige config.json");
    return 1;
}

try
{
    using var service = new PdfSorterService(config);
    //using (new PdfSorterService(config))

    // Print the path of the downloads folder and the target folder
    Console.WriteLine($"Überwache: {Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}/Downloads");
    Console.WriteLine($"Zielordner: {config.Path}");
    Console.WriteLine("Drücke Enter zum Beenden...");

    // Wait for the user to press enter to finish the program
    Console.ReadLine();
}
// Catch the exception if the directory is not found
catch (DirectoryNotFoundException ex)
{
    // Print the error message if the directory is not found + return 1 to indicate that the program finished with an error
    Console.Error.WriteLine(ex.Message);
    return 1;
}

// Return 0 to indicate that the program finished successfully + this is the exit code of the program
return 0;