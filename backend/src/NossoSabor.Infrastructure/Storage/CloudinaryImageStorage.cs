using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Common;
using NossoSabor.Application.Images;

namespace NossoSabor.Infrastructure.Storage;

/// <summary>
/// Grava as imagens no Cloudinary, pela API de upload assinada:
/// https://cloudinary.com/documentation/authentication_signatures
/// </summary>
internal sealed partial class CloudinaryImageStorage(
    HttpClient http,
    IOptions<StorageOptions> options,
    TimeProvider clock,
    ILogger<CloudinaryImageStorage> logger) : IImageStorage
{
    private const string Folder = "nossosabor";

    /// <summary>
    /// Aplicada antes de guardar: a foto fica em pé, com até 1600 px, e o original (com o GPS) é descartado.
    /// </summary>
    private const string IncomingTransformation = "c_limit,fl_force_strip,h_1600,w_1600";

    private readonly CloudinaryOptions _options = options.Value.Cloudinary;

    private string DeliveryUrl => $"https://res.cloudinary.com/{_options.CloudName}/image/upload/";

    public async Task<Result<string>> SaveAsync(Stream content, ImageFormat format, CancellationToken cancellationToken = default)
    {
        using var form = SignedForm(new()
        {
            ["public_id"] = $"{Folder}/{Guid.NewGuid():N}",
            ["transformation"] = IncomingTransformation,
        });
        form.Add(new StreamContent(content), "\"file\"", $"\"foto{format.Extension}\"");

        try
        {
            using var response = await http.PostAsync(ApiUrl("upload"), form, cancellationToken);
            if (response.IsSuccessStatusCode)
                return (await response.Content.ReadFromJsonAsync<UploadResult>(cancellationToken))!.SecureUrl;

            logger.UploadRejected((int)response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
            return response.StatusCode == HttpStatusCode.BadRequest ? ImageErrors.Unreadable : ImageErrors.StorageUnavailable;
        }
        catch (Exception ex) when (IsServiceFailure(ex, cancellationToken))
        {
            logger.UploadFailed(ex);
            return ImageErrors.StorageUnavailable;
        }
    }

    public async Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        if (PublicIdOf(url) is not { } publicId) return;

        using var form = SignedForm(new() { ["invalidate"] = "true", ["public_id"] = publicId });
        try
        {
            using var response = await http.PostAsync(ApiUrl("destroy"), form, cancellationToken);
            if (!response.IsSuccessStatusCode)
                logger.DeleteRejected(publicId, (int)response.StatusCode);
        }
        catch (Exception ex) when (IsServiceFailure(ex, cancellationToken))
        {
            logger.DeleteFailed(ex, publicId);
        }
    }

    private Uri ApiUrl(string action) => new($"https://api.cloudinary.com/v1_1/{_options.CloudName}/image/{action}");

    /// <summary>A assinatura é o SHA-256 dos parâmetros em ordem alfabética, seguidos do segredo.</summary>
    private MultipartFormDataContent SignedForm(SortedDictionary<string, string> parameters)
    {
        parameters["timestamp"] = clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

        var toSign = string.Join('&', parameters.Select(p => $"{p.Key}={p.Value}")) + _options.ApiSecret;
        var signature = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(toSign)));

        var form = new MultipartFormDataContent();
        foreach (var (name, value) in parameters)
            form.Add(new StringContent(value), $"\"{name}\"");
        form.Add(new StringContent(_options.ApiKey), "\"api_key\"");
        form.Add(new StringContent(signature), "\"signature\"");
        return form;
    }

    /// <summary>Extrai o id da foto da URL; devolve null se ela não foi enviada por este site.</summary>
    private string? PublicIdOf(string url) =>
        url.StartsWith(DeliveryUrl, StringComparison.OrdinalIgnoreCase)
        && UploadedImagePath().Match(url[DeliveryUrl.Length..]) is { Success: true } match
            ? match.Groups["id"].Value
            : null;

    private static bool IsServiceFailure(Exception ex, CancellationToken cancellationToken) =>
        ex is HttpRequestException or JsonException
        || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested); // tempo esgotado

    [GeneratedRegex($@"^v\d+/(?<id>{Folder}/[0-9a-f]{{32}})\.\w+$")]
    private static partial Regex UploadedImagePath();

    private sealed record UploadResult([property: System.Text.Json.Serialization.JsonPropertyName("secure_url")] string SecureUrl);
}

internal static partial class CloudinaryLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "O Cloudinary recusou a foto ({StatusCode}): {Response}")]
    public static partial void UploadRejected(this ILogger logger, int statusCode, string response);

    [LoggerMessage(Level = LogLevel.Error, Message = "Falha ao enviar a foto ao Cloudinary.")]
    public static partial void UploadFailed(this ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "O Cloudinary não apagou a foto {PublicId} ({StatusCode}).")]
    public static partial void DeleteRejected(this ILogger logger, string publicId, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Falha ao apagar a foto {PublicId} do Cloudinary.")]
    public static partial void DeleteFailed(this ILogger logger, Exception exception, string publicId);
}
