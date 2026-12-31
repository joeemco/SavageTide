using System;
using System.Collections.Generic;
using System.Text;

// The small machines a Sui wallet needs. Unity does not have them, so here they are.

// Blake2b makes a short "fingerprint" of 32 bytes. Sui uses it for addresses and for signing.
public static class Blake2b
{
    static readonly ulong[] Start = { 0x6a09e667f3bcc908, 0xbb67ae8584caa73b, 0x3c6ef372fe94f82b, 0xa54ff53a5f1d36f1, 0x510e527fade682d1, 0x9b05688c2b3e6c1f, 0x1f83d9abfb41bd6b, 0x5be0cd19137e2179 };
    static readonly byte[] Order = {
        0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15, 14,10,4,8,9,15,13,6,1,12,0,2,11,7,5,3, 11,8,12,0,5,2,15,13,10,14,3,6,7,1,9,4, 7,9,3,1,13,12,11,14,2,6,5,10,4,0,15,8,
        9,0,5,7,2,4,10,15,14,1,11,12,6,8,3,13, 2,12,6,10,0,11,8,3,4,13,7,5,15,14,1,9, 12,5,1,15,14,13,4,10,0,7,6,3,9,2,8,11, 13,11,7,14,12,1,3,9,5,0,15,4,8,6,2,10,
        6,15,14,9,11,3,0,8,12,2,13,7,1,4,10,5, 10,2,8,4,7,6,1,5,15,11,9,14,3,12,13,0, 0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15, 14,10,4,8,9,15,13,6,1,12,0,2,11,7,5,3 };

    static ulong Turn(ulong a, int by) { return (a >> by) | (a << (64 - by)); }

    static void Mix(ulong[] v, int a, int b, int c, int d, ulong x, ulong y)
    {
        v[a] = v[a] + v[b] + x; v[d] = Turn(v[d] ^ v[a], 32); v[c] += v[d]; v[b] = Turn(v[b] ^ v[c], 24);
        v[a] = v[a] + v[b] + y; v[d] = Turn(v[d] ^ v[a], 16); v[c] += v[d]; v[b] = Turn(v[b] ^ v[c], 63);
    }

    public static byte[] Hash(byte[] data)
    {
        ulong[] h = (ulong[])Start.Clone(), v = new ulong[16], m = new ulong[16];
        h[0] ^= 0x01010020; // no key, 32 bytes long
        int at = 0;
        do
        {
            int many = Math.Min(128, data.Length - at);
            bool last = at + many >= data.Length;
            byte[] block = new byte[128];
            Array.Copy(data, at, block, 0, many);
            at += many;
            for (int i = 0; i < 16; i++) m[i] = BitConverter.ToUInt64(block, i * 8);
            for (int i = 0; i < 8; i++) { v[i] = h[i]; v[i + 8] = Start[i]; }
            v[12] ^= (ulong)at;
            if (last) v[14] = ~v[14];
            for (int r = 0; r < 12; r++)
            {
                int s = r * 16;
                Mix(v, 0, 4, 8, 12, m[Order[s]], m[Order[s + 1]]); Mix(v, 1, 5, 9, 13, m[Order[s + 2]], m[Order[s + 3]]);
                Mix(v, 2, 6, 10, 14, m[Order[s + 4]], m[Order[s + 5]]); Mix(v, 3, 7, 11, 15, m[Order[s + 6]], m[Order[s + 7]]);
                Mix(v, 0, 5, 10, 15, m[Order[s + 8]], m[Order[s + 9]]); Mix(v, 1, 6, 11, 12, m[Order[s + 10]], m[Order[s + 11]]);
                Mix(v, 2, 7, 8, 13, m[Order[s + 12]], m[Order[s + 13]]); Mix(v, 3, 4, 9, 14, m[Order[s + 14]], m[Order[s + 15]]);
            }
            for (int i = 0; i < 8; i++) h[i] ^= v[i] ^ v[i + 8];
        } while (at < data.Length);
        byte[] end = new byte[32];
        for (int i = 0; i < 4; i++) BitConverter.GetBytes(h[i]).CopyTo(end, i * 8);
        return end;
    }
}

