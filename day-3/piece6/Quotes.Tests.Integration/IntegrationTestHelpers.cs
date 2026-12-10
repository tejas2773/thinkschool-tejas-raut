using System.Net;
using System.Text.Json;
using System.Net.Http.Json;

namespace Quotes.Tests.Integration;

internal static class IntegrationTestHelpers
{
    public static async Task<int> CreateQuoteAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/quotes",
            new { author = "Integration author", text = "An integration-test quote" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("id").GetInt32();
    }

    public static async Task<int> CreateCollectionAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/collections/",
            new { name = "Integration favorites", ownerId = 1 });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("id").GetInt32();
    }
}
