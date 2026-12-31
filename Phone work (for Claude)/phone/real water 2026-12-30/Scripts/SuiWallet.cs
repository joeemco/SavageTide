using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// Your own little Sui wallet inside the game. It talks to the Sui TESTNET over the internet.
// TESTNET = play money. The secret key stays on this phone, but it is not locked away like in a real wallet.
// So never send real money to it!
public static class SuiWallet
{
    public const string Usdc = "0xa1ec7fc00a6f40db9693ad1415d0c193ad3906494428cf252621037bd7117e29::usdc::USDC", Sui = "0x2::sui::SUI";
    const string Door = "https://graphql.testnet.sui.io/graphql";
    const ulong Budget = 30000000;          // the network never takes more than 0.03 test SUI for one thing
    public const int FirstSki = 4;          // vehicle 4, 5, 6 and 7 are the four jet skis on Sui

    // ------------------------------------------------ what we know right now
    public class Model { public string name; public ulong price; public int most, made; }
    public static ulong MySui, MyUsdc, ShopUsdc, PerCoin;
    public static bool Fresh, Busy, ShopOpen;     // Fresh = we got an answer from Sui
    public static string Say = "";
    public static readonly List<Model> Models = new List<Model>();
    static List<SuiThing> suiCoins = new List<SuiThing>(), usdcCoins = new List<SuiThing>();
    static ulong gasPrice = 1000, shopVersion, coinSui, pocketSui, epoch; // pocket = your "address balance", the faucet pays into that
    static string chain = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { MySui = MyUsdc = ShopUsdc = PerCoin = shopVersion = coinSui = pocketSui = 0; Fresh = Busy = ShopOpen = false; Say = ""; Models.Clear(); suiCoins.Clear(); usdcCoins.Clear(); address = null; }

    // ------------------------------------------------ the key
    static string KeyName { get { return Save.slot == "test" ? "sui wallet test" : "sui wallet"; } } // tests never touch your real wallet
    static byte[] Seed { get { return Convert.FromBase64String(PlayerPrefs.GetString(KeyName)); } }
    public static bool Have { get { return PlayerPrefs.HasKey(KeyName); } }
    static string address;
    public static string Address { get { if (address == null && Have) address = AddressOf(Ed25519.PublicKey(Seed)); return address ?? ""; } }
    public static string Short { get { return Address.Length < 12 ? "" : Address.Substring(0, 8) + "..." + Address.Substring(Address.Length - 6); } }
    public static string Secret { get { return Words.SecretKey(Seed); } }

    public static string AddressOf(byte[] open)
    {
        byte[] all = new byte[33]; // the 0 in front says: Ed25519
        open.CopyTo(all, 1);
        return Words.Hex(Blake2b.Hash(all));
    }

    public static void Make()
    {
        if (Have) return; // never write over a wallet!
        byte[] seed = new byte[32];
        using (RandomNumberGenerator dice = RandomNumberGenerator.Create()) dice.GetBytes(seed);
        PlayerPrefs.SetString(KeyName, Convert.ToBase64String(seed));
        PlayerPrefs.Save();
        address = null;
    }

    // ------------------------------------------------ where is the shop? The website knows it, so the game never needs a new file for this
    [Serializable] class Where { public string package = "", shop = ""; }
    static Where where;
    public static string Package { get { return Place.package; } }
    static Where Place { get { if (where == null) where = JsonUtility.FromJson<Where>(PlayerPrefs.GetString("sui place", "{}")); return where; } }
    public static bool ShopKnown { get { return !string.IsNullOrEmpty(Place.package) && !string.IsNullOrEmpty(Place.shop); } }

    static async Task FindShop()
    {
        try
        {
            using (UnityWebRequest ask = UnityWebRequest.Get(ClaimCode.Site + "sui.json?t=" + DateTime.UtcNow.Ticks))
            {
                ask.timeout = 12;
                await ask.SendWebRequest();
                if (ask.result != UnityWebRequest.Result.Success) return; // then we use what we knew before
                Where found = JsonUtility.FromJson<Where>(ask.downloadHandler.text);
                if (found == null || string.IsNullOrEmpty(found.package) || string.IsNullOrEmpty(found.shop)) return;
                Words.Address(found.package); Words.Address(found.shop); // is it a good address?
                where = found;
                PlayerPrefs.SetString("sui place", JsonUtility.ToJson(found));
            }
        }
        catch (Exception problem) { Debug.LogWarning("Where is the shop? " + problem.Message); }
    }

