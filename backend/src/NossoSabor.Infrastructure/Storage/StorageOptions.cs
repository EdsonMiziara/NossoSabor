namespace NossoSabor.Infrastructure.Storage;

public enum StorageProvider
{
    Local,
    AzureBlob,
}

public sealed class StorageOptions
{
    public const string Section = "Storage";

    public StorageProvider Provider { get; set; } = StorageProvider.Local;
    public LocalStorageOptions Local { get; set; } = new();
    public AzureBlobStorageOptions AzureBlob { get; set; } = new();
}

public sealed class LocalStorageOptions
{
    /// <summary>Pasta física onde os arquivos são gravados (a API aponta para wwwroot/uploads).</summary>
    public string RootPath { get; set; } = string.Empty;

    /// <summary>Caminho público pelo qual os arquivos são servidos.</summary>
    public string RequestPath { get; set; } = "/uploads";
}

public sealed class AzureBlobStorageOptions
{
    /// <summary>Use a connection string OU o AccountUrl (autenticando via Managed Identity).</summary>
    public string? ConnectionString { get; set; }
    public Uri? AccountUrl { get; set; }
    public string ContainerName { get; set; } = "images";
}
