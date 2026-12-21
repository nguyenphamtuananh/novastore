using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Utils;
using NovaStore.Application.DTOs;
using NovaStore.Application.Helpers;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Application.Validators;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Entities;
using NovaStore.Domain.Enums;
using NovaStore.Infrastructure.Persistence;

namespace NovaStore.Infrastructure.Services;

public partial class EmailMarketingService(
    HttpClient httpClient,
    NovaStoreDbContext db,
    IOptions<MailChimpOptions> mailChimpAccessor,
    IOptions<SmtpOptions> smtpAccessor,
    IWebHostEnvironment env,
    ILogger<EmailMarketingService> logger) : IEmailMarketingService
{
    private readonly MailChimpOptions _mailChimp = mailChimpAccessor.Value;
    private readonly SmtpOptions _smtp = smtpAccessor.Value;

    public bool MailChimpConfigured => _mailChimp.IsConfigured;
    public bool SmtpConfigured => _smtp.IsConfigured;

    public async Task<NewsletterSubscribeResult> SubscribeAsync(
        NewsletterSubscribeRequest request,
        CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var fullName = request.FullName?.Trim();

        var existing = await db.NewsletterSubscribers
            .FirstOrDefaultAsync(s => s.Email == email, ct);

        if (existing is null)
        {
            existing = new NewsletterSubscriber
            {
                Email = email,
                FullName = fullName,
                SubscribedAt = DateTime.UtcNow,
                IsSyncedToMailChimp = false,
                MailChimpStatus = _mailChimp.IsConfigured ? "PendingSync" : "LocalOnly"
            };
            db.NewsletterSubscribers.Add(existing);
            await db.SaveChangesAsync(ct);
        }
        else if (!string.IsNullOrWhiteSpace(fullName) && string.IsNullOrWhiteSpace(existing.FullName))
        {
            existing.FullName = fullName;
            await db.SaveChangesAsync(ct);
        }

        var synced = false;
        if (_mailChimp.IsConfigured)
        {
            var syncResult = await SyncMemberToMailChimpAsync(email, fullName, ct);
            existing.IsSyncedToMailChimp = syncResult.IsSuccess;
            existing.MailChimpStatus = syncResult.IsSuccess ? "Subscribed" : syncResult.Note;
            synced = syncResult.IsSuccess;
            await db.SaveChangesAsync(ct);
        }

        var message = synced
            ? "Đăng ký nhận tin thành công và đã đồng bộ MailChimp."
            : "Đăng ký nhận tin thành công! Cảm ơn bạn đã theo dõi NovaStore.";

        return new NewsletterSubscribeResult
        {
            IsSuccess = true,
            Message = message,
            SyncedToMailChimp = synced
        };
    }

    public async Task<MarketingDashboardViewModel> GetDashboardAsync(CancellationToken ct = default)
    {
        var subscribers = await db.NewsletterSubscribers
            .AsNoTracking()
            .OrderByDescending(s => s.SubscribedAt)
            .ToListAsync(ct);

        var campaigns = await db.EmailCampaigns
            .AsNoTracking()
            .OrderByDescending(c => c.SentAt)
            .ToListAsync(ct);

        return new MarketingDashboardViewModel
        {
            MailChimpConfigured = _mailChimp.IsConfigured,
            SmtpConfigured = _smtp.IsConfigured,
            Subscribers = subscribers,
            Campaigns = campaigns,
            NewCampaign = new SendCampaignViewModel
            {
                Channel = _smtp.IsConfigured ? EmailChannel.Smtp : EmailChannel.MailChimp
            }
        };
    }

    public async Task<OperationResult<EmailCampaign>> SendCampaignAsync(
        SendCampaignViewModel model,
        string baseUrl,
        CancellationToken ct = default)
    {
        var validation = EmailCampaignValidator.Validate(model);
        if (!validation.IsSuccess)
            return OperationResult<EmailCampaign>.Fail(validation.ErrorMessage!);

        var absoluteHtml = SeoHelper.RewriteHtmlRelativeLinks(model.HtmlContent, baseUrl);
        var subscribers = await db.NewsletterSubscribers
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .ToListAsync(ct);

        var campaign = new EmailCampaign
        {
            Title = model.Title.Trim(),
            Subject = model.Subject.Trim(),
            PreviewText = model.PreviewText?.Trim(),
            HtmlContent = absoluteHtml,
            Channel = model.Channel,
            RecipientCount = subscribers.Count,
            SentAt = DateTime.UtcNow
        };

        // Strictly respect the admin-selected channel — NEVER silently switch channels.
        if (model.Channel == EmailChannel.MailChimp)
        {
            if (!_mailChimp.IsConfigured)
            {
                campaign.IsSuccess = false;
                campaign.StatusNote = "Chưa cấu hình MailChimp API Key / ServerPrefix / AudienceId.";
                db.EmailCampaigns.Add(campaign);
                await db.SaveChangesAsync(ct);
                return OperationResult<EmailCampaign>.Fail(campaign.StatusNote);
            }

            var mcResult = await SendViaMailChimpAsync(campaign, ct);
            campaign.IsSuccess = mcResult.IsSuccess;
            campaign.StatusNote = mcResult.Note;
        }
        else
        {
            if (!_smtp.IsConfigured)
            {
                campaign.IsSuccess = false;
                campaign.StatusNote = "Chưa cấu hình Gmail SMTP (Host / Username / Password).";
                db.EmailCampaigns.Add(campaign);
                await db.SaveChangesAsync(ct);
                return OperationResult<EmailCampaign>.Fail(campaign.StatusNote);
            }

            if (subscribers.Count == 0)
            {
                campaign.IsSuccess = false;
                campaign.StatusNote = "Chưa có người đăng ký nhận tin trong hệ thống.";
                db.EmailCampaigns.Add(campaign);
                await db.SaveChangesAsync(ct);
                return OperationResult<EmailCampaign>.Fail(campaign.StatusNote);
            }

            var realSubscribers = subscribers
                .Where(s => !IsPlaceholderDemoEmail(s.Email))
                .ToList();
            var skippedDemoCount = subscribers.Count - realSubscribers.Count;

            if (realSubscribers.Count == 0)
            {
                campaign.IsSuccess = false;
                campaign.RecipientCount = 0;
                campaign.StatusNote = "Chỉ có địa chỉ email mẫu (@example.com) trong danh sách. Vui lòng đăng ký ít nhất 1 email thật ở trang chủ trước khi gửi SMTP.";
                db.EmailCampaigns.Add(campaign);
                await db.SaveChangesAsync(ct);
                return OperationResult<EmailCampaign>.Fail(campaign.StatusNote);
            }

            var smtpResult = await SendViaSmtpAsync(campaign, realSubscribers, baseUrl, skippedDemoCount, ct);
            campaign.IsSuccess = smtpResult.IsSuccess;
            campaign.StatusNote = smtpResult.Note;
            campaign.RecipientCount = smtpResult.SentCount;
        }

        db.EmailCampaigns.Add(campaign);
        await db.SaveChangesAsync(ct);

        return campaign.IsSuccess
            ? OperationResult<EmailCampaign>.Ok(campaign, campaign.StatusNote)
            : OperationResult<EmailCampaign>.Fail(campaign.StatusNote ?? "Gửi chiến dịch thất bại.");
    }

    private async Task<(bool IsSuccess, string Note)> SyncMemberToMailChimpAsync(
        string email,
        string? fullName,
        CancellationToken ct)
    {
        try
        {
            var subscriberHash = Convert.ToHexString(
                MD5.HashData(Encoding.UTF8.GetBytes(email.ToLowerInvariant()))).ToLowerInvariant();
            var url = $"https://{_mailChimp.ServerPrefix.Trim()}.api.mailchimp.com/3.0/lists/{Uri.EscapeDataString(_mailChimp.AudienceId.Trim())}/members/{subscriberHash}";

            var payload = new
            {
                email_address = email,
                status_if_new = "subscribed",
                status = "subscribed",
                merge_fields = new
                {
                    FNAME = fullName ?? string.Empty
                }
            };

            using var request = new HttpRequestMessage(HttpMethod.Put, url);
            request.Headers.Authorization = BuildMailChimpAuth();
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await httpClient.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return (true, "Subscribed");

            var body = await response.Content.ReadAsStringAsync(ct);
            logger.LogWarning("MailChimp sync failed: {StatusCode} {Body}", response.StatusCode, body);
            return (false, $"SyncError ({(int)response.StatusCode})");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "MailChimp member sync exception for {Email}", email);
            return (false, "SyncException");
        }
    }

    private async Task<(bool IsSuccess, string Note)> SendViaMailChimpAsync(
        EmailCampaign campaign,
        CancellationToken ct)
    {
        try
        {
            var apiBase = $"https://{_mailChimp.ServerPrefix.Trim()}.api.mailchimp.com/3.0";

            // 1. Create campaign
            var createPayload = new
            {
                type = "regular",
                recipients = new
                {
                    list_id = _mailChimp.AudienceId.Trim()
                },
                settings = new
                {
                    subject_line = campaign.Subject,
                    preview_text = campaign.PreviewText ?? string.Empty,
                    title = campaign.Title,
                    from_name = string.IsNullOrWhiteSpace(_mailChimp.FromName) ? "NovaStore" : _mailChimp.FromName,
                    reply_to = string.IsNullOrWhiteSpace(_mailChimp.ReplyTo) ? _smtp.FromEmail : _mailChimp.ReplyTo
                }
            };

            using var createReq = new HttpRequestMessage(HttpMethod.Post, $"{apiBase}/campaigns");
            createReq.Headers.Authorization = BuildMailChimpAuth();
            createReq.Content = new StringContent(JsonSerializer.Serialize(createPayload), Encoding.UTF8, "application/json");

            using var createResp = await httpClient.SendAsync(createReq, ct);
            var createBody = await createResp.Content.ReadAsStringAsync(ct);
            if (!createResp.IsSuccessStatusCode)
            {
                logger.LogWarning("MailChimp create campaign failed: {Status} {Body}", createResp.StatusCode, createBody);
                return (false, $"MailChimp tạo chiến dịch lỗi ({(int)createResp.StatusCode}).");
            }

            using var doc = JsonDocument.Parse(createBody);
            var campaignId = doc.RootElement.GetProperty("id").GetString();

            // 2. Set HTML content
            using var contentReq = new HttpRequestMessage(HttpMethod.Put, $"{apiBase}/campaigns/{campaignId}/content");
            contentReq.Headers.Authorization = BuildMailChimpAuth();
            contentReq.Content = new StringContent(
                JsonSerializer.Serialize(new { html = campaign.HtmlContent }),
                Encoding.UTF8,
                "application/json");

            using var contentResp = await httpClient.SendAsync(contentReq, ct);
            if (!contentResp.IsSuccessStatusCode)
            {
                return (false, $"MailChimp cập nhật nội dung lỗi ({(int)contentResp.StatusCode}).");
            }

            // 3. Send campaign
            using var sendReq = new HttpRequestMessage(HttpMethod.Post, $"{apiBase}/campaigns/{campaignId}/actions/send");
            sendReq.Headers.Authorization = BuildMailChimpAuth();
            using var sendResp = await httpClient.SendAsync(sendReq, ct);
            if (!sendResp.IsSuccessStatusCode)
            {
                return (false, $"MailChimp gửi chiến dịch lỗi ({(int)sendResp.StatusCode}).");
            }

            return (true, $"Đã gửi thành công qua MailChimp API (ID: {campaignId}).");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "MailChimp send campaign exception.");
            return (false, $"Lỗi kết nối MailChimp: {ex.Message}");
        }
    }

    private async Task<(bool IsSuccess, int SentCount, string Note)> SendViaSmtpAsync(
        EmailCampaign campaign,
        List<NewsletterSubscriber> subscribers,
        string baseUrl,
        int skippedDemoCount,
        CancellationToken ct)
    {
        var sentCount = 0;
        var host = _smtp.Host.Trim();
        var username = _smtp.Username.Trim();
        var password = _smtp.Password.Trim();
        var fromEmail = string.IsNullOrWhiteSpace(_smtp.FromEmail) ? username : _smtp.FromEmail.Trim();
        var fromName = string.IsNullOrWhiteSpace(_smtp.FromName) ? "NovaStore" : _smtp.FromName.Trim();

        var (preparedHtml, inlineImages) = PrepareInlineImages(campaign.HtmlContent, baseUrl);

        using var client = new SmtpClient { Timeout = 20_000 };
        try
        {
            await ConnectSmtpIpv4Async(client, host, _smtp.Port, _smtp.EnableSsl, ct);
            await client.AuthenticateAsync(username, password, ct);

            foreach (var sub in subscribers)
            {
                ct.ThrowIfCancellationRequested();
                using var message = new MimeMessage();
                message.From.Add(new MailboxAddress(fromName, fromEmail));
                message.To.Add(new MailboxAddress(sub.FullName ?? string.Empty, sub.Email));
                message.Subject = campaign.Subject;

                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = preparedHtml
                };

                foreach (var (filePath, cid) in inlineImages)
                {
                    var resource = await bodyBuilder.LinkedResources.AddAsync(filePath, ct);
                    resource.ContentId = cid;
                }

                message.Body = bodyBuilder.ToMessageBody();
                await client.SendAsync(FormatOptions.Default, new MailKit.SendRequest(message), ct);
                sentCount++;
            }

            var note = skippedDemoCount > 0
                ? $"Đã gửi thành công {sentCount}/{subscribers.Count} email thật qua Gmail SMTP (đã bỏ qua {skippedDemoCount} địa chỉ mẫu @example.com)."
                : $"Đã gửi thành công {sentCount}/{subscribers.Count} email qua Gmail SMTP.";

            return (true, sentCount, note);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SMTP campaign send failed after {SentCount}/{Total} real emails.", sentCount, subscribers.Count);
            return (sentCount > 0, sentCount, $"SMTP gửi được {sentCount}/{subscribers.Count} email. Lỗi: {ex.Message}");
        }
        finally
        {
            if (client.IsConnected)
            {
                try
                {
                    await client.DisconnectAsync(true, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    logger.LogDebug(ex, "SMTP disconnect cleanup warning.");
                }
            }
        }
    }

    private static async Task ConnectSmtpIpv4Async(
        SmtpClient client,
        string host,
        int configuredPort,
        bool enableSsl,
        CancellationToken ct)
    {
        var attempts = new List<(int Port, SecureSocketOptions Security)>();
        if (configuredPort == 465)
        {
            attempts.Add((465, SecureSocketOptions.SslOnConnect));
            attempts.Add((587, SecureSocketOptions.StartTls));
        }
        else
        {
            attempts.Add((configuredPort, enableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto));
            if (enableSsl && configuredPort == 587)
            {
                attempts.Add((465, SecureSocketOptions.SslOnConnect));
            }
        }

        IPAddress[] ipv4Addresses;
        try
        {
            ipv4Addresses = await Dns.GetHostAddressesAsync(host, AddressFamily.InterNetwork, ct);
        }
        catch
        {
            ipv4Addresses = [];
        }

        if (ipv4Addresses.Length == 0)
        {
            var fallback = attempts[0];
            await client.ConnectAsync(host, fallback.Port, fallback.Security, ct);
            return;
        }

        Exception? lastError = null;
        foreach (var (port, security) in attempts)
        {
            foreach (var ip in ipv4Addresses)
            {
                ct.ThrowIfCancellationRequested();
                Socket? socket = null;
                try
                {
                    using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    connectCts.CancelAfter(TimeSpan.FromSeconds(15));

                    socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                    await socket.ConnectAsync(ip, port, connectCts.Token);
                    await client.ConnectAsync(socket, host, port, security, connectCts.Token);
                    return;
                }
                catch (Exception ex)
                {
                    lastError = ex;
                    if (socket is not null && !client.IsConnected)
                    {
                        socket.Dispose();
                    }
                    if (client.IsConnected)
                    {
                        try { await client.DisconnectAsync(false, CancellationToken.None); } catch { }
                    }
                }
            }
        }

        throw lastError ?? new SocketException((int)SocketError.TimedOut);
    }

    private (string Html, Dictionary<string, string> InlineImages) PrepareInlineImages(string html, string baseUrl)
    {
        var inlineImages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(html) || string.IsNullOrWhiteSpace(env.WebRootPath))
            return (html, inlineImages);

        var webRootFull = Path.GetFullPath(env.WebRootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var normalizedBase = (baseUrl ?? string.Empty).Trim().TrimEnd('/');

        var rewritten = ImgSrcRegex().Replace(html, match =>
        {
            var rawSrc = match.Groups["src"].Value.Trim();
            string? relativePath = null;

            if (rawSrc.StartsWith("/images/", StringComparison.OrdinalIgnoreCase) ||
                rawSrc.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            {
                relativePath = rawSrc;
            }
            else if (!string.IsNullOrEmpty(normalizedBase) &&
                     rawSrc.StartsWith(normalizedBase + "/", StringComparison.OrdinalIgnoreCase))
            {
                var candidate = rawSrc[normalizedBase.Length..];
                if (candidate.StartsWith("/images/", StringComparison.OrdinalIgnoreCase) ||
                    candidate.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
                {
                    relativePath = candidate;
                }
            }

            if (relativePath is null)
                return match.Value;

            var queryIdx = relativePath.IndexOfAny(['?', '#']);
            if (queryIdx >= 0)
                relativePath = relativePath[..queryIdx];

            var unescaped = Uri.UnescapeDataString(relativePath.TrimStart('/'))
                .Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(webRootFull, unescaped));

            if (!fullPath.StartsWith(webRootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                return match.Value;

            var ext = Path.GetExtension(fullPath);
            if (!AllowedInlineImageExtensions.Contains(ext))
                return match.Value;

            var info = new FileInfo(fullPath);
            if (!info.Exists || info.Length <= 0 || info.Length > MaxInlineImageBytes)
                return match.Value;

            if (!inlineImages.TryGetValue(fullPath, out var cid))
            {
                cid = MimeUtils.GenerateMessageId();
                inlineImages[fullPath] = cid;
            }

            return $"{match.Groups["prefix"].Value}{match.Groups["quote"].Value}cid:{cid}{match.Groups["quote"].Value}";
        });

        return (rewritten, inlineImages);
    }

    private static bool IsPlaceholderDemoEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return true;

        var atIndex = email.LastIndexOf('@');
        if (atIndex < 0 || atIndex == email.Length - 1)
            return true;

        var domain = email[(atIndex + 1)..].Trim().ToLowerInvariant();
        return domain is "example.com" or "example.org" or "example.net"
               || domain.EndsWith(".example.com", StringComparison.Ordinal)
               || domain.EndsWith(".example.org", StringComparison.Ordinal)
               || domain.EndsWith(".example.net", StringComparison.Ordinal)
               || domain.EndsWith(".invalid", StringComparison.Ordinal)
               || domain.EndsWith(".test", StringComparison.Ordinal)
               || domain.EndsWith(".localhost", StringComparison.Ordinal);
    }

    private const long MaxInlineImageBytes = 2 * 1024 * 1024;

    private static readonly HashSet<string> AllowedInlineImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp"
    };

    [GeneratedRegex(@"(?<prefix><img\b[^>]*?\bsrc\s*=\s*)(?<quote>[""'])(?<src>[^""']+)\k<quote>", RegexOptions.IgnoreCase)]
    private static partial Regex ImgSrcRegex();

    private AuthenticationHeaderValue BuildMailChimpAuth()
    {
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes($"anystring:{_mailChimp.ApiKey.Trim()}"));
        return new AuthenticationHeaderValue("Basic", encoded);
    }
}
