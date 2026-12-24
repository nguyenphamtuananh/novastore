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

    public static bool ValidateImageSignature(Stream content, string normalizedExtension)
    {
        if (content is null)
            return false;

        Span<byte> header = stackalloc byte[12];
        var originalPosition = content.CanSeek ? content.Position : 0;
        if (content.CanSeek)
            content.Position = 0;

        var totalRead = 0;
        while (totalRead < header.Length)
        {
            var read = content.Read(header[totalRead..]);
            if (read == 0)
                break;
            totalRead += read;
        }

        if (content.CanSeek)
            content.Position = originalPosition;

        var ext = normalizedExtension.ToLowerInvariant();
        if (ext is ".jpg" or ".jpeg")
        {
            return totalRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        }

        if (ext == ".png")
        {
            return totalRead >= 8 &&
                   header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                   header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
        }

        if (ext == ".webp")
        {
            return totalRead >= 12 &&
                   header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' &&
                   header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P';
        }

        return false;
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
