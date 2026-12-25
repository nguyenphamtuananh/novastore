using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NovaStore.Application.DTOs;
using NovaStore.Application.Helpers;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Domain.Constants;

namespace NovaStore.Infrastructure.Services;

public class SupabaseStorageFileStorageService(
    IHttpClientFactory httpClientFactory,
    IOptions<SupabaseStorageOptions> optionsAccessor,
    LocalFileStorageService localFallback,
    ILogger<SupabaseStorageFileStorageService> logger) : IFileStorageService
{
    private readonly SupabaseStorageOptions _options = optionsAccessor.Value;

    public async Task<FileUploadResult> SaveImageAsync(
        FileUploadRequest request,
        CancellationToken ct = default)
    {
        if (!_options.IsConfigured)
            return await localFallback.SaveImageAsync(request, ct);

        var (isValid, errorMessage, ext) = FileStorageHelper.ValidateImageFile(request.FileName, request.Length);
        if (!isValid)
            return new FileUploadResult { IsSuccess = false, ErrorMessage = errorMessage };

        await using var buffer = new MemoryStream();
        await request.Content.CopyToAsync(buffer, ct);
        if (buffer.Length <= 0 || buffer.Length > DomainConstants.MaxUploadSizeBytes)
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

        var safeFolder = new string((request.Folder ?? "products")
            .Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')
            .ToArray())
            .ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(safeFolder))
            safeFolder = "products";

        var fileName = FileStorageHelper.GenerateSafeFileName(ext);
        var objectPath = $"{safeFolder}/{fileName}";
        var contentType = ResolveContentType(ext);
        var projectUrl = _options.ProjectUrl.Trim().TrimEnd('/');
        var bucket = _options.Bucket.Trim();
        var key = _options.ServiceRoleKey.Trim();
        var fileBytes = buffer.ToArray();

        try
        {
            var client = httpClientFactory.CreateClient("SupabaseStorage");
            var (statusCode, body) = await UploadObjectAsync(client, projectUrl, bucket, objectPath, key, fileBytes, contentType, ct);

            if (statusCode == HttpStatusCode.NotFound &&
                body.Contains("Bucket not found", StringComparison.OrdinalIgnoreCase))
            {
                await TryEnsurePublicBucketAsync(client, projectUrl, bucket, key, ct);
                (statusCode, body) = await UploadObjectAsync(client, projectUrl, bucket, objectPath, key, fileBytes, contentType, ct);
            }

            if ((int)statusCode is >= 200 and < 300)
            {
                var publicUrl = $"{projectUrl}/storage/v1/object/public/{bucket}/{objectPath}";
                return new FileUploadResult
                {
                    IsSuccess = true,
                    PublicUrl = publicUrl
                };
            }

            logger.LogWarning(
                "Supabase Storage upload failed for {ObjectPath}: {StatusCode} {Body}",
                objectPath,
                statusCode,
                body);

            return new FileUploadResult
            {
                IsSuccess = false,
                ErrorMessage = $"Tải ảnh lên Supabase Storage thất bại ({(int)statusCode})."
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Supabase Storage upload exception for {ObjectPath}", objectPath);
            return new FileUploadResult
            {
                IsSuccess = false,
                ErrorMessage = "Không thể kết nối tới Supabase Storage. Vui lòng thử lại."
            };
        }
    }

    public void DeleteIfLocalUpload(string? publicUrl)
    {
        localFallback.DeleteIfLocalUpload(publicUrl);

        if (!_options.IsConfigured || string.IsNullOrWhiteSpace(publicUrl))
            return;

        var projectUrl = _options.ProjectUrl.Trim().TrimEnd('/');
        var bucket = _options.Bucket.Trim();
        var publicPrefix = $"{projectUrl}/storage/v1/object/public/{bucket}/";

        if (!publicUrl.StartsWith(publicPrefix, StringComparison.OrdinalIgnoreCase))
            return;

        var objectPath = publicUrl[publicPrefix.Length..].TrimStart('/');
        if (string.IsNullOrWhiteSpace(objectPath))
            return;

        var key = _options.ServiceRoleKey.Trim();
        _ = Task.Run(async () =>
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var client = httpClientFactory.CreateClient("SupabaseStorage");
                using var req = new HttpRequestMessage(HttpMethod.Delete, $"{projectUrl}/storage/v1/object/{bucket}/{objectPath}");
                ApplySupabaseAuth(req, key);
                using var resp = await client.SendAsync(req, cts.Token);
                if (!resp.IsSuccessStatusCode)
                {
                    var body = await resp.Content.ReadAsStringAsync(cts.Token);
                    logger.LogDebug("Supabase Storage delete warning for {ObjectPath}: {StatusCode} {Body}", objectPath, resp.StatusCode, body);
                }
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Supabase Storage delete cleanup exception for {ObjectPath}", objectPath);
            }
        });
    }

    private static async Task<(HttpStatusCode StatusCode, string Body)> UploadObjectAsync(
        HttpClient client,
        string projectUrl,
        string bucket,
        string objectPath,
        string key,
        byte[] fileBytes,
        string contentType,
        CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{projectUrl}/storage/v1/object/{bucket}/{objectPath}");
        ApplySupabaseAuth(req, key);
        req.Headers.TryAddWithoutValidation("x-upsert", "true");

        var content = new ByteArrayContent(fileBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        req.Content = content;

        using var resp = await client.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        return (resp.StatusCode, body);
    }

    private async Task TryEnsurePublicBucketAsync(
        HttpClient client,
        string projectUrl,
        string bucket,
        string key,
        CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{projectUrl}/storage/v1/bucket");
            ApplySupabaseAuth(req, key);
            var payload = JsonSerializer.Serialize(new
            {
                id = bucket,
                name = bucket,
                @public = true
            });
            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            using var resp = await client.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync(ct);
                logger.LogWarning("Supabase Storage auto-create bucket failed ({StatusCode}): {Body}", resp.StatusCode, body);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Supabase Storage auto-create bucket exception for {Bucket}", bucket);
        }
    }

    private static void ApplySupabaseAuth(HttpRequestMessage request, string key)
    {
        request.Headers.TryAddWithoutValidation("apikey", key);
        if (!key.StartsWith("sb_secret_", StringComparison.OrdinalIgnoreCase))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }
    }

    private static string ResolveContentType(string ext) => ext.ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "application/octet-stream"
    };
}
