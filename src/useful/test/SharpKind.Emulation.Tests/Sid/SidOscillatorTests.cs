// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using SharpKind.Emulation.Sid;

namespace SharpKind.Emulation.Tests.Sid;

public class SidOscillatorTests
{
    [Fact]
    public void ASawRepeatsOnceEveryTwoToTheTwentyFourthOverTheFrequency()
    {
        // Arrange
        SidOscillator oscillator = new() { Frequency = 0x1000, Control = SidOscillator.SawBit };
        int wraps = 0;

        // Act: 2^24 / 2^12 = 4096 cycles a period.
        for (int i = 0; i < 4096 * 5; i++)
        {
            oscillator.Clock();

            if (oscillator.Output(ringSourceMsb: false) == 0)
            {
                wraps++;
            }
        }

        // Assert
        Assert.Equal(5, wraps);
    }

    [Fact]
    public void ThePulseSpendsPulseWidthOverFourThousandAndNinetySixLow()
    {
        // Arrange: a quarter width.
        SidOscillator oscillator = new() { Frequency = 0x1000, PulseWidth = 0x400, Control = SidOscillator.PulseBit };
        int high = 0;

        // Act
        for (int i = 0; i < 4096; i++)
        {
            oscillator.Clock();
            high += oscillator.Output(ringSourceMsb: false) == 0xFFF ? 1 : 0;
        }

        // Assert
        Assert.InRange(high, 3072 - 2, 3072 + 2);
    }

    [Fact]
    public void TheTestBitHoldsTheAccumulatorAtZero()
    {
        // Arrange
        SidOscillator oscillator = new() { Frequency = 0x1000 };
        oscillator.WriteControl(SidOscillator.SawBit | SidOscillator.TestBit);

        // Act
        for (int i = 0; i < 1000; i++)
        {
            oscillator.Clock();
        }

        // Assert
        Assert.Equal(0, oscillator.Output(ringSourceMsb: false));
    }

    [Fact]
    public void NoiseChangesOnlyWhenTheClockBitRises()
    {
        // Arrange: bit 19 rises every 2^20 / 2^12 = 256 cycles at this frequency.
        SidOscillator oscillator = new() { Frequency = 0x1000, Control = SidOscillator.NoiseBit };
        int changes = 0;
        int last = oscillator.Output(ringSourceMsb: false);

        // Act
        for (int i = 0; i < 4096; i++)
        {
            oscillator.Clock();

            int now = oscillator.Output(ringSourceMsb: false);
            changes += now != last ? 1 : 0;
            last = now;
        }

        // Assert
        Assert.InRange(changes, 1, 16);
    }

    [Fact]
    public void SyncRestartsTheAccumulatorWhenTheSourceWraps()
    {
        // Arrange
        SidOscillator oscillator = new() { Frequency = 0x0100, Control = SidOscillator.SawBit | SidOscillator.SyncBit };

        for (int i = 0; i < 100; i++)
        {
            oscillator.Clock();
        }

        // Act
        oscillator.Synchronise(sourceRose: true);

        // Assert
        Assert.Equal(0, oscillator.Output(ringSourceMsb: false));
    }

    [Fact]
    public void TheTriangleFoldsAtHalfWay()
    {
        // Arrange
        SidOscillator oscillator = new() { Frequency = 0x0800, Control = SidOscillator.TriangleBit };
        int peak = 0;

        // Act
        for (int i = 0; i < 4096; i++)
        {
            oscillator.Clock();
            peak = Math.Max(peak, oscillator.Output(ringSourceMsb: false));
        }

        // Assert
        Assert.InRange(peak, 0xFF0, 0xFFF);
    }

    // Advance runs a sample's cycles at once for a silent chip; it has to leave the voice exactly where clocking would.
    [Theory]
    [InlineData(0x0000, 22)]
    [InlineData(0x0001, 23)]
    [InlineData(0x1D44, 22)]
    [InlineData(0xFFFF, 23)]
    [InlineData(0xFFFF, 1)]
    [InlineData(0x7FFF, 5000)]
    public void AdvanceLeavesTheVoiceWhereClockingWould(int frequency, int cycles)
    {
        // Arrange: both part way through, and both just restarted by the test bit, which leaves the noise clock's last
        // state behind the accumulator's.
        SidOscillator advanced = new() { Frequency = frequency };
        SidOscillator clocked = new() { Frequency = frequency };
        foreach (SidOscillator oscillator in new[] { advanced, clocked })
        {
            for (int i = 0; i < 300_000; i++)
            {
                oscillator.Clock();
            }

            oscillator.WriteControl(SidOscillator.TestBit);
            oscillator.WriteControl(0);
        }

        // Act
        for (int block = 0; block < 50; block++)
        {
            advanced.Advance(cycles);
            for (int i = 0; i < cycles; i++)
            {
                clocked.Clock();
            }

            // Assert
            Assert.Equal(clocked.MsbRose, advanced.MsbRose);
            Assert.Equal(Waves(clocked), Waves(advanced));
        }

        for (int i = 0; i < 100_000; i++)
        {
            advanced.Clock();
            clocked.Clock();
            Assert.Equal(Waves(clocked), Waves(advanced));
        }
    }

    [Fact]
    public void AdvanceWithTheTestBitSetHoldsTheVoiceAtZero()
    {
        // Arrange
        SidOscillator oscillator = new() { Frequency = 0x1234 };
        oscillator.Advance(1000);
        oscillator.WriteControl(SidOscillator.TestBit | SidOscillator.SawBit);

        // Act
        oscillator.Advance(1000);

        // Assert
        Assert.Equal(0, oscillator.Output(ringSourceMsb: false));
    }

    // The saw shows the accumulator and the noise shows the shift register.
    private static (int Saw, int Noise) Waves(SidOscillator oscillator)
    {
        byte control = oscillator.Control;
        oscillator.Control = SidOscillator.SawBit;
        int saw = oscillator.Output(ringSourceMsb: false);
        oscillator.Control = SidOscillator.NoiseBit;
        int noise = oscillator.Output(ringSourceMsb: false);
        oscillator.Control = control;
        return (saw, noise);
    }
}
