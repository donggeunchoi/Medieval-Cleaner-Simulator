// ECO-01 경제 규칙. 화면·저장소에 접근하지 않는 순수 모듈이며 상태는 JSON 객체 하나다.
// 모든 변경 함수는 검사를 끝낸 뒤에만 상태를 바꾼다. 실패하면 금화·보유품이 그대로 남는다.
import { RULES, REGIONS, GRADES, ITEMS, CONTRACTS, CONTRACT_BY_ID } from './data.js';

export function newGame(_options = {})
{
    const inventory = {};
    for (const [id, item] of Object.entries(ITEMS))
    {
        if (item.starter)
        {
            inventory[id] = 1;
        }
    }
    return {
        gold: 0, rep: 0, day: 0, arrears: 0,
        tier: 0, depotLevel: 0, hasCart: false,
        inventory, furniture: {},
        taxes: {}, rents: {}, ledger: [],
        nextRunId: 1, nextTxn: 1, run: null, results: {}, lastResultId: null,
        phase: 'base',
        prices: { ..._options.prices },
        ..._options.state,
    };
}

export const priceOf = (_s, _id) => _s.prices[_id] ?? ITEMS[_id].price;
export const owned = (_s, _id) => _s.inventory[_id] ?? 0;
export const depotCapacity = _s => RULES.depotSlots[_s.depotLevel];
export const fieldCapacity = _s => RULES.carrySlots + (_s.hasCart ? RULES.cartSlots : 0);
export const homeCells = _s => RULES.homeCells[_s.tier];
export const taxForTier = _tier => RULES.taxByTier[_tier];

// 장비는 종류당 한 칸, 세정제는 보유량이 있으면 한 칸
export function depotUsed(_s)
{
    let used = 0;
    for (const [id, qty] of Object.entries(_s.inventory))
    {
        if (qty > 0)
        {
            used += 1;
        }
    }
    return used;
}

function addRow(_s, _key, _seq, _item, _delta, _repDelta, _note)
{
    const before = _s.gold;
    _s.gold += _delta;
    _s.rep += _repDelta;
    _s.ledger.push({ key: _key, seq: _seq, day: _s.day, item: _item, before, delta: _delta, after: _s.gold, repDelta: _repDelta, arrears: _s.arrears, note: _note });
}

// ---------- 해금 ----------

export function unlockConditions(_s, _contract)
{
    const region = REGIONS[_contract.region];
    const grade = GRADES[_contract.grade];
    const depotNow = _s.depotLevel > 0 ? '확장' : '기본';
    const list = [];
    list.push({ label: `${region.name} 평판`, current: _s.rep, required: region.minRep, met: _s.rep >= region.minRep });
    if (region.depot)
    {
        list.push({ label: `${region.name} 거점 확장`, current: depotNow, required: '확장', met: _s.depotLevel > 0 });
    }
    if (grade.minRep > 0)
    {
        list.push({ label: `${grade.name} 등급 평판`, current: _s.rep, required: grade.minRep, met: _s.rep >= grade.minRep });
    }
    if (grade.depot && !region.depot)
    {
        list.push({ label: `${grade.name} 등급 거점 확장`, current: depotNow, required: '확장', met: _s.depotLevel > 0 });
    }
    list.push({ label: '계약 평판', current: _s.rep, required: _contract.minRep, met: _s.rep >= _contract.minRep });
    return list;
}

export const isUnlocked = (_s, _contract) => unlockConditions(_s, _contract).every(c => c.met);
export const unlockedIds = _s => CONTRACTS.filter(c => isUnlocked(_s, c)).map(c => c.id);

// 그룹 간 모두, 그룹 안 하나 이상. _have는 보유 또는 적재한 장비 ID 집합
export function missingToolGroups(_contract, _have)
{
    return _contract.tools.filter(group => !group.some(id => _have.has(id)));
}

export function ownedToolSet(_s)
{
    return new Set(Object.keys(_s.inventory).filter(id => ITEMS[id].kind === 'equipment' && _s.inventory[id] > 0));
}

// ---------- 상점 ----------

