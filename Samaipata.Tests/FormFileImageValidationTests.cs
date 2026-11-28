using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Samaipata.API.Media;
using Samaipata.Infrastructure.Media;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Samaipata.Tests;

public class FormFileImageValidationTests
{
    private static byte[] PngBytes()
    {
        using var image = new Image<Rgba32>(4, 4);
        using var ms = new MemoryStream();
        image.SaveAsPng(ms);
        return ms.ToArray();
    }

    private static IFormFile SeekableFormFile(byte[] content) =>
        new FormFile(new MemoryStream(content), 0, content.Length, "file", "upload.png");

    private static IFormFile NonSeekableFormFile(byte[] content)
    {
        var file = new Mock<IFormFile>();
        file.Setup(f => f.OpenReadStream()).Returns(() => new NonSeekableStream(content));
        file.Setup(f => f.Length).Returns(content.Length);
        return file.Object;
    }

    [Fact]
    public async Task ValidateAsync_SeekableUploadWithPng_IsValid()
    {
        var result = await FormFileImageValidation.ValidateAsync(SeekableFormFile(PngBytes()), ImageValidation.DefaultAllowedFormats);

        result.IsValid.Should().BeTrue();
        result.Format.Should().Be("PNG");
    }

    [Fact]
    public async Task ValidateAsync_NonSeekableUploadWithPng_IsBufferedAndValid()
    {
        var result = await FormFileImageValidation.ValidateAsync(NonSeekableFormFile(PngBytes()), ImageValidation.DefaultAllowedFormats);

        result.IsValid.Should().BeTrue();
        result.Format.Should().Be("PNG");
    }

    [Fact]
    public async Task ValidateAsync_NonSeekableUploadWithText_IsInvalidWithStandardMessage()
    {
        var text = Encoding.UTF8.GetBytes("this is not an image, just plain text");

        var result = await FormFileImageValidation.ValidateAsync(NonSeekableFormFile(text), ImageValidation.DefaultAllowedFormats);

        result.IsValid.Should().BeFalse();
        result.Error.Should().Be(ImageValidation.InvalidImageMessage);
    }

    [Fact]
    public async Task ValidateAsync_NullFile_Throws()
    {
        var act = () => FormFileImageValidation.ValidateAsync(null!, ImageValidation.DefaultAllowedFormats);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    private sealed class NonSeekableStream(byte[] content) : MemoryStream(content)
    {
        public override bool CanSeek => false;
    }
}
