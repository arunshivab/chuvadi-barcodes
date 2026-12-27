using System;
using System.IO;
using Chuvadi.Barcodes.Imaging.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Imaging.Tests;

/// <summary>
/// Rule 5 §4b: bytes we allocate per decode, per pixel, against the working-memory table
/// (±10 %). Measured with <see cref="GC.GetAllocatedBytesForCurrentThread"/> on 2000 × 1500 files.
/// </summary>
public sealed class WorkingMemoryTests
{
    [Theory]
    [InlineData("memory-3mp.jpg", true, 1.0)] // sequential Y only: the Y plane is the output (12 MB at 12 MP)
    [InlineData("memory-3mp.jpg", false, 3.0)] // sequential RGB: output + one MCU row (36 MB)
    [InlineData("memory-3mp-progressive.jpg", true, 3.0)] // progressive Y: 2-byte coefficients + plane (24 + 12 MB)
    [InlineData("memory-3mp-progressive.jpg", false, 6.0)] // progressive 4:2:0 RGB: coefficients + output (36 + 36 MB)
    [InlineData("memory-3mp.png", true, 1.0)] // PNG luminance: output + 2 rows (+ the compressed data copy)
    [InlineData("memory-3mp.png", false, 3.0)] // PNG RGB
    public void StaysWithinTheTable(string name, bool luminance, double bytesPerPixel)
    {
        byte[] file = File.ReadAllBytes(Path.Combine(Fixtures.Jpeg, name));
        _ = luminance ? ImageReader.ReadLuminance(file) : (object)ImageReader.Read(file); // warm up
        long before = GC.GetAllocatedBytesForCurrentThread();
        object result = luminance ? ImageReader.ReadLuminance(file) : ImageReader.Read(file);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        GC.KeepAlive(result);
        double perPixel = allocated / (2000.0 * 1500.0);
        perPixel.Should().BeInRange(bytesPerPixel * 0.9, bytesPerPixel * 1.1);
    }
}
