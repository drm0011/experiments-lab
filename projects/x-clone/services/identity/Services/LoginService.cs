using Identity.Service.Contracts;
using Identity.Service.Data;
using Identity.Service.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Identity.Service.Services;

public class InvalidCredentialsException() : Exception("Invalid username or password.");

public class LoginService(AppDbContext dbContext, PasswordHasher<User> passwordHasher)
{
    public async Task<User> AuthenticateAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        User? user = await dbContext.Users
            .SingleOrDefaultAsync(u => u.Username == request.Username, cancellationToken);

        if (user is null)
        {
            throw new InvalidCredentialsException();
        }

        PasswordVerificationResult result =
            passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (result != PasswordVerificationResult.Success)
        {
            throw new InvalidCredentialsException();
        }

        return user;
    }
}
