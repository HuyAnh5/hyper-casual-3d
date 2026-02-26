using UnityEngine;

public static class MetaProgressionSave
{
    const string KEY_INIT = "META_INIT";
    const string KEY_MONEY = "META_MONEY";
    const string KEY_TOKENS = "META_TOKENS";

    // Optional if later you want buying tokens:
    const string KEY_BUY_PRICE = "META_BUY_PRICE";

    public static void EnsureInit()
    {
        if (PlayerPrefs.GetInt(KEY_INIT, 0) == 1) return;

        // ✅ Default values as requested
        PlayerPrefs.SetInt(KEY_MONEY, 1000);
        PlayerPrefs.SetInt(KEY_TOKENS, 3);
        PlayerPrefs.SetFloat(KEY_BUY_PRICE, 1000f); // optional starter price

        PlayerPrefs.SetInt(KEY_INIT, 1);
        PlayerPrefs.Save();
    }

    public static int Money
    {
        get { EnsureInit(); return PlayerPrefs.GetInt(KEY_MONEY, 0); }
        set { EnsureInit(); PlayerPrefs.SetInt(KEY_MONEY, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static int TokenTotal
    {
        get { EnsureInit(); return PlayerPrefs.GetInt(KEY_TOKENS, 0); }
        set { EnsureInit(); PlayerPrefs.SetInt(KEY_TOKENS, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static float BuyTokenPrice
    {
        get { EnsureInit(); return PlayerPrefs.GetFloat(KEY_BUY_PRICE, 1000f); }
        set { EnsureInit(); PlayerPrefs.SetFloat(KEY_BUY_PRICE, Mathf.Max(0f, value)); PlayerPrefs.Save(); }
    }

    public static void AddMoney(int amount) => Money = Money + Mathf.Max(0, amount);
    public static bool TrySpendMoney(int amount)
    {
        amount = Mathf.Max(0, amount);
        if (Money < amount) return false;
        Money -= amount;
        return true;
    }

    public static void AddTokens(int amount) => TokenTotal = TokenTotal + Mathf.Max(0, amount);
}