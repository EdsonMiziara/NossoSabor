using NossoSabor.Application.Images;

namespace NossoSabor.UnitTests.Application;

public class ImageServiceTests
{
    private readonly ImageService _sut = new(new FakeImageStorage());

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 }, ".jpg")]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 }, ".png")]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 }, ".webp")]
    public async Task Upload_ComAssinaturaValida_Salva(byte[] bytes, string extension)
    {
        using var stream = new MemoryStream(bytes);

        var result = await _sut.UploadAsync(stream, stream.Length);

        Assert.EndsWith(extension, result.Value, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Upload_ComArquivoQueNaoEImagem_Rejeita()
    {
        using var stream = new MemoryStream("<script>alert(1)</script>"u8.ToArray());

        var result = await _sut.UploadAsync(stream, stream.Length);

        Assert.Equal("image.unsupported", result.Error?.Code);
    }

    [Fact]
    public async Task Upload_AcimaDoLimite_Rejeita()
    {
        using var stream = new MemoryStream([0xFF, 0xD8, 0xFF]);

        var result = await _sut.UploadAsync(stream, ImageService.MaxBytes + 1);

        Assert.Equal("image.too_large", result.Error?.Code);
    }
}
