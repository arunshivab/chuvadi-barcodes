using System.Collections.Generic;
using System.Threading;
using Chuvadi.Barcodes.Decoders.Detection;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// T5-17 (D-933): under strong perspective the near finder can measure more than 1.5 times the
/// far one (photos A13, A16: 1.53–1.54), so grouping accepts module sizes up to 2.0 times apart.
/// </summary>
public sealed class FinderGroupingTests
{
    private static List<FinderTriple> Group(double nearModule, double farModule)
    {
        // A right-angled triple, 600 px legs: the corner and one end near, the other end far.
        List<FinderCandidate> candidates =
        [
            new(1000, 1000, nearModule, 1),
            new(1600, 1000, nearModule, 1),
            new(1000, 1600, farModule, 1),
        ];
        return FinderGrouper.Group(candidates, ReadLimits.Default, CancellationToken.None);
    }

    [Theory]
    [InlineData(10.0)]
    [InlineData(14.0)]
    [InlineData(15.4)]
    [InlineData(19.0)]
    [InlineData(20.0)]
    public void GroupsFindersUpTo2TimesApartInModuleSize(double nearModule)
    {
        Group(nearModule, 10).Should().ContainSingle();
    }

    [Theory]
    [InlineData(20.5)]
    [InlineData(25.0)]
    public void DoesNotGroupFindersMoreThan2TimesApart(double nearModule)
    {
        Group(nearModule, 10).Should().BeEmpty();
    }
}
