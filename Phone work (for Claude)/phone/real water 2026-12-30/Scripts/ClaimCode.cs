using System;
using System.Numerics;
using System.Security.Cryptography;
using UnityEngine;

// Your race coins can go to the website, and there they become testnet USDC on Sui.
// The game writes a CLAIM CODE: how many coins, a number that is used only once, and a signature.
// The signature is like a stamp: only the game has the stamp, and the shop on Sui checks it.
// (Everything is on the TESTNET, so it is play money. The stamp is inside the app, so never use this for real money!)
public static class ClaimCode
{
    public const string Site = "https://joeemco.github.io/SavageTide/";
    public const int Least = 100, Most = 4000; // so many coins fit in one code (the shop gives 2 USDC in one day)
    const string Prefix = "SAVAGE_TIDE_CLAIM_V1", LastKey = "yeti claim";

    static byte[] seed;
    static byte[] Seed
    {
        get
        {
            if (seed != null) return seed;
            TextAsset file = Resources.Load<TextAsset>("GameKey"); // this file is NOT on GitHub
            try { seed = file == null ? new byte[0] : Convert.FromBase64String(file.text.Trim()); } catch (FormatException) { seed = new byte[0]; }
            return seed;
        }
    }

    public static bool Ready { get { return Seed.Length == 32; } }
    public static string Last { get { return PlayerPrefs.GetString(LastKey, ""); } }

    // Takes the coins and gives you a code. We keep the last code, so it never gets lost.
    public static bool Make(int coins)
    {
        if (!Ready || coins < Least || coins > Most || !Save.Now.Pay(coins)) return false;
        byte[] nonce = new byte[16];
        using (RandomNumberGenerator dice = RandomNumberGenerator.Create()) dice.GetBytes(nonce);
        PlayerPrefs.SetString(LastKey, Write(Seed, (ulong)coins, nonce));
        Save.Now.Write();
        return true;
    }

    public static void Done() { PlayerPrefs.DeleteKey(LastKey); PlayerPrefs.Save(); } // the shop took it

    public static void Read(string code, out ulong coins, out byte[] nonce, out byte[] stamp)
    {
        byte[] all = Convert.FromBase64String(code.Replace('-', '+').Replace('_', '/') + "==");
        coins = BitConverter.ToUInt64(all, 0);
        nonce = new byte[16]; Array.Copy(all, 8, nonce, 0, 16);
        stamp = new byte[64]; Array.Copy(all, 24, stamp, 0, 64);
    }

    public static string Link(string code) { return Site + "#claim=" + code; }

    public static string Write(byte[] key, ulong coins, byte[] nonce)
    {
        byte[] body = new byte[24];
        for (int i = 0; i < 8; i++) body[i] = (byte)(coins >> (8 * i)); // the small end first, like Sui does it
        Array.Copy(nonce, 0, body, 8, 16);
        byte[] stamp = Ed25519.Sign(key, Join(System.Text.Encoding.ASCII.GetBytes(Prefix), body));
        return Convert.ToBase64String(Join(body, stamp)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    static byte[] Join(byte[] a, byte[] b) { byte[] all = new byte[a.Length + b.Length]; a.CopyTo(all, 0); b.CopyTo(all, a.Length); return all; }
}

// Ed25519 signatures, like in the document RFC 8032. Unity does not have them, so here they are.
public static class Ed25519
{
    static readonly BigInteger P = BigInteger.Pow(2, 255) - 19;
    static readonly BigInteger L = BigInteger.Pow(2, 252) + BigInteger.Parse("27742317777372353535851937790883648493");
    static readonly BigInteger D = Mod(-121665 * BigInteger.ModPow(121666, P - 2, P));
    static readonly BigInteger By = Mod(4 * BigInteger.ModPow(5, P - 2, P));
    static readonly BigInteger Bx = BigInteger.Parse("15112221349535400772501151409588531511454012693041857206046113283949847762202");

    struct Point { public BigInteger x, y, z, t; }

    static BigInteger Mod(BigInteger a) { a %= P; return a.Sign < 0 ? a + P : a; }

    static Point Add(Point a, Point b)
    {
        BigInteger A = Mod((a.y - a.x) * (b.y - b.x)), B = Mod((a.y + a.x) * (b.y + b.x)), C = Mod(2 * a.t * Mod(b.t * D)), E = Mod(2 * a.z * b.z);
        BigInteger e = B - A, f = E - C, g = E + C, h = B + A;
        return new Point { x = Mod(e * f), y = Mod(g * h), z = Mod(f * g), t = Mod(e * h) };
    }

    static byte[] Times(BigInteger much)
    {
        Point sum = new Point { x = 0, y = 1, z = 1, t = 0 }, now = new Point { x = Bx, y = By, z = 1, t = Mod(Bx * By) };
        for (; much > 0; much >>= 1) { if (!much.IsEven) sum = Add(sum, now); now = Add(now, now); }
        BigInteger one = BigInteger.ModPow(sum.z, P - 2, P), x = Mod(sum.x * one), y = Mod(sum.y * one);
        byte[] bytes = Bytes(y);
        if (!x.IsEven) bytes[31] |= 0x80;
        return bytes;
    }

    static byte[] Bytes(BigInteger a) { byte[] all = new byte[32], some = a.ToByteArray(); Array.Copy(some, all, Math.Min(32, some.Length)); return all; }
    static BigInteger Number(byte[] a, int from, int many) { byte[] some = new byte[many + 1]; Array.Copy(a, from, some, 0, many); return new BigInteger(some); }

    static byte[] Hash(params byte[][] parts)
    {
        using (SHA512 sha = SHA512.Create())
        {
            foreach (byte[] part in parts) sha.TransformBlock(part, 0, part.Length, null, 0);
            sha.TransformFinalBlock(new byte[0], 0, 0);
            return sha.Hash;
        }
    }

    static BigInteger Secret(byte[] seed, out byte[] rest)
    {
        byte[] h = Hash(seed);
        h[0] &= 248; h[31] &= 127; h[31] |= 64;
        rest = new byte[32]; Array.Copy(h, 32, rest, 0, 32);
        return Number(h, 0, 32);
    }

    public static byte[] PublicKey(byte[] seed) { return Times(Secret(seed, out _)); }

    public static byte[] Sign(byte[] seed, byte[] words)
    {
        BigInteger a = Secret(seed, out byte[] rest);
        byte[] open = Times(a);
        BigInteger r = Number(Hash(rest, words), 0, 64) % L;
        byte[] R = Times(r);
        BigInteger k = Number(Hash(R, open, words), 0, 64) % L;
        byte[] all = new byte[64];
        R.CopyTo(all, 0); Bytes((r + k * a) % L).CopyTo(all, 32);
        return all;
    }
}
