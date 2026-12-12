using SportMate.Application.Media;

namespace SportMate.UnitTests.Application;

public sealed class MediaInputRulesTests
{
    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xDB }, ".jpg")]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, ".png")]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x45, 0x42, 0x50 }, ".webp")]
    public void ImageExtension_RecognisesTheFormatFromItsFirstBytes(byte[] content, string expected) =>
        Assert.Equal(expected, MediaInputRules.ImageExtension(content));

    [Theory]
    [InlineData(new byte[] { })]
    [InlineData(new byte[] { 0xFF, 0xD8 })]
    [InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 })] // GIF
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x41, 0x56, 0x49, 0x20 })] // AVI, also RIFF
    [InlineData(new byte[] { 0x3C, 0x73, 0x76, 0x67 })] // "<svg"
    public void ImageExtension_RejectsOtherContent(byte[] content) =>
        Assert.Null(MediaInputRules.ImageExtension(content));

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("http://youtube.com/watch?feature=share&v=dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?si=abc")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/embed/dQw4w9WgXcQ")]
    [InlineData("  https://M.YOUTUBE.COM/watch?v=dQw4w9WgXcQ  ")]
    public void YouTubeVideoId_ReadsTheIdOfAVideoLink(string url) =>
        Assert.Equal("dQw4w9WgXcQ", MediaInputRules.YouTubeVideoId(url));

    [Theory]
    [InlineData(null)]
    [InlineData("dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXc")] // 10 characters
    [InlineData("https://www.youtube.com/channel/UC1234567890")]
    [InlineData("https://evil.example/youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://youtube.com.evil.example/watch?v=dQw4w9WgXcQ")]
    [InlineData("javascript:alert(1)//youtu.be/dQw4w9WgXcQ")]
    public void YouTubeVideoId_RejectsEverythingElse(string? url) =>
        Assert.Null(MediaInputRules.YouTubeVideoId(url));
}
