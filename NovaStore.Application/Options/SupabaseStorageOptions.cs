namespace NovaStore.Application.Options;

public class SupabaseStorageOptions
{
    public const string SectionName = "SupabaseStorage";
    public string ProjectUrl { get; set; } = string.Empty;
    public string ServiceRoleKey { get; set; } = string.Empty;
    public string Bucket { get; set; } = "novastore-uploads";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ProjectUrl) &&
        !string.IsNullOrWhiteSpace(ServiceRoleKey) &&
        !string.IsNullOrWhiteSpace(Bucket) &&
        !ServiceRoleKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);
}
