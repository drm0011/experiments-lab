using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Identity.Service.Tests;

public class MeEndpointTests : IClassFixture<IdentityApiFactory>
{
    private readonly IdentityApiFactory _factory;

    public MeEndpointTests(IdentityApiFactory factory)
    {
        _factory = factory;
    }

    private string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 9, 31)];

    [Fact]
    public async Task Me_returns_401_without_token()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_returns_401_for_garbage_token()
    {
        HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "not-a-real-token");

        HttpResponseMessage response = await client.GetAsync("/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_returns_profile_for_valid_token()
    {
        HttpClient client = _factory.CreateClient();
        string username = Unique("user");
        string email = $"{username}@example.com";

        HttpResponseMessage register = await client.PostAsJsonAsync("/register",
            new { username, email, password = "password123" });
        RegisterBody registered = (await register.Content.ReadFromJsonAsync<RegisterBody>())!;

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", registered.Token);
        HttpResponseMessage response = await client.GetAsync("/me");
        MeBody body = (await response.Content.ReadFromJsonAsync<MeBody>())!;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(registered.Id.ToString(), body.Id);
        Assert.Equal(username, body.Username);
        Assert.Equal(email, body.Email);
    }

    private record RegisterBody(Guid Id, string Username, string Email, string Token);
    private record MeBody(string? Id, string? Username, string? Email);
}
