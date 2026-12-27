using System.Text;
using Chuvadi.Barcodes.Imaging.Png;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Imaging.Tests;

public sealed class Crc32Tests
{
    [Fact]
    public void MatchesTheIendChunkCrcFromThePngSpecification()
    {
        // Every PNG ends with IEND, length 0, CRC AE 42 60 82 (W3C PNG 3rd ed., any conforming file).
        Crc32.Compute("IEND"u8, []).Should().Be(0xAE426082u);
    }

    [Fact]
    public void ChecksTheStandardCheckValue() =>
        Crc32.Compute(Encoding.ASCII.GetBytes("123456789"), []).Should().Be(0xCBF43926u);
}
