using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Samaipata.API.Controllers;
using Samaipata.Infrastructure.Media;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Samaipata.Tests;

public class UploadValidationTests
{
    private const string SvgPayload =
        "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>";

    private static byte[] PngBytes()
    {
        using var image = new Image<Rgba32>(4, 4);
        using var ms = new MemoryStream();
        image.SaveAsPng(ms);
        return ms.ToArray();
    }

    private static byte[] JpegBytes()
    {
        using var image = new Image<Rgba32>(4, 4);
        using var ms = new MemoryStream();
        image.SaveAsJpeg(ms);
        return ms.ToArray();
    }

    private static byte[] TextBytes() => Encoding.UTF8.GetBytes("this is not an image, just plain text");

    private static IFormFile FormFile(byte[] content, string fileName)
    {
        var stream = new MemoryStream(content);
        return new FormFile(stream, 0, content.Length, "file", fileName);
    }

    // ── ImageValidation helper ─────────────────────────────

    [Fact]
    public async Task ValidateAsync_AcceptsRealPng()
    {
        await using var stream = new MemoryStream(PngBytes());

        var result = await ImageValidation.ValidateAsync(stream, ImageValidation.DefaultAllowedFormats);

        result.IsValid.Should().BeTrue();
        result.Format.Should().Be("PNG");
        stream.Position.Should().Be(0, "the stream must be rewound for later processing");
    }

    [Fact]
    public async Task ValidateAsync_RejectsTextBytes()
    {
        await using var stream = new MemoryStream(TextBytes());

        var result = await ImageValidation.ValidateAsync(stream, ImageValidation.DefaultAllowedFormats);

        result.IsValid.Should().BeFalse();
        result.Error.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task ValidateAsync_RejectsSvg()
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(SvgPayload));

        var result = await ImageValidation.ValidateAsync(stream, ImageValidation.DefaultAllowedFormats);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_RejectsRealImageOfDisallowedFormat()
    {
        await using var stream = new MemoryStream(PngBytes());
        var onlyJpeg = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "JPEG" };

        var result = await ImageValidation.ValidateAsync(stream, onlyJpeg);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_AcceptsRealJpeg()
    {
        await using var stream = new MemoryStream(JpegBytes());

        var result = await ImageValidation.ValidateAsync(stream, ImageValidation.DefaultAllowedFormats);

        result.IsValid.Should().BeTrue();
        result.Format.Should().Be("JPEG");
    }

    [Fact]
    public async Task ValidateAsync_RejectsRealTiff()
    {
        // TIFF decoding is exposed to GHSA-wmxv-xphr-5c9g in ImageSharp 3.x and is not needed for uploads.
        using var image = new Image<Rgba32>(4, 4);
        await using var stream = new MemoryStream();
        await image.SaveAsTiffAsync(stream);
        stream.Position = 0;

        var result = await ImageValidation.ValidateAsync(stream, ImageValidation.DefaultAllowedFormats);

        result.IsValid.Should().BeFalse();
    }

    // ── UploadController ──────────────────────────────────

