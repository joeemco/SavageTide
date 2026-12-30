using System.Collections.Generic;
using UnityEngine;

// Everything the game must remember when you close it: your coins, your vehicles and your medals.
[System.Serializable]
public class Save
{
    public int coins = 200;
    public int vehicle;                                 // the vehicle you ride
    public List<int> owned = new List<int> { 0 };       // the vehicles you bought
    public List<int> upgrades = new List<int>();        // 4 numbers for every vehicle: speed, push, turn, boost
    public int openDivisions = 1;
    public List<int> medals = new List<int>();          // for every division: 0 = nothing, 1 = gold, 2 = silver, 3 = bronze

    // The division you are busy with
    public int division = -1;
    public int race;                                    // 0, 1 or 2
    public List<int> points = new List<int>();

    public const int MaxUpgrade = 5;
    public static string slot = "yeti race"; // tests use another slot, so they never touch your real game

    static Save now;
    public static Save Now { get { if (now == null) Load(); return now; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget()
    {
        now = null;
        slot = "yeti race";
#if UNITY_EDITOR
        if (UnityEditor.SessionState.GetBool("race test", false)) slot = "test";
#endif
    }

    public static void Load()
    {
        string text = PlayerPrefs.GetString(slot, "");
        now = text == "" ? new Save() : JsonUtility.FromJson<Save>(text);
        while (now.upgrades.Count < GameData.Vehicles.Count * 4) now.upgrades.Add(0);
        while (now.medals.Count < GameData.Divisions.Count) now.medals.Add(0);
    }

    public void Write()
    {
        PlayerPrefs.SetString(slot, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    public int Upgrade(int vehicle, int what) { return upgrades[vehicle * 4 + what]; }

    public static int UpgradePrice(int level) { return 200 + level * level * 150 + level * 150; }

    // Buys something, but only if you have enough coins.
    public bool Pay(int price)
    {
        if (coins < price) return false;
        coins -= price;
        return true;
    }

    public void StartDivision(int number)
    {
        division = number;
        race = 0;
        points = new List<int>(new int[7]);
        Write();
    }

    // Who has the most points? The list has the numbers of the racers, the best one first.
    public List<int> Table()
    {
        List<int> table = new List<int> { 0, 1, 2, 3, 4, 5, 6 };
        table.Sort((a, b) => points[a] != points[b] ? points[b] - points[a] : a - b);
        return table;
    }
}