    // ------------------------------------------------ asking Sui
    [Serializable] public class Answer { public Data data; public Error[] errors; }
    [Serializable] public class Error { public string message; }
    [Serializable] public class Data { public string chainIdentifier; public Person address; public Epoch epoch; public Thing shop; public Sent simulateTransaction, executeTransaction; public Sent2 transaction; }
    [Serializable] public class Person { public Money sui, usdc; public Things suiCoins, usdcCoins, skis; }
    [Serializable] public class Money { public string addressBalance; }
    [Serializable] public class Things { public Thing[] nodes; }
    [Serializable] public class Thing { public string address, digest; public ulong version; public Owner owner; public Move asMoveObject; public Inside contents; }
    [Serializable] public class Owner { public ulong initialSharedVersion; }
    [Serializable] public class Move { public Inside contents; }
    [Serializable] public class Inside { public Fields json; }
    [Serializable] public class Fields { public string balance, model, number, money, per_coin; public bool open; public ModelFields[] models; }
    [Serializable] public class ModelFields { public string name, price, most, made; }
    [Serializable] public class Epoch { public string referenceGasPrice; public ulong epochId; }
    [Serializable] public class Sent { public Effects effects; }
    [Serializable] public class Sent2 { public string digest; }
    [Serializable] public class Effects { public string status, digest; public Problem executionError; }
    [Serializable] public class Problem { public string message, constant; }

    public static async Task<Data> Ask(string query, string variables)
    {
        string body = "{\"query\":\"" + query.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ") + "\",\"variables\":" + variables + "}";
        using (UnityWebRequest ask = UnityWebRequest.Post(Door, body, "application/json"))
        {
            ask.timeout = 25;
            await ask.SendWebRequest();
            string text = ask.downloadHandler == null ? "" : ask.downloadHandler.text;
            if (ask.result != UnityWebRequest.Result.Success && !text.Contains("\"errors\"")) throw new Exception("NO INTERNET");
            Answer answer = JsonUtility.FromJson<Answer>(text);
            if (answer.errors != null && answer.errors.Length > 0) throw new Exception(answer.errors[0].message);
            return answer.data;
        }
    }

