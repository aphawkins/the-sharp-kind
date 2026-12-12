// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Security.Cryptography;

namespace SharpKind.Security.Cryptography;

/// <summary>
/// Enigma Reflector settings generator.
/// </summary>
internal static class EnigmaRotorGenerator
{
    public static IEnigmaRotors Generate()
    {
        int nextRandomNumber;
        Dictionary<EnigmaRotorPosition, IEnigmaRotor> rotors = [];
        List<int> unusedRotorNumbers = [.. Enumerable.Range(0, EnigmaRotors.RotorSet.Count)];

        foreach (EnigmaRotorPosition rotorPosition in EnigmaRotors.RotorPositions)
        {
            int index = RandomNumberGenerator.GetInt32(0, unusedRotorNumbers.Count);
            nextRandomNumber = unusedRotorNumbers[index];
            unusedRotorNumbers.RemoveAt(index);

            rotors[rotorPosition] = new EnigmaRotor
            {
                RotorNumber = EnigmaRotors.RotorSet[nextRandomNumber],
                RingPosition = RandomNumberGenerator.GetInt32(1, 27),
                CurrentSetting = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"[RandomNumberGenerator.GetInt32(0, 26)],
            };
        }

        return new EnigmaRotors
        {
            Rotors = rotors,
        };
    }
}
