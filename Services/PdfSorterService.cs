using PdfSorter.Models;
using UglyToad.PdfPig;

namespace PdfSorter.Services;

public sealed class PdfSorterService : IDisposable
{
    //---------------------------------- Constants ----------------------------------
    // the variables are used to check if the file is stable and to move the file to the correct folder in WaitForStableFile
    private const double CheckIntervalSeconds = 0.5;
    private const double RequiredStableSeconds = 2.0;
    
    // only this var is not used in WaitForStableFile method because it is mainly used to move the file to the correct folder in TryMoveFile
    private const int MaxMoveAttempts = 5;

    //---------------------------------- Fields ----------------------------------
    // the config is used to get the path of the university folder and the courses
    private readonly AppConfig _config;
    // the downloads path is used to watch the downloads folder for new files
    private readonly string _downloadsPath;
    // the watcher is used to watch the downloads folder for new files
    private readonly FileSystemWatcher _watcher;
    // the recent files are used to check if the file is stable and to move the file to the correct folder in WaitForStableFile
    private readonly Dictionary<string, DateTime> _recentFiles = new();

    //---------------------------------- Constructor ----------------------------------
    // the constructor is used to initialize the PdfSorterService
    public PdfSorterService(AppConfig config)
    {
        // assign the config to the field
        _config = config;
        // assign the downloads path to the field
        _downloadsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");

        // check if the downloads folder exists
        if (!Directory.Exists(_downloadsPath))
        {
            throw new DirectoryNotFoundException(
                $"Downloads-Ordner nicht gefunden: {_downloadsPath}");
        }

        // create a new watcher to watch the downloads folder for new files
        _watcher = new FileSystemWatcher(_downloadsPath)
        {
            // filter for pdf files
            Filter = "*.pdf",
            // notify filter for file name
            // new pdf = new file name 
            NotifyFilter = NotifyFilters.FileName,
            // enable raising events when a new file is created and so that the HandlePdf method is called
            EnableRaisingEvents = true
        };

        /*
        .Created is an event that is raised when a new file is created in the downloads folder
        _watcher can be notified when a new file is created and so that the HandlePdf method is called
        += when a new file is created, the HandlePdf method is called
        (_, e) = the sender is being ignored and e is the event arguments
        e.FullPath is the full path of the new file
        */
        _watcher.Created += (_, e) => HandlePdf(e.FullPath);
    }
    // the HandlePdf method is used to handle the new pdf file


    private void HandlePdf(string fullPath)
    {
        // get the file name of the new pdf file
        var fileName = Path.GetFileName(fullPath);
        // get the current date and time
        var now = DateTime.Now;

        // this if is to check for duplicate files
        // if the file name is already in the dictionary and the file is not older than 30 seconds, return
        if (_recentFiles.TryGetValue(fileName, out var lastSeen)
            && now - lastSeen < TimeSpan.FromSeconds(30))
        {
            return;
        }

        _recentFiles[fileName] = now;

        // for the next step, we need to check if the file is stable and finished downloading
        // mainly because of safari browser because it downloads the file as a partial file and then the file is not stable
        if (!WaitForStableFile(fullPath))
        {
            return;
        }

        // Case 1: Keyword in file name
        /*
        foreach is used to iterate over the courses in the config
        if the file name contains the keyword of the course, move the file to the correct folder and return
        */
        foreach (var course in _config.Courses)
        {
            if (fileName.Contains(course.Keyword, StringComparison.OrdinalIgnoreCase))
            {
                MoveToCourse(fullPath, fileName, course, "Dateiname");
                return;
            }
        }

        // Case 2: Keyword in PDF title (metadata)
        /*
        ReadPdfTitle is used to read the title of the pdf file
        if the title contains the keyword of one of the courses, move the file to the correct folder and return
        */
        var pdfTitle = ReadPdfTitle(fullPath);
        /* 
        for the kurses the pdf needs to have a title to check if it is the correct course
        if the titel is null we can go to the next case
        */
        if (pdfTitle is not null)
        {
                foreach (var course in _config.Courses)
            {
                if (pdfTitle.Contains(course.Keyword, StringComparison.OrdinalIgnoreCase))
                {
                    MoveToCourse(fullPath, fileName, course, "PDF-Titel");
                    return;
                }
            }
        }

        // Case 3: Keyword in first page text
        /*
        ReadFirstPageText is used to read the text of the first page of the pdf file
        if the text contains the keyword of one of the courses, move the file to the correct folder and return
        */
        var firstPageText = ReadFirstPageText(fullPath);
        if (firstPageText is not null)
        {
            foreach (var course in _config.Courses)
            {
                if (firstPageText.Contains(course.Keyword, StringComparison.OrdinalIgnoreCase))
                {
                    MoveToCourse(fullPath, fileName, course, "Erste Seite");
                    return;
                }
            }
        }

        // Case 4: No match – move to unknown
        MoveToUnbekannt(fullPath, fileName);
    }

