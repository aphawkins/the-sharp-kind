// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Security.Cryptography;

namespace SharpKind.Security.Cryptography;

/// <summary>
/// Reflector key generator.
/// </summary>
internal static class ReflectorSettingsGenerator
{
    public static ReflectorSettings Generate()
    {
        ReflectorSettings settings = new();
        List<char> allowedLettersCloneFrom = [.. settings.CharacterSet];
        List<char> allowedLettersCloneTo = [.. settings.CharacterSet];

        int indexFrom;
        int indexTo;

        char from;
        char to;

        // Each pass pairs off at least one of the letters.
        int letters = allowedLettersCloneFrom.Count;
        for (int pair = 0; pair < letters && allowedLettersCloneFrom.Count > 0; pair++)
        {
            indexFrom = RandomNumberGenerator.GetInt32(0, allowedLettersCloneFrom.Count);
            from = allowedLettersCloneFrom[indexFrom];
            allowedLettersCloneFrom.RemoveAt(indexFrom);
            _ = allowedLettersCloneTo.Remove(from);

            indexTo = RandomNumberGenerator.GetInt32(0, allowedLettersCloneTo.Count);
            to = allowedLettersCloneTo[indexTo];

            allowedLettersCloneTo.RemoveAt(indexTo);
            _ = allowedLettersCloneFrom.Remove(to);

            settings.SetSubstitution(from, to);
        }

        return settings;
    }
}
