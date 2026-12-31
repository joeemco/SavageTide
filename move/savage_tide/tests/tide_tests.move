#[test_only]
module savage_tide::tide_tests;

use savage_tide::tide::{Self, AdminCap, Jetski, Shop};
use sui::clock;
use sui::coin;
use sui::test_scenario::{Self as ts, Scenario};

/// Play money for the tests.
public struct PLAY has drop {}

const OWNER: address = @0xA;
const RACER: address = @0xB;

// The key and the signature were made by the game itself (ClaimCode.cs) with the test key of RFC 8032.
// It says: 1000 coins, nonce 00 01 02 ... 0f.
const KEY: vector<u8> = x"d75a980182b10ab7d54bfed3c964073a0ee172f3daa62325af021a68f707511a";
const NONCE: vector<u8> = x"000102030405060708090a0b0c0d0e0f";
const SIGNATURE: vector<u8> =
    x"bf8aa73792391c3e67d93205ed796f4b9b5e39b102bb39130ef0fb5b14a367b57d911defa4ccf6f48fdadf20cd2889cde40a09256caff85fc2ebc5277657ab04";

/// A shop with 5 USDC, where one race coin is worth 0.0005 USDC, and one jet ski for 0.25 USDC.
fun start(per_day: u64, most: u64): Scenario {
    let mut s = ts::begin(OWNER);
    tide::init_for_testing(s.ctx());
    s.next_tx(OWNER);
    let cap = s.take_from_sender<AdminCap>();
    tide::open_shop<PLAY>(&cap, KEY, 500, 100, per_day, s.ctx());
    s.next_tx(OWNER);
    let mut shop = s.take_shared<Shop<PLAY>>();
    tide::add_model(&cap, &mut shop, b"Glacier Lofi".to_string(), b"Cool".to_string(), b"https://x.y/z.png".to_string(), 250_000, most, 7, 6, 8, 5);
    tide::fill(&mut shop, coin::mint_for_testing<PLAY>(5_000_000, s.ctx()));
    ts::return_shared(shop);
    s.return_to_sender(cap);
    s
}

#[test]
fun claim_and_buy() {
    let mut s = start(2_000_000, 10);
    s.next_tx(RACER);
    let mut shop = s.take_shared<Shop<PLAY>>();
    let clock = clock::create_for_testing(s.ctx());
    let mut money = tide::claim(&mut shop, 1000, NONCE, SIGNATURE, &clock, s.ctx());
    assert!(money.value() == 500_000);
    assert!(shop.money_left() == 4_500_000);
    assert!(shop.is_used(NONCE));

    let pay = money.split(250_000, s.ctx());
    let ski: Jetski = tide::buy(&mut shop, 0, pay, s.ctx());
    assert!(ski.number() == 1 && ski.model() == 0);
    assert!(shop.money_left() == 4_750_000); // the money went back into the shop
    transfer::public_transfer(ski, RACER);
    transfer::public_transfer(money, RACER);
    clock.destroy_for_testing();
    ts::return_shared(shop);
    s.end();
}

#[test, expected_failure(abort_code = tide::EUsedCode)]
fun one_code_works_only_once() {
    let mut s = start(2_000_000, 10);
    s.next_tx(RACER);
    let mut shop = s.take_shared<Shop<PLAY>>();
    let clock = clock::create_for_testing(s.ctx());
    transfer::public_transfer(tide::claim(&mut shop, 1000, NONCE, SIGNATURE, &clock, s.ctx()), RACER);
    transfer::public_transfer(tide::claim(&mut shop, 1000, NONCE, SIGNATURE, &clock, s.ctx()), RACER);
    abort 0
}

#[test, expected_failure(abort_code = tide::EBadCode)]
fun nobody_can_change_the_coins() {
    let mut s = start(2_000_000, 10);
    s.next_tx(RACER);
    let mut shop = s.take_shared<Shop<PLAY>>();
    let clock = clock::create_for_testing(s.ctx());
    transfer::public_transfer(tide::claim(&mut shop, 4000, NONCE, SIGNATURE, &clock, s.ctx()), RACER);
    abort 0
}

#[test, expected_failure(abort_code = tide::EDailyLimit)]
fun not_too_much_in_one_day() {
    let mut s = start(400_000, 10);
    s.next_tx(RACER);
    let mut shop = s.take_shared<Shop<PLAY>>();
    let clock = clock::create_for_testing(s.ctx());
    transfer::public_transfer(tide::claim(&mut shop, 1000, NONCE, SIGNATURE, &clock, s.ctx()), RACER);
    abort 0
}

#[test, expected_failure(abort_code = tide::EWrongPrice)]
fun pay_the_right_price() {
    let mut s = start(2_000_000, 10);
    s.next_tx(RACER);
    let mut shop = s.take_shared<Shop<PLAY>>();
    let ski = tide::buy(&mut shop, 0, coin::mint_for_testing<PLAY>(1, s.ctx()), s.ctx());
    transfer::public_transfer(ski, RACER);
    abort 0
}

#[test, expected_failure(abort_code = tide::ESoldOut)]
fun sold_out() {
    let mut s = start(2_000_000, 1);
    s.next_tx(RACER);
    let mut shop = s.take_shared<Shop<PLAY>>();
    let one = tide::buy(&mut shop, 0, coin::mint_for_testing<PLAY>(250_000, s.ctx()), s.ctx());
    let two = tide::buy(&mut shop, 0, coin::mint_for_testing<PLAY>(250_000, s.ctx()), s.ctx());
    transfer::public_transfer(one, RACER);
    transfer::public_transfer(two, RACER);
    abort 0
}
