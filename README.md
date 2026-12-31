# SAVAGE TIDE

Yeti jet ski racing for Android, with Lofi the Yeti and jet skis that are real objects on **Sui testnet**.

Website: https://joeemco.github.io/SavageTide/ · Made for the CLAY Hackathon (Lofi x Sui).

## What it does

Seven yetis race through ice, crystal caves, jungle and lava to a full stadium. You pick up coins on the way.
Those coins can leave the game:

1. **SUI WALLET** in the menu makes a testnet wallet on your phone with one tap.
2. **SWAP** takes race coins out of your save and signs a claim (Ed25519). The Move shop checks it and pays **testnet USDC** (1000 coins = 0.50).
3. In the shop you buy a Lofi jet ski: a numbered object in your own wallet. The USDC goes back into the shop, so the next racer can win it.
4. The game reads your wallet from Sui, and you **race on the jet ski you own**. Give it away, and it is gone from your garage.

## How the game talks to Sui

There is no Sui kit for Unity that works with today's testnet, because the old JSON-RPC is switched off. So the wallet is written from scratch in C#:
`SuiTools.cs` (Blake2b, Base58, Bech32, BCS transactions) and `SuiWallet.cs` (Sui GraphQL, simulate, sign, send).
Its address, transaction bytes and signature are the same, byte for byte, as those of the official TypeScript SDK.

## Why it matters

Players do not need to know anything about a blockchain to start. They race first, and own something later.

## What is in here

| Folder | What |
| --- | --- |
| `Assets/` | The Unity 6 game (laptop version) |
| `Phone work (for Claude)/` | The scripts and shaders of the phone version |
| `move/savage_tide/` | The Sui Move package: shop, claim, jet skis, tests |
| `docs/` | The website (no build step; settings in `docs/config.js` and `docs/sui.json`) |

## The Move package

- `claim` checks the game's signature, uses every code only once, and has a daily limit for each wallet.
- `buy` takes the exact price, counts the numbers, and stops when a jet ski is sold out.
- `Jetski` has `key, store`, so it can be sent and traded. Pictures come from Sui Display.

```
cd move/savage_tide
sui move test
```

The page `owner.html` on the website does the rest with your own wallet: publish, open the shop, add the jet skis, fill it. It shows what to put in `docs/sui.json`. The game reads `sui.json` from the website, so it needs no new APK.

## Good to know

- Testnet only. The money is play money.
- The game signs claim codes on the phone, so its key could be dug out of the app. The daily limit and the small shop keep that harmless on testnet. For real money, a server would have to check the races and sign.
- The key is not in this repository. Without `GameKey.txt` the game runs, and the SUI WALLET button stays hidden.
- The wallet key lies on the phone without extra protection. Fine for testnet, not for real money.