// 검사 순서: 소유 한도 → 보관 여유 → 금화. 원인별 거부 사유를 돌려준다.
export function checkPurchase(_s, _id)
{
    const item = ITEMS[_id];
    const price = priceOf(_s, _id);
    if (_s.phase !== 'base')
    {
        return { ok: false, reason: 'place', message: '구매는 거점에서만 가능합니다' };
    }
    if (item.starter)
    {
        return { ok: false, reason: 'limit', message: '시작 지급 장비입니다' };
    }
    if (item.kind === 'equipment' && owned(_s, _id) >= 1)
    {
        return { ok: false, reason: 'limit', message: '이미 보유 중 (1개 한도)' };
    }
    if (item.kind === 'consumable' && owned(_s, _id) >= RULES.cleanerStack)
    {
        return { ok: false, reason: 'limit', message: `한 칸 최대 ${RULES.cleanerStack}회분` };
    }
    if (item.kind === 'furniture' && _id in _s.furniture)
    {
        return { ok: false, reason: 'limit', message: '이미 보유 중 (1점 한도)' };
    }
    if (item.kind === 'upgrade' && upgradeDone(_s, _id))
    {
        return { ok: false, reason: 'limit', message: '이미 완료한 확장입니다' };
    }
    const needsSlot = (item.kind === 'equipment' || item.kind === 'consumable') && owned(_s, _id) === 0;
    if (needsSlot && depotUsed(_s) >= depotCapacity(_s))
    {
        return { ok: false, reason: 'storage', message: `거점 보관 칸 부족 (${depotUsed(_s)}/${depotCapacity(_s)})` };
    }
    if (_s.gold < price)
    {
        return { ok: false, reason: 'gold', message: `금화 부족 · 부족액 ${price - _s.gold}`, shortfall: price - _s.gold };
    }
    return { ok: true, price };
}

function upgradeDone(_s, _id)
{
    switch (_id)
    {
        case 'CART':
        {
            return _s.hasCart;
        }
        case 'DEPOT':
        {
            return _s.depotLevel > 0;
        }
        case 'HOME':
        {
            return _s.tier > 0;
        }
        default:
        {
            return false;
        }
    }
}

// 차감과 지급을 함께 처리한다. 실패 시 아무것도 바뀌지 않는다.
export function purchase(_s, _id)
{
    const check = checkPurchase(_s, _id);
    if (!check.ok)
    {
        return check;
    }
    const item = ITEMS[_id];
    addRow(_s, `buy-${_s.nextTxn++}`, 1, _id, -check.price, 0, item.name);
    switch (item.kind)
    {
        case 'furniture':
        {
            _s.furniture[_id] = null;
            break;
        }
        case 'upgrade':
        {
            if (_id === 'CART')
            {
                _s.hasCart = true;
            }
            if (_id === 'DEPOT')
            {
                _s.depotLevel = 1;
            }
            if (_id === 'HOME')
            {
                _s.tier = 1;
            }
            break;
        }
        default:
        {
            _s.inventory[_id] = owned(_s, _id) + 1;
            break;
        }
    }
    return { ok: true, price: check.price };
}

// ---------- 주거 꾸미기: 배치·회수는 금화를 다시 차감하지 않는다 ----------

export function placeFurniture(_s, _id, _cell)
{
    if (!(_id in _s.furniture))
    {
        return { ok: false, message: '보유하지 않은 가구입니다' };
    }
    if (_cell < 0 || _cell >= homeCells(_s))
    {
        return { ok: false, message: '집 안 허용 공간이 아닙니다' };
    }
    const occupant = Object.entries(_s.furniture).find(([id, cell]) => cell === _cell && id !== _id);
    if (occupant)
    {
        return { ok: false, message: `${ITEMS[occupant[0]].name}이(가) 놓인 자리입니다` };
    }
    _s.furniture[_id] = _cell;
    return { ok: true };
}

export function retrieveFurniture(_s, _id)
{
    if (!(_id in _s.furniture))
    {
        return { ok: false, message: '보유하지 않은 가구입니다' };
    }
    _s.furniture[_id] = null;
    return { ok: true };
}

// ---------- 계약 준비·수락 ----------

