// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using System.Diagnostics.CodeAnalysis;

namespace BubbleBobbleSharpLib.Items;

// main:$30A5, SCORE_ADD: add the BCD value in DE to the current player's score. PLAYER_NOW (`E5D6`) picks the score:
// 0 is SCORE_P1 (`E641`), anything else SCORE_P2 (`E646`). A score is three BCD bytes, low byte first, shown times ten.
// E goes on the low byte; a carry out of it is `inc d`, which wraps and is not decimal-adjusted, and D goes on the
// middle byte. A carry out of the middle byte adds 1 to the high byte, and a carry out of that sets all three bytes to
// `$99`. Each add is the Z80's ADD and DAA, so a byte that is not BCD adjusts as the Z80 adjusts it.
[SuppressMessage(
    "Design",
    "MA0182",
    Justification = "Used by the test project through InternalsVisibleTo.")]
internal static class ScoreAdd
{
    internal static void Add(byte playerNow, Span<byte> scoreP1, Span<byte> scoreP2, ushort de)
    {
        Span<byte> score = playerNow == 0 ? scoreP1 : scoreP2;
        byte d = (byte)(de >> 8);

        (score[0], bool carry) = AddDecimal(score[0], (byte)de);

        if (carry)
        {
            d++;
        }

        (score[1], carry) = AddDecimal(score[1], d);

        if (!carry)
        {
            return;
        }

        (score[2], carry) = AddDecimal(score[2], 0x01);

        if (!carry)
        {
            return;
        }

        score[..3].Fill(0x99);
    }

    // ADD A,n then DAA, with N clear: the half carry and the carry come from the add.
    private static (byte Sum, bool Carry) AddDecimal(byte a, byte n)
    {
        bool half = (a & 0x0F) + (n & 0x0F) > 0x0F;
        int sum = a + n;
        bool carry = sum > 0xFF;
        byte binary = (byte)sum;
        int correction = 0;

        if (half || (binary & 0x0F) > 0x09)
        {
            correction = 0x06;
        }

        if (carry || binary > 0x99)
        {
            correction |= 0x60;
            carry = true;
        }

        return ((byte)(binary + correction), carry);
    }
}
