// Everything that talks to Sui. The versions are fixed, so an update can never break the page.
import { CONFIG } from './config.js';

const CDN = 'https://esm.sh/';
const [{ SuiGrpcClient }, { Transaction, coinWithBalance }, { bcs }, { createDAppKit }] = await Promise.all([
  import(CDN + '@mysten/sui@3.2.0/grpc'),
  import(CDN + '@mysten/sui@3.2.0/transactions'),
  import(CDN + '@mysten/sui@3.2.0/bcs'),
  import(CDN + '@mysten/dapp-kit-core@2.0.6?deps=@mysten/sui@3.2.0'),
]);
await import(CDN + '@mysten/dapp-kit-core@2.0.6/web?deps=@mysten/sui@3.2.0');

export { Transaction, coinWithBalance, bcs };

export const kit = createDAppKit({
  networks: [CONFIG.network],
  createClient: (network) => new SuiGrpcClient({ network, baseUrl: CONFIG.rpc }),
});
export const client = () => kit.getClient();
export const me = () => kit.stores.$connection.get().account?.address ?? null;

export function walletButton(place) {
  const button = document.createElement('mysten-dapp-kit-connect-button');
  button.instance = kit;
  place.replaceChildren(button);
}

// The same order as in tide.move!
const Model = bcs.struct('Model', { name: bcs.string(), words: bcs.string(), picture: bcs.string(), price: bcs.u64(), most: bcs.u64(), made: bcs.u64(), speed: bcs.u8(), push: bcs.u8(), turn: bcs.u8(), boost: bcs.u8() });
const Table = bcs.struct('Table', { id: bcs.Address, size: bcs.u64() });
const Shop = bcs.struct('Shop', { id: bcs.Address, open: bcs.bool(), money: bcs.u64(), game_key: bcs.vector(bcs.u8()), per_coin: bcs.u64(), min_coins: bcs.u64(), daily_limit: bcs.u64(), used: Table, days: Table, models: bcs.vector(Model) });
const Jetski = bcs.struct('Jetski', { id: bcs.Address, model: bcs.u64(), name: bcs.string(), words: bcs.string(), picture: bcs.string(), number: bcs.u64(), speed: bcs.u8(), push: bcs.u8(), turn: bcs.u8(), boost: bcs.u8() });

export async function readShop(id = CONFIG.shopId) {
  const { object } = await client().getObject({ objectId: id, include: { content: true } });
  return Shop.parse(object.content);
}

export async function readGarage(owner) {
  const all = [];
  let cursor = null;
  do {
    const page = await client().listOwnedObjects({ owner, type: `${CONFIG.packageId}::tide::Jetski`, limit: 50, cursor, include: { content: true } });
    for (const object of page.objects) all.push(Jetski.parse(object.content));
    cursor = page.hasNextPage ? page.cursor : null;
  } while (cursor);
  return all;
}

export async function usdcOf(owner) {
  const { balance } = await client().getBalance({ owner, coinType: CONFIG.usdc });
  return BigInt(balance.balance);
}

// The wallet asks you first. Then we wait until Sui has done it.
export async function send(tx) {
  const result = await kit.signAndExecuteTransaction({ transaction: tx });
  if (result.FailedTransaction) throw new Error(result.FailedTransaction.status.error?.message ?? 'Sui said no');
  await client().waitForTransaction({ digest: result.Transaction.digest });
  return result.Transaction.digest;
}

export function buyTx(model, price, to) {
  const tx = new Transaction();
  const ski = tx.moveCall({
    target: `${CONFIG.packageId}::tide::buy`, typeArguments: [CONFIG.usdc],
    arguments: [tx.object(CONFIG.shopId), tx.pure.u64(model), coinWithBalance({ type: CONFIG.usdc, balance: BigInt(price) })],
  });
  tx.transferObjects([ski], to);
  return tx;
}
