namespace NovaStore.Application.Options;

public class SiteSettingsOptions
{
    public const string SectionName = "SiteSettings";
    public string SiteName { get; set; } = "NovaStore";
    public string BaseUrl { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = "contact@novastore.vn";
    public string ContactPhone { get; set; } = "1900 6868";
    public string Address { get; set; } = "227 Nguyễn Văn Cừ, Phường 4, Quận 5, TP. Hồ Chí Minh";
    public string GoogleMapsEmbedUrl { get; set; } = "https://www.google.com/maps?q=227+Nguyen+Van+Cu,+Quan+5,+Ho+Chi+Minh&output=embed";
    public string FacebookAppId { get; set; } = string.Empty;
    public string DefaultOgImage { get; set; } = "/images/og-default.png";
}
