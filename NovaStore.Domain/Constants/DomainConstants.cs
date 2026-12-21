namespace NovaStore.Domain.Constants;

public static class DomainConstants
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Customer = "Customer";
    }

    public const string PlaceholderImageUrl = "/images/placeholder.png";
    public const string DefaultOgImageUrl = "/images/og-default.png";
    public const long MaxUploadSizeBytes = 2 * 1024 * 1024; // 2 MB

    public static readonly string[] AllowedImageExtensions =
    [
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    ];

    public const string CartSessionKey = "NovaStore.Cart";
    public const string PendingOrderSessionKey = "NovaStore.PendingCheckout";
}
