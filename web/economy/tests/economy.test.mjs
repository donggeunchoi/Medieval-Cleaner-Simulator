// features/acceptance.md의 경제 시험(T번호)을 규칙 모듈에 그대로 적용한다. 실행: node --test web/economy/tests
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { CONTRACT_BY_ID } from '../data.js';
import * as E from '../economy.js';

function loadoutFor(_s, _contractId, _extra = [])
{
    const have = E.ownedToolSet(_s);
    const picks = CONTRACT_BY_ID[_contractId].tools.map(group => group.find(id => have.has(id)));
    return { equipment: [...new Set([...picks, ..._extra])], cleaner: 0 };
}

function play(_s, _contractId, _options = {})
{
    const accepted = E.accept(_s, _contractId, loadoutFor(_s, _contractId));
    assert.ok(accepted.ok, `${_contractId} 수락 실패: ${accepted.errors}`);
    for (const target of CONTRACT_BY_ID[_contractId].targets)
    {
        if (target.required || _options.bonus)
        {
            E.work(_s, accepted.runId, target.id, target.amount);
        }
    }
    const settled = E.settle(_s, accepted.runId);
    assert.ok(settled.ok);
    E.closeResult(_s);
    return settled.result;
}

function buy(_s, ..._ids)
{
    for (const id of _ids)
    {
        const r = E.purchase(_s, id);
        assert.ok(r.ok, `${id} 구매 실패: ${r.message}`);
    }
}

test('T04 · 완료 요청 두 번에도 보상 한 건', () =>
{
    const s = E.newGame();
    const { runId } = E.accept(s, 'ST-01', loadoutFor(s, 'ST-01'));
    E.work(s, runId, 'soil', 10);
    assert.equal(E.settle(s, runId).ok, false, '짚 미처리 시 정산 불가');
    E.work(s, runId, 'straw', 1);
    E.settle(s, runId);
    E.settle(s, runId);
    assert.equal(s.gold, 100);
    assert.equal(s.rep, 5);
    assert.equal(s.ledger.filter(r => r.item === 'ST-01').length, 1);
});

test('T05 · 60금화 빗자루 구매 후 80금화 마차는 거부, 부족액 40', () =>
{
    const s = E.newGame({ prices: { CART: 80 } });
    play(s, 'ST-01');
    buy(s, 'BR-02');
    const r = E.purchase(s, 'CART');
    assert.equal(r.ok, false);
    assert.equal(r.reason, 'gold');
    assert.equal(r.shortfall, 40);
    assert.equal(s.gold, 40);
    assert.equal(s.rep, 5);
    assert.equal(s.hasCart, false);
});

test('T06 · 평판 5에서 목공방 해금, 넓은 빗자루 없이도 수락', () =>
{
    const s = E.newGame();
    assert.equal(E.isUnlocked(s, CONTRACT_BY_ID['WS-01']), false);
    const r = play(s, 'ST-01');
    assert.ok(r.newlyUnlocked.includes('WS-01'));
    assert.ok(E.accept(s, 'WS-01', { equipment: ['BR-01'] }).ok);
});

test('T09 · 마차와 거점 확장은 각 보관 한도를 1회씩 늘림', () =>
{
    const s = E.newGame({ state: { gold: 1000 } });
    buy(s, 'CART', 'DEPOT');
    assert.equal(E.fieldCapacity(s), 6);
    assert.equal(E.depotCapacity(s), 12);
    assert.equal(E.purchase(s, 'CART').reason, 'limit');
    assert.equal(E.purchase(s, 'DEPOT').reason, 'limit');
});

test('T11 · 구매 없이 공방까지 정산 → 250금화·평판 13', () =>
{
    const s = E.newGame();
    play(s, 'ST-01');
    play(s, 'WS-01');
    assert.deepEqual([s.gold, s.rep], [250, 13]);
});

test('T12 · 넓은형 구매 후 공방까지 정산 → 190금화·평판 13', () =>
{
    const s = E.newGame();
    play(s, 'ST-01');
    buy(s, 'BR-02');
    assert.equal(s.gold, 40);
    play(s, 'WS-01');
    assert.deepEqual([s.gold, s.rep], [190, 13]);
});

test('T34·T35 · HM-01 창틀 보너스는 완료했을 때만 1회', () =>
{
    const a = E.newGame();
    play(a, 'HM-01');
    assert.deepEqual([a.gold, a.rep], [100, 5]);
    const b = E.newGame();
    const r = play(b, 'HM-01', { bonus: true });
    E.settle(b, r.runId);
    assert.deepEqual([b.gold, b.rep], [110, 6]);
});

