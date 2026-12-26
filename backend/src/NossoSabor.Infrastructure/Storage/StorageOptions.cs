namespace NossoSabor.Infrastructure.Storage;

public enum StorageProvider
{
    Local,
    Cloudinary,
}

public sealed class StorageOptions
{
    public const string Section = "Storage";

    public StorageProvider Provider { get; set; } = StorageProvider.Local;
    public LocalStorageOptions Local { get; set; } = new();
    public CloudinaryOptions Cloudinary { get; set; } = new();

    public bool IsValid => Provider != StorageProvider.Cloudinary || Cloudinary.IsComplete;
}

public sealed class LocalStorageOptions
{
    /// <summary>Pasta física onde os arquivos são gravados (a API aponta para wwwroot/uploads).</summary>
    public string RootPath { get; set; } = string.Empty;

    /// <summary>Caminho público pelo qual os arquivos são servidos.</summary>
    public string RequestPath { get; set; } = "/uploads";
}

/// <summary>As três chaves ficam em Settings › API Keys, no painel do Cloudinary.</summary>
public sealed class CloudinaryOptions
{
    public string CloudName { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ApiSecret { get; set; } = string.Empty;

    public bool IsComplete =>
        !string.IsNullOrWhiteSpace(CloudName) && !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(ApiSecret);
}
