// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using System.Globalization;

namespace BubbleBobbleSharpLib.Tests.Oracle;

// One bracket of an arcade main CPU routine, read out of MAME by `bublbobl/tools/capture.py`. A line is
// `frame=N in=AF,BC,DE,HL,IX,IY,SP out=... ram=ADDR:BB>AA,...`: the registers at entry and exit, and every RAM byte
// the routine read or wrote, with its value at entry and at exit. Lines starting `#` are the file's header.
internal sealed record ArcadeCapture(int Frame, ushort[] In, ushort[] Out, (int Address, byte Before, byte After)[] Ram)
{
    internal const int DE = 2;

    internal static List<ArcadeCapture> Read(params string[] path)
        => [
            .. File.ReadAllLines(Path.Combine([AppContext.BaseDirectory, .. path]))
                .Where(static line => !line.StartsWith('#', StringComparison.Ordinal))
                .Select(Parse),
        ];

    // All 64K, with the captured bytes at their entry values and the rest zero.
    internal byte[] Before()
    {
        byte[] memory = new byte[0x10000];

        foreach ((int address, byte before, _) in Ram)
        {
            memory[address] = before;
        }

        return memory;
    }

    // As `Before`, with the captured bytes at their exit values.
    internal byte[] After()
    {
        byte[] memory = Before();

        foreach ((int address, _, byte after) in Ram)
        {
            memory[address] = after;
        }

        return memory;
    }

    private static ArcadeCapture Parse(string line)
    {
        Dictionary<string, string> fields = line.Split(' ').Select(static f => f.Split('=', 2))
            .ToDictionary(f => f[0], f => f[1], StringComparer.Ordinal);

        return new(
            int.Parse(fields["frame"], CultureInfo.InvariantCulture),
            Registers(fields["in"]),
            Registers(fields["out"]),
            [
                .. fields["ram"].Split(',').Select(static b => (
                    Hex(b[..4]),
                    (byte)Hex(b.Substring(5, 2)),
                    (byte)Hex(b.Substring(8, 2)))),
            ]);
    }

    private static ushort[] Registers(string text)
        => [.. text.Split(',').Select(static r => (ushort)Hex(r))];

    private static int Hex(string text)
        => int.Parse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
}
