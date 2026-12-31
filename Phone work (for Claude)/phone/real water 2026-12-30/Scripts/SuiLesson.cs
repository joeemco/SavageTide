using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A little lesson for people who know nothing about Sui: what your coins are good for, what a wallet is, and how to swap.
// Six pages, few words, one picture on every page. It opens by itself the first time you press SUI WALLET.
public static class SuiLesson
{
    static string SeenKey { get { return Save.slot == "test" ? "sui lesson test" : "sui lesson"; } }
    public static bool Seen { get { return PlayerPrefs.GetInt(SeenKey, 0) == 1; } }
    public static void Done() { PlayerPrefs.SetInt(SeenKey, 1); PlayerPrefs.Save(); }

    static readonly Color Green = new Color(0.48f, 0.92f, 0.24f), Row = new Color(1f, 1f, 1f, 0.10f);
    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f), TopLeft = new Vector2(0f, 1f);

    static readonly string[] Heads =
    {
        "YOUR COINS CAN BUY REAL RIDES",
        "WHAT DOES \"REALLY YOURS\" MEAN?",
        "YOUR WALLET IS YOUR GARAGE",
        "FIRST YOU NEED A STAMP",
        "SWAP YOUR COINS",
        "BUY YOUR RIDE AND RACE!"
    };

    static readonly string[] Words =
    {
        "You win coins in every race.\n\nYou can swap them and buy a special Lofi jet ski. It is not only a thing in this game: it really belongs to <color=#FFC740>you</color>.",
        "Sui is like a big notebook on the internet. Everybody can read it, and nobody can secretly change it.\n\nWhen you buy a jet ski, the notebook says: <color=#FFC740>this one is yours</color>. People call that \"onchain\".",
        "It keeps your jet skis and your money. You make it with one tap, right here on your phone.\n\nYour <color=#7BEA3C>address</color> is like your house number: you can show it. Your <color=#FF731A>secret key</color> opens the door: never show it to anyone!",
        "A letter needs a stamp. On Sui, every swap needs a tiny bit of a coin called SUI.\n\nIt is <color=#FFC740>free</color> here. Press GET FREE TEST SUI, then press the Request button on the page that opens.",
        "Press SWAP. Your race coins go away, and USDC comes into your wallet. It takes a few seconds.\n\nUSDC is money for the internet. Here it is <color=#FFC740>TEST</color> money: play money, free and safe to try.",
        "Press SUI JET SKIS, pick the one you like and press BUY.\n\nNow it is in your wallet, with its own number. Choose it and race with it <color=#FFC740>right away</color>!"
    };

    public static int Pages { get { return Heads.Length; } }

    public static void Draw(Transform to, int step, Action<int> go, Action finish)
    {
        Ui.Full(to, new Color(0f, 0.03f, 0.06f, 0.55f)).transform.SetAsFirstSibling();
        Ui.Text(to, TopLeft, new Vector2(60f, -36f), new Vector2(1200f, 100f), "HOW IT WORKS", 84f, Color.white, TextAlignmentOptions.Left);
        Image card = Ui.Box(to, Middle, new Vector2(0f, 10f), new Vector2(1740f, 640f), Ui.Dark, "Lesson");
        Ui.Box(card.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1740f, 8f), Ui.Line);
        Ui.Text(card.transform, TopLeft, new Vector2(50f, -36f), new Vector2(1640f, 90f), "<color=#4DD1FF>" + (step + 1) + "</color>   " + Heads[step], 62f, Color.white, TextAlignmentOptions.Left);
        Ui.Text(card.transform, TopLeft, new Vector2(50f, -150f), new Vector2(820f, 450f), Words[step], 46f, Color.white, TextAlignmentOptions.TopLeft, false);
        Image picture = Ui.Box(card.transform, new Vector2(1f, 1f), new Vector2(-50f, -150f), new Vector2(760f, 440f), new Color(0.10f, 0.20f, 0.30f, 0.9f), "Picture");
        Draw(picture.transform, step);

        for (int i = 0; i < Pages; i++) // the dots show how far you are
        {
            Image dot = Ui.Box(to, new Vector2(0.5f, 0f), new Vector2((i - (Pages - 1) * 0.5f) * 46f, 72f), new Vector2(26f, 26f), i == step ? Ui.Gold : i < step ? Ui.Line : new Color(1f, 1f, 1f, 0.3f), "Dot");
            dot.sprite = Ui.Round;
        }
        Ui.Button(to, Vector2.zero, new Vector2(60f, 40f), new Vector2(300f, 90f), step == 0 ? "SKIP" : "BACK", 48f, Ui.Dark, Color.white, () => { if (step == 0) finish(); else go(step - 1); });
        bool last = step == Pages - 1;
        Ui.Button(to, new Vector2(1f, 0f), new Vector2(-60f, 40f), new Vector2(520f, 110f), last ? "TO MY WALLET" : "NEXT", 56f, Ui.Gold, Ui.Dark, () => { if (last) finish(); else go(step + 1); });
    }

    // ------------------------------------------------ the pictures
    static void Draw(Transform to, int step)
    {
        string money = SuiWallet.Money2(500 * (SuiWallet.PerCoin > 0 ? SuiWallet.PerCoin : 500));
        switch (step)
        {
            case 0: Ride(to, "COINS", Ui.Gold, "4000", 3, "LAVA KING"); break;
            case 1:
                Ui.Text(to, new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(680f, 60f), "THE BIG NOTEBOOK", 44f, Ui.Soft);
                Line(to, 0, "GLACIER LOFI  #7", "YOU", Ui.Gold); Line(to, 1, "GLACIER LOFI  #8", "ANNA", Color.white); Line(to, 2, "LAVA KING  #1", "SAM", Color.white);
                break;
            case 2:
                Sign(to, 95f, "ADDRESS", "0x12ab...89ef", "OK TO SHOW", Green); Sign(to, -95f, "SECRET KEY", "* * * * * *", "NEVER SHOW!", Ui.Fire);
                break;
            case 3: Two(to, "1", "TEST SUI", Ui.Line, "~200", "SWAPS OR BUYS", Ui.Gold); break;
            case 4: Two(to, "500", "RACE COINS", Ui.Gold, money, "TEST USDC", Green); break;
            case 5: Ride(to, "TEST USDC", Green, "0.25", 0, "GLACIER LOFI  #7"); break;
        }
    }

    // this -> becomes that
    static void Two(Transform to, string a, string aName, Color aColour, string b, string bName, Color bColour)
    {
        Ball(to, -205f, a, aName, aColour); Ball(to, 205f, b, bName, bColour);
        Ui.Box(to, Middle, new Vector2(0f, 40f), new Vector2(90f, 90f), Color.white, "Arrow").sprite = Ui.Arrow;
    }

    // this -> becomes a jet ski
    static void Ride(Transform to, string aName, Color aColour, string a, int ski, string name)
    {
        Ball(to, -254f, a, aName, aColour);
        Ui.Box(to, Middle, new Vector2(-92f, 40f), new Vector2(76f, 76f), Color.white, "Arrow").sprite = Ui.Arrow;
        Texture2D photo = Resources.Load<Texture2D>("Lesson Ride " + ski);
        if (photo != null)
        {
            RawImage show = new GameObject("Ride", typeof(RectTransform)).AddComponent<RawImage>();
            show.texture = photo; show.raycastTarget = false;
            Ui.Put(show.rectTransform, to, Middle, new Vector2(158f, 44f), new Vector2(400f, 400f * (ski == 0 ? 470f / 760f : 471f / 848f)));
        }
        Ui.Text(to, Middle, new Vector2(158f, -138f), new Vector2(420f, 60f), name, 38f, Color.white);
    }

    static void Ball(Transform to, float x, string big, string name, Color colour)
    {
        Image ball = Ui.Box(to, Middle, new Vector2(x, 40f), new Vector2(210f, 210f), colour, "Ball");
        ball.sprite = Ui.Round;
        Ui.Text(ball.transform, Middle, Vector2.zero, new Vector2(200f, 110f), big, 66f, Ui.Dark);
        Ui.Text(to, Middle, new Vector2(x, -138f), new Vector2(330f, 60f), name, 36f, Color.white);
    }

    static void Line(Transform to, int number, string what, string who, Color colour)
    {
        Image row = Ui.Box(to, new Vector2(0.5f, 1f), new Vector2(0f, -104f - number * 104f), new Vector2(680f, 90f), Row, "Row");
        Ui.Text(row.transform, new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(460f, 70f), what, 40f, Color.white, TextAlignmentOptions.Left);
        Ui.Text(row.transform, new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(180f, 70f), who, 44f, colour, TextAlignmentOptions.Right);
    }

    static void Sign(Transform to, float y, string name, string what, string rule, Color colour)
    {
        Image box = Ui.Box(to, Middle, new Vector2(0f, y), new Vector2(680f, 166f), Row, "Sign");
        Ui.Box(box.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(16f, 166f), colour);
        Ui.Text(box.transform, TopLeft, new Vector2(44f, -18f), new Vector2(380f, 60f), name, 44f, Color.white, TextAlignmentOptions.Left);
        Ui.Text(box.transform, Vector2.zero, new Vector2(44f, 22f), new Vector2(380f, 56f), what, 38f, Ui.Soft, TextAlignmentOptions.Left, false);
        Ui.Text(box.transform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(270f, 80f), rule, 38f, colour, TextAlignmentOptions.Right);
    }
}
