/// SAVAGE TIDE on Sui (TESTNET ONLY: nothing here has real value).
///
/// 1. You race and collect coins in the game.
/// 2. The game writes a claim code: how many coins, a number that is used only once, and a signature.
/// 3. `claim` checks the code and pays you testnet USDC out of the shop.
/// 4. `buy` takes testnet USDC and gives you a Lofi jet ski. The jet ski is your own object.
///    The USDC you pay goes back into the shop, so the next racer can claim it.
module savage_tide::tide;

use std::bcs;
use std::string::String;
use sui::balance::{Self, Balance};
use sui::clock::Clock;
use sui::coin::{Self, Coin};
use sui::display_registry::{Self, DisplayRegistry};
use sui::ed25519;
use sui::event;
use sui::package::{Self, Publisher};
use sui::table::{Self, Table};

// ---------------------------------------------------------------- errors

#[error]
const EClosed: vector<u8> = b"The shop is closed right now";
#[error]
const EBadCode: vector<u8> = b"This claim code was not made by the game";
#[error]
const EUsedCode: vector<u8> = b"This claim code was used before";
#[error]
const ETooFew: vector<u8> = b"You need more race coins to claim";
#[error]
const EDailyLimit: vector<u8> = b"That is more than one wallet can claim in one day";
#[error]
const EShopEmpty: vector<u8> = b"The shop has no testnet USDC left";
#[error]
const ENoModel: vector<u8> = b"There is no jet ski with this number";
#[error]
const EWrongPrice: vector<u8> = b"Pay exactly the price of the jet ski";
#[error]
const ESoldOut: vector<u8> = b"This jet ski is sold out";
#[error]
const EBadKey: vector<u8> = b"The key of the game must have 32 bytes";
#[error]
const EBadNonce: vector<u8> = b"The number in the claim code must have 16 bytes";
#[error]
const EZero: vector<u8> = b"One race coin must be worth something";

// ---------------------------------------------------------------- numbers

/// Every claim message starts with these letters, so a signature can never be used for something else.
const PREFIX: vector<u8> = b"SAVAGE_TIDE_CLAIM_V1";
const DAY_MS: u64 = 86_400_000;

// ---------------------------------------------------------------- objects

public struct TIDE has drop {}

/// Whoever holds this looks after the shop.
public struct AdminCap has key, store { id: UID }

/// The shop. `T` is the money, for example Circle's testnet USDC.
public struct Shop<phantom T> has key {
    id: UID,
    open: bool,
    money: Balance<T>,
    /// The public key of the game. Only claim codes signed by the game are good.
    game_key: vector<u8>,
    /// So much money (in the smallest unit) is one race coin.
    per_coin: u64,
    min_coins: u64,
    /// So much money one wallet can claim in one day.
    daily_limit: u64,
    used: Table<vector<u8>, bool>,
    days: Table<address, Day>,
    models: vector<Model>,
}

public struct Day has copy, drop, store { day: u64, claimed: u64 }

/// One kind of jet ski in the shop.
public struct Model has copy, drop, store {
    name: String,
    words: String,
    picture: String,
    price: u64,
    /// So many can ever be made.
    most: u64,
    made: u64,
    speed: u8,
    push: u8,
    turn: u8,
    boost: u8,
}

/// Your jet ski. It is a real object in your wallet: keep it, or give it to a friend.
public struct Jetski has key, store {
    id: UID,
    model: u64,
    name: String,
    words: String,
    picture: String,
    /// The first one that was made has number 1.
    number: u64,
    speed: u8,
    push: u8,
    turn: u8,
    boost: u8,
}

// ---------------------------------------------------------------- events

public struct Claimed has copy, drop { racer: address, coins: u64, paid: u64 }
public struct Bought has copy, drop { racer: address, jetski: ID, model: u64, number: u64, price: u64 }

// ---------------------------------------------------------------- start

fun init(witness: TIDE, ctx: &mut TxContext) {
    package::claim_and_keep(witness, ctx);
    transfer::transfer(AdminCap { id: object::new(ctx) }, ctx.sender());
}

/// Opens a shop for the money `T`.
public fun open_shop<T>(
    _: &AdminCap,
    game_key: vector<u8>,
    per_coin: u64,
    min_coins: u64,
    daily_limit: u64,
    ctx: &mut TxContext,
) {
    assert!(game_key.length() == 32, EBadKey);
    assert!(per_coin > 0, EZero);
    transfer::share_object(Shop<T> {
        id: object::new(ctx),
        open: true,
        money: balance::zero(),
        game_key,
        per_coin,
        min_coins,
        daily_limit,
        used: table::new(ctx),
        days: table::new(ctx),
        models: vector[],
    });
}

/// Tells wallets how to show a jet ski: its name, its picture and its words.
public fun make_display(registry: &mut DisplayRegistry, publisher: &mut Publisher, ctx: &mut TxContext) {
    let (mut display, cap) = display_registry::new_with_publisher<Jetski>(registry, publisher, ctx);
    display.set(&cap, b"name".to_string(), b"{name} #{number}".to_string());
    display.set(&cap, b"description".to_string(), b"{words}".to_string());
    display.set(&cap, b"image_url".to_string(), b"{picture}".to_string());
    display.set(&cap, b"project_url".to_string(), b"https://joeemco.github.io/SavageTide/".to_string());
    display.set(&cap, b"creator".to_string(), b"SAVAGE TIDE".to_string());
    display.share();
    transfer::public_transfer(cap, ctx.sender());
}

