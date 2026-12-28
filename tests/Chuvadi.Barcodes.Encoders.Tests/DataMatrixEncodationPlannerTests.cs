using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Chuvadi.Barcodes.Encoders.DataMatrix;
using Chuvadi.Barcodes.Encoders.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>The planner finds the fewest codewords and breaks ties by the API shape's rule, checked by <see cref="EncodationSearch"/>.</summary>
public sealed class DataMatrixEncodationPlannerTests
{
    // One character for each way the encodations differ: C40 letter, Text letter, digit, X12 and EDIFACT sign, control, EDIFACT-only sign, high byte.
    private static readonly byte[] Alphabet = [(byte)'A', (byte)'a', (byte)'7', (byte)'*', 13, (byte)'%', 0xE9];

    [Fact]
    public void EveryStringUpToFourBytesIsOptimal()
    {
        for (int length = 1; length <= 4; length++)
        {
            byte[] data = new byte[length];
            int count = (int)Math.Pow(Alphabet.Length, length);
            for (int number = 0; number < count; number++)
            {
                int rest = number;
                for (int i = 0; i < length; i++)
                {
                    (rest, int letter) = Math.DivRem(rest, Alphabet.Length);
                    data[i] = Alphabet[letter];
                }

                CheckAgainstEverySplit(data);
            }
        }
    }

    [Fact]
    public void SeededStringsOfFiveToSixteenBytesAreOptimal()
    {
        Random random = new(20261228);
        for (int i = 0; i < 1500; i++)
        {
            CheckAgainstEverySplit(Stretches(random, random.Next(5, 17)));
        }
    }

    [Fact]
    public void SeededLongerDataIsOptimal()
    {
        Random random = new(507);
        for (int i = 0; i < 60; i++)
        {
            byte[] data = Stretches(random, random.Next(20, 90));
            Planned(data).Codewords.Should().Be(new EncodationSearch(data).FewestByRuns(), Convert.ToHexString(data));
        }
    }

    // DM-1: a length above 249 takes a second codeword.
    [Theory]
    [InlineData(248)]
    [InlineData(249)]
    [InlineData(251)]
    [InlineData(500)]
    public void LongBinaryDataIsOneBase256Run(int length)
    {
        byte[] data = [.. Enumerable.Repeat((byte)0xE9, length)];
        (List<EncodationRun> runs, int codewords) = Planned(data);
        runs.Should().Equal(new EncodationRun(Encodation.Base256, 0, length));
        codewords.Should().Be(length + (length > 249 ? 3 : 2));
    }

    // 250 bytes: one field costs 1 + 2 + 250; an ASCII byte (2) and a field of 249 (1 + 1 + 249) cost the same 253, and ASCII comes first.
    [Fact]
    public void ATieAtTheLengthBoundaryStartsInAscii()
    {
        (List<EncodationRun> runs, int codewords) = Planned([.. Enumerable.Repeat((byte)0xE9, 250)]);
        runs.Should().Equal(new EncodationRun(Encodation.Ascii, 0, 1), new EncodationRun(Encodation.Base256, 1, 250));
        codewords.Should().Be(253);
    }

    [Fact]
    public void EveryEncodationWinsSomewhere()
    {
        (string Text, Encodation Expected)[] cases =
        [
            ("1234567890", Encodation.Ascii),
            ("ABCDEFGHIJKL", Encodation.C40),
            ("abcdefghijkl", Encodation.Text),
            ("AB*CD*EF*GH*", Encodation.X12),
            ("A%B/C(D)E.F:G+H", Encodation.Edifact),
            ("\u00E9\u00E8\u00EA\u00EB", Encodation.Base256),
        ];
        foreach ((string text, Encodation expected) in cases)
        {
            byte[] data = Encoding.Latin1.GetBytes(text);
            Planned(data).Runs.Should().Equal([new EncodationRun(expected, 0, data.Length)], text);
        }
    }

