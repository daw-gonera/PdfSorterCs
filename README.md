# PdfSorter

A lightweight macOS tool that automatically monitors your Downloads folder 
and sorts incoming PDFs into predefined university course folders.

## Features
- Three-stage keyword detection: filename → PDF metadata title → first page text
- Duplicate detection within a 30-second window
- Download completion check before moving files
- Defensive error handling (missing folders, deleted files, locked files)

## Requirements
- .NET 10 SDK
- macOS

## Installation
1. Clone the repository "git clone https://github.com/daw-gonera/PdfSorterCs"
2. Navigate to the project folder
3. Run `dotnet restore`
4. Configure `config.json` (see below)
5. Run with `dotnet run`

## Configuration
Edit `config.json` before running:

An example: 
```json
{
  "path": "/Users/yourname/Documents/Uni",
  "courses": [
    { "keyword": "Betriebssysteme", "folder": "Betriebssysteme" },
    { "keyword": "Mathe", "folder": "Mathematik" }
  ]
}
```

- `path` — absolute path to your target folder
- `keyword` — word to search for in filename, metadata, or first page
- `folder` — subfolder name inside `path`

PDFs that don't match any keyword are moved to an `Unbekannt` folder.

## Development
Built with AI-assisted development (Cursor + Claude) to practice 
integrating AI tooling into a real C# project workflow.