// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using System.Globalization;

namespace BubbleBobbleSharp.Abstractions.Views;

/// <summary>The scores, the high score, the lives and the credits beside the level.</summary>
public sealed class HudModel
{
    private const char Blank = ' ';

    // `$E3A7` writes a zero after a score's last digit, so every score is a multiple of ten.
    private const char Units = '0';

    /// <summary>Initializes a new instance of the <see cref="HudModel"/> class.</summary>
    /// <param name="playerOneScore">Player one's score, as packed BCD.</param>
    /// <param name="playerTwoScore">Player two's score, as packed BCD.</param>
    /// <param name="highScore">The high score, as packed BCD.</param>
    /// <param name="playerOneLives">Player one's lives.</param>
    /// <param name="playerTwoLives">Player two's lives.</param>
    /// <param name="credits">The credits shown, none below zero.</param>
    public HudModel(
        ReadOnlySpan<byte> playerOneScore,
        ReadOnlySpan<byte> playerTwoScore,
        ReadOnlySpan<byte> highScore,
        int playerOneLives,
        int playerTwoLives,
        int credits)
    {
        PlayerOneScore = Digits(playerOneScore, nameof(playerOneScore));
        PlayerTwoScore = Digits(playerTwoScore, nameof(playerTwoScore));
        HighScore = Digits(highScore, nameof(highScore));
        PlayerOneLives = playerOneLives;
        PlayerTwoLives = playerTwoLives;
        Credits = Math.Max(0, credits);
    }

    /// <summary>Gets how many bytes of packed BCD one score is.</summary>
    public static int ScoreBytes
        => 3;

    /// <summary>Gets how many digits those bytes are drawn as.</summary>
    public static int ScoreDigits
        => ScoreBytes * 2;

    /// <summary>Gets how many characters a score is drawn as: its digits, and the zero that every score ends in.</summary>
    public static int ScoreCharacters
        => ScoreDigits + 1;

    /// <summary>Gets how many cells a player's lives are drawn in.</summary>
    public static int LifeCells
        => 7;

    /// <summary>Gets player one's score, seven characters, leading zeros blanked, and the zero every score ends in.</summary>
    public string PlayerOneScore { get; }

    /// <summary>Gets player two's score, seven characters, leading zeros blanked, and the zero every score ends in.</summary>
    public string PlayerTwoScore { get; }

    /// <summary>Gets the high score, seven characters, leading zeros blanked, and the zero every score ends in.</summary>
    public string HighScore { get; }

    /// <summary>Gets player one's lives.</summary>
    public int PlayerOneLives { get; }

    /// <summary>Gets player two's lives.</summary>
    public int PlayerTwoLives { get; }

    /// <summary>Gets the credits, as the one digit the game shows.</summary>
    public int Credits { get; }

    /// <summary>Whether a player's lives are drawn at all.</summary>
    /// <param name="lives">The player's lives.</param>
    /// <returns>Whether the row is drawn; if not, the player is out and the row says GAME OVER.</returns>
    public static bool IsPlaying(int lives)
        => lives >= 0;

    /// <summary>How many life markers a count is drawn as.</summary>
    /// <param name="lives">The player's lives.</param>
    /// <returns>The markers to draw, none of them if the player is out.</returns>
    public static int LifeMarkers(int lives)
        => IsPlaying(lives) ? Math.Min(lives, LifeCells) : 0;

    private static string Digits(ReadOnlySpan<byte> score, string name)
    {
        if (score.Length != ScoreBytes)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"A score is {ScoreBytes} bytes of BCD, not {score.Length}."),
                name);
        }

        Span<char> digits = stackalloc char[ScoreDigits];
        bool seen = false;

        for (int digit = 0; digit < ScoreDigits; digit++)
        {
            byte packed = score[digit / 2];
            int value = (digit % 2) == 0 ? packed >> 4 : packed & 0x0F;

            seen |= value != 0;
            digits[digit] = seen || digit == ScoreDigits - 1
                ? (char)('0' + value)
                : Blank;
        }

        return new string(digits) + Units;
    }
}
