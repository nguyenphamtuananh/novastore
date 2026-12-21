namespace NovaStore.Application.DTOs;

public class SeoMetadata
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CanonicalUrl { get; set; } = string.Empty;
    public string OgImageUrl { get; set; } = string.Empty;
    public string OgType { get; set; } = "website";
    public string? JsonLd { get; set; }
    public bool NoIndex { get; set; }
}
