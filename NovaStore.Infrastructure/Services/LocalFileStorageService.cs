using Microsoft.AspNetCore.Hosting;
using NovaStore.Application.DTOs;
using NovaStore.Application.Helpers;
using NovaStore.Application.Interfaces;

namespace NovaStore.Infrastructure.Services;

public class LocalFileStorageService(IWebHostEnvironment environment) : IFileStorageService
{
    public async Task<FileUploadResult> SaveImageAsync(
        FileUploadRequest request,
        CancellationToken ct = default)
    {
        var (isValid, errorMessage, ext) = FileStorageHelper.ValidateImageFile(request.FileName, request.Length);
        if (!isValid)
            return new FileUploadResult { IsSuccess = false, ErrorMessage = errorMessage };

        await using var buffer = new MemoryStream();
        await request.Content.CopyToAsync(buffer, ct);
        if (buffer.Length <= 0 || buffer.Length > NovaStore.Domain.Constants.DomainConstants.MaxUploadSizeBytes)
        {
            return new FileUploadResult
            {
                IsSuccess = false,
                ErrorMessage = "Dung lượng ảnh không hợp lệ hoặc vượt quá giới hạn 2MB."
            };
        }

        buffer.Position = 0;
        if (!FileStorageHelper.ValidateImageSignature(buffer, ext))
        {
            return new FileUploadResult
            {
                IsSuccess = false,
                ErrorMessage = "Nội dung tệp không khớp định dạng ảnh hợp lệ (.jpg, .png hoặc .webp)."
            };
        }
        buffer.Position = 0;

        var safeFolder = new string((request.Folder ?? "products")
            .Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')
            .ToArray())
            .ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(safeFolder))
            safeFolder = "products";

        var webRoot = string.IsNullOrWhiteSpace(environment.WebRootPath)
            ? Path.Combine(environment.ContentRootPath, "wwwroot")
            : environment.WebRootPath;

        var uploadDir = Path.Combine(webRoot, "uploads", safeFolder);
        Directory.CreateDirectory(uploadDir);

        var fileName = FileStorageHelper.GenerateSafeFileName(ext);
        var fullPath = Path.Combine(uploadDir, fileName);

        await using var targetStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await buffer.CopyToAsync(targetStream, ct);

        return new FileUploadResult
        {
            IsSuccess = true,
            PublicUrl = $"/uploads/{safeFolder}/{fileName}"
        };
    }

    public void DeleteIfLocalUpload(string? publicUrl)
    {
        if (string.IsNullOrWhiteSpace(publicUrl) || !publicUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return;

        var webRoot = string.IsNullOrWhiteSpace(environment.WebRootPath)
            ? Path.Combine(environment.ContentRootPath, "wwwroot")
            : environment.WebRootPath;

        var relative = publicUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(webRoot, relative));
        var uploadsRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads"))
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (fullPath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