public static class Words
{
    public static byte[] Address(string text) // "0x6" becomes 32 bytes
    {
        string hex = text.StartsWith("0x") ? text.Substring(2) : text;
        hex = hex.PadLeft(64, '0');
        byte[] all = new byte[32];
        for (int i = 0; i < 32; i++) all[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return all;
    }

    public static string Hex(byte[] bytes)
    {
        StringBuilder text = new StringBuilder("0x");
        foreach (byte b in bytes) text.Append(b.ToString("x2"));
        return text.ToString();
    }

    const string Letters58 = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";
    public static byte[] From58(string text) // Sui writes fingerprints of objects like this. They always have 32 bytes
    {
        byte[] all = new byte[32];
        foreach (char c in text)
        {
            int carry = Letters58.IndexOf(c);
            if (carry < 0) throw new FormatException("not a Sui digest");
            for (int i = 31; i >= 0; i--) { carry += all[i] * 58; all[i] = (byte)carry; carry >>= 8; }
        }
        return all;
    }

    // Your secret key in the way other Sui wallets can read it: "suiprivkey1..."
    const string Letters32 = "qpzry9x8gf2tvdw0s3jn54khce6mua7l";
    public static string SecretKey(byte[] seed)
    {
        const string front = "suiprivkey";
        List<int> five = new List<int>();
        int bits = 0, held = 0;
        for (int i = 0; i < 33; i++) // the first byte 0 says: Ed25519
        {
            held = (held << 8) | (i == 0 ? 0 : seed[i - 1]); bits += 8;
            while (bits >= 5) { bits -= 5; five.Add((held >> bits) & 31); }
            held &= (1 << bits) - 1;
        }
        if (bits > 0) five.Add((held << (5 - bits)) & 31);
        uint sum = 1;
        foreach (char c in front) sum = Step(sum, c >> 5);
        sum = Step(sum, 0);
        foreach (char c in front) sum = Step(sum, c & 31);
        foreach (int f in five) sum = Step(sum, f);
        for (int i = 0; i < 6; i++) sum = Step(sum, 0);
        sum ^= 1;
        StringBuilder text = new StringBuilder(front + "1");
        foreach (int f in five) text.Append(Letters32[f]);
        for (int i = 0; i < 6; i++) text.Append(Letters32[(int)((sum >> (5 * (5 - i))) & 31)]);
        return text.ToString();
    }

    static uint Step(uint sum, int value)
    {
        uint top = sum >> 25;
        sum = ((sum & 0x1ffffff) << 5) ^ (uint)value;
        uint[] mix = { 0x3b6a57b2, 0x26508e6d, 0x1ea119fa, 0x3d4233dd, 0x2a1462b3 };
        for (int i = 0; i < 5; i++) if (((top >> i) & 1) == 1) sum ^= mix[i];
        return sum;
    }
}

// One thing on Sui: its address, how often it changed, and its fingerprint.
public struct SuiThing { public string address; public ulong version; public string digest; }

// Writes a transaction exactly the way Sui wants it (this way of writing is called BCS).
public class SuiTx
{
    readonly List<byte[]> inputs = new List<byte[]>(), commands = new List<byte[]>();

