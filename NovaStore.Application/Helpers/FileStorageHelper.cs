using NovaStore.Domain.Constants;

namespace NovaStore.Application.Helpers;

public static class FileStorageHelper
{
    public static (bool IsValid, string? ErrorMessage, string NormalizedExtension) ValidateImageFile(
        string? fileName,
        long fileSizeBytes)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return (false, "Vui lòng chọn tệp hình ảnh.", string.Empty);

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!DomainConstants.AllowedImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return (
                false,
                "Chỉ chấp nhận tệp ảnh định dạng .jpg, .jpeg, .png hoặc .webp.",
                string.Empty);
        }

        if (fileSizeBytes <= 0)
            return (false, "Tệp hình ảnh rỗng.", string.Empty);

        if (fileSizeBytes > DomainConstants.MaxUploadSizeBytes)
            return (false, "Dung lượng ảnh vượt quá giới hạn 2MB.", string.Empty);

        return (true, null, extension);
    }

    public static string GenerateSafeFileName(string normalizedExtension)
    {
        var shortGuid = Guid.NewGuid().ToString("N")[..16];
        var ext = normalizedExtension.StartsWith('.')
            ? normalizedExtension.ToLowerInvariant()
            : "." + normalizedExtension.ToLowerInvariant();
        return shortGuid + ext;
    }
}
