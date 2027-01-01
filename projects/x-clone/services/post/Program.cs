using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Post.Service.Contracts;
using Post.Service.Data;
using Post.Service.Exceptions;
using Post.Service.Outbox;
using Post.Service.Services;
using PostEntity = Post.Service.Models.Post;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PostsDb")
        ?? throw new InvalidOperationException("Connection string 'PostsDb' is not configured.")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<PostService>();
builder.Services.AddSingleton<IOutboxPublisher, RabbitMqOutboxPublisher>();
builder.Services.AddHostedService<OutboxRelay>();

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

string jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key is not configured.");
string jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "x-clone";
string jwtAudience = builder.Configuration["Jwt:Audience"] ?? "x-clone";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization();

WebApplication app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    for (int attempt = 1; ; attempt++)
    {
        try
        {
            db.Database.Migrate();
            break;
        }
        catch when (attempt < 10)
        {
            Thread.Sleep(3000);
        }
    }
}

app.UseCors();

app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();

app.MapGet("/health", () => Results.Ok(new { service = "post", status = "ok" }));

app.MapPost("/posts", async (CreatePostRequest request, ClaimsPrincipal principal, PostService posts, CancellationToken ct) =>
{
    if (!Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out Guid authorId))
    {
        return Results.Unauthorized();
    }

    PostEntity post = await posts.CreateAsync(authorId, request, ct);
    return Results.Created($"/posts/{post.Id}", new PostResponse(post.Id, post.AuthorId, post.Content, post.CreatedAt));
}).RequireAuthorization();

app.MapGet("/posts", async (ClaimsPrincipal principal, PostService posts, CancellationToken ct) =>
{
    if (!Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out Guid authorId))
    {
        return Results.Unauthorized();
    }

    List<PostResponse> result = await posts.ListByAuthorAsync(authorId, ct);
    return Results.Ok(result);
}).RequireAuthorization();

app.Run();

public partial class Program { }
