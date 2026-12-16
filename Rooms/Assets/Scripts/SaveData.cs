using UnityEngine;

// Everything that survives between runs (and between game launches) — stored in PlayerPrefs.
public static class SaveData
{
    public static int Tokens
    {
        get => PlayerPrefs.GetInt("tokens", 0);
        set { PlayerPrefs.SetInt("tokens", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static int BestRoom
    {
        get => PlayerPrefs.GetInt("bestRoom", 0);
        set { PlayerPrefs.SetInt("bestRoom", value); PlayerPrefs.Save(); }
    }

    public static bool Has(string itemId) => PlayerPrefs.GetInt("item_" + itemId, 0) == 1;

    public static void Give(string itemId)
    {
        PlayerPrefs.SetInt("item_" + itemId, 1);
        PlayerPrefs.Save();
    }

    // Which flashlight the player brings when they own the gummy one.
    public static bool UseGummy
    {
        get => Has("gummy") && PlayerPrefs.GetInt("useGummy", 1) == 1;
        set { PlayerPrefs.SetInt("useGummy", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
}