    private static (UploadController Controller, Mock<IFileService> FileService, Mock<IImageOptimizationService> Optimizer) CreateUploadController()
    {
        var fileService = new Mock<IFileService>();
        var optimizer = new Mock<IImageOptimizationService>();
        optimizer.Setup(o => o.IsSupportedImage(It.IsAny<string>()))
            .Returns<string>(ext => new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp" }.Contains(ext));
        var video = new Mock<IVideoOptimizationService>();
        video.Setup(v => v.IsSupportedVideo(It.IsAny<string>())).Returns(false);

        var controller = new UploadController(
            NullLogger<UploadController>.Instance, fileService.Object, optimizer.Object, video.Object);
        return (controller, fileService, optimizer);
    }

    [Fact]
    public async Task Upload_RejectsTextRenamedAsJpg()
    {
        var (controller, fileService, optimizer) = CreateUploadController();

        var result = await controller.Upload(FormFile(TextBytes(), "fake.jpg"));

        result.Should().BeOfType<BadRequestObjectResult>();
        optimizer.Verify(o => o.OptimizeImageAsync(It.IsAny<Stream>(), It.IsAny<string>()), Times.Never);
        fileService.Verify(f => f.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Upload_RejectsSvg()
    {
        var (controller, fileService, _) = CreateUploadController();

        var result = await controller.Upload(FormFile(Encoding.UTF8.GetBytes(SvgPayload), "evil.svg"));

        result.Should().BeOfType<BadRequestObjectResult>();
        fileService.Verify(f => f.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Upload_RejectsUnsafeFolder()
    {
        var (controller, _, optimizer) = CreateUploadController();

        var result = await controller.Upload(FormFile(PngBytes(), "ok.png"), "../../etc");

        result.Should().BeOfType<BadRequestObjectResult>();
        optimizer.Verify(o => o.OptimizeImageAsync(It.IsAny<Stream>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UploadMultiple_RejectsUnsafeFolder()
    {
        var (controller, _, _) = CreateUploadController();

        var result = await controller.UploadMultiple(new List<IFormFile> { FormFile(PngBytes(), "ok.png") }, "/abs/path");

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task UploadMultiple_SkipsNonImageContent()
    {
        var (controller, fileService, _) = CreateUploadController();

        var result = await controller.UploadMultiple(new List<IFormFile> { FormFile(TextBytes(), "fake.png") });

        result.Should().BeOfType<BadRequestObjectResult>();
        fileService.Verify(f => f.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("samaipata/general", true)]
    [InlineData("samaipata/atractivos", true)]
    [InlineData("samaipata/home_2026-v2", true)]
    [InlineData("../etc", false)]
    [InlineData("samaipata/../secret", false)]
    [InlineData("/absolute", false)]
    [InlineData("trailing/", false)]
    [InlineData("double//slash", false)]
    [InlineData("Upper/Case", false)]
    [InlineData("with space", false)]
    [InlineData("", false)]
    public void IsValidFolder_AcceptsOnlySafeSlugPaths(string folder, bool expected)
    {
        UploadController.IsValidFolder(folder).Should().Be(expected);
    }

    [Fact]
    public void IsValidFolder_RejectsPathsLongerThan64Chars()
    {
        UploadController.IsValidFolder(new string('a', 65)).Should().BeFalse();
        UploadController.IsValidFolder(new string('a', 64)).Should().BeTrue();
    }

    // ── MediaController ───────────────────────────────────

    private static (MediaController Controller, Mock<ICloudinaryService> Cloudinary) CreateMediaController()
    {
        var cloudinary = new Mock<ICloudinaryService>();
        cloudinary.Setup(c => c.UploadImageAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(("https://example.test/img.png", "general/img"));
        var controller = new MediaController(cloudinary.Object, NullLogger<MediaController>.Instance);
        return (controller, cloudinary);
    }

    [Fact]
    public async Task MediaUpload_RejectsSvg()
    {
        var (controller, cloudinary) = CreateMediaController();

        var result = await controller.Upload(FormFile(Encoding.UTF8.GetBytes(SvgPayload), "evil.svg"));

        result.Result.Should().BeOfType<BadRequestObjectResult>();
        cloudinary.Verify(c => c.UploadImageAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task MediaUpload_RejectsTextRenamedAsJpg()
    {
        var (controller, cloudinary) = CreateMediaController();

        var result = await controller.Upload(FormFile(TextBytes(), "fake.jpg"));

        result.Result.Should().BeOfType<BadRequestObjectResult>();
        cloudinary.Verify(c => c.UploadImageAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task MediaUpload_AcceptsRealPng()
    {
        var (controller, cloudinary) = CreateMediaController();

        var result = await controller.Upload(FormFile(PngBytes(), "ok.png"));

        result.Result.Should().BeOfType<OkObjectResult>();
        cloudinary.Verify(c => c.UploadImageAsync(It.IsAny<Stream>(), "ok.png", "general"), Times.Once);
    }

    [Fact]
    public async Task MediaUploadBatch_SkipsInvalidFiles()
    {
        var (controller, cloudinary) = CreateMediaController();
        var files = new List<IFormFile>
        {
            FormFile(PngBytes(), "ok.png"),
            FormFile(Encoding.UTF8.GetBytes(SvgPayload), "evil.svg"),
            FormFile(TextBytes(), "fake.webp"),
        };

        var result = await controller.UploadBatch(files);

        result.Result.Should().BeOfType<OkObjectResult>();
        cloudinary.Verify(c => c.UploadImageAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        cloudinary.Verify(c => c.UploadImageAsync(It.IsAny<Stream>(), "ok.png", It.IsAny<string>()), Times.Once);
    }
}
