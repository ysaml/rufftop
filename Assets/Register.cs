
public static class Register
{
    public const string PLAYER_PREFS_COINS = "PlayerCoins";
    public const string PLAYER_PREFS_HIGHSCORE = "PlayerHighScore";

    // Add other constants as needed

    static readonly string[] tips = new string[]
    {
        "Tip: When shield is broken, you lose 50% control until it recovers!",
        "Tip: Use the dash ability to evade attacks.",
        "Tip: Use the dash ability to attack opponents quickly.",
        "Tip: Timing your shield can save you from heavy damage.",
        "Tip: Practice makes perfect! Keep battling to improve your skills.",
        "Tip: Some parts will break after battles. Buy replacements in the Shop!",
    };
    public static string GetRandomTip()
    {
        int randomIndex = UnityEngine.Random.Range(0, tips.Length);
        return tips[randomIndex];
    }

    public static GameMode CurrentGameMode { get;  set; } = GameMode.SinglePlayer;
}

public enum Rarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

public enum GameMode
{
    SinglePlayer,
    LocalMultiplayer,
    OnlineMultiplayer,
    TimeAttack,
    Survival
}
