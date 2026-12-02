using System.Net.Http.Headers;
using Gateway.Models;

namespace Gateway.Clients;

public class FileStoringClient(HttpClient httpClient) : IFileStoringClient
{
    private const string ServiceName = "FileStoringService";

    public async Task<SubmissionDto> UploadSubmissionAsync(
        string studentName,
        string assignmentId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var fileStream = file.OpenReadStream();
        using var formContent = new MultipartFormDataContent();
        formContent.Add(new StringContent(studentName), "studentName");
        formContent.Add(new StringContent(assignmentId), "assignmentId");

        var streamContent = new StreamContent(fileStream);
        if (!string.IsNullOrWhiteSpace(file.ContentType))
        {
            streamContent.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);
        }

        var fileName = string.IsNullOrWhiteSpace(file.FileName) ? "submission.bin" : file.FileName;
        formContent.Add(streamContent, "file", fileName);

        return await DownstreamHttpHelper.SendAndReadJsonAsync<SubmissionDto>(
            httpClient,
            () => new HttpRequestMessage(HttpMethod.Post, "api/submissions") { Content = formContent },
            ServiceName,
            cancellationToken);
    }
}
