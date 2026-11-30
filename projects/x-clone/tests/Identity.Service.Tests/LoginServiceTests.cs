using Identity.Service.Contracts;
using Identity.Service.Data;
using Identity.Service.Exceptions;
using Identity.Service.Models;
using Identity.Service.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Identity.Service.Tests;

public class LoginServiceTests
{
    private static AppDbContext NewDbContext()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task Authenticate_returns_user_for_correct_credentials()
    {
        AppDbContext db = NewDbContext();
        RegistrationService registration = new(db, new PasswordHasher<User>());
        User created = await registration.RegisterAsync(
            new RegisterRequest("alice", "alice@example.com", "password123"));

        LoginService login = new(db, new PasswordHasher<User>());
        User authenticated = await login.AuthenticateAsync(
            new LoginRequest("alice", "password123"));

        Assert.Equal(created.Id, authenticated.Id);
    }

    [Fact]
    public async Task Authenticate_throws_for_wrong_password()
    {
        AppDbContext db = NewDbContext();
        RegistrationService registration = new(db, new PasswordHasher<User>());
        await registration.RegisterAsync(
            new RegisterRequest("alice", "alice@example.com", "password123"));

        LoginService login = new(db, new PasswordHasher<User>());

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            login.AuthenticateAsync(new LoginRequest("alice", "wrong-password")));
    }

    [Fact]
    public async Task Authenticate_throws_for_unknown_user()
    {
        AppDbContext db = NewDbContext();
        LoginService login = new(db, new PasswordHasher<User>());

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            login.AuthenticateAsync(new LoginRequest("ghost", "whatever123")));
    }
}
