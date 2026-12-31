import { CONFIG, JETSKIS } from './config.js';

const $ = (id) => document.getElementById(id);
const usdc = (small) => (Number(small) / 1e6).toFixed(2);
const say = (id, words, kind = '') => { $(id).textContent = words; $(id).className = 'say ' + kind; };
const live = Boolean(CONFIG.packageId && CONFIG.shopId);
let sui = null, shop = null;

// Sui errors in simple words
function simple(error) {
  const text = String(error?.message ?? error);
  const known = [
    [/ESoldOut|sold out/i, 'Sold out! Somebody was faster.'],
    [/insufficient|not enough|no valid gas|balance/i, 'Your wallet needs more. You pay with testnet USDC, plus a little testnet SUI for the network.'],
    [/reject|denied|cancel/i, 'You stopped it in your wallet. Nothing happened.'],
  ];
  return known.find(([sign]) => sign.test(text))?.[1] ?? 'That did not work: ' + text.slice(0, 180);
}

// ------------------------------------------------ the shop
// The cards are made one time. After that only the words change, so nothing blinks.
const cards = JETSKIS.map((ski, i) => {
    const card = document.createElement('article');
    card.className = 'ski';
    card.innerHTML = `
      <div class="pic" style="background-color:${ski.colour}"><img src="img/ski-${i}.png" alt="Lofi on the ${ski.name}" loading="lazy"></div>
      <div class="info"><h3>${ski.name}</h3><p>${ski.words}</p>
        <dl class="stats">${['speed', 'push', 'turn', 'boost'].map((s) => `<dt>${s[0].toUpperCase() + s.slice(1)}</dt><dd aria-label="${ski[s]} of 100"><i style="--full:${ski[s] / 100}"></i></dd>`).join('')}</dl>
        <div class="pay"><b><span></span><small></small></b><button class="btn lime" type="button"></button></div></div>`;
    return card;
});
$('skis').replaceChildren(...cards);

function drawShop() {
  const me = sui?.me();
  cards.forEach((card, i) => {
    const ski = JETSKIS[i], model = shop?.models[i], left = model ? Number(model.most) - Number(model.made) : ski.most, price = model?.price ?? ski.price;
    card.querySelector('.pay span').textContent = `${usdc(price)} USDC`;
    card.querySelector('.pay small').textContent = live && model ? `${left} of ${ski.most} left` : `Only ${ski.most} will be made`;
    const button = card.querySelector('.pay button');
    button.textContent = !live ? 'Opens soon' : left < 1 ? 'Sold out' : me ? 'Buy' : 'Connect wallet to buy';
    button.disabled = !live || left < 1 || !me || !model;
    button.onclick = () => buy(i, price, button);
  });
}

async function buy(i, price, button) {
  button.disabled = true;
  say('shop-say', 'Look in your wallet and say yes…');
  try {
    await sui.send(sui.buyTx(i, price, sui.me()));
    say('shop-say', `The ${JETSKIS[i].name} is yours! It is in your garage.`, 'good');
    await refresh();
    $('garage').scrollIntoView();
  } catch (error) { say('shop-say', simple(error), 'bad'); drawShop(); }
}

// The garage of any wallet: looking is free for everybody.
$('look').addEventListener('submit', async (event) => {
  event.preventDefault();
  const who = $('who').value.trim();
  if (!/^0x[0-9a-fA-F]{64}$/.test(who)) return note('That is not a whole address. Press COPY in the game and paste it here.');
  if (!live) return note('The shop on Sui is not open yet.');
  if (!sui) return note('Sui is still loading. Try again in a moment.');
  note('Asking Sui…');
  try { const mine = await sui.readGarage(who); drawGarage(mine); if (!mine.length) note('No jet ski in this wallet yet.'); } catch (error) { console.warn('garage', error); note('Sui does not answer. Try again.'); }
});
function note(words) { $('mine').replaceChildren(); $('garage-empty').hidden = false; $('garage-empty').textContent = words; }

function drawGarage(mine) {
  $('garage-empty').hidden = mine.length > 0;
  $('garage-empty').textContent = !live ? 'The shop on Sui opens soon.' : sui?.me() ? 'No jet ski yet. Win some coins!' : 'Or connect your wallet to see your jet skis.';
  $('mine').replaceChildren(...mine.map((ski) => {
    const link = document.createElement('a'), picture = document.createElement('img');
    link.href = `${CONFIG.explorer}/object/${ski.id}`; link.target = '_blank'; link.rel = 'noopener';
    picture.src = `img/ski-${Number(ski.model)}.png`; picture.alt = '';
    link.append(picture, `${ski.name} #${ski.number}`);
    return link;
  }));
}

async function refresh() {
  const me = sui.me();
  if (live) {
    try { shop = await sui.readShop(); $('left').textContent = usdc(shop.money) + ' USDC'; } catch (error) { console.warn('shop', error); }
  }
  drawShop();
  $('purse').hidden = !me;
  if (!me) return drawGarage([]);
  try { $('purse').textContent = `Your wallet has ${usdc(await sui.usdcOf(me))} testnet USDC`; } catch { $('purse').hidden = true; }
  try { drawGarage(live ? await sui.readGarage(me) : []); } catch (error) { console.warn('garage', error); drawGarage([]); }
}

// ------------------------------------------------ start: the page works right away, Sui comes a moment later
drawShop(); drawGarage([]);
const link = (id, kind) => { const a = document.createElement('a'); a.href = `${CONFIG.explorer}/object/${id}`; a.textContent = id; a.target = '_blank'; a.rel = 'noopener'; $(kind).replaceChildren(a); };
if (CONFIG.packageId) link(CONFIG.packageId, 'pkg');
if (CONFIG.shopId) link(CONFIG.shopId, 'shopid');

try {
  sui = await import('./sui.js');
  sui.walletButton($('wallet'));
  let last;
  sui.kit.stores.$connection.subscribe(() => { const now = sui.me(); if (now !== last) { last = now; refresh(); } });
} catch (error) {
  console.error('Sui did not load', error);
  $('connect-wait').textContent = 'Wallet not loaded';
  say('shop-say', 'The wallet part did not load. Check your internet and open the page again.', 'bad');
}