    // The composer relies on this to skip the other endings when one codeword can't change the size.
    [Fact]
    public void NoEndingSavesMoreThanOneCodeword()
    {
        Random random = new(7225);
        for (int i = 0; i < 1500; i++)
        {
            byte[] data = Stretches(random, random.Next(1, i % 50 == 0 ? 400 : 40));
            int closed = Planned(data).Codewords;
            foreach (PlanEnding ending in Enum.GetValues<PlanEnding>())
            {
                if (EncodationPlanner.Plan(data, ending, CancellationToken.None) is EncodationPlan plan)
                {
                    plan.Codewords.Should().BeGreaterThanOrEqualTo(closed - 1, Convert.ToHexString(data));

                    // Two last digits planned as two codewords are written as one pair.
                    int saved = plan.Codewords - Written(plan, data);
                    saved.Should().BeInRange(0, ending == PlanEnding.EdifactAndTwo ? 1 : 0, $"{ending} {Convert.ToHexString(data)}");
                }
            }
        }
    }

    // By hand: latch, three triplets, one codeword; and latch, one length codeword, 278 bytes.
    [Fact]
    public void ExactPlansCostWhatTheRulesSay()
    {
        Cost(Encoding.ASCII.GetBytes("A*>A*>A*>a")).Should().Be(8);
        Cost(Encoding.ASCII.GetBytes("A*>A*>A*>77")).Should().Be(8);
        Cost([.. Enumerable.Repeat((byte)0xE9, 278)]).Should().Be(280);

        static int Cost(byte[] data) => EncodationPlanner.Plan(data, PlanEnding.Exact, CancellationToken.None)!.Codewords;
    }

    [Fact]
    public void EmptyDataNeedsNothing()
    {
        (List<EncodationRun> runs, int codewords) = Planned([]);
        runs.Should().BeEmpty();
        codewords.Should().Be(0);
    }

    [Fact]
    public void CancelledTokenStopsThePlan()
    {
        Action plan = () => EncodationPlanner.Plan(new byte[3000], PlanEnding.Closed, new CancellationToken(true));
        plan.Should().Throw<OperationCanceledException>();
    }

    private static void CheckAgainstEverySplit(byte[] data)
    {
        EncodationSearch search = new(data);
        Encodation[] expected = search.TrySplits();
        (List<EncodationRun> runs, int codewords) = Planned(data);
        string because = Convert.ToHexString(data);
        Assert.True(search.Fewest == codewords, because);
        Assert.True(expected.SequenceEqual(runs.SelectMany(r => Enumerable.Repeat(r.Encodation, r.End - r.Start))), because);
    }

    // Plans, then writes the runs: they must join up and cost exactly what the plan says.
    private static (List<EncodationRun> Runs, int Codewords) Planned(byte[] data)
    {
        (IReadOnlyList<EncodationRun> planned, int codewords, _) = EncodationPlanner.Plan(data, PlanEnding.Closed, CancellationToken.None)!;
        List<EncodationRun> runs = [.. planned];
        DataMatrixCodewordWriter writer = new();
        int next = 0;
        foreach (EncodationRun run in runs)
        {
            run.Start.Should().Be(next);
            writer.WriteRun(run.Encodation, data.AsSpan(run.Start, run.End - run.Start));
            next = run.End;
        }

        next.Should().Be(data.Length);
        writer.Count.Should().Be(codewords);
        return (runs, codewords);
    }

    // The codewords of a plan, its last run other than the ASCII after it left open.
    private static int Written(EncodationPlan plan, byte[] data)
    {
        bool asciiLast = plan.Runs[^1].Encodation == Encodation.Ascii;
        int open = plan.Ending == PlanEnding.Closed ? -1 : plan.Runs.Count - (asciiLast ? 2 : 1);
        DataMatrixCodewordWriter writer = new();
        for (int i = 0; i < plan.Runs.Count; i++)
        {
            writer.WriteRun(plan.Runs[i].Encodation, data.AsSpan(plan.Runs[i].Start, plan.Runs[i].End - plan.Runs[i].Start), i == open);
        }

        return writer.Count;
    }

    private static byte[] Stretches(Random random, int length)
    {
        string[] kinds = ["ABCDEFGHXYZ 0123", "abcdefghxyz 0123", "0123456789", "AB12*>\r ", "AZ09%&/()=.,:+-", "\u00E9\u00FC\u0080\u00FF\u0001", "Aa1*%\u00E9\r~"];
        StringBuilder text = new();
        while (text.Length < length)
        {
            string kind = kinds[random.Next(kinds.Length)];
            for (int i = random.Next(1, 15); i > 0; i--)
            {
                text.Append(kind[random.Next(kind.Length)]);
            }
        }

        return Encoding.Latin1.GetBytes(text.ToString(0, length));
    }
}
