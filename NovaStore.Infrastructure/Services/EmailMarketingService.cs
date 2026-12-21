using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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

public class EmailMarketingService(
    HttpClient httpClient,
    NovaStoreDbContext db,
    IOptions<MailChimpOptions> mailChimpAccessor,
    IOptions<SmtpOptions> smtpAccessor,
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

            var smtpResult = await SendViaSmtpAsync(campaign, subscribers, ct);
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
        CancellationToken ct)
    {
        var sentCount = 0;
        var fromEmail = string.IsNullOrWhiteSpace(_smtp.FromEmail) ? _smtp.Username.Trim() : _smtp.FromEmail.Trim();
        var fromName = string.IsNullOrWhiteSpace(_smtp.FromName) ? "NovaStore" : _smtp.FromName.Trim();

        try
        {
            using var client = new SmtpClient(_smtp.Host.Trim(), _smtp.Port)
            {
                EnableSsl = _smtp.EnableSsl,
                Credentials = new NetworkCredential(_smtp.Username.Trim(), _smtp.Password)
            };

            foreach (var sub in subscribers)
            {
                ct.ThrowIfCancellationRequested();
                using var message = new MailMessage
                {
                    From = new MailAddress(fromEmail, fromName),
                    Subject = campaign.Subject,
                    Body = campaign.HtmlContent,
                    IsBodyHtml = true,
                    BodyEncoding = Encoding.UTF8,
                    SubjectEncoding = Encoding.UTF8
                };
                message.To.Add(sub.Email);
                await client.SendMailAsync(message, ct);
                sentCount++;
            }

            return (true, sentCount, $"Đã gửi thành công {sentCount}/{subscribers.Count} email qua Gmail SMTP.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SMTP campaign send failed after {SentCount} emails.", sentCount);
            return (sentCount > 0, sentCount, $"SMTP gửi được {sentCount}/{subscribers.Count} email. Lỗi: {ex.Message}");
        }
    }

    private AuthenticationHeaderValue BuildMailChimpAuth()
    {
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes($"anystring:{_mailChimp.ApiKey.Trim()}"));
        return new AuthenticationHeaderValue("Basic", encoded);
    }
}
