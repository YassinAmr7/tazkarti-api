using Microsoft.EntityFrameworkCore;
using Tazkarti.API.Common;
using Tazkarti.API.Common.Exceptions;
using Tazkarti.API.Data;
using Tazkarti.API.DTOs.Auth;
using Tazkarti.API.Models.Entities;
using Tazkarti.API.Models.Enums;
using Tazkarti.API.Services.Interfaces;

namespace Tazkarti.API.Services.Implementations;

public class AuthService : IAuthService
{
    private const int BcryptWorkFactor = 11;

    private readonly AppDbContext _context;
    private readonly ITokenService _tokenService;

    public AuthService(AppDbContext context, ITokenService tokenService)
    {
        _context = context;
        _tokenService = tokenService;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var email = NormalizeEmail(dto.Email);

        bool emailTaken = await _context.Users.AnyAsync(u => u.Email == email);
        if (emailTaken)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, BcryptWorkFactor),
            Role = UserRole.Client,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // two requests with the same email at the same time
            throw new ConflictException("An account with this email already exists.");
        }

        return BuildAuthResponse(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var email = NormalizeEmail(dto.Email);
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        return BuildAuthResponse(user);
    }

    public async Task<UserProfileDto> GetProfileAsync(int userId)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
        {
            throw new NotFoundException("User not found.");
        }

        return MapToProfile(user);
    }

    private AuthResponseDto BuildAuthResponse(User user)
    {
        JwtToken jwt = _tokenService.CreateToken(user);

        return new AuthResponseDto
        {
            Token = jwt.Token,
            ExpiresAt = jwt.ExpiresAt,
            User = MapToProfile(user)
        };
    }

    private static UserProfileDto MapToProfile(User user)
    {
        return new UserProfileDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        };
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
}