    //-------------------------------------------------------------------------------------------------
    // --- File System Operations & Retry Logic ---

    // the MoveToCourse method is used to move the file to the correct folder
    private void MoveToCourse(string fullPath, string fileName, Course course, string matchQuelle)
    {
        // create the destination directory
        var destDir = Path.Combine(_config.Path, course.Folder);
        Directory.CreateDirectory(destDir);

        // create the destination path
        var destPath = Path.Combine(destDir, fileName);

        // try to move the file to the correct folder
        if (TryMoveFile(fullPath, destPath))
        {
            Console.WriteLine($"Verschoben ({matchQuelle}): {fileName} -> {destPath}");
        }
        // if the file could not be moved, print an error message
        else
        {
            Console.Error.WriteLine(
                $"Fehler beim Verschieben nach {MaxMoveAttempts} Versuchen: {fileName}");
        }
    }

    // the MoveToUnbekannt method is used to move the file to the unknown folder
    private void MoveToUnbekannt(string fullPath, string fileName)
    {
        // create the destination directory
        var destDir = Path.Combine(_config.Path, "Unbekannt");
        Directory.CreateDirectory(destDir);

        // create the destination path
        var destPath = Path.Combine(destDir, fileName);

        // try to move the file to the unknown folder
        if (TryMoveFile(fullPath, destPath))
        {
            Console.WriteLine($"Verschoben (Unbekannt): {fileName} -> {destPath}");
            // if the file could not be moved, print an error message
        }
        else
        {
            Console.Error.WriteLine(
                $"Fehler beim Verschieben nach {MaxMoveAttempts} Versuchen: {fileName}");
        }
    }

    // the ReadPdfTitle method is used to read the title of the pdf file from the metadata
    private static string? ReadPdfTitle(string fullPath)
    {
        try
        // try to read the title of the pdf file from the metadata
        {
            using var document = PdfDocument.Open(fullPath);
            return document.Information?.Title;
        }
        catch (Exception)
        {
            Console.Error.WriteLine($"PDF-Titel konnte nicht gelesen werden: {fullPath}");
            return null;
        }
    }

    // the ReadFirstPageText is used with the PdfPig library to read the text of the first page of the pdf file
    private static string? ReadFirstPageText(string fullPath)
    {
        try
        // try to read the text of the first page of the pdf file
        {
            using var document = PdfDocument.Open(fullPath);
            // if the number of pages is less than 1, return null
            if (document.NumberOfPages < 1)
            {
                return null;
            }
            // get the text of the first page
            return document.GetPage(1).Text;
        }
        // if the text could not be read, print an error message
        catch (Exception)
        {
            Console.Error.WriteLine($"Erste PDF-Seite konnte nicht gelesen werden: {fullPath}");
            return null;
        }
    }

    // the WaitForStableFile method is used to wait for download to be finished
    private static bool WaitForStableFile(string fullPath)
    {
        try
        {
            // get the size of the file
            long lastSize = new FileInfo(fullPath).Length;
            double stableSeconds = 0;

            // while the file is not stable, wait for the file to be stable
            // the file needs 2.0 seconds to be stable
            while (stableSeconds < RequiredStableSeconds)
            {
                // wait and check the file size again
                Thread.Sleep((int)(CheckIntervalSeconds * 1000));
                // for every attempt, get the size of the file and check it with the last size
                long currentSize = new FileInfo(fullPath).Length;

                // if the file size is the same as the last size, add the check interval to the stable seconds
                if (currentSize == lastSize)
                {
                    stableSeconds += CheckIntervalSeconds;
                }
                else
                {
                    // if the file size is not the same as the last size, reset the stable seconds
                    // and set the last size to the current size
                    stableSeconds = 0;
                    lastSize = currentSize;
                }
            }

            return true;
        }
        // if the file could not be found, print an error message
        // the catch is also important if the file is deleted before the program can move it
        catch (FileNotFoundException)
        {
            Console.Error.WriteLine($"Datei nicht gefunden: {fullPath}");
            return false;
        }
    }

    // the TryMoveFile method is used to try to move the file to the correct folder
    private static bool TryMoveFile(string sourcePath, string destPath)
    {
        // for the next step, we need to try to move the file to the correct folder
        // if the file could not be moved, try again
        // max attempts is 5
        for (int attempt = 1; attempt <= MaxMoveAttempts; attempt++)
        {
            try
            {
                File.Move(sourcePath, destPath, overwrite: true);
                return true;
            }
            catch (IOException) when (attempt < MaxMoveAttempts)
            {
                Thread.Sleep(1000);
            }
        }

        return false;
    }

    // Dispose the watcher to stop the program and free the resources
    public void Dispose() => _watcher.Dispose();
}