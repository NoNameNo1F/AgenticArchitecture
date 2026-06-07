using AgentIntelligent.Application.Chat;
using FluentAssertions;

namespace AgenticArchitecture.Tests.Chat;

/// <summary>
/// Tests for <see cref="FileValidator"/> — MIME type, size, and count validation.
/// </summary>
public class FileValidatorTests
{
    // ── MIME type validation ───────────────────────────────────────────────────

    [Theory]
    [InlineData("image/png")]
    [InlineData("image/jpeg")]
    [InlineData("image/webp")]
    [InlineData("text/plain")]
    [InlineData("text/csv")]
    [InlineData("application/json")]
    [InlineData("application/pdf")]
    public void ValidateMimeType_AllowedTypes_ReturnsNull(string mimeType)
    {
        var result = FileValidator.ValidateMimeType(mimeType);
        result.Should().BeNull("allowed MIME type should pass validation");
    }

    [Theory]
    [InlineData("application/zip")]
    [InlineData("application/x-executable")]
    [InlineData("video/mp4")]
    [InlineData("audio/mpeg")]
    [InlineData("application/octet-stream")]
    public void ValidateMimeType_DisallowedType_ReturnsErrorMessage(string mimeType)
    {
        var result = FileValidator.ValidateMimeType(mimeType);
        result.Should().NotBeNull()
              .And.Contain(mimeType, "error message should mention the rejected type");
    }

    [Fact]
    public void ValidateMimeType_EmptyString_ReturnsError()
    {
        var result = FileValidator.ValidateMimeType("");
        result.Should().NotBeNull();
    }

    // ── Size validation ────────────────────────────────────────────────────────

    [Theory]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(10L * 1024 * 1024)]   // 10 MB
    [InlineData(20L * 1024 * 1024)]   // exactly 20 MB — allowed
    public void ValidateSize_WithinLimit_ReturnsNull(long sizeBytes)
    {
        var result = FileValidator.ValidateSize(sizeBytes);
        result.Should().BeNull("size at or below 20 MB should pass");
    }

    [Theory]
    [InlineData(20L * 1024 * 1024 + 1)]  // 20 MB + 1 byte
    [InlineData(25L * 1024 * 1024)]       // 25 MB
    [InlineData(100L * 1024 * 1024)]      // 100 MB
    public void ValidateSize_ExceedsLimit_ReturnsErrorMessage(long sizeBytes)
    {
        var result = FileValidator.ValidateSize(sizeBytes);
        result.Should().NotBeNull("size above 20 MB must be rejected")
              .And.Contain("20 MB");
    }

    // ── MIME magic-byte sniffing ──────────────────────────────────────────────

    [Fact]
    public async Task SniffMimeAsync_ZipMaskedAsCsv_ReturnsError()
    {
        // PK\x03\x04 — ZIP local-file header magic
        var zip = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
        using var stream = new MemoryStream(zip);
        var result = await FileValidator.SniffMimeAsync(stream, "text/csv");
        result.Should().NotBeNull("ZIP content must be rejected regardless of declared MIME type");
        result.Should().Contain("ZIP");
    }

    [Fact]
    public async Task SniffMimeAsync_ValidPng_ReturnsNull()
    {
        // \x89PNG\r\n\x1a\n
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        using var stream = new MemoryStream(png);
        var result = await FileValidator.SniffMimeAsync(stream, "image/png");
        result.Should().BeNull("valid PNG magic should pass sniffing");
    }

    [Fact]
    public async Task SniffMimeAsync_ValidJpeg_ReturnsNull()
    {
        var jpeg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        using var stream = new MemoryStream(jpeg);
        var result = await FileValidator.SniffMimeAsync(stream, "image/jpeg");
        result.Should().BeNull("valid JPEG magic should pass sniffing");
    }

    [Fact]
    public async Task SniffMimeAsync_ValidPdf_ReturnsNull()
    {
        // %PDF
        var pdf = new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D };
        using var stream = new MemoryStream(pdf);
        var result = await FileValidator.SniffMimeAsync(stream, "application/pdf");
        result.Should().BeNull("valid PDF magic should pass sniffing");
    }

    [Fact]
    public async Task SniffMimeAsync_TextContent_ReturnsNull()
    {
        var text = System.Text.Encoding.UTF8.GetBytes("hello, world");
        using var stream = new MemoryStream(text);
        var result = await FileValidator.SniffMimeAsync(stream, "text/plain");
        result.Should().BeNull("text/plain has no fixed magic — any bytes are accepted");
    }

    [Fact]
    public async Task SniffMimeAsync_PngBytesButClaimedAsJpeg_ReturnsError()
    {
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        using var stream = new MemoryStream(png);
        var result = await FileValidator.SniffMimeAsync(stream, "image/jpeg");
        result.Should().NotBeNull("PNG content claiming to be JPEG must be rejected");
    }

    [Fact]
    public async Task SniffMimeAsync_ValidWebp_ReturnsNull()
    {
        // RIFF????WEBP — 4-byte RIFF, 4-byte size, 4-byte "WEBP"
        var webp = new byte[]
        {
            0x52, 0x49, 0x46, 0x46,  // RIFF
            0x00, 0x00, 0x00, 0x00,  // size (arbitrary)
            0x57, 0x45, 0x42, 0x50   // WEBP
        };
        using var stream = new MemoryStream(webp);
        var result = await FileValidator.SniffMimeAsync(stream, "image/webp");
        result.Should().BeNull("valid WEBP magic should pass sniffing");
    }

    // ── Count validation ───────────────────────────────────────────────────────

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]   // exactly 5 — allowed
    public void ValidateCount_AtOrBelowMax_ReturnsNull(int count)
    {
        var result = FileValidator.ValidateCount(count);
        result.Should().BeNull("up to 5 files should pass");
    }

    [Theory]
    [InlineData(6)]
    [InlineData(10)]
    public void ValidateCount_AboveMax_ReturnsErrorMessage(int count)
    {
        var result = FileValidator.ValidateCount(count);
        result.Should().NotBeNull("more than 5 files must be rejected")
              .And.Contain("5");
    }
}
