// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Globalization;
using System.Text;

namespace SharpKind.Security.Cryptography;

/// <summary>
/// The Caesar cipher.
/// </summary>
public sealed class CaesarSymmetric : ClassicalSymmetricAlgorithm
{
    private Caesar _algorithm = new(new CaesarSettings());

    /// <inheritdoc />
    public override byte[] Key
    {
        get
            => Encoding.Unicode.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{_algorithm.Settings.RightShift}"));

        set
        {
            _algorithm = new(GetSettings(value));
            base.Key = value;
        }
    }

    /// <inheritdoc />
    private protected override ICipher Cipher
        => _algorithm;

    /// <inheritdoc />
    public override void GenerateKey()
    {
        _algorithm.GenerateSettings();
        KeyValue = Key;
    }

    private static CaesarSettings GetSettings(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (!int.TryParse(
            Encoding.Unicode.GetString(key),
            NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out int rightShift))
        {
            throw new ArgumentException("Value must be a number.", nameof(key));
        }

        bool isInRange = rightShift is >= 0 and <= 25;

        return isInRange
            ? new CaesarSettings { RightShift = rightShift }
            : throw new ArgumentOutOfRangeException(nameof(key), "Value must be between 0 and 25.");
    }
}