// _loadout: { equipment: [ID...], cleaner: 회분 }
export function validateLoadout(_s, _contractId, _loadout)
{
    const contract = CONTRACT_BY_ID[_contractId];
    const errors = [];
    const equipment = _loadout.equipment ?? [];
    const cleaner = _loadout.cleaner ?? 0;
    if (new Set(equipment).size !== equipment.length)
    {
        errors.push('같은 장비를 두 번 담을 수 없습니다');
    }
    for (const id of equipment)
    {
        if (owned(_s, id) < 1)
        {
            errors.push(`${ITEMS[id].name} 미보유`);
        }
    }
    if (cleaner > owned(_s, 'CL-01'))
    {
        errors.push('보유한 세정제보다 많이 담았습니다');
    }
    const slots = equipment.length + (cleaner > 0 ? 1 : 0);
    if (slots > fieldCapacity(_s))
    {
        errors.push(`적재 초과 (${slots}/${fieldCapacity(_s)}칸)`);
    }
    for (const group of missingToolGroups(contract, new Set(equipment)))
    {
        errors.push(`필요 장비 미적재: ${group.map(id => ITEMS[id].name).join(' 또는 ')}`);
    }
    return { ok: errors.length === 0, errors, slots };
}

export function accept(_s, _contractId, _loadout)
{
    const contract = CONTRACT_BY_ID[_contractId];
    if (_s.phase !== 'base')
    {
        return { ok: false, errors: ['이미 진행 중인 계약이 있습니다'] };
    }
    if (!isUnlocked(_s, contract))
    {
        return { ok: false, errors: ['잠긴 계약입니다'] };
    }
    const check = validateLoadout(_s, _contractId, _loadout);
    if (!check.ok)
    {
        return check;
    }
    const runId = _s.nextRunId++;
    _s.run = {
        runId, contractId: _contractId,
        equipment: [..._loadout.equipment], cleanerTaken: _loadout.cleaner ?? 0, cleanerUsed: 0,
        progress: Object.fromEntries(contract.targets.map(target => [target.id, 0])),
    };
    _s.phase = 'field';
    return { ok: true, runId };
}

// 다른 수락 건의 이벤트는 상태 검사 전에 버린다.
export function work(_s, _runId, _targetId, _amount)
{
    const run = _s.run;
    if (!run || run.runId !== _runId || _s.phase !== 'field')
    {
        return false;
    }
    const target = CONTRACT_BY_ID[run.contractId].targets.find(x => x.id === _targetId);
    const next = Math.max(0, Math.min(target.amount, run.progress[_targetId] + _amount));
    run.progress[_targetId] = next;
    return true;
}

export function useCleaner(_s, _runId)
{
    const run = _s.run;
    if (!run || run.runId !== _runId || run.cleanerUsed >= run.cleanerTaken)
    {
        return false;
    }
    run.cleanerUsed += 1;
    return true;
}

export function requiredRemaining(_s)
{
    const contract = CONTRACT_BY_ID[_s.run.contractId];
    return contract.targets.filter(x => x.required && _s.run.progress[x.id] < x.amount);
}

// 포기: 진행량·임시 소모를 폐기하고 수락 직전 소유품으로 되돌린다. 작업일·세금·보상 불변, 번호는 재사용하지 않는다.
export function abandon(_s, _runId)
{
    if (!_s.run || _s.run.runId !== _runId || _s.phase !== 'field')
    {
        return false;
    }
    _s.run = null;
    _s.phase = 'base';
    return true;
}

// ---------- 작업일 종료: 미납 상환 → 재산세 → 월세 ----------

// 정산 보상 지급 직후 호출한다. 시험에서는 보상 반영 직후 잔액을 주입해 직접 호출할 수 있다.
export function endDay(_s, _key, _startSeq = 2)
{
    let seq = _startSeq;
    _s.day += 1;
    const out = { day: _s.day, repaid: 0, tax: null, rent: null };
    if (_s.arrears > 0)
    {
        const repaid = Math.min(_s.gold, _s.arrears);
        if (repaid > 0)
        {
            _s.arrears -= repaid;
            addRow(_s, _key, seq++, 'ARREARS', -repaid, 0, '미납금 상환');
            out.repaid = repaid;
        }
    }
    if (_s.day % RULES.taxPeriodDays === 0)
    {
        const period = _s.day / RULES.taxPeriodDays;
        if (!_s.taxes[period])
        {
            const assessed = taxForTier(_s.tier);
            const paid = Math.min(_s.gold, assessed);
            _s.arrears += assessed - paid;
            addRow(_s, _key, seq++, `TAX-P${period}`, -paid, 0, `재산세 ${period}주기 (${RULES.tierNames[_s.tier]})`);
            _s.taxes[period] = { day: _s.day, assessed, paid };
            out.tax = { period, assessed, paid };
        }
    }
    if (_s.day % RULES.monthDays === 0)
    {
        const month = _s.day / RULES.monthDays;
        if (!_s.rents[month])
        {
            const base = _s.gold;
            const amount = Math.floor(base * RULES.rentRate);
            if (amount > 0)
            {
                addRow(_s, _key, seq++, `RENT-M${month}`, -amount, 0, `${month}월 월세 ${Math.round(RULES.rentRate * 100)}%`);
            }
            _s.rents[month] = { day: _s.day, base, amount };
            out.rent = { month, base, amount };
        }
    }
    return out;
}

