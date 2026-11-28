using FluentAssertions;
using Samaipata.Infrastructure.Media;

namespace Samaipata.Tests;

public class CloudinarySearchExpressionTests
{
    [Fact]
    public void WithoutFolder_SearchesAllImages()
    {
        CloudinaryService.BuildSearchExpression(null, dynamicFolders: true)
            .Should().Be("resource_type:image");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankFolder_SearchesAllImages(string folder)
    {
        CloudinaryService.BuildSearchExpression(folder, dynamicFolders: false)
            .Should().Be("resource_type:image");
    }

    [Fact]
    public void FixedFolderMode_UsesFolderPrefixSearch()
    {
        // "folder=" is an exact match; "folder:<path>/*" returns the folder and its subfolders.
        CloudinaryService.BuildSearchExpression("samaipata/atractivos", dynamicFolders: false)
            .Should().Be("resource_type:image AND folder:samaipata/atractivos/*");
    }

    [Fact]
    public void DynamicFolderMode_UsesAssetFolderPrefixSearch()
    {
        CloudinaryService.BuildSearchExpression("samaipata/atractivos", dynamicFolders: true)
            .Should().Be("resource_type:image AND asset_folder:samaipata/atractivos/*");
    }

    [Fact]
    public void EscapesSpacesAndReservedCharacters()
    {
        CloudinaryService.BuildSearchExpression("samaipata/Portal Web", dynamicFolders: true)
            .Should().Be(@"resource_type:image AND asset_folder:samaipata/Portal\ Web/*");

        CloudinaryService.BuildSearchExpression("a:b(c)*", dynamicFolders: false)
            .Should().Be(@"resource_type:image AND folder:a\:b\(c\)\*/*");
    }

    [Fact]
    public void TrailingSlashIsNotDuplicated()
    {
        CloudinaryService.BuildSearchExpression("samaipata/home/", dynamicFolders: true)
            .Should().Be("resource_type:image AND asset_folder:samaipata/home/*");
    }

    [Theory]
    [InlineData("""{"cloud_name":"x","settings":{"folder_mode":"dynamic"}}""", true)]
    [InlineData("""{"cloud_name":"x","settings":{"folder_mode":"fixed"}}""", false)]
    [InlineData("""{"cloud_name":"x"}""", null)]
    [InlineData("not json", null)]
    public void ParsesFolderModeFromConfigResponse(string json, bool? expected)
    {
        CloudinaryService.ParseDynamicFolderMode(json).Should().Be(expected);
    }
}
