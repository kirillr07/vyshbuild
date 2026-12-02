using System.Net.Http.Json;
using Gateway.Models;

namespace Gateway.Clients;

internal static class DownstreamHttpHelper
{
    public static async Task<T> SendAndReadJsonAsync<T>(
        HttpClient httpClient,
        Func<HttpRequestMessage> requestFactory,
        string serviceName,
        CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            using var request = requestFactory();
            response = await httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new DownstreamServiceException(
                serviceName,
                StatusCodes.Status503ServiceUnavailable,
                "ServiceUnavailable",
                $"{serviceName} is currently unavailable.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DownstreamServiceException(
                serviceName,
                StatusCodes.Status504GatewayTimeout,
                "ServiceTimeout",
                $"{serviceName} did not respond in time.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                var statusCode = (int)response.StatusCode >= 500
                    ? StatusCodes.Status502BadGateway
                    : (int)response.StatusCode;

                throw new DownstreamServiceException(
                    serviceName,
                    statusCode,
                    "DownstreamError",
                    $"{serviceName} returned {(int)response.StatusCode}: {(string.IsNullOrWhiteSpace(body) ? response.ReasonPhrase : body)}");
            }

            var result = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
            if (result is null)
            {
                throw new DownstreamServiceException(
                    serviceName,
                    StatusCodes.Status502BadGateway,
                    "InvalidDownstreamResponse",
                    $"{serviceName} returned an empty JSON response.");
            }

            return result;
        }
    }
}
