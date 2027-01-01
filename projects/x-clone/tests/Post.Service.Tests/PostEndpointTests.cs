using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Post.Service.Tests;

public class PostApiFactory : WebApplicationFactory<Program>
{
    public static readonly string TestJwtKey =
        Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));

    public static string TestConnectionString =>
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
        ?? "Host=localhost;Port=5433;Database=posts_test_db;Username=xclone;Password=xclone-dev";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostsDb", TestConnectionString);
        builder.UseSetting("Jwt:Key", TestJwtKey);
    }

    public static string IssueToken(Guid userId)
    {
        SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(TestJwtKey));
        SigningCredentials credentials = new(key, SecurityAlgorithms.HmacSha256);
        JwtSecurityToken token = new(
            issuer: "x-clone",
            audience: "x-clone",
            claims: [new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())],
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public class PostEndpointTests : IClassFixture<PostApiFactory>
{
    private readonly PostApiFactory _factory;

    public PostEndpointTests(PostApiFactory factory)
    {
        _factory = factory;
    }

    private HttpClient ClientWithToken(Guid userId)
    {
        HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", PostApiFactory.IssueToken(userId));
        return client;
    }

    [Fact]
    public async Task Create_returns_401_without_token()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync("/posts", new { content = "hello" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_and_list_roundtrip_for_the_same_author()
    {
        Guid userId = Guid.NewGuid();
        HttpClient client = ClientWithToken(userId);

        HttpResponseMessage created = await client.PostAsJsonAsync("/posts", new { content = "first post" });
        PostBody post = (await created.Content.ReadFromJsonAsync<PostBody>())!;

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(userId, post.AuthorId);
        Assert.Equal("first post", post.Content);

        HttpResponseMessage listResponse = await client.GetAsync("/posts");
        List<PostBody> list = (await listResponse.Content.ReadFromJsonAsync<List<PostBody>>())!;

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Single(list);
        Assert.Equal(post.Id, list[0].Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_returns_400_for_empty_content(string content)
    {
        HttpClient client = ClientWithToken(Guid.NewGuid());

        HttpResponseMessage response = await client.PostAsJsonAsync("/posts", new { content });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_returns_400_for_content_over_280_characters()
    {
        HttpClient client = ClientWithToken(Guid.NewGuid());

        HttpResponseMessage response = await client.PostAsJsonAsync("/posts", new { content = new string('a', 281) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_does_not_leak_other_authors_posts()
    {
        Guid alice = Guid.NewGuid();
        Guid bob = Guid.NewGuid();

        await ClientWithToken(alice).PostAsJsonAsync("/posts", new { content = "alice here" });
        await ClientWithToken(bob).PostAsJsonAsync("/posts", new { content = "bob here" });

        List<PostBody> bobList =
            (await ClientWithToken(bob).GetFromJsonAsync<List<PostBody>>("/posts"))!;

        Assert.All(bobList, post => Assert.Equal(bob, post.AuthorId));
        Assert.DoesNotContain(bobList, post => post.Content == "alice here");
    }

    private record PostBody(Guid Id, Guid AuthorId, string Content, DateTime CreatedAt);
}
