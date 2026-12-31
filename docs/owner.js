import { CONFIG, JETSKIS } from './config.js';
import { Transaction, coinWithBalance, kit, me, client, send, walletButton, readShop } from './sui.js';

const $ = (id) => document.getElementById(id);
const say = (id, words, kind = '') => { $(id).textContent = words; $(id).className = 'say ' + kind; };
const call = (tx, name, args, types = [CONFIG.usdc]) => tx.moveCall({ target: `${CONFIG.packageId}::tide::${name}`, typeArguments: types, arguments: args });
walletButton($('wallet'));
// We keep the two addresses in this browser too, so you can close the page between two steps.
CONFIG.packageId ||= localStorage.getItem('tide package') ?? '';
$('package').value = CONFIG.packageId;
$('shop').value = CONFIG.shopId || (localStorage.getItem('tide shop') ?? '');
function remember() {
  CONFIG.packageId = $('package').value.trim();
  localStorage.setItem('tide package', CONFIG.packageId);
  localStorage.setItem('tide shop', $('shop').value.trim());
  if (CONFIG.packageId && $('shop').value.trim()) $('json').textContent = JSON.stringify({ package: CONFIG.packageId, shop: $('shop').value.trim() }, null, 2);
}
$('package').addEventListener('change', remember);
$('shop').addEventListener('change', remember);
remember();

async function owned(type) { const page = await client().listOwnedObjects({ owner: me(), type, limit: 50 }); return page.objects; }
async function findCap() { if (me() && CONFIG.packageId) $('cap').value = (await owned(`${CONFIG.packageId}::tide::AdminCap`))[0]?.objectId ?? ''; }
kit.stores.$connection.subscribe(() => { findCap().catch(console.warn); });

const job = (button, line, work) => $(button).addEventListener('click', async () => {
  if (button !== 'publish' && !CONFIG.packageId) return say(line, 'Do step 0 first.', 'bad');
  if (!me()) return say(line, 'Connect your wallet first.', 'bad');
  $(button).disabled = true; say(line, 'Look in your wallet…');
  try { say(line, await work(), 'good'); } catch (error) { say(line, String(error.message ?? error), 'bad'); }
  $(button).disabled = false;
});

job('publish', 's0', async () => {
  if (CONFIG.packageId) throw new Error('There is a package already. Empty the box below if you really want a new one.');
  const { modules, dependencies } = await fetch('move-build.json', { cache: 'no-store' }).then((r) => r.json());
  const tx = new Transaction();
  tx.transferObjects([tx.publish({ modules, dependencies })], me());
  const digest = await send(tx);
  const { Transaction: done } = await client().getTransaction({ digest, include: { effects: true } });
  $('package').value = done.effects.changedObjects.find((o) => o.outputState === 'PackageWrite').objectId;
  remember();
  await findCap();
  return 'The contract is on testnet!';
});

job('open', 's1', async () => {
  const tx = new Transaction();
  const key = CONFIG.gameKey.match(/../g).map((x) => parseInt(x, 16));
  call(tx, 'open_shop', [tx.object($('cap').value.trim()), tx.pure.vector('u8', key), tx.pure.u64(CONFIG.perCoin), tx.pure.u64(CONFIG.minCoins), tx.pure.u64(CONFIG.dailyLimit)]);
  const digest = await send(tx);
  const { Transaction: done } = await client().getTransaction({ digest, include: { effects: true, objectTypes: true } });
  const id = Object.entries(done?.objectTypes ?? {}).find(([, type]) => type.includes('::tide::Shop<'))?.[0];
  if (id) { $('shop').value = id; remember(); }
  return id ? 'The shop is open!' : `Open! Look up the Shop ID here: ${CONFIG.explorer}/tx/${digest}`;
});

job('models', 's2', async () => {
  const id = $('shop').value.trim(), shop = await readShop(id);
  if (shop.models.length) return 'The jet skis are in the shop already.';
  const tx = new Transaction(), cap = tx.object($('cap').value.trim());
  JETSKIS.forEach((s, i) => call(tx, 'add_model', [cap, tx.object(id), tx.pure.string(s.name), tx.pure.string(s.words), tx.pure.string(`${CONFIG.site}img/ski-${i}.png`), tx.pure.u64(s.price), tx.pure.u64(s.most), ...['speed', 'push', 'turn', 'boost'].map((k) => tx.pure.u8(s[k]))]));
  const page = await client().listOwnedObjects({ owner: me(), type: '0x2::package::Publisher', limit: 50, include: { json: true } });
  const publisher = page.objects.find((o) => JSON.stringify(o.json ?? '').includes(CONFIG.packageId.replace(/^0x0*/, ''))) ?? (page.objects.length === 1 ? page.objects[0] : null);
  if (publisher) call(tx, 'make_display', [tx.object('0xd'), tx.object(publisher.objectId)], []);
  await send(tx);
  return publisher ? 'The four jet skis are in the shop.' : 'The jet skis are in, but I did not find your Publisher object, so wallets show them without a picture.';
});

job('fill', 's3', async () => {
  const much = Math.round(parseFloat($('much').value) * 1e6);
  if (!(much > 0)) throw new Error('Type a number, for example 10');
  const tx = new Transaction();
  call(tx, 'fill', [tx.object($('shop').value.trim()), coinWithBalance({ type: CONFIG.usdc, balance: BigInt(much) })]);
  await send(tx);
  return `The shop now has ${(Number((await readShop($('shop').value.trim())).money) / 1e6).toFixed(2)} USDC.`;
});