// ---------------------------------------------------------------- for the owner of the shop

public fun add_model<T>(
    _: &AdminCap,
    shop: &mut Shop<T>,
    name: String,
    words: String,
    picture: String,
    price: u64,
    most: u64,
    speed: u8,
    push: u8,
    turn: u8,
    boost: u8,
) {
    shop.models.push_back(Model { name, words, picture, price, most, made: 0, speed, push, turn, boost });
}

public fun set_price<T>(_: &AdminCap, shop: &mut Shop<T>, model: u64, price: u64) {
    assert!(model < shop.models.length(), ENoModel);
    shop.models[model].price = price;
}

public fun set_open<T>(_: &AdminCap, shop: &mut Shop<T>, open: bool) { shop.open = open }

public fun set_game_key<T>(_: &AdminCap, shop: &mut Shop<T>, game_key: vector<u8>) {
    assert!(game_key.length() == 32, EBadKey);
    shop.game_key = game_key;
}

public fun set_rules<T>(_: &AdminCap, shop: &mut Shop<T>, per_coin: u64, min_coins: u64, daily_limit: u64) {
    assert!(per_coin > 0, EZero);
    shop.per_coin = per_coin;
    shop.min_coins = min_coins;
    shop.daily_limit = daily_limit;
}

/// Takes testnet money out of the shop again.
public fun take_out<T>(_: &AdminCap, shop: &mut Shop<T>, amount: u64, ctx: &mut TxContext): Coin<T> {
    assert!(shop.money.value() >= amount, EShopEmpty);
    coin::take(&mut shop.money, amount, ctx)
}

// ---------------------------------------------------------------- for everybody

/// Everybody may fill the shop with testnet money.
public fun fill<T>(shop: &mut Shop<T>, money: Coin<T>) { shop.money.join(money.into_balance()); }

/// Race coins become testnet USDC.
public fun claim<T>(
    shop: &mut Shop<T>,
    coins: u64,
    nonce: vector<u8>,
    signature: vector<u8>,
    clock: &Clock,
    ctx: &mut TxContext,
): Coin<T> {
    assert!(shop.open, EClosed);
    assert!(coins >= shop.min_coins, ETooFew);
    assert!(nonce.length() == 16, EBadNonce);
    assert!(!shop.used.contains(nonce), EUsedCode);
    assert!(ed25519::ed25519_verify(&signature, &shop.game_key, &claim_message(coins, nonce)), EBadCode);

    // A very big number of coins must stop here, and not at "times".
    assert!(coins <= shop.daily_limit / shop.per_coin, EDailyLimit);
    let pay = coins * shop.per_coin;
    let racer = ctx.sender();
    let today = clock.timestamp_ms() / DAY_MS;
    if (!shop.days.contains(racer)) shop.days.add(racer, Day { day: today, claimed: 0 });
    let day = &mut shop.days[racer];
    if (day.day != today) { day.day = today; day.claimed = 0; };
    assert!(day.claimed + pay <= shop.daily_limit, EDailyLimit);
    day.claimed = day.claimed + pay;
    assert!(shop.money.value() >= pay, EShopEmpty);

    shop.used.add(nonce, true);
    event::emit(Claimed { racer, coins, paid: pay });
    coin::take(&mut shop.money, pay, ctx)
}

/// Buys a jet ski. The money goes back into the shop.
public fun buy<T>(shop: &mut Shop<T>, model: u64, money: Coin<T>, ctx: &mut TxContext): Jetski {
    assert!(shop.open, EClosed);
    assert!(model < shop.models.length(), ENoModel);
    let kind = &mut shop.models[model];
    assert!(money.value() == kind.price, EWrongPrice);
    assert!(kind.made < kind.most, ESoldOut);
    kind.made = kind.made + 1;
    let jetski = Jetski {
        id: object::new(ctx),
        model,
        name: kind.name,
        words: kind.words,
        picture: kind.picture,
        number: kind.made,
        speed: kind.speed,
        push: kind.push,
        turn: kind.turn,
        boost: kind.boost,
    };
    event::emit(Bought { racer: ctx.sender(), jetski: object::id(&jetski), model, number: kind.made, price: kind.price });
    shop.money.join(money.into_balance());
    jetski
}

/// These are exactly the bytes the game signs: the letters, the coins (8 bytes, small end first) and the nonce.
public fun claim_message(coins: u64, nonce: vector<u8>): vector<u8> {
    let mut message = PREFIX;
    message.append(bcs::to_bytes(&coins));
    message.append(nonce);
    message
}

// ---------------------------------------------------------------- questions

public fun money_left<T>(shop: &Shop<T>): u64 { shop.money.value() }
public fun is_used<T>(shop: &Shop<T>, nonce: vector<u8>): bool { shop.used.contains(nonce) }
public fun price<T>(shop: &Shop<T>, model: u64): u64 { shop.models[model].price }
public fun number(jetski: &Jetski): u64 { jetski.number }
public fun model(jetski: &Jetski): u64 { jetski.model }

#[test_only]
public fun init_for_testing(ctx: &mut TxContext) { init(TIDE {}, ctx) }