test('T38 · 적재 한도·중복·필요 장비 검사', () =>
{
    const s = E.newGame({ state: { gold: 1000 } });
    buy(s, 'BR-02', 'RK-01', 'SB-01');
    assert.equal(E.validateLoadout(s, 'ST-01', { equipment: ['BR-01', 'BR-02', 'RK-01', 'SB-01'] }).ok, false);
    assert.equal(E.validateLoadout(s, 'ST-01', { equipment: ['BR-01', 'BR-01'] }).ok, false);
    assert.equal(E.validateLoadout(s, 'ST-01', { equipment: ['CT-01'] }).ok, false);
    buy(s, 'CART');
    assert.equal(E.validateLoadout(s, 'ST-01', { equipment: ['BR-01', 'BR-02', 'RK-01', 'SB-01'] }).ok, true);
});

test('T40 · 가구 재배치·회수는 가격을 다시 차감하지 않음', () =>
{
    const s = E.newGame({ state: { gold: 100 } });
    buy(s, 'BED', 'CHAIR');
    assert.equal(s.gold, 10);
    assert.ok(E.placeFurniture(s, 'BED', 0).ok);
    assert.equal(E.placeFurniture(s, 'CHAIR', 0).ok, false, '같은 자리 중복 금지');
    assert.ok(E.placeFurniture(s, 'BED', 3).ok);
    assert.ok(E.retrieveFurniture(s, 'BED').ok);
    assert.ok(E.placeFurniture(s, 'BED', 1).ok);
    assert.equal(E.placeFurniture(s, 'BED', 4).ok, false, '작은 집은 4칸');
    assert.equal(s.gold, 10);
    assert.equal(E.purchase(s, 'BED').reason, 'limit');
});

test('T41 · 6일째 정산으로 7일 진입 → 세금 20 1회, 80금화', () =>
{
    const s = E.newGame({ state: { day: 6 } });
    const r = play(s, 'ST-01');
    E.settle(s, r.runId);
    assert.equal(s.day, 7);
    assert.equal(Object.keys(s.taxes).length, 1);
    assert.equal(s.gold, 80);
});

test('T42 · 잔액 5에서 세금 → 미납 15, 다음 정산 후 85', () =>
{
    const s = E.newGame({ state: { day: 6, gold: 5 } });
    E.endDay(s, 'inject');
    assert.deepEqual([s.taxes[1].paid, s.arrears, s.gold], [5, 15, 0]);
    play(s, 'ST-01');
    assert.deepEqual([s.arrears, s.gold], [0, 85]);
});

test('T43 · 확장된 집은 예정액 40, 부과 1회', () =>
{
    const s = E.newGame({ state: { gold: 240, day: 6 } });
    assert.equal(E.upcoming(s).taxAfterExpansion, 40);
    buy(s, 'HOME');
    assert.equal(E.upcoming(s).taxNow, 40);
    play(s, 'ST-01');
    assert.deepEqual(s.taxes[1], { day: 7, assessed: 40, paid: 40 });
    assert.equal(s.gold, 60);
});

test('T44 · 미납 중에도 기본 계약 수락 가능', () =>
{
    const s = E.newGame({ state: { arrears: 15 } });
    assert.ok(E.accept(s, 'ST-01', loadoutFor(s, 'ST-01')).ok);
});

test('T51 · 잔액 59는 부족 1, 60이면 구매 후 재입력은 한도 거부', () =>
{
    const a = E.newGame({ state: { gold: 59 } });
    const fail = E.purchase(a, 'BR-02');
    assert.deepEqual([fail.ok, fail.shortfall, a.gold], [false, 1, 59]);
    const b = E.newGame({ state: { gold: 60 } });
    buy(b, 'BR-02');
    assert.equal(E.purchase(b, 'BR-02').reason, 'limit');
    assert.deepEqual([b.gold, b.inventory['BR-02']], [0, 1]);
});

test('T55 · 보관 6/6에서 구매 실패 → 거점 확장 6/12 → 구매 7/12', () =>
{
    const s = E.newGame({ state: { gold: 1000 } });
    buy(s, 'BR-02', 'RK-01', 'HB-01', 'SB-01');
    assert.equal(E.depotUsed(s), 6);
    const before = s.gold;
    assert.equal(E.purchase(s, 'GR-01').reason, 'storage');
    assert.equal(s.gold, before);
    buy(s, 'DEPOT');
    assert.equal(`${E.depotUsed(s)}/${E.depotCapacity(s)}`, '6/12');
    buy(s, 'GR-01');
    assert.equal(`${E.depotUsed(s)}/${E.depotCapacity(s)}`, '7/12');
});

