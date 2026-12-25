using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NovaStore.Application.DTOs;
using NovaStore.Application.Helpers;
using NovaStore.Application.Interfaces;
using NovaStore.Domain.Entities;
using NovaStore.Infrastructure.Persistence;

namespace NovaStore.Infrastructure.Services;

public partial class ChatService(
    NovaStoreDbContext db,
    ICouponService couponService) : IChatService
{
    public async Task<List<ChatMessageDto>> GetHistoryAsync(int userId, int take = 60, CancellationToken ct = default)
    {
        if (userId <= 0)
            return [];

        take = Math.Clamp(take, 1, 200);

        var recent = await db.ChatMessages
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Take(take)
            .Select(m => new ChatMessageDto
            {
                Id = m.Id,
                IsFromBot = m.IsFromBot,
                Content = m.Content,
                CreatedAt = m.CreatedAt
            })
            .ToListAsync(ct);

        recent.Reverse();
        return recent;
    }

    public async Task<SendChatResponse> SendMessageAsync(int? userId, string message, CancellationToken ct = default)
    {
        var trimmed = (message ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return new SendChatResponse
            {
                IsSuccess = false,
                SavedToAccount = false,
                Message = "Vui lòng nhập nội dung tin nhắn."
            };
        }

        if (trimmed.Length > 1000)
        {
            return new SendChatResponse
            {
                IsSuccess = false,
                SavedToAccount = false,
                Message = "Tin nhắn không được vượt quá 1000 ký tự."
            };
        }

        var reply = await GenerateReplyAsync(trimmed, ct);
        var now = DateTime.UtcNow;
        var botTime = now.AddMilliseconds(20);

        var canSave = userId.HasValue && userId.Value > 0 &&
            await db.AppUsers.AsNoTracking().AnyAsync(u => u.Id == userId.Value, ct);

        if (canSave)
        {
            var userEntity = new ChatMessage
            {
                UserId = userId!.Value,
                IsFromBot = false,
                Content = trimmed,
                CreatedAt = now
            };
            var botEntity = new ChatMessage
            {
                UserId = userId.Value,
                IsFromBot = true,
                Content = reply,
                CreatedAt = botTime
            };

            db.ChatMessages.AddRange(userEntity, botEntity);
            await db.SaveChangesAsync(ct);

            return new SendChatResponse
            {
                IsSuccess = true,
                SavedToAccount = true,
                UserMessage = ToDto(userEntity),
                BotMessage = ToDto(botEntity)
            };
        }

        return new SendChatResponse
        {
            IsSuccess = true,
            SavedToAccount = false,
            UserMessage = new ChatMessageDto { Id = 0, IsFromBot = false, Content = trimmed, CreatedAt = now },
            BotMessage = new ChatMessageDto { Id = 0, IsFromBot = true, Content = reply, CreatedAt = botTime }
        };
    }

    public async Task<OperationResult> ClearHistoryAsync(int userId, CancellationToken ct = default)
    {
        if (userId <= 0)
            return OperationResult.Fail("Bạn cần đăng nhập để xóa lịch sử chat.");

        var msgs = await db.ChatMessages
            .Where(m => m.UserId == userId)
            .ToListAsync(ct);

        if (msgs.Count == 0)
            return OperationResult.Ok("Lịch sử trò chuyện hiện đang trống.");

        db.ChatMessages.RemoveRange(msgs);
        await db.SaveChangesAsync(ct);

        return OperationResult.Ok($"Đã xóa {msgs.Count} tin nhắn lịch sử của tài khoản.");
    }

    private async Task<string> GenerateReplyAsync(string rawText, CancellationToken ct)
    {
        var t = NormalizeForMatch(rawText);

        if (CouponRegex().IsMatch(t))
        {
            var rules = await couponService.GetActiveVoucherRulesAsync(ct);
            var activeList = rules
                .Take(6)
                .Select(r => string.IsNullOrWhiteSpace(r.Description)
                    ? $"{r.Code} ({r.Title})"
                    : $"{r.Code} ({r.Title} - {r.Description})")
                .ToList();

            var voucherText = activeList.Count > 0
                ? $"NovaStore đang có các mã giảm giá đơn hàng: {string.Join(", ", activeList)}."
                : "Hiện chưa có mã giảm giá thủ công nào đang mở.";

            return $"{voucherText} Ngoài ra đơn từ {OrderDiscountHelper.AutoTierMinAmount / 1_000_000m:0} triệu tự động giảm {OrderDiscountHelper.AutoTierPercent}% ({OrderDiscountHelper.AutoTierCode}). Bạn nhập mã ngay tại /gio-hang nhé!";
        }

        if (PaymentRegex().IsMatch(t))
            return "NovaStore hỗ trợ 4 phương thức an toàn: COD (kiểm tra hàng trước khi trả), VNPAY Sandbox (QR/ATM HMAC-SHA512), PayPal REST v2 và Stripe Checkout (Visa/Mastercard). Mã giảm giá đơn hàng được đồng bộ tự động trên cả 4 cổng!";

        if (WarrantyRegex().IsMatch(t))
            return "Tất cả sản phẩm cam kết 100% chính hãng, đổi mới miễn phí trong 15 ngày nếu lỗi kỹ thuật nhà sản xuất và bảo hành điện tử theo hãng từ 12–36 tháng.";

        if (ShippingRegex().IsMatch(t))
            return "NovaStore miễn phí giao hàng toàn quốc! Nội thành TP.HCM giao nhanh 2–4 giờ, các tỉnh thành khác 2–4 ngày làm việc.";

        if (LaptopRegex().IsMatch(t))
            return "Mời bạn xem các mẫu laptop nổi bật (ASUS Zenbook OLED, MacBook Air M3 15\", Dell XPS 13, ROG Zephyrus G14...) tại mục /danh-muc/laptop nhé!";

        if (MonitorRegex().IsMatch(t))
            return "NovaStore có các mẫu màn hình 2K/4K chuẩn màu & gaming (LG UltraGear OLED 240Hz, Dell UltraSharp U2723QE, Sony INZONE M9...) tại /danh-muc/man-hinh.";

        if (PeripheralsRegex().IsMatch(t))
            return "Bạn có thể khám phá bàn phím cơ tại /danh-muc/ban-phim-co, chuột gaming/công thái học tại /danh-muc/chuot-gaming và tai nghe ANC tại /danh-muc/tai-nghe.";

        if (ContactRegex().IsMatch(t))
            return "Địa chỉ: 227 Nguyễn Văn Cừ, P.4, Q.5, TP.HCM • Hotline: 1900 6868 • Email: contact@novastore.vn • Mở cửa 08:30–21:00 hằng ngày.";

        return "Cảm ơn bạn đã nhắn tin! Mình là NovaBot (trả lời tự động). Bạn có thể hỏi về: Mã giảm giá, Thanh toán VNPAY/PayPal, Bảo hành, Giao hàng hoặc Laptop/Màn hình — hoặc nhắn nhân viên trực tiếp qua Tawk.to / trang /lien-he nhé.";
    }

    private static string NormalizeForMatch(string input)
    {
        var formD = input.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (var ch in formD)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
                continue;

            sb.Append(ch switch
            {
                'đ' or 'Đ' => 'd',
                _ => char.ToLowerInvariant(ch)
            });
        }
        return sb.ToString();
    }

    private static ChatMessageDto ToDto(ChatMessage entity) => new()
    {
        Id = entity.Id,
        IsFromBot = entity.IsFromBot,
        Content = entity.Content,
        CreatedAt = entity.CreatedAt
    };

    [GeneratedRegex(@"giam|voucher|coupon|\bma\b|uu dai|khuyen mai|sale")]
    private static partial Regex CouponRegex();

    [GeneratedRegex(@"thanh toan|vnpay|paypal|stripe|cod|\bthe\b|visa|mastercard")]
    private static partial Regex PaymentRegex();

    [GeneratedRegex(@"bao hanh|doi tra|loi|hoan|sua chua")]
    private static partial Regex WarrantyRegex();

    [GeneratedRegex(@"giao hang|ship|van chuyen|bao lau")]
    private static partial Regex ShippingRegex();

    [GeneratedRegex(@"laptop|macbook|zenbook|xps|vivobook|rog")]
    private static partial Regex LaptopRegex();

    [GeneratedRegex(@"man hinh|monitor|4k|oled|240hz")]
    private static partial Regex MonitorRegex();

    [GeneratedRegex(@"ban phim|phim co|keychron|chuot|logitech|tai nghe|sony|airpods")]
    private static partial Regex PeripheralsRegex();

    [GeneratedRegex(@"lien he|dia chi|hotline|sdt|email|o dau|gio mo cua")]
    private static partial Regex ContactRegex();
}
