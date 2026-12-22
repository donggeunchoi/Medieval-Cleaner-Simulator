// 거점 창고 화면 시안. 규칙은 economy.js를 그대로 쓰고, 화면은 Unity로 옮길 표시 갱신만 담당한다.
// 표시 대상(창고 레이어·상점 카드·의뢰 카드)은 처음에 한 번 만들고, 이후에는 상태·텍스트만 바꾼다(UGUI에서 씬에 미리 배치할 구조).
import { RULES, ITEMS, CONTRACTS, CONTRACT_BY_ID, REGIONS, GRADES } from './data.js';
import * as E from './economy.js';

{
    const STORE_KEY = 'mcs-mockup-v1';
    const CANVAS_W = 1600;
    const LAYERS = ['BR-01', 'BR-02', 'RK-01', 'LT-01', 'GR-01', 'SH-01', 'HB-01', 'SB-01', 'CT-01', 'CL-01-1', 'CL-01-2', 'CL-01-3'];
    const THUMB = new Set(['BR-01', 'BR-02', 'CT-01', 'RK-01', 'HB-01', 'SB-01', 'GR-01', 'SH-01', 'LT-01', 'CL-01', 'CART', 'BED', 'TABLE', 'CHAIR', 'CHEST', 'VASE']);
    const GLYPH = { DEPOT: '창고', HOME: '주택' };
    const STORE_PLACE = { 'BR-01': '긴 도구 거치대', 'BR-02': '긴 도구 거치대', 'RK-01': '긴 도구 거치대', 'LT-01': '긴 도구 거치대', 'GR-01': '걸이판', 'SH-01': '걸이판', 'HB-01': '선반 가운데 칸', 'SB-01': '선반 가운데 칸', 'CT-01': '선반 위 칸', 'CL-01': '선반 위 칸' };

    // 현장 화면이 있는 계약(나머지는 검수용 한 번에 수행)과 의뢰인 요청 문구(features/graphics/characters.md)
    const FIELD_SITES = { 'ST-01': 'ST', 'WS-01': 'WS' };
    const REQUESTS = {
        'ST-01': '말을 들이기 전에 입구 흙을 쓸고 짚을 수레에 넣어 주세요.',
        'WS-01': '문을 열어야 하는데 바닥에 톱밥이 가득합니다. 나무 조각 두 개도 치워 주세요.',
    };

    const $ = _id => document.getElementById(_id);
    const num = _n => _n.toLocaleString('ko-KR');
    // 이름 끝 글자의 받침 유무로 조사를 고른다(받침 있음: 을, 없음: 를). 한글이 아니면 "을(를)"
    const objJosa = _name =>
    {
        const code = _name.charCodeAt(_name.length - 1) - 0xAC00;
        if (code < 0 || code > 11171)
        {
            return `${_name}을(를)`;
        }
        return `${_name}${code % 28 ? "을" : "를"}`;
    };
    const esc = _t => String(_t).replace(/[&<>"]/g, _c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[_c]);

    // ---------- 캐릭터 명단: 캐릭터마다 경제 상태(state)를 따로 둔다 ----------
    // ?store=이름 을 붙이면 다른 저장 공간을 쓴다(검사가 사용자의 시안 기록을 건드리지 않게)
    const STORE_SUFFIX = new URLSearchParams(location.search).get('store');
    const ROSTER_KEY = 'mcs-mockup-roster-v1' + (STORE_SUFFIX ? `-${STORE_SUFFIX}` : '');
    const DEFAULT_NAME = '청소부';
    const DEFAULT_APRON = 'woad';
    const APRONS = {
        burlap: { name: '삼베', color: '#b59a6a' },
        woad: { name: '쪽빛', color: '#3b5f86' },
        madder: { name: '꼭두서니', color: '#a5452f' },
        moss: { name: '이끼', color: '#5f7a3a' },
    };

    const roster = loadRoster();
    let hero = null;
    let s = null;
    const ui = { tab: 'shop', kind: 'equipment', screen: 'personal' };

    function readJson(_key)
    {
        try
        {
            const raw = localStorage.getItem(_key);
            return raw ? JSON.parse(raw) : null;
        }
        catch
        {
            return null;
        }
    }

    function loadRoster()
    {
        const saved = readJson(ROSTER_KEY);
        if (saved && Array.isArray(saved.heroes))
        {
            return saved;
        }
        // 이전 시안(캐릭터 없음)의 진행 상태가 있으면 첫 청소부로 옮긴다
        // 시험용 저장 공간(?store=)에서는 옮기지 않는다(빈 상태로 시작해야 한다)
        const legacy = STORE_SUFFIX ? null : readJson(STORE_KEY);
        const heroes = legacy ? [{ id: 'h1', name: '첫 청소부', apron: 'burlap', state: legacy }] : [];
        return { lastId: legacy ? 'h1' : null, nextId: 2, heroes };
    }

    function save()
    {
        try
        {
            localStorage.setItem(ROSTER_KEY, JSON.stringify(roster));
        }
        catch
        {
            // 저장할 수 없는 환경이면 이번 화면에서만 유지한다
        }
    }

    // 청소부 초상: 두건·얼굴·앞치마(선택 색)·빗자루. 이미지 에셋이 없어 SVG로 그린다.
    function portrait(_apron)
    {
        const apron = APRONS[_apron]?.color ?? APRONS.burlap.color;
        return `<svg viewBox="0 0 120 120" role="presentation">
          <rect width="120" height="120" fill="#e9dcc0"/>
          <circle cx="60" cy="60" r="58" fill="#d8c59f"/>
          <line x1="96" y1="20" x2="78" y2="118" stroke="#7a5532" stroke-width="5" stroke-linecap="round"/>
          <path d="M22 120 C24 92 38 80 60 80 C82 80 96 92 98 120 Z" fill="#6b5640"/>
          <path d="M40 120 L44 90 C52 94 68 94 76 90 L80 120 Z" fill="${apron}"/>
          <path d="M44 90 C52 94 68 94 76 90" stroke="rgba(0,0,0,.25)" stroke-width="2" fill="none"/>
          <circle cx="60" cy="56" r="19" fill="#e2b48a"/>
          <path d="M38 60 C36 34 50 26 60 26 C72 26 86 34 82 60 C80 50 72 42 60 42 C48 42 40 50 38 60 Z" fill="${apron}"/>
          <path d="M38 60 C40 70 44 76 48 78 L44 82 C38 76 36 68 38 60 Z M82 60 C80 70 76 76 72 78 L76 82 C82 76 84 68 82 60 Z" fill="${apron}" opacity=".85"/>
          <circle cx="53" cy="57" r="2.2" fill="#3a2a1c"/><circle cx="67" cy="57" r="2.2" fill="#3a2a1c"/>
          <path d="M54 66 C58 69 62 69 66 66" stroke="#8a5a3c" stroke-width="2" fill="none" stroke-linecap="round"/>
          <path d="M70 118 C74 104 84 98 92 100 L88 120 Z" fill="#c9a24e"/>
        </svg>`;
    }

    // ---------- 캔버스 맞춤 (CanvasScaler 대응) ----------
    const fit = $('fit');
    const canvas = $('canvas');
    new ResizeObserver(() =>
    {
        const k = fit.clientWidth / CANVAS_W;
        canvas.style.transform = `scale(${k})`;
        fit.style.height = `${1000 * k}px`;
    }).observe(fit);

    // ---------- 한 번만 만드는 표시 대상 ----------
    const room = $('room');
    for (const id of LAYERS)
    {
        const img = document.createElement('img');
        img.className = 'layer';
        img.src = `mockup/${id}.webp`;
        img.alt = '';
        img.dataset.layer = id;
        room.appendChild(img);
    }

    $('shop-list').innerHTML = Object.entries(ITEMS).map(([id, item]) => `
        <li class="card" data-item="${id}" data-kind="${item.kind}">
          ${THUMB.has(id) ? `<img class="thumb" src="mockup/thumbs/${id}.webp" alt="">` : `<div class="glyph" aria-hidden="true">${GLYPH[id]}</div>`}
          <h3>${esc(item.name)}</h3>
          <span class="price"></span>
          <span class="meta">${esc(item.effect)}</span>
          <span class="why" aria-live="polite"></span>
          <button data-buy="${id}">구매</button>
        </li>`).join('');

    $('board-list').innerHTML = CONTRACTS.map(c => `
        <li class="card contract" data-contract="${c.id}">
          <span class="tag">${c.id} · ${REGIONS[c.region].name} · ${GRADES[c.grade].name}등급</span>
          <h3>${esc(c.title)}</h3>
          <span class="pay">${c.gold}금화 · 평판 ${c.rep}</span>
          <span class="tools">필요: ${c.tools.map(g => g.map(t => ITEMS[t].name).join('/')).join(' + ')}</span>
          <span class="why"></span>
          ${FIELD_SITES[c.id] ? `<button data-detail="${c.id}">수락 · 현장으로</button>` : `<button data-run="${c.id}">수행 (검수용)</button>`}
        </li>`).join('');

    // ---------- 갱신 ----------
    let lastGold = 0;

    function render()
    {
        $('personal').hidden = ui.screen !== 'personal';
        if (ui.screen === 'personal')
        {
            renderPersonal();
        }
        renderHud();
        renderRoom();
        renderShop();
        renderBoard();
        renderLedger();
        save();
    }

    // ---------- 청소부(한 명) ----------
    function ownedKit(_state)
    {
        return Object.keys(_state.inventory).filter(id => _state.inventory[id] > 0 && ITEMS[id].kind !== 'furniture');
    }

    // 기록이 없으면 기본 청소부를 만들고, 있으면 마지막에 쓴 청소부(없으면 첫 청소부)로 들어간다
    function enterSingleHero()
    {
        let h = roster.heroes.find(x => x.id === roster.lastId) ?? roster.heroes[0];
        if (!h)
        {
            h = { id: `h${roster.nextId++}`, name: DEFAULT_NAME, apron: DEFAULT_APRON, state: E.newGame() };
            roster.heroes.push(h);
        }
        enterHero(h.id);
    }

    function enterHero(_id)
    {
        hero = roster.heroes.find(h => h.id === _id);
        s = hero.state;
        roster.lastId = hero.id;
        // 정산 결과를 보던 중 떠났으면 닫고, 진행 중 계약은 포기 규칙(금화·작업일 불변)으로 되돌린다
        if (s.phase === 'result')
        {
            E.closeResult(s);
        }
        if (s.phase === 'field' && s.run)
        {
            E.abandon(s, s.run.runId);
        }
        lastGold = s.gold;
        $('result').hidden = true;
        setTab('shop');
        // 개인 화면이 누구로 들어왔는지 보여 주므로 입장 알림은 띄우지 않는다(상태 칸을 가리지 않게)
        openPersonal();
    }

    // ---------- 청소부 개인 화면 ----------
    function renderPersonal()
    {
        $('p-portrait').innerHTML = portrait(hero.apron);
        $('p-name').textContent = hero.name;
        $('p-tier').textContent = `${APRONS[hero.apron]?.name ?? ''} 앞치마 · ${RULES.tierNames[s.tier]}${s.hasCart ? ' · 말과 마차' : ''}`;
        const stats = [
            ['금화', num(s.gold), 'gold'],
            ['평판', s.rep, ''],
            ['작업일', `${s.day}일`, ''],
            ['미납금', num(s.arrears), s.arrears ? 'warn' : ''],
            ['거점 보관', `${E.depotUsed(s)}/${E.depotCapacity(s)}칸`, ''],
            ['현장 적재', `${E.fieldCapacity(s)}칸`, ''],
        ];
        $('p-stats').innerHTML = stats.map(([k, v, c]) => `<div class="${c}"><dt>${k}</dt><dd>${v}</dd></div>`).join('');
        const kit = ownedKit(s);
        $('p-kit-count').textContent = `${kit.length}종`;
        $('p-kit').innerHTML = kit.map(id => `<li><img src="mockup/thumbs/${id}.webp" alt=""><span>${esc(ITEMS[id].name)}${ITEMS[id].kind === 'consumable' ? ` ×${s.inventory[id]}` : ''}</span></li>`).join('');
        const recent = s.ledger.slice(-4).reverse();
        $('p-recent').innerHTML = recent.length === 0
            ? '<li class="none">아직 기록이 없습니다</li>'
            : recent.map(r => `<li><span>${r.day}일 · ${esc(label(r.item))} · ${esc(r.note)}</span><b class="${r.delta < 0 ? 'minus' : 'plus'}">${r.delta > 0 ? '+' : ''}${num(r.delta)}</b></li>`).join('');
    }

    function openPersonal()
    {
        ui.screen = 'personal';
        render();
        $('personal').querySelector('[data-go="shop"]').focus();
    }

    // ---------- 확인 창 ----------
    let pending = null;

    function ask(_title, _text, _okLabel, _onOk)
    {
        $('confirm-title').textContent = _title;
        $('confirm-text').textContent = _text;
        $('confirm-ok').textContent = _okLabel;
        pending = _onOk;
        $('confirm').hidden = false;
        $('confirm-cancel').focus();
    }

    function closeAsk(_ok)
    {
        $('confirm').hidden = true;
        const run = pending;
        pending = null;
        if (_ok && run)
        {
            run();
        }
    }

    function renderHud()
    {
        $('who-name').textContent = hero.name;
        $('who-portrait').innerHTML = portrait(hero.apron);
        const gold = $('hud-gold');
        gold.textContent = num(s.gold);
        if (s.gold !== lastGold)
        {
            gold.classList.remove('bump');
            void gold.offsetWidth;
            gold.classList.add('bump');
            lastGold = s.gold;
        }
        $('hud-rep').textContent = s.rep;
        $('hud-day').textContent = `${s.day}일`;
        $('hud-arrears').textContent = num(s.arrears);
        $('hud-arrears-box').classList.toggle('warn', s.arrears > 0);
        $('hud-tier').textContent = RULES.tierNames[s.tier] + (s.hasCart ? ' · 말과 마차' : '');
        const used = E.depotUsed(s);
        const cap = E.depotCapacity(s);
        pips($('hud-depot'), used, cap, RULES.depotSlots[1]);
        $('hud-depot-text').textContent = `${used}/${cap}`;
        $('hud-depot').setAttribute('aria-label', `거점 보관 ${used}/${cap}칸`);
        const carry = E.fieldCapacity(s);
        pips($('hud-carry'), 0, carry, RULES.carrySlots + RULES.cartSlots);
        $('hud-carry-text').textContent = `${carry}칸`;
        $('hud-carry').setAttribute('aria-label', `현장 적재 ${carry}칸`);
        const up = E.upcoming(s);
        $('hud-tax').textContent = up.taxNow;
        $('hud-taxday').textContent = `${up.nextTaxDay}일 종료 시`;
        $('hud-rentday').textContent = `${up.nextRentDay}일 정산 시`;
    }

    // 최대치 칸까지 그려 두고, 아직 열리지 않은 칸은 점선으로 보인다
    function pips(_ol, _used, _cap, _max)
    {
        if (_ol.children.length !== _max)
        {
            _ol.innerHTML = '<li></li>'.repeat(_max);
        }
        [..._ol.children].forEach((li, i) =>
        {
            li.className = i < _used ? 'used' : (i >= _cap ? 'extra' : '');
        });
    }

    function renderRoom()
    {
        const bottles = Math.min(E.owned(s, 'CL-01'), 3);
        for (const img of room.querySelectorAll('.layer'))
        {
            const id = img.dataset.layer;
            const on = id.startsWith('CL-01') ? Number(id.slice(-1)) <= bottles : E.owned(s, id) > 0;
            img.classList.toggle('on', on);
        }
    }

    function renderShop()
    {
        for (const card of $('shop-list').children)
        {
            const id = card.dataset.item;
            const item = ITEMS[id];
            card.hidden = item.kind !== ui.kind;
            const check = E.checkPurchase(s, id);
            const have = item.kind === 'furniture' ? id in s.furniture : item.kind === 'upgrade' ? check.reason === 'limit' : E.owned(s, id) > 0;
            card.classList.toggle('owned', have);
            const price = E.priceOf(s, id);
            card.querySelector('.price').textContent = item.starter ? '시작 지급' : (item.kind === 'consumable' ? `${price}금화 · 보유 ${E.owned(s, id)}/${RULES.cleanerStack}` : `${price}금화`);
            const button = card.querySelector('button');
            button.disabled = !check.ok;
            button.textContent = have && check.reason === 'limit' ? '보유 중' : '구매';
            card.querySelector('.why').textContent = check.ok || check.reason === 'limit' && have ? '' : check.message;
        }
        for (const b of $('shop-filters').children)
        {
            b.setAttribute('aria-pressed', String(b.dataset.kind === ui.kind));
        }
    }

    function loadoutFor(_contractId)
    {
        const have = E.ownedToolSet(s);
        const picks = CONTRACT_BY_ID[_contractId].tools.map(group => group.find(id => have.has(id))).filter(Boolean);
        return { equipment: [...new Set(picks)], cleaner: 0 };
    }

    function renderBoard()
    {
        for (const card of $('board-list').children)
        {
            const c = CONTRACT_BY_ID[card.dataset.contract];
            const unmet = E.unlockConditions(s, c).filter(x => !x.met);
            const missing = E.missingToolGroups(c, E.ownedToolSet(s));
            const locked = unmet.length > 0;
            card.classList.toggle('locked', locked);
            let why = '';
            if (locked)
            {
                why = `잠김 · ${unmet.map(x => `${x.label} ${x.current}/${x.required}`).join(', ')}`;
            }
            else if (missing.length > 0)
            {
                why = `장비 없음 · ${missing.map(g => g.map(t => ITEMS[t].name).join('/')).join(', ')}`;
            }
            card.querySelector('.why').textContent = why;
            card.querySelector('button').disabled = locked || missing.length > 0;
        }
    }

    function renderLedger()
    {
        const rows = s.ledger.slice(-40).reverse();
        $('ledger-body').innerHTML = rows.length === 0
            ? '<tr><td class="empty" colspan="7">아직 기록이 없습니다. 의뢰를 수행하거나 물건을 사 보세요.</td></tr>'
            : rows.map(r => `<tr><td>${r.day}</td><td>${esc(label(r.item))}</td><td>${esc(r.note)}</td><td class="num">${num(r.before)}</td><td class="num ${r.delta < 0 ? 'minus' : 'plus'}">${r.delta > 0 ? '+' : ''}${num(r.delta)}</td><td class="num">${num(r.after)}</td><td class="num">${r.repDelta ? `+${r.repDelta}` : ''}</td></tr>`).join('');
    }

    function label(_item)
    {
        if (_item === 'ARREARS')
        {
            return '미납 상환';
        }
        if (_item.startsWith('TAX'))
        {
            return '재산세';
        }
        if (_item.startsWith('RENT'))
        {
            return '월세';
        }
        if (CONTRACT_BY_ID[_item])
        {
            return '의뢰 보수';
        }
        return '구매';
    }

    // ---------- 동작 ----------
    let toastTimer = 0;

    function toast(_text, _bad = false)
    {
        const t = $('toast');
        t.textContent = _text;
        t.classList.toggle('bad', _bad);
        t.classList.add('show');
        clearTimeout(toastTimer);
        toastTimer = setTimeout(() => t.classList.remove('show'), 2600);
    }

    function buy(_id)
    {
        const r = E.purchase(s, _id);
        if (!r.ok)
        {
            toast(r.message, true);
            render();
            return;
        }
        const item = ITEMS[_id];
        const place = STORE_PLACE[_id];
        toast(place ? `${item.name} 구매 · ${place}에 보관했습니다` : `${item.name} 구매 완료 · ${r.price}금화`);
        render();
    }

    // ---------- 계약 상세: 가져갈 도구·세정제 고르기 ----------
    function openDetail(_id)
    {
        ui.detail = { id: _id, equipment: new Set(loadoutFor(_id).equipment), cleaner: 0 };
        renderDetail();
        $('detail').hidden = false;
        $('detail-accept').focus();
    }

    function detailLoadout()
    {
        return { equipment: [...ui.detail.equipment], cleaner: ui.detail.cleaner };
    }

    function renderDetail()
    {
        const c = CONTRACT_BY_ID[ui.detail.id];
        $('detail-id').textContent = `${c.id} · ${c.client} · ${REGIONS[c.region].name} · ${GRADES[c.grade].name}등급`;
        $('detail-title').textContent = c.title;
        $('detail-request').textContent = `“${REQUESTS[c.id] ?? c.title}”`;
        $('detail-goals').innerHTML = c.targets.map(t => `<li class="${t.required ? '' : 'extra'}"><span>${esc(t.label)}${t.required ? '' : ` (추가 · +${t.bonusGold}금화)`}</span><b>${t.amount}${t.kind === 'SurfaceDirt' ? '단위' : '개'}</b></li>`).join('');
        $('detail-reward').textContent = `${c.gold}금화 · 평판 ${c.rep}`;
        $('detail-need').textContent = `필요: ${c.tools.map(g => g.map(t => ITEMS[t].name).join(' 또는 ')).join(' + ')}`;
        const owned = [...E.ownedToolSet(s)];
        $('detail-pick').innerHTML = owned.map(id => `<li><button data-pick="${id}" aria-pressed="${ui.detail.equipment.has(id)}"><img src="mockup/thumbs/${id}.webp" alt=""><span>${esc(ITEMS[id].name)}<small>${esc(ITEMS[id].effect)}</small></span></button></li>`).join('');
        const cl = E.owned(s, 'CL-01');
        $('detail-cleaner').innerHTML = cl > 0 ? `세정제 <button data-cleaner="-1" aria-label="세정제 줄이기">−</button><b>${ui.detail.cleaner}</b><button data-cleaner="1" aria-label="세정제 늘리기">+</button> / 보유 ${cl}회분` : '';
        const check = E.validateLoadout(s, c.id, detailLoadout());
        $('detail-slots').textContent = `적재 ${check.slots}/${E.fieldCapacity(s)}칸`;
        $('detail-errors').innerHTML = check.errors.map(e => `<li>${esc(e)}</li>`).join('');
        $('detail-accept').disabled = !check.ok;
    }

    let fieldHandle = null;

    async function acceptAndGo()
    {
        const id = ui.detail.id;
        const loadout = detailLoadout();
        const accepted = E.accept(s, id, loadout);
        if (!accepted.ok)
        {
            toast(accepted.errors.join(' · '), true);
            return;
        }
        save();
        $('detail').hidden = true;
        const runId = accepted.runId;
        const contract = CONTRACT_BY_ID[id];
        try
        {
            const { openField } = await import('./field.js');
            fieldHandle = openField({
                root: $('field'), contract, runId, siteId: FIELD_SITES[id], equipment: loadout.equipment, request: REQUESTS[id],
                // 현장은 목표별 현재 진척만 알린다. 저장은 정산 때 한 번 확정된다.
                onProgress: (_targetId, _value) => E.work(s, runId, _targetId, _value - s.run.progress[_targetId]),
                onSettle: () =>
                {
                    const r = E.settle(s, runId);
                    fieldHandle = null;
                    render();
                    showResult(r.result);
                },
                onAbandon: () =>
                {
                    E.abandon(s, runId);
                    fieldHandle = null;
                    render();
                    toast('의뢰를 포기했습니다 · 금화와 작업일은 그대로입니다');
                },
            });
            window.__field = fieldHandle;
        }
        catch (_e)
        {
            // 현장을 열지 못하면 수락을 되돌리고 게시판에 남는다(미지급)
            E.abandon(s, runId);
            render();
            toast('현장을 불러오지 못했습니다 · 게시판으로 돌아갑니다', true);
        }
    }

    function runContract(_id)
    {
        const accepted = E.accept(s, _id, loadoutFor(_id));
        if (!accepted.ok)
        {
            toast(accepted.errors.join(' · '), true);
            return;
        }
        const bonus = $('bonus').checked;
        for (const target of CONTRACT_BY_ID[_id].targets)
        {
            if (target.required || bonus)
            {
                E.work(s, accepted.runId, target.id, target.amount);
            }
        }
        const settled = E.settle(s, accepted.runId);
        showResult(settled.result);
        render();
    }

    function showResult(_r)
    {
        $('result-id').textContent = `${_r.contractId} · ${_r.day}일째 정산`;
        $('result-title').textContent = _r.title;
        const rows = [
            ['시작 잔액', num(_r.startGold), ''],
            ['기본 보수', `+${num(_r.baseGold)}`, 'plus'],
        ];
        if (_r.bonusGold)
        {
            rows.push([`추가 보수 (${_r.bonusLabels.join(', ')})`, `+${num(_r.bonusGold)}`, 'plus']);
        }
        if (_r.repaid)
        {
            rows.push(['미납금 상환', `−${num(_r.repaid)}`, 'minus']);
        }
        if (_r.tax)
        {
            rows.push([`재산세 ${_r.tax.period}주기`, `−${num(_r.tax.paid)}${_r.tax.paid < _r.tax.assessed ? ` (미납 ${_r.tax.assessed - _r.tax.paid})` : ''}`, 'minus']);
        }
        if (_r.rent && _r.rent.amount)
        {
            rows.push([`${_r.rent.month}월 월세 10%`, `−${num(_r.rent.amount)}`, 'minus']);
        }
        rows.push(['평판', `${_r.startRep} → ${_r.endRep}`, '']);
        $('result-rows').innerHTML = rows.map(([k, v, c]) => `<dt>${esc(k)}</dt><dd class="${c}">${v}</dd>`).join('')
            + `<dt class="total">정산 후 잔액</dt><dd class="total">${num(_r.endGold)}금화</dd>`;
        $('result-unlock').textContent = _r.newlyUnlocked.length ? `새로 열린 의뢰: ${_r.newlyUnlocked.map(id => CONTRACT_BY_ID[id].title).join(', ')}` : '';
        $('result').hidden = false;
        $('result-close').focus();
    }

    function closeResult()
    {
        E.closeResult(s);
        $('result').hidden = true;
        render();
    }

    function setTab(_tab)
    {
        ui.tab = _tab;
        for (const b of document.querySelectorAll('[data-tab]'))
        {
            b.setAttribute('aria-selected', String(b.dataset.tab === _tab));
        }
        for (const id of ['shop', 'board', 'ledger'])
        {
            $(`tab-${id}`).hidden = id !== _tab;
        }
        $('shop-filters').hidden = _tab !== 'shop';
        $('board-options').hidden = _tab !== 'board';
    }

    // 문서의 도달 검산 7건(T56)을 새 장부에서 그대로 진행한다
    function replay()
    {
        s = E.newGame();
        hero.state = s;
        const steps = [['ST-01'], ['WS-01', 'DEPOT'], ['WS-01', 'GR-01', 'SH-01'], ['HM-01'], ['LS-01', 'LT-01'], ['BF-01', 'SB-01'], ['PL-01']];
        for (const [contractId, ...buys] of steps)
        {
            const r = E.accept(s, contractId, loadoutFor(contractId));
            for (const target of CONTRACT_BY_ID[contractId].targets.filter(x => x.required))
            {
                E.work(s, r.runId, target.id, target.amount);
            }
            E.settle(s, r.runId);
            E.closeResult(s);
            for (const id of buys)
            {
                E.purchase(s, id);
            }
        }
        setTab('ledger');
        render();
        toast(`도달 검산 완료 · ${s.day}일 ${num(s.gold)}금화 · 평판 ${s.rep} · 미납 ${s.arrears}`);
    }

    document.addEventListener('click', _e =>
    {
        const b = _e.target.closest('button');
        if (!b || b.disabled)
        {
            return;
        }
        if (b.dataset.tab)
        {
            setTab(b.dataset.tab);
        }
        else if (b.dataset.kind)
        {
            ui.kind = b.dataset.kind;
            renderShop();
        }
        else if (b.dataset.buy)
        {
            buy(b.dataset.buy);
        }
        else if (b.dataset.run)
        {
            runContract(b.dataset.run);
        }
        else if (b.dataset.detail)
        {
            openDetail(b.dataset.detail);
        }
        else if (b.dataset.pick)
        {
            const set = ui.detail.equipment;
            set.has(b.dataset.pick) ? set.delete(b.dataset.pick) : set.add(b.dataset.pick);
            renderDetail();
        }
        else if (b.dataset.cleaner)
        {
            ui.detail.cleaner = Math.max(0, Math.min(E.owned(s, 'CL-01'), ui.detail.cleaner + Number(b.dataset.cleaner)));
            renderDetail();
        }
        else if (b.id === 'detail-close')
        {
            $('detail').hidden = true;
        }
        else if (b.id === 'detail-accept')
        {
            acceptAndGo();
        }
        else if (b.id === 'result-close')
        {
            closeResult();
        }
        else if (b.id === 'reset')
        {
            ask(`${objJosa(hero.name)} 처음부터 시작할까요?`, `금화 ${num(s.gold)}, 평판 ${s.rep}, 보유 도구와 장부가 모두 지워지고 기본 빗자루와 천만 남습니다. 다른 청소부의 기록은 그대로입니다.`, '처음부터 시작', () =>
            {
                s = E.newGame();
                hero.state = s;
                $('result').hidden = true;
                render();
                toast(`${hero.name} · 기본 빗자루와 천만 들고 다시 시작합니다`);
            });
        }
        else if (b.id === 'replay')
        {
            ask('도달 검산을 재생할까요?', `${hero.name}의 기록을 지우고 문서의 도달 검산 7건을 처음부터 진행합니다.`, '재생', replay);
        }
        else if (b.id === 'who')
        {
            openPersonal();
        }
        else if (b.dataset.go)
        {
            ui.screen = 'base';
            setTab(b.dataset.go === 'board' ? 'board' : 'shop');
            render();
            if (b.dataset.go === 'room')
            {
                toast(`${hero.name}의 창고 · 보관 ${E.depotUsed(s)}/${E.depotCapacity(s)}칸`);
            }
        }
        else if (b.id === 'confirm-ok')
        {
            closeAsk(true);
        }
        else if (b.id === 'confirm-cancel')
        {
            closeAsk(false);
        }
    });

    document.addEventListener('keydown', _e =>
    {
        if (_e.key === 'Escape' && !$('confirm').hidden)
        {
            closeAsk(false);
        }
        else if (_e.key === 'Escape' && !$('detail').hidden)
        {
            $('detail').hidden = true;
        }
        else if (_e.key === 'Escape' && !$('result').hidden)
        {
            closeResult();
        }
    });

    // 청소부는 한 명: 시작하면 바로 그 청소부의 개인 화면을 연다
    setTab('shop');
    enterSingleHero();
}
