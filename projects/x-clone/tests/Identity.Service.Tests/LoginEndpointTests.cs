using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Identity.Service.Tests;

public class LoginEndpointTests : IClassFixture<IdentityApiFactory>
{
    private readonly IdentityApiFactory _factory;

    public LoginEndpointTests(IdentityApiFactory factory)
    {
        _factory = factory;
    }

    private string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 9, 31)];

    private async Task RegisterAsync(HttpClient client, string username, string password)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("/register",
            new { username, email = $"{username}@example.com", password });
        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Login_returns_200_with_token_for_correct_credentials()
    {
        HttpClient client = _factory.CreateClient();
        string username = Unique("user");
        await RegisterAsync(client, username, "password123");

        HttpResponseMessage response = await client.PostAsJsonAsync("/login",
            new { username, password = "password123" });
        LoginResponse body = (await response.Content.ReadFromJsonAsync<LoginResponse>())!;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(username, body.Username);
        Assert.False(string.IsNullOrEmpty(body.Token));

        JwtSecurityToken token = new JwtSecurityTokenHandler().ReadJwtToken(body.Token);
        Assert.Equal(body.Id.ToString(), token.Subject);
    }

    [Fact]
    public async Task Login_returns_401_for_wrong_password()
    {
        HttpClient client = _factory.CreateClient();
        string username = Unique("user");
        await RegisterAsync(client, username, "password123");

        HttpResponseMessage response = await client.PostAsJsonAsync("/login",
            new { username, password = "wrong-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_returns_401_for_unknown_user()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync("/login",
            new { username = "ghost", password = "whatever123" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private record LoginResponse(Guid Id, string Username, string Email, string Token);
}
