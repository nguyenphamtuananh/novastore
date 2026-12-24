using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NovaStore.Application.DTOs;
using NovaStore.Application.Interfaces;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Constants;
using NovaStore.Domain.Entities;
using NovaStore.Infrastructure.Persistence;

namespace NovaStore.Infrastructure.Services;

public class AuthService(
    NovaStoreDbContext db,
    IPasswordHasher<AppUser> passwordHasher) : IAuthService
{
    public async Task<OperationResult<AppUser>> AuthenticateAsync(
        string usernameOrEmail,
        string password,
        CancellationToken ct = default)
    {
        var key = usernameOrEmail.Trim().ToLowerInvariant();
        var user = await db.AppUsers
            .FirstOrDefaultAsync(u =>
                u.Username.ToLower() == key || u.Email.ToLower() == key, ct);

        if (user is null)
            return OperationResult<AppUser>.Fail("Tài khoản hoặc mật khẩu không chính xác.");

        var verify = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verify == PasswordVerificationResult.Failed)
            return OperationResult<AppUser>.Fail("Tài khoản hoặc mật khẩu không chính xác.");

        if (!user.IsActive)
            return OperationResult<AppUser>.Fail("Tài khoản của bạn đã bị tạm khóa.");

        if (verify == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            await db.SaveChangesAsync(ct);
        }

        return OperationResult<AppUser>.Ok(user);
    }

    public async Task<OperationResult<AppUser>> RegisterAsync(
        RegisterViewModel model,
        CancellationToken ct = default)
    {
        var username = model.Username.Trim();
        var usernameLower = username.ToLowerInvariant();
        var email = model.Email.Trim().ToLowerInvariant();

        if (await db.AppUsers.AnyAsync(u => u.Username.ToLower() == usernameLower, ct))
            return OperationResult<AppUser>.Fail("Tên đăng nhập đã được sử dụng.");

        if (await db.AppUsers.AnyAsync(u => u.Email.ToLower() == email, ct))
            return OperationResult<AppUser>.Fail("Email đã được đăng ký trước đó.");

        var user = new AppUser
        {
            Username = username,
            FullName = model.FullName.Trim(),
            Email = email,
            Phone = model.Phone?.Trim(),
            Address = model.Address?.Trim(),
            AvatarUrl = DomainConstants.PlaceholderImageUrl,
            Role = DomainConstants.Roles.Customer,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, model.Password);

        db.AppUsers.Add(user);
        await db.SaveChangesAsync(ct);

        return OperationResult<AppUser>.Ok(user, "Đăng ký tài khoản thành công.");
    }

    public Task<AppUser?> GetByIdAsync(int userId, CancellationToken ct = default)
    {
        return db.AppUsers.FirstOrDefaultAsync(u => u.Id == userId, ct);
    }

    public async Task<OperationResult<AppUser>> UpdateProfileAsync(
        int userId,
        ProfileViewModel model,
        string? newAvatarUrl = null,
        CancellationToken ct = default)
    {
        var user = await db.AppUsers.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return OperationResult<AppUser>.Fail("Không tìm thấy tài khoản.");

        user.FullName = model.FullName.Trim();
        user.Phone = model.Phone?.Trim();
        user.Address = model.Address?.Trim();
        user.DateOfBirth = model.DateOfBirth.HasValue
            ? DateTime.SpecifyKind(model.DateOfBirth.Value.Date, DateTimeKind.Utc)
            : null;
        if (!string.IsNullOrWhiteSpace(newAvatarUrl))
        {
            user.AvatarUrl = newAvatarUrl;
        }

        await db.SaveChangesAsync(ct);
        return OperationResult<AppUser>.Ok(user, "Cập nhật thông tin cá nhân thành công.");
    }
}