    class Pen
    {
        public readonly List<byte> ink = new List<byte>();
        public Pen Byte(int b) { ink.Add((byte)b); return this; }
        public Pen Raw(byte[] b) { ink.AddRange(b); return this; }
        public Pen Many(int n) { while (n >= 128) { ink.Add((byte)(n & 127 | 128)); n >>= 7; } ink.Add((byte)n); return this; }
        public Pen Bytes(byte[] b) { return Many(b.Length).Raw(b); }
        public Pen Text(string t) { return Bytes(Encoding.UTF8.GetBytes(t)); }
        public Pen Long(ulong n) { for (int i = 0; i < 8; i++) ink.Add((byte)(n >> (8 * i))); return this; }
        public Pen Short(int n) { return Byte(n & 255).Byte(n >> 8); }
        public Pen Thing(SuiThing t) { return Raw(Words.Address(t.address)).Long(t.version).Bytes(Words.From58(t.digest)); }
        public Pen List(List<byte[]> all) { Many(all.Count); foreach (byte[] one in all) Raw(one); return this; }
        public Pen Type(string type) // 0x..::usdc::USDC
        {
            string[] p = type.Split(new[] { "::" }, StringSplitOptions.None);
            return Byte(7).Raw(Words.Address(p[0])).Text(p[1]).Text(p[2]).Many(0);
        }
        public byte[] Done() { return ink.ToArray(); }
    }

    // The answers of these are the numbers you put into Call, Split and so on.
    public static byte[] Input(int number) { return new Pen().Byte(1).Short(number).Done(); }
    public static byte[] Result(int number) { return new Pen().Byte(2).Short(number).Done(); }
    public static byte[] Part(int number, int part) { return new Pen().Byte(3).Short(number).Short(part).Done(); }
    byte[] AddInput(Pen pen) { inputs.Add(pen.Done()); return Input(inputs.Count - 1); }
    int Add(Pen pen) { commands.Add(pen.Done()); return commands.Count - 1; }

    public byte[] Pure(byte[] value) { return AddInput(new Pen().Byte(0).Bytes(value)); }
    public byte[] Number(ulong n) { return Pure(new Pen().Long(n).Done()); }
    public byte[] ByteList(byte[] b) { return Pure(new Pen().Bytes(b).Done()); }
    public byte[] Person(string address) { return Pure(Words.Address(address)); }
    public byte[] Owned(SuiThing thing) { return AddInput(new Pen().Byte(1).Byte(0).Thing(thing)); }
    public byte[] Shared(string address, ulong first, bool change) { return AddInput(new Pen().Byte(1).Byte(1).Raw(Words.Address(address)).Long(first).Byte(change ? 1 : 0)); }

    public int Call(string package, string module, string function, string[] types, params byte[][] arguments)
    {
        Pen pen = new Pen().Byte(0).Raw(Words.Address(package)).Text(module).Text(function).Many(types.Length);
        foreach (string type in types) pen.Type(type);
        return Add(pen.List(new List<byte[]>(arguments)));
    }
    public int Give(byte[] what, byte[] to) { return Add(new Pen().Byte(1).Many(1).Raw(what).Raw(to)); }
    public int Split(byte[] coin, byte[] amount) { return Add(new Pen().Byte(2).Raw(coin).Many(1).Raw(amount)); }
    public int Merge(byte[] into, List<byte[]> coins) { return Add(new Pen().Byte(3).Raw(into).List(coins)); }

    // Today the faucet does not give you coins, but puts the SUI into your "address balance".
    // Then we give no coins for the network, and we must say when and where the transaction is good.
    public byte[] Write(string sender, ulong price, ulong budget, ulong epoch, string chain, uint once)
    {
        return new Pen().Byte(0).Byte(0).List(inputs).List(commands).Raw(Words.Address(sender)).Many(0).Raw(Words.Address(sender)).Long(price).Long(budget)
            .Byte(2).Byte(1).Long(epoch).Byte(1).Long(epoch + 1).Byte(0).Byte(0).Bytes(Words.From58(chain)).Raw(BitConverter.GetBytes(once)).Done();
    }

    public byte[] Write(string sender, List<SuiThing> gas, ulong price, ulong budget)
    {
        Pen pen = new Pen().Byte(0).Byte(0).List(inputs).List(commands).Raw(Words.Address(sender)).Many(gas.Count);
        foreach (SuiThing coin in gas) pen.Thing(coin);
        return pen.Raw(Words.Address(sender)).Long(price).Long(budget).Byte(0).Done();
    }
}
