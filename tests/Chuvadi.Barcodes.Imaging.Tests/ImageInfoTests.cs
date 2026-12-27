using System;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Imaging.Tests;

/// <summary>Owner review A1-5: ImageInfo accepts only values the readers can report.</summary>
public sealed class ImageInfoTests
{
    [Theory]
    [InlineData(ImageFileFormat.Png, 1, 1, 1, true)]
    [InlineData(ImageFileFormat.Jpeg, 10, 0, 8, true)]
    [InlineData(ImageFileFormat.Png, 10, 0, 1, false)]
    [InlineData(ImageFileFormat.Png, 0, 1, 1, false)]
    [InlineData(ImageFileFormat.Png, 1, -1, 1, false)]
    [InlineData(ImageFileFormat.Png, 1, 1, 0, false)]
    [InlineData(ImageFileFormat.Png, 1, 1, 9, false)]
    [InlineData((ImageFileFormat)7, 1, 1, 1, false)]
    public void ValidatesItsValues(ImageFileFormat format, int width, int height, int orientation, bool valid)
    {
        Func<ImageInfo> make = () => new ImageInfo(format, width, height, orientation, ExifStatus.None);
        if (valid)
        {
            make().Width.Should().Be(width);
        }
        else
        {
            FluentActions.Invoking(make).Should().Throw<ArgumentOutOfRangeException>();
        }
    }
}
