using System.Text.Json;

namespace LensFlow.IntegrationTests.Infrastructure;

internal static class HttpResponseMessageExtensions
{
    public static async Task<string?> ReadErrorCodeAsync(
        this HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement.TryGetProperty(
            "code",
            out var code)
                ? code.GetString()
                : null;
    }
}
