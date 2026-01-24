# Icon Finder

A .NET WinForms application that extracts and displays icons from Windows EXE and DLL files, allowing you to search through them and copy icon paths in the format used by Windows shortcuts.

## Features

- **Icon Extraction**: Extracts all icons from EXE and DLL files
- **Common System Files**: Pre-configured list of common Windows system files (shell32.dll, imageres.dll, etc.)
- **Custom File Selection**: Browse and select custom EXE/DLL files to scan
- **Search Functionality**: Search icons by filename, file path, or icon path
- **Icon Path Copying**: Copy icon paths in the format `path\to\file.exe,0` (as used in Windows shortcuts)
  - Double-click an icon to copy its path
  - Right-click and select "Copy Icon Path"
  - Select an icon and press Enter or Ctrl+C

## Requirements

- .NET 8.0 or later
- Windows OS

## Building

```bash
dotnet build
```

## Running

```bash
dotnet run
```

Or run the executable from `bin\Debug\net8.0-windows\IconFinder.exe`

## Usage

1. **Scan Common Paths**: Click "Scan Common Paths" to load icons from common Windows system files
2. **Browse Custom Files**: Click "Browse Files..." to select your own EXE/DLL files
3. **Search**: Type in the search box to filter icons by filename, path, or icon path
4. **Copy Icon Path**: Double-click an icon or right-click and select "Copy Icon Path" to copy the path in the format `C:\path\to\file.exe,0`

## Icon Path Format

Icons are copied in the format: `C:\path\to\file.exe,0`

Where:
- The first part is the full path to the file
- The second part (after the comma) is the icon index within that file

This format is compatible with Windows shortcuts and can be used directly in shortcut properties.
