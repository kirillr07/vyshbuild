using System.IO.Compression;

namespace FileAnalysisService.Services;

public record BuildAnalysisResult(bool IsSuccess, string Status, string Details);

public class BuildAnalyzer
{
    public BuildAnalysisResult Analyze(byte[] content, string fileName)
    {
        if (content.Length == 0)
        {
            return new BuildAnalysisResult(false, "Failed", "File is empty (0 bytes).");
        }

        if (!Path.GetExtension(fileName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
        {
            return new BuildAnalysisResult(true, "Success", $"File '{fileName}' ({content.Length} bytes) is valid.");
        }

        List<string> fileNames;
        try
        {
            using var stream = new MemoryStream(content);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

            fileNames = archive.Entries
                .Where(e => !string.IsNullOrEmpty(e.Name) && !e.FullName.EndsWith('/'))
                .Select(e => e.Name)
                .ToList();
        }
        catch (InvalidDataException)
        {
            return new BuildAnalysisResult(false, "Failed", "Archive is corrupted or not a valid ZIP file.");
        }

        if (fileNames.Count == 0)
        {
            return new BuildAnalysisResult(false, "Failed", "ZIP archive is empty (contains no files).");
        }

        if (fileNames.All(name => name.StartsWith("README", StringComparison.OrdinalIgnoreCase)))
        {
            return new BuildAnalysisResult(false, "Failed", "Archive contains only README file(s) and no source code.");
        }

        return new BuildAnalysisResult(true, "Success", $"ZIP archive is valid and contains {fileNames.Count} file(s).");
    }
}
