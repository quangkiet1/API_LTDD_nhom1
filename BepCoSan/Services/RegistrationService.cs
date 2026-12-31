using BepCoSan.Data;
using BepCoSan.Dtos;
using BepCoSan.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BepCoSan.Services;

public sealed class RegistrationService : IRegistrationService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;

    public RegistrationService(AppDbContext db, IPasswordHasher<User> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    public async Task<RegisterResponse?> RegisterAsync(
        RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var normalizedEmail = email.ToUpperInvariant();

        if (await _db.Users.AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            return null;
        }

        var user = new User
        {
            DisplayName = request.DisplayName.Trim(),
            Email = email,
            NormalizedEmail = normalizedEmail
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Another request may have inserted the same email after the initial check.
            _db.Entry(user).State = EntityState.Detached;
            if (await _db.Users.AnyAsync(existing => existing.NormalizedEmail == normalizedEmail, cancellationToken))
            {
                return null;
            }

            throw;
        }

        return new RegisterResponse(user.UserId, user.DisplayName, user.Email);
    }
}