    static ulong Big(string text) { return ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out ulong n) ? n : 0; }
    static string Q(string text) { return "\"" + text + "\""; }

    // Asks everything at once: your money, your jet skis and the shop.
    public static async Task Look()
    {
        await FindShop();
        if (!Have) return;
        await LookAt(Address);
        Save save = Save.Now;
        if (!ShopKnown || skis == null) return;
        bool changed = false;
        for (int i = 0; i < 4; i++)
        {
            int number = FirstSki + i;
            bool mine = skis.Contains(i), had = save.owned.Contains(number);
            if (mine && !had) { save.owned.Add(number); changed = true; }
            if (!mine && had) { save.owned.Remove(number); if (save.vehicle == number) save.vehicle = 0; changed = true; } // you gave it away
        }
        if (changed) save.Write();
    }

    static HashSet<int> skis;
    public static async Task LookAt(string who)
    {
        string coin = "{nodes{address version digest contents{json}}}";
        string query = "query($a:SuiAddress!){ chainIdentifier epoch{epochId referenceGasPrice} address(address:$a){ sui:balance(coinType:\"0x2::sui::SUI\"){addressBalance}"
            + " suiCoins:objects(first:10,filter:{type:\"0x2::coin::Coin<0x2::sui::SUI>\"})" + coin + " usdcCoins:objects(first:40,filter:{type:\"0x2::coin::Coin<" + Usdc + ">\"})" + coin
            + (ShopKnown ? " skis:objects(first:50,filter:{type:\"" + Place.package + "::tide::Jetski\"}){nodes{address contents{json}}}" : "") + " }"
            + (ShopKnown ? " shop:object(address:\"" + Place.shop + "\"){owner{... on Shared{initialSharedVersion}} asMoveObject{contents{json}}}" : "") + " }";
        Data data = await Ask(query, "{\"a\":" + Q(who) + "}");
        gasPrice = Math.Max(1, Big(data.epoch.referenceGasPrice));
        epoch = data.epoch.epochId; chain = data.chainIdentifier;
        coinSui = 0; MyUsdc = 0;
        suiCoins = Coins(data.address.suiCoins, ref coinSui);
        pocketSui = data.address.sui == null ? 0 : Big(data.address.sui.addressBalance);
        MySui = coinSui + pocketSui;
        usdcCoins = Coins(data.address.usdcCoins, ref MyUsdc);
        if (ShopKnown)
        {
            skis = new HashSet<int>();
            if (data.address.skis != null && data.address.skis.nodes != null) foreach (Thing ski in data.address.skis.nodes) skis.Add((int)Big(ski.contents.json.model));
            Fields shop = data.shop == null || data.shop.asMoveObject == null ? null : data.shop.asMoveObject.contents.json;
            if (shop != null && shop.models != null)
            {
                shopVersion = data.shop.owner.initialSharedVersion;
                ShopOpen = shop.open; ShopUsdc = Big(shop.money); PerCoin = Big(shop.per_coin);
                Models.Clear();
                foreach (ModelFields m in shop.models) Models.Add(new Model { name = m.name, price = Big(m.price), most = (int)Big(m.most), made = (int)Big(m.made) });
            }
        }
        Fresh = true;
    }

    // We count only money that lies in coins, because that is what we can pay with.
    static List<SuiThing> Coins(Things all, ref ulong sum)
    {
        List<SuiThing> coins = new List<SuiThing>();
        if (all == null || all.nodes == null) return coins;
        foreach (Thing one in all.nodes)
        {
            ulong many = Big(one.contents.json.balance);
            if (many == 0) continue;
            sum += many;
            coins.Add(new SuiThing { address = one.address, version = one.version, digest = one.digest });
        }
        return coins;
    }

    // ------------------------------------------------ doing things on Sui
    public static bool CanPayNetwork { get { return coinSui >= Budget || pocketSui >= Budget; } }

    public static SuiTx ClaimTx(string package, string shop, ulong version, ulong coins, byte[] nonce, byte[] stamp, string me)
    {
        SuiTx tx = new SuiTx();
        byte[] theShop = tx.Shared(shop, version, true), many = tx.Number(coins), once = tx.ByteList(nonce), sign = tx.ByteList(stamp), clock = tx.Shared("0x6", 1, false), to = tx.Person(me);
        int money = tx.Call(package, "tide", "claim", new[] { Usdc }, theShop, many, once, sign, clock);
        tx.Give(SuiTx.Result(money), to);
        return tx;
    }

    public static SuiTx BuyTx(string package, string shop, ulong version, int model, ulong price, List<SuiThing> purse, string me)
    {
        SuiTx tx = new SuiTx();
        byte[] theShop = tx.Shared(shop, version, true), which = tx.Number((ulong)model), much = tx.Number(price), to = tx.Person(me), first = tx.Owned(purse[0]);
        List<byte[]> more = new List<byte[]>();
        for (int i = 1; i < purse.Count; i++) more.Add(tx.Owned(purse[i]));
        if (more.Count > 0) tx.Merge(first, more);
        int pay = tx.Split(first, much);
        int ski = tx.Call(package, "tide", "buy", new[] { Usdc }, theShop, which, SuiTx.Part(pay, 0));
        tx.Give(SuiTx.Result(ski), to);
        return tx;
    }

    // Who pays the network? Your coins, or your pocket.
    public static byte[] Finish(SuiTx tx, string me)
    {
        return pocketSui >= Budget ? tx.Write(me, gasPrice, Budget, epoch, chain, (uint)UnityEngine.Random.Range(1, int.MaxValue)) : tx.Write(me, suiCoins, gasPrice, Budget);
    }

    // First we only try it (that costs nothing). If Sui says yes, you sign it and we send it.
    static async Task Send(SuiTx tx)
    {
        byte[] bytes = Finish(tx, Address);
        await Try(bytes);
        string sign = Sign(Seed, bytes);
        Data data = await Ask("mutation($t:Base64!,$s:[Base64!]!){executeTransaction(transactionDataBcs:$t,signatures:$s){effects{status digest executionError{message constant}}}}",
            "{\"t\":" + Q(Convert.ToBase64String(bytes)) + ",\"s\":[" + Q(sign) + "]}");
        Check(data.executeTransaction);
        string digest = data.executeTransaction.effects.digest;
        for (int i = 0; i < 15; i++) // wait until everybody can see it
        {
            await Task.Delay(700);
            Data seen = await Ask("query($d:String!){transaction(digest:$d){digest}}", "{\"d\":" + Q(digest) + "}");
            if (seen.transaction != null && seen.transaction.digest == digest) return;
        }
    }

    public static async Task Try(byte[] bytes)
    {
        Data data = await Ask("query($t:JSON!){simulateTransaction(transaction:$t){effects{status digest executionError{message constant}}}}", "{\"t\":{\"bcs\":{\"value\":" + Q(Convert.ToBase64String(bytes)) + "}}}");
        Check(data.simulateTransaction);
    }

    static void Check(Sent sent)
    {
        if (sent == null || sent.effects == null) throw new Exception("Sui gave no answer");
        if (sent.effects.status == "SUCCESS") return;
        Problem why = sent.effects.executionError;
        throw new Exception(why == null ? "Sui said no" : why.constant + " " + why.message);
    }

    public static string Sign(byte[] seed, byte[] tx)
    {
        byte[] all = new byte[tx.Length + 3]; // three times 0 in front says: this is a Sui transaction
        tx.CopyTo(all, 3);
        byte[] sign = new byte[97];
        Ed25519.Sign(seed, Blake2b.Hash(all)).CopyTo(sign, 1);
        Ed25519.PublicKey(seed).CopyTo(sign, 65);
        return Convert.ToBase64String(sign);
    }

    // ------------------------------------------------ the two big buttons
    public static async Task<bool> Swap(int coins)
    {
        if (Busy) return false;
        Busy = true;
        try
        {
            await Look();
            if (!ShopKnown || !ShopOpen) { Say = "The shop on Sui is not open yet. You keep your coins."; return false; }
            if (!CanPayNetwork) { Say = "First get free test SUI. The network needs a tiny bit of it."; return false; }
            if (ClaimCode.Last == "")
            {
                if (ShopUsdc < (ulong)coins * PerCoin) { Say = "The shop has too little test USDC right now. You keep your coins."; return false; }
                if (!ClaimCode.Make(coins)) { Say = "You have not enough race coins."; return false; }
            }
            ClaimCode.Read(ClaimCode.Last, out ulong many, out byte[] nonce, out byte[] stamp);
            await Send(ClaimTx(Place.package, Place.shop, shopVersion, many, nonce, stamp, Address));
            ClaimCode.Done();
            Say = many + " race coins became " + Money2(many * PerCoin) + " test USDC!";
            await Look();
            return true;
        }
        catch (Exception problem)
        {
            Say = Simple(problem.Message);
            if (Has(problem.Message, "EUsedCode", "used before")) { ClaimCode.Done(); Say = "This swap was done already."; }
            return false;
        }
        finally { Busy = false; }
    }

    public static async Task<bool> Buy(int model)
    {
        if (Busy) return false;
        Busy = true;
        try
        {
            await Look();
            if (!ShopKnown || !ShopOpen || model >= Models.Count) { Say = "The shop on Sui is not open yet."; return false; }
            if (!CanPayNetwork) { Say = "First get free test SUI. The network needs a tiny bit of it."; return false; }
            Model ski = Models[model];
            if (ski.made >= ski.most) { Say = "Sold out!"; return false; }
            if (MyUsdc < ski.price) { Say = "You need " + Money2(ski.price - MyUsdc) + " more test USDC. Swap some race coins!"; return false; }
            await Send(BuyTx(Place.package, Place.shop, shopVersion, model, ski.price, usdcCoins, Address));
            Say = ski.name + " is yours!";
            await Look();
            return true;
        }
        catch (Exception problem) { Say = Simple(problem.Message); return false; }
        finally { Busy = false; }
    }

    public static string Money2(ulong small) { return (small / 1000000.0).ToString("0.00", CultureInfo.InvariantCulture); }
    public static string Sui3(ulong small) { return (small / 1000000000.0).ToString("0.000", CultureInfo.InvariantCulture); }

    static bool Has(string text, params string[] signs) { foreach (string sign in signs) if (text.IndexOf(sign, StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }

    public static string Simple(string problem)
    {
        Debug.LogWarning("Sui: " + problem);
        if (Has(problem, "NO INTERNET")) return "No internet, or Sui does not answer. Try again.";
        if (Has(problem, "EDailyLimit", "in one day")) return "That is enough for today. Try again tomorrow, your swap waits for you.";
        if (Has(problem, "EShopEmpty", "no testnet USDC left")) return "The shop has too little test USDC. Your swap waits for you.";
        if (Has(problem, "EBadCode", "not made by the game")) return "The shop does not know this game. Your swap waits for you.";
        if (Has(problem, "ESoldOut", "sold out")) return "Sold out! Somebody was faster.";
        if (Has(problem, "EWrongPrice", "exactly the price")) return "The price just changed. Look again.";
        if (Has(problem, "EClosed", "closed right now")) return "The shop is closed right now.";
        return "Sui said no: " + (problem.Length > 90 ? problem.Substring(0, 90) : problem);
    }
}
