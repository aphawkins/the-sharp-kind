// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Text;
using Xunit;

namespace SharpKind.Security.Cryptography.Tests;

public class EnigmaTests
{
    [Fact]
    public void Name()
    {
        IEnigmaSettings settings = new EnigmaSettings();
        Enigma cipher = new(settings);
        Assert.Equal("Enigma M3", cipher.CipherName);
        Assert.Equal("Enigma M3", cipher.ToString());
    }

    [Theory]
    [InlineData("", "", 'A')]
    [InlineData("HELLOWORLD", "MFNCZBBFZM", 'K')]
    [InlineData("HELLO WORLD", "MFNCZ BBFZM", 'K')]
    [InlineData("HeLlOwOrLd", "MFNCZBBFZM", 'K')]
    [InlineData("Å", "", 'A')]
    public void Encrypt(string plaintext, string ciphertext, char newFastestRotorPosition)
    {
        EnigmaSettings settings = new();
        Enigma cipher = new(settings);
        Assert.Equal(ciphertext, cipher.Encrypt(plaintext));
        Assert.Equal(newFastestRotorPosition, settings.Rotors[EnigmaRotorPosition.Fastest].CurrentSetting);
    }

    [Theory]
    [InlineData("", "", 'A')]
    [InlineData("HELLOWORLD", "MFNCZBBFZM", 'K')]
    [InlineData("HELLO WORLD", "MFNCZ BBFZM", 'K')]
    [InlineData("HELLOWORLD", "MfNcZbBfZm", 'K')]
    [InlineData("", "Å", 'A')]
    public void Decrypt(string plaintext, string ciphertext, char newFastestRotorPosition)
    {
        EnigmaSettings settings = new();
        Enigma cipher = new(settings);
        Assert.Equal(plaintext, cipher.Decrypt(ciphertext));
        Assert.Equal(newFastestRotorPosition, settings.Rotors[EnigmaRotorPosition.Fastest].CurrentSetting);
    }

    [Fact]
    public void ResetRewindsTheRotors()
    {
        EnigmaSettings settings = new();
        Enigma cipher = new(settings);

        string ciphertext = cipher.Encrypt("HELLOWORLD");
        Assert.Equal('K', settings.Rotors[EnigmaRotorPosition.Fastest].CurrentSetting);

        cipher.Reset();
        Assert.Equal('A', settings.Rotors[EnigmaRotorPosition.Fastest].CurrentSetting);

        // Having rewound the rotors, the same key round trips the message.
        Assert.Equal("HELLOWORLD", cipher.Decrypt(ciphertext));
    }

    [Fact]
    public void ResetReturnsToTheGeneratedRotorPositions()
    {
        Enigma cipher = new(new EnigmaSettings());
        cipher.GenerateSettings();

        List<char> generated = [
            .. EnigmaRotors.RotorPositions
                .Select(position => cipher.Settings.Rotors[position].CurrentSetting),
        ];

        string ciphertext = cipher.Encrypt("HELLOWORLD");
        cipher.Reset();

        List<char> afterReset = [
            .. EnigmaRotors.RotorPositions
                .Select(position => cipher.Settings.Rotors[position].CurrentSetting),
        ];

        Assert.Equal(generated, afterReset);
        Assert.Equal("HELLOWORLD", cipher.Decrypt(ciphertext));
    }

    [Fact]
    public void Enigma19410707T1925()
    {
        string ciphertext = new StringBuilder()
            .Append("EDPUD NRGYS ZRCXN UYTPO MRMBO ")
            .Append("FKTBZ REZKM LXLVE FGUEY SIOZV ")
            .Append("EQMIK UBPMM YLKLT TDEIS MDICA ")
            .Append("GYKUA CTCDO MOHWX MUUIA UBSTS ")
            .Append("LRNBZ SZWNR FXWFY SSXJZ VIJHI ")
            .Append("DISHP RKLKA YUPAD TXQSP INQMA ")
            .Append("TLPIF SVKDA SCTAC DPBOP VHJK")
            .ToString();

        // Reflector: B
        // Wheel order: II IV V
        // Ring positions:  02 21 12  (B U L)
        // Plug pairs: AV BS CG DL FU HZ IN KM OW RX
        // Message key: BLA
        // Final key: BRS
        IEnigmaReflector reflector = new EnigmaReflector { ReflectorNumber = EnigmaReflectorNumber.B };

        EnigmaRotors rotors = CreateRotors(
            (EnigmaRotorNumber.V, 12, 'A'),
            (EnigmaRotorNumber.IV, 21, 'L'),
            (EnigmaRotorNumber.II, 2, 'B'));

        IEnigmaPlugboard plugboard = CreatePlugboard("AV BS CG DL FU HZ IN KM OW RX");

        string plaintext = new StringBuilder()
            .Append("AUFKL XABTE ILUNG XVONX KURTI ")
            .Append("NOWAX KURTI NOWAX NORDW ESTLX ")
            .Append("SEBEZ XSEBE ZXUAF FLIEG ERSTR ")
            .Append("ASZER IQTUN GXDUB ROWKI XDUBR ")
            .Append("OWKIX OPOTS CHKAX OPOTS CHKAX ")
            .Append("UMXEI NSAQT DREIN ULLXU HRANG ")
            .Append("ETRET ENXAN GRIFF XINFX RGTX")
            .ToString();

        IEnigmaSettings settings = new EnigmaSettings { Reflector = reflector, Rotors = rotors, Plugboard = plugboard };
        Enigma cipher = new(settings);
        string newPlaintext = cipher.Decrypt(ciphertext);
        Assert.Equal(plaintext, newPlaintext);
        Assert.Equal('S', rotors[EnigmaRotorPosition.Fastest].CurrentSetting);
        Assert.Equal('R', rotors[EnigmaRotorPosition.Second].CurrentSetting);
        Assert.Equal('B', rotors[EnigmaRotorPosition.Third].CurrentSetting);
    }

