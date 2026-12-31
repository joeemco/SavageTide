// The two addresses of the shop are in sui.json. The game reads that file too, so there is only one place to change.
const place = await fetch('sui.json', { cache: 'no-store' }).then((r) => r.json()).catch(() => ({}));

export const CONFIG = {
  packageId: place.package || '',   // from "sui client publish"
  shopId: place.shop || '',         // from owner.html, step 1

  network: 'testnet',
  rpc: 'https://fullnode.testnet.sui.io:443',
  usdc: '0xa1ec7fc00a6f40db9693ad1415d0c193ad3906494428cf252621037bd7117e29::usdc::USDC', // Circle's official testnet USDC
  gameKey: 'ecd532794202774c09f548b5ca4e0fa13059dd9b12c387aa4dc57123a9879cb4',             // the PUBLIC key of the game
  site: 'https://joeemco.github.io/SavageTide/',
  explorer: 'https://suiscan.xyz/testnet',

  perCoin: 500,          // one race coin = 0.0005 USDC (USDC has 6 digits)
  minCoins: 100,
  dailyLimit: 2_000_000, // 2 USDC for one wallet in one day
};

// The jet skis. owner.html puts exactly this list into the shop on Sui.
export const JETSKIS = [
  { name: 'Glacier Lofi',  colour: '#ff9ec7', words: 'Painted in Sui blue. Cool on the ice, calm in the bends.', price: 250_000,   most: 500, speed: 36, push: 35, turn: 48, boost: 39 },
  { name: 'Yeti Fang',     colour: '#ffc21a', words: 'Lime green, and it bites. Made for fast corners.',          price: 500_000,   most: 250, speed: 46, push: 42, turn: 77, boost: 43 },
  { name: 'Golden Paw',    colour: '#7bea3c', words: 'Two hulls and a big wing. It flies over the waves.',        price: 1_000_000, most: 100, speed: 61, push: 58, turn: 52, boost: 57 },
  { name: 'Lava King',     colour: '#c8dcf7', words: 'Straight out of the volcano. Only 25 will ever exist.',     price: 2_000_000, most: 25,  speed: 79, push: 69, turn: 68, boost: 70 },
];
