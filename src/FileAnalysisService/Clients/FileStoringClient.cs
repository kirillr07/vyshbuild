using System.Net;

namespace FileAnalysisService.Clients;

public record DownloadedFile(byte[] Content, string FileName);

public class FileStoringClient(HttpClient httpClient)
{
    public async Task<DownloadedFile?> DownloadFileAsync(Guid fileId, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"api/files/{fileId}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? $"{fileId}.bin";

        return new DownloadedFile(content, fileName);
    }
}