// ---------- 정산: 수락 건 ID가 중복 방지 키. 같은 요청을 반복해도 결과가 변하지 않는다 ----------

export function settle(_s, _runId)
{
    if (_s.results[_runId])
    {
        return { ok: true, result: _s.results[_runId], repeated: true };
    }
    const run = _s.run;
    if (!run || run.runId !== _runId || _s.phase !== 'field')
    {
        return { ok: false, errors: ['현재 수락 건이 아닙니다'] };
    }
    const remaining = requiredRemaining(_s);
    if (remaining.length > 0)
    {
        return { ok: false, errors: remaining.map(x => `${x.label} ${run.progress[x.id]}/${x.amount}`) };
    }
    const contract = CONTRACT_BY_ID[run.contractId];
    const unlockedBefore = new Set(unlockedIds(_s));
    const startGold = _s.gold;
    const startRep = _s.rep;
    const bonuses = contract.targets.filter(x => !x.required && run.progress[x.id] >= x.amount);
    const bonusGold = bonuses.reduce((sum, x) => sum + x.bonusGold, 0);
    const bonusRep = bonuses.reduce((sum, x) => sum + x.bonusRep, 0);
    const key = `run-${_runId}`;
    addRow(_s, key, 1, contract.id, contract.gold + bonusGold, contract.rep + bonusRep, bonuses.length ? `기본 ${contract.gold} + 추가 ${bonusGold}` : '기본 보수');
    const afterReward = _s.gold;
    const dayEnd = endDay(_s, key);
    if (run.cleanerUsed > 0)
    {
        // 소비품은 구매 때만 현금 차감한다. 여기서는 보유 수량만 줄인다.
        _s.inventory['CL-01'] -= run.cleanerUsed;
    }
    const result = {
        runId: _runId, contractId: contract.id, title: contract.title, day: _s.day,
        startGold, baseGold: contract.gold, bonusGold, afterReward,
        repaid: dayEnd.repaid, tax: dayEnd.tax, rent: dayEnd.rent,
        endGold: _s.gold, arrears: _s.arrears,
        startRep, baseRep: contract.rep, bonusRep, endRep: _s.rep,
        bonusLabels: bonuses.map(x => x.label),
        missedBonus: contract.targets.filter(x => !x.required && run.progress[x.id] < x.amount).map(x => x.label),
        newlyUnlocked: unlockedIds(_s).filter(id => !unlockedBefore.has(id)),
        cleanerUsed: run.cleanerUsed,
    };
    _s.results[_runId] = result;
    _s.lastResultId = _runId;
    _s.run = null;
    _s.phase = 'result';
    return { ok: true, result };
}

export function closeResult(_s)
{
    if (_s.phase === 'result')
    {
        _s.phase = 'base';
    }
}

// ---------- 예정 지출 안내 ----------

export function upcoming(_s)
{
    const nextTaxDay = (Math.floor(_s.day / RULES.taxPeriodDays) + 1) * RULES.taxPeriodDays;
    const nextRentDay = (Math.floor(_s.day / RULES.monthDays) + 1) * RULES.monthDays;
    return {
        nextTaxDay,
        taxNow: taxForTier(_s.tier),
        taxAfterExpansion: _s.tier === 0 ? taxForTier(1) : null,
        nextRentDay,
        rentRate: RULES.rentRate,
    };
}