    [Fact]
    public void PracticalCryptography()
    {
        string ciphertext = new StringBuilder()
            .Append("YXBMXADQBDBAAYIMKDODAYIXNBDQZF")
            .Append("JKOLFVEEQBCLUUXDFVQYGKEYBVRHON")
            .Append("JKPJMKUNLYLZUKBKJOAJTWVWMOMDPG")
            .Append("VXEPUKXBVSGHROFOSBCNKEHEHAKWKO")
            .Append("GWTBZFXSYCGSUUPPIZTRTFVCXZVCXT")
            .Append("FLMTPTAQVMREGWSBFZBM")
            .ToString();

        // Reflector: B
        // Wheel order: II V I
        // Ring positions:  23 15 02  (W O B)
        // Plug pairs: PO ML IU KJ NH YT
        // Message key: KJS
        // Final key: KPG
        IEnigmaReflector reflector = new EnigmaReflector { ReflectorNumber = EnigmaReflectorNumber.B };

        EnigmaRotors rotors = CreateRotors(
            (EnigmaRotorNumber.I, 2, 'S'),
            (EnigmaRotorNumber.V, 15, 'J'),
            (EnigmaRotorNumber.II, 23, 'K'));

        IEnigmaPlugboard plugboard = CreatePlugboard("PO ML IU KJ NH YT");

        string plaintext = new StringBuilder()
            .Append("THEENIGMACIPHERWASAFIELDCIPHER")
            .Append("USEDBYTHEGERMANSDURINGWORLDWAR")
            .Append("IITHEENIGMAISONEOFTHEBETTERKNO")
            .Append("WNHISTORICALENCRYPTIONMACHINES")
            .Append("ANDITACTUALLYREFERSTOARANGEOFS")
            .Append("IMILARCIPHERMACHINES")
            .ToString();

        IEnigmaSettings settings = new EnigmaSettings { Reflector = reflector, Rotors = rotors, Plugboard = plugboard };
        Enigma cipher = new(settings);
        string newPlaintext = cipher.Decrypt(ciphertext);
        Assert.Equal(plaintext, newPlaintext);
        Assert.Equal('G', rotors[EnigmaRotorPosition.Fastest].CurrentSetting);
        Assert.Equal('P', rotors[EnigmaRotorPosition.Second].CurrentSetting);
        Assert.Equal('K', rotors[EnigmaRotorPosition.Third].CurrentSetting);
    }

    private static EnigmaRotors CreateRotors(
        (EnigmaRotorNumber Number, int Ring, char Setting) fastest,
        (EnigmaRotorNumber Number, int Ring, char Setting) second,
        (EnigmaRotorNumber Number, int Ring, char Setting) third)
    {
        static IEnigmaRotor Rotor((EnigmaRotorNumber Number, int Ring, char Setting) rotor)
            => new EnigmaRotor { RotorNumber = rotor.Number, RingPosition = rotor.Ring, CurrentSetting = rotor.Setting };

        return new()
        {
            Rotors = new Dictionary<EnigmaRotorPosition, IEnigmaRotor>
            {
                { EnigmaRotorPosition.Fastest, Rotor(fastest) },
                { EnigmaRotorPosition.Second, Rotor(second) },
                { EnigmaRotorPosition.Third, Rotor(third) },
            },
        };
    }

    // Pairs as written on the key sheet, such as "AV BS".
    private static EnigmaPlugboard CreatePlugboard(string pairs)
        => new([.. pairs.Split(' ').Select(pair => new EnigmaPlugboardPair { From = pair[0], To = pair[1] })]);
}