test('T56 · 도달 검산 7건: 6일 625/50, 7일 955/65·미납 0', () =>
{
    const s = E.newGame();
    play(s, 'ST-01');
    assert.deepEqual([s.gold, s.rep], [100, 5]);
    play(s, 'WS-01');
    buy(s, 'DEPOT');
    assert.deepEqual([s.gold, s.rep], [50, 13]);
    play(s, 'WS-01');
    buy(s, 'GR-01', 'SH-01');
    assert.deepEqual([s.gold, s.rep], [60, 21]);
    play(s, 'HM-01');
    assert.deepEqual([s.gold, s.rep], [160, 26]);
    play(s, 'LS-01');
    buy(s, 'LT-01');
    assert.deepEqual([s.gold, s.rep], [370, 38]);
    play(s, 'BF-01');
    buy(s, 'SB-01');
    assert.deepEqual([s.day, s.gold, s.rep], [6, 625, 50]);
    assert.ok(E.isUnlocked(s, CONTRACT_BY_ID['PL-01']));
    play(s, 'PL-01');
    assert.deepEqual([s.day, s.gold, s.rep, s.arrears], [7, 955, 65, 0]);
});

test('T58 · 13일·미납 15·잔액 0에서 ST 정산 → 14일 잔액 65', () =>
{
    const s = E.newGame({ state: { day: 13, arrears: 15, rep: 0 } });
    const r = play(s, 'ST-01');
    E.settle(s, r.runId);
    assert.deepEqual([s.day, s.arrears, s.gold], [14, 0, 65]);
    assert.deepEqual([r.repaid, r.tax.paid], [15, 20]);
});

test('T65 · 포기하면 세정제·금화·작업일 복원, 번호는 새로 발급', () =>
{
    const s = E.newGame({ state: { gold: 100, rep: 15 } });
    buy(s, 'SB-01', 'CL-01', 'CL-01');
    const gold = s.gold;
    const first = E.accept(s, 'PB-01', { equipment: ['SB-01'], cleaner: 2 });
    E.useCleaner(s, first.runId);
    E.abandon(s, first.runId);
    assert.deepEqual([s.inventory['CL-01'], s.gold, s.day], [2, gold, 0]);
    const second = E.accept(s, 'PB-01', { equipment: ['SB-01'], cleaner: 2 });
    assert.ok(second.runId > first.runId);
    assert.equal(E.work(s, first.runId, 'stain', 20), false, '이전 수락 건 이벤트 무시');
});

// T70 · 28일 장부 3종
test('T70 · 초기 작은 집 ST 28회 → 월세 272, 2,448금화', () =>
{
    const s = E.newGame();
    for (let i = 0; i < 28; i++)
    {
        play(s, 'ST-01');
    }
    assert.equal(Object.keys(s.taxes).length, 4);
    assert.equal(s.rents[1].amount, 272);
    assert.deepEqual([s.gold, s.rep], [2448, 140]);
});

test('T70 · 이미 확장된 집 ST 28회 → 월세 264, 2,376금화', () =>
{
    const s = E.newGame({ state: { tier: 1 } });
    for (let i = 0; i < 28; i++)
    {
        play(s, 'ST-01');
    }
    assert.equal(s.rents[1].amount, 264);
    assert.deepEqual([s.gold, s.rep], [2376, 140]);
});

test('T70 · 혼합 경로 7건 후 HOME·CART, ST 21회 → 2,515 → 월세 251, 2,264금화', () =>
{
    const s = E.newGame();
    play(s, 'ST-01');
    play(s, 'WS-01');
    buy(s, 'DEPOT');
    play(s, 'WS-01');
    buy(s, 'GR-01', 'SH-01');
    play(s, 'HM-01');
    play(s, 'LS-01');
    buy(s, 'LT-01');
    play(s, 'BF-01');
    buy(s, 'SB-01');
    play(s, 'PL-01');
    buy(s, 'HOME', 'CART');
    let last;
    for (let i = 0; i < 21; i++)
    {
        last = play(s, 'ST-01');
    }
    assert.deepEqual([2, 3, 4].map(p => s.taxes[p].paid), [40, 40, 40]);
    assert.equal(last.rent.base, 2515);
    assert.equal(last.rent.amount, 251);
    assert.deepEqual([s.gold, s.rep], [2264, 170]);
    E.settle(s, last.runId);
    assert.equal(s.gold, 2264, '같은 정산 재시도 후 잔액 유지');
});

test('잔액은 음수가 되지 않고 장부 행은 전후 잔액이 이어짐', () =>
{
    const s = E.newGame();
    for (let i = 0; i < 30; i++)
    {
        play(s, 'ST-01');
    }
    let gold = 0;
    for (const row of s.ledger)
    {
        assert.equal(row.before, gold);
        assert.equal(row.after, row.before + row.delta);
        assert.ok(row.after >= 0);
        gold = row.after;
    }
});
