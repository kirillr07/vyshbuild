namespace FileStoringService.Services;

public class LocalFileStorage
{
    private readonly string _storagePath;

    public LocalFileStorage(IConfiguration configuration)
    {
        var configuredPath = configuration["Storage:Path"] ?? "storage";
        _storagePath = Path.GetFullPath(configuredPath);
        Directory.CreateDirectory(_storagePath);
    }

    public async Task<string> SaveAsync(Guid fileId, IFormFile file, CancellationToken cancellationToken)
    {
        var safeOriginalName = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(safeOriginalName);
        var storedFileName = $"{fileId}{extension}";
        var fullPath = Path.Combine(_storagePath, storedFileName);

        await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream, cancellationToken);

        return storedFileName;
    }

    public Stream? OpenRead(string storedFileName)
    {
        var fullPath = Path.Combine(_storagePath, Path.GetFileName(storedFileName));
        if (!File.Exists(fullPath))
        {
            return null;
        }

        return new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public void DeleteIfExists(string storedFileName)
    {
        var fullPath = Path.Combine(_storagePath, Path.GetFileName(storedFileName));
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
