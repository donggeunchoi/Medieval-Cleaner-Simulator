// 화면 계층. 규칙 계산은 economy.js에만 두고 여기서는 확정 결과만 그린다.
import { RULES, REGIONS, GRADES, ITEMS, CONTRACTS, CONTRACT_BY_ID } from './data.js';
import * as E from './economy.js';

{
    const SAVE_KEY = 'mcs-eco-v1';
    const $ = _id => document.getElementById(_id);
    const esc = _v => String(_v).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const num = _n => Number(_n).toLocaleString('ko-KR');
    const KIND_LABEL = { SurfaceDirt: '표면 오염', Waste: '수거', Grooming: '털 관리', Weeding: '뽑기', GrassTrimming: '잔디', Pruning: '전정', Arrangement: '배치', Recovery: '수습' };

    let s;
    const ui = { tab: 'board', selected: 'ST-01', loadout: null, homePick: null };

    function load(_data)
    {
        if (_data && _data.s)
        {
            s = _data.s;
            Object.assign(ui, _data.ui);
            return;
        }
        try
        {
            const raw = localStorage.getItem(SAVE_KEY);
            s = raw ? JSON.parse(raw) : E.newGame();
        }
        catch
        {
            s = E.newGame();
        }
    }

    function save()
    {
        try
        {
            localStorage.setItem(SAVE_KEY, JSON.stringify(s));
        }
        catch
        {
            // 저장소가 없어도 화면은 계속 동작한다
        }
    }

    window.claude?.hot?.snapshot?.(() => ({ s, ui: { tab: ui.tab, selected: ui.selected } }));

    let toastTimer = 0;
    function toast(_text)
    {
        const el = $('toast');
        el.textContent = _text;
        el.classList.add('show');
        clearTimeout(toastTimer);
        toastTimer = setTimeout(() => el.classList.remove('show'), 2600);
    }

    function ask(_title, _body, _actions)
    {
        $('dlg-title').textContent = _title;
        $('dlg-body').textContent = _body;
        const box = $('dlg-actions');
        box.innerHTML = '';
        for (const action of _actions)
        {
            const b = document.createElement('button');
            b.textContent = action.label;
            if (action.primary)
            {
                b.className = 'primary';
            }
            b.addEventListener('click', () =>
            {
                $('dialog').hidden = true;
                action.run?.();
            });
            box.append(b);
        }
        $('dialog').hidden = false;
        box.querySelector('button')?.focus();
    }

    function commit()
    {
        save();
        render();
    }

    // ---------- 상단 상태 ----------

    function renderStats()
    {
        const up = E.upcoming(s);
        const stats = [
            ['금화', num(s.gold)],
            ['평판', s.rep],
            ['작업일', `${s.day}일`],
            ['미납금', num(s.arrears), s.arrears > 0],
            ['다음 재산세', `${up.taxNow}금화`, false, `${up.nextTaxDay}일 종료 시`],
            ['다음 월세', `${Math.round(up.rentRate * 100)}%`, false, `${up.nextRentDay}일 정산 시`],
        ];
        $('stats').innerHTML = stats.map(([k, v, alert, sub]) => `<div><dt>${k}</dt><dd class="${alert ? 'alert' : ''}">${esc(v)}${sub ? `<small>${esc(sub)}</small>` : ''}</dd></div>`).join('');
    }

    // ---------- 게시판 ----------

    function defaultLoadout(_contractId)
    {
        const have = E.ownedToolSet(s);
        const picks = CONTRACT_BY_ID[_contractId].tools.map(group => group.find(id => have.has(id))).filter(Boolean);
        return { contractId: _contractId, equipment: [...new Set(picks)], cleaner: 0 };
    }

    function renderBoard()
    {
        const have = E.ownedToolSet(s);
        const cards = CONTRACTS.map(c =>
        {
            const unlocked = E.isUnlocked(s, c);
            const missing = E.missingToolGroups(c, have);
            const firstLock = E.unlockConditions(s, c).find(x => !x.met);
            const status = !unlocked
                ? `<span class="tag">잠김 · ${esc(firstLock.label)} ${esc(firstLock.current)}/${esc(firstLock.required)}</span>`
                : missing.length
                    ? `<span class="tag">장비 필요 · ${esc(missing.map(g => ITEMS[g[0]].name).join(', '))}</span>`
                    : '<span class="tag ok">수락 가능</span>';
            return `<button class="card ${unlocked ? '' : 'locked'}" data-contract="${c.id}" aria-pressed="${ui.selected === c.id}">
                <span class="meta"><span>${c.id} · ${esc(REGIONS[c.region].name)} · ${GRADES[c.grade].name}</span><span>${esc(c.client)}</span></span>
                <strong>${esc(c.title)}</strong>
                <span class="soft small">${c.targets.filter(x => x.required).map(x => `${esc(x.label)} ${x.amount}`).join(' · ')}</span>
                <span class="row"><span class="pay">${c.gold}금화 · 평판 ${c.rep}</span><span class="grow"></span>${status}</span>
            </button>`;
        }).join('');
        return `<div class="board"><section><h2>의뢰 게시판</h2><div class="cards">${cards}</div></section>${renderDetail()}</div>`;
    }

    function renderDetail()
    {
        const c = CONTRACT_BY_ID[ui.selected];
        if (!ui.loadout || ui.loadout.contractId !== c.id)
        {
            ui.loadout = defaultLoadout(c.id);
        }
        const locks = E.unlockConditions(s, c);
        const unlocked = locks.every(x => x.met);
        const ownedEquip = Object.keys(ITEMS).filter(id => ITEMS[id].kind === 'equipment' && E.owned(s, id) > 0);
        const check = E.validateLoadout(s, c.id, ui.loadout);
        const cap = E.fieldCapacity(s);
        const pct = Math.min(100, (check.slots / cap) * 100);
        const bonus = c.targets.filter(x => !x.required);
        return `<aside class="panel sticky" aria-label="계약 상세">
            <div><p class="soft small">${c.id} · ${esc(c.client)}의 요청</p><h2>${esc(c.title)}</h2></div>
            <dl class="kv">
                <dt>장소</dt><dd>${esc(REGIONS[c.region].name)} · ${GRADES[c.grade].name} 등급</dd>
                <dt>필수 목표</dt><dd>${c.targets.filter(x => x.required).map(x => `${esc(x.label)} ${x.amount}`).join(', ')}</dd>
                ${bonus.length ? `<dt>추가 목표</dt><dd>${bonus.map(x => `${esc(x.label)} ${x.amount} → +${x.bonusGold}금화·평판 ${x.bonusRep}`).join(', ')}</dd>` : ''}
                <dt>필요 장비</dt><dd>${c.tools.map(g => g.map(id => ITEMS[id].name).join(' 또는 ')).join(', ')}</dd>
                <dt>보수</dt><dd><b>${c.gold}금화 · 평판 ${c.rep}</b></dd>
            </dl>
            <div><h3>해금 조건</h3><ul class="plain locks">${locks.map(x => `<li><span>${esc(x.label)}</span><span class="${x.met ? 'met' : 'miss'}">${esc(x.current)} / ${esc(x.required)}</span></li>`).join('')}</ul></div>
            ${unlocked ? `<div>
                <div class="row"><h3>적재</h3><span class="grow"></span><span class="soft small">${check.slots} / ${cap}칸${s.hasCart ? ' (휴대 3 + 마차 3)' : ' (휴대 3)'}</span></div>
                <div class="meter ${check.slots > cap ? 'over' : ''}"><i style="width:${pct}%"></i></div>
                <div class="pick" style="margin-top:10px">${ownedEquip.map(id => `<label><input type="checkbox" id="ld-${id}" data-load="${id}" ${ui.loadout.equipment.includes(id) ? 'checked' : ''}>${esc(ITEMS[id].name)}</label>`).join('')}</div>
                ${E.owned(s, 'CL-01') > 0 ? `<label class="row" style="margin-top:10px">세정제 <input type="number" id="ld-cleaner" min="0" max="${E.owned(s, 'CL-01')}" value="${ui.loadout.cleaner}"> <span class="soft small">보유 ${E.owned(s, 'CL-01')}회분 · 석재 전용</span></label>` : ''}
                ${check.errors.length ? `<ul class="plain errors" style="margin-top:10px">${check.errors.map(e => `<li>${esc(e)}</li>`).join('')}</ul>` : ''}
            </div>` : ''}
            <div class="row"><button class="primary" id="accept" ${unlocked && check.ok ? '' : 'disabled'}>계약 수락</button>
            ${E.missingToolGroups(c, E.ownedToolSet(s)).length ? '<button id="goShop">거점 상점에서 장비 보기</button>' : ''}</div>
        </aside>`;
    }

    // ---------- 현장 ----------

    function renderField()
    {
        const run = s.run;
        const c = CONTRACT_BY_ID[run.contractId];
        const remaining = E.requiredRemaining(s);
        const hasStain = c.targets.some(x => x.id === 'stain');
        const rows = c.targets.map(x =>
        {
            const p = run.progress[x.id];
            const done = p >= x.amount;
            return `<div class="target ${done ? 'done' : ''}">
                <div><b>${esc(x.label)}</b>${x.required ? '' : `<span class="opt">추가 · +${x.bonusGold}금화</span>`}<div class="soft small">${KIND_LABEL[x.kind]} · ${p} / ${x.amount}</div></div>
                <div class="row"><button data-work="${x.id}" data-amt="1" ${done ? 'disabled' : ''}>+1</button><button data-work="${x.id}" data-amt="${x.amount}" ${done ? 'disabled' : ''}>모두 처리</button></div>
                <div class="meter"><i style="width:${(p / x.amount) * 100}%"></i></div>
            </div>`;
        }).join('');
        return `<section class="field">
            <div class="row"><div><p class="soft small">수락 번호 ${run.runId} · ${esc(REGIONS[c.region].name)}</p><h2>${esc(c.title)}</h2></div><span class="grow"></span>
            <span class="soft small">휴대: ${run.equipment.map(id => esc(ITEMS[id].name)).join(', ')}${run.cleanerTaken ? ` · 세정제 ${run.cleanerTaken - run.cleanerUsed}/${run.cleanerTaken}` : ''}</span></div>
            ${rows}
            ${hasStain && run.cleanerTaken ? `<div class="row"><button id="useCleaner" ${run.cleanerUsed >= run.cleanerTaken ? 'disabled' : ''}>세정제 1회분 사용</button><span class="soft small">사용분은 정산 때 보유량에서 빠지고, 포기하면 복원됩니다.</span></div>` : ''}
            <div class="row"><button class="primary" id="settle" ${remaining.length ? 'disabled' : ''}>정산 요청 (Enter)</button>
            <span class="soft small">${remaining.length ? `남은 필수: ${remaining.map(x => esc(x.label)).join(', ')}` : '필수 목표 충족'}</span><span class="grow"></span>
            <button id="abandon" class="ghost">의뢰 포기</button></div>
        </section>`;
    }

    function requestSettle()
    {
        const run = s.run;
        if (!run || E.requiredRemaining(s).length)
        {
            return;
        }
        const c = CONTRACT_BY_ID[run.contractId];
        const missed = c.targets.filter(x => !x.required && run.progress[x.id] < x.amount);
        const go = () =>
        {
            E.settle(s, run.runId);
            commit();
        };
        if (missed.length)
        {
            ask('추가 목표가 남았습니다', `${missed.map(x => x.label).join(', ')}을(를) 끝내지 않으면 추가 보상 없이 정산합니다.`, [
                { label: `${missed[0].label} 보너스 없이 정산`, primary: true, run: go },
                { label: '계속 작업' },
            ]);
            return;
        }
        go();
    }

    // ---------- 정산 결과 ----------

    function renderResult()
    {
        const r = s.results[s.lastResultId];
        const step = (_label, _value, _neg) => `<div class="${_neg ? 'neg' : ''}"><span>${esc(_label)}</span><span>${_neg ? '−' : '+'}${num(_value)}</span></div>`;
        const lines = [
            `<div><span>시작 금화</span><span>${num(r.startGold)}</span></div>`,
            step('기본 보수', r.baseGold),
            r.bonusGold ? step(`추가 보상 (${r.bonusLabels.join(', ')})`, r.bonusGold) : '',
            r.repaid ? step('미납금 상환', r.repaid, true) : '',
            r.tax ? step(`재산세 ${r.tax.period}주기 (부과 ${r.tax.assessed})`, r.tax.paid, true) : '',
            r.rent ? step(`${r.rent.month}월 월세 (${num(r.rent.base)} × ${Math.round(RULES.rentRate * 100)}%)`, r.rent.amount, true) : '',
            `<div class="total"><span>최종 금화</span><span>${num(r.endGold)}</span></div>`,
        ].join('');
        return `<section class="panel result">
            <div><p class="soft small">${r.contractId} · 수락 번호 ${r.runId} · ${r.day}일째 정산</p><h2>${esc(r.title)} 정산 완료</h2></div>
            <div class="steps">${lines}</div>
            <dl class="kv">
                <dt>평판</dt><dd>${r.startRep} → <b>${r.endRep}</b> (+${r.baseRep + r.bonusRep})</dd>
                ${r.arrears ? `<dt>미납금</dt><dd class="errors">${num(r.arrears)}금화 · 다음 정산 보상에서 먼저 납부</dd>` : ''}
                ${r.missedBonus.length ? `<dt>놓친 추가 보상</dt><dd>${esc(r.missedBonus.join(', '))}</dd>` : ''}
                ${r.newlyUnlocked.length ? `<dt>새로 열린 의뢰</dt><dd><b>${r.newlyUnlocked.map(id => `${id} ${esc(CONTRACT_BY_ID[id].title)}`).join(', ')}</b></dd>` : ''}
            </dl>
            <div class="row"><button class="primary" id="closeResult">거점으로 돌아가기</button></div>
        </section>`;
    }

    // ---------- 거점·상점 ----------

    function renderBase()
    {
        const groups = [['equipment', '장비'], ['consumable', '세정제'], ['upgrade', '마차 · 확장'], ['furniture', '가구 · 장식']];
        const shop = groups.map(([kind, title]) => `<h3>${title}</h3>` + Object.keys(ITEMS).filter(id => ITEMS[id].kind === kind && !ITEMS[id].starter).map(id =>
        {
            const item = ITEMS[id];
            const check = E.checkPurchase(s, id);
            const have = kind === 'consumable' ? `보유 ${E.owned(s, id)}/${RULES.cleanerStack}` : '';
            return `<div class="item"><div><b>${esc(item.name)}</b> <span class="soft small">${id} · ${esc(item.effect)} ${have}</span></div>
                <div class="row"><span class="price">${num(E.priceOf(s, id))}금화</span><button data-buy="${id}" ${check.ok ? '' : 'disabled'}>구매</button></div>
                ${check.ok ? '' : `<div class="why">${esc(check.message)}</div>`}</div>`;
        }).join('')).join('');
        const used = E.depotUsed(s);
        const cap = E.depotCapacity(s);
        const stored = Object.keys(s.inventory).filter(id => s.inventory[id] > 0);
        const up = E.upcoming(s);
        return `<div class="base">
            <section class="panel shop"><h2>거점 상점</h2><p class="soft small">검사 순서: 소유 한도 → 보관 여유 → 금화. 실패하면 금화와 보유품이 그대로 남습니다.</p>${shop}</section>
            <aside class="panel sticky">
                <h2>보관과 고정비</h2>
                <div><div class="row"><b>거점 장비 보관</b><span class="grow"></span><span>${used} / ${cap}칸</span></div><div class="meter"><i style="width:${(used / cap) * 100}%"></i></div></div>
                <ul class="plain">${stored.map(id => `<li class="row"><span>${esc(ITEMS[id].name)}</span><span class="grow"></span><span class="soft small">${ITEMS[id].kind === 'consumable' ? `${s.inventory[id]}회분` : id}</span></li>`).join('')}</ul>
                <dl class="kv">
                    <dt>현장 적재</dt><dd>${E.fieldCapacity(s)}칸 ${s.hasCart ? '(마차 보유)' : '(휴대만)'}</dd>
                    <dt>주거</dt><dd>${RULES.tierNames[s.tier]} · 재산세 ${up.taxNow}금화 / ${RULES.taxPeriodDays}작업일</dd>
                    <dt>다음 납부</dt><dd>${up.nextTaxDay}일 종료 시 ${up.taxNow}금화 (현재 잔액 ${num(s.gold)})</dd>
                    ${up.taxAfterExpansion ? `<dt>확장 후 세액</dt><dd>${up.taxAfterExpansion}금화</dd>` : ''}
                    <dt>월세</dt><dd>${up.nextRentDay}일 정산 시 세후 잔액의 ${Math.round(up.rentRate * 100)}% (내림)</dd>
                    ${s.arrears ? `<dt>미납금</dt><dd class="errors">${num(s.arrears)}금화 · 기본 계약은 계속 가능</dd>` : ''}
                </dl>
            </aside>
        </div>`;
    }

    // ---------- 개인 집 ----------

    const FURNITURE_ART = {
        BED: '<svg viewBox="0 0 40 40"><rect x="6" y="6" width="28" height="30" rx="3" fill="#7a5a3a"/><rect x="8" y="8" width="24" height="9" rx="2" fill="#f3efe6"/><rect x="8" y="17" width="24" height="17" rx="2" fill="#c2361c"/></svg>',
        TABLE: '<svg viewBox="0 0 40 40"><ellipse cx="20" cy="22" rx="15" ry="11" fill="#5b3f26"/><ellipse cx="20" cy="20" rx="15" ry="11" fill="#8a6440"/></svg>',
        CHAIR: '<svg viewBox="0 0 40 40"><rect x="10" y="8" width="20" height="6" rx="2" fill="#5b3f26"/><rect x="10" y="14" width="20" height="18" rx="2" fill="#8a6440"/></svg>',
        CHEST: '<svg viewBox="0 0 40 40"><rect x="5" y="10" width="30" height="22" rx="3" fill="#6b4a2c"/><rect x="5" y="10" width="30" height="7" rx="3" fill="#8a6440"/><rect x="17" y="17" width="6" height="6" fill="#d8b25a"/></svg>',
        VASE: '<svg viewBox="0 0 40 40"><path d="M15 8h10l-1 6c6 3 7 9 5 15-1 4-4 6-9 6s-8-2-9-6c-2-6-1-12 5-15z" fill="#1f4a6b"/><path d="M17 14c-3 3-4 8-3 12" stroke="#fff" stroke-opacity=".4" stroke-width="2" fill="none"/></svg>',
    };

    function renderHome()
    {
        const cells = E.homeCells(s);
        const at = Object.fromEntries(Object.entries(s.furniture).filter(([, cell]) => cell !== null).map(([id, cell]) => [cell, id]));
        const room = Array.from({ length: cells }, (_, i) =>
        {
            const id = at[i];
            return `<button class="cell ${id && ui.homePick === id ? 'sel' : ''}" data-cell="${i}" aria-label="${id ? `${ITEMS[id].name}, 눌러서 회수` : `빈 자리 ${i + 1}`}">${id ? FURNITURE_ART[id] : ''}</button>`;
        }).join('');
        const ownedList = Object.keys(s.furniture);
        const box = ownedList.filter(id => s.furniture[id] === null);
        return `<div class="home">
            <section class="panel"><div class="row"><h2>${RULES.tierNames[s.tier]}</h2><span class="grow"></span><span class="soft small">배치 공간 ${cells}칸</span></div>
                <div class="room">${room}</div>
                <p class="soft small">가구함에서 가구를 고른 뒤 빈 자리를 누르면 배치합니다. 놓인 가구를 누르면 가구함으로 회수합니다. 재배치에는 금화가 들지 않습니다.</p>
            </section>
            <aside class="panel sticky"><h2>가구함</h2>
                ${box.length ? `<div class="box">${box.map(id => `<button data-pick="${id}" aria-pressed="${ui.homePick === id}">${esc(ITEMS[id].name)}</button>`).join('')}</div>` : `<p class="soft">${ownedList.length ? '모든 가구가 배치되어 있습니다.' : '아직 가구가 없습니다. 거점 상점에서 구매할 수 있습니다.'}</p>`}
                <p class="soft small">집 꾸미기는 상위 계약 수락 조건이 아닙니다. 주택 확장(240금화)은 배치 공간을 ${RULES.homeCells[1]}칸으로 늘리고 재산세를 ${RULES.taxByTier[1]}금화로 올립니다.</p>
            </aside>
        </div>`;
    }

    // ---------- 장부 ----------

    function renderLedger()
    {
        const income = s.ledger.filter(r => r.delta > 0).reduce((a, r) => a + r.delta, 0);
        const sum = _prefix => s.ledger.filter(r => r.item.startsWith(_prefix)).reduce((a, r) => a - r.delta, 0);
        const spend = s.ledger.filter(r => r.key.startsWith('buy-')).reduce((a, r) => a - r.delta, 0);
        const rows = [...s.ledger].reverse().map(r => `<tr><td class="l">${esc(r.key)}·${r.seq}</td><td>${r.day}</td><td class="l">${esc(r.item)}</td><td class="l">${esc(r.note ?? '')}</td><td>${num(r.before)}</td><td class="${r.delta < 0 ? 'neg' : ''}">${r.delta > 0 ? '+' : ''}${num(r.delta)}</td><td>${num(r.after)}</td><td>${r.repDelta ? `+${r.repDelta}` : ''}</td><td>${num(r.arrears)}</td></tr>`).join('');
        return `<section>
            <h2>경제 장부</h2>
            <div class="summary">
                <div>수입 (보수·추가)<b>${num(income)}</b></div>
                <div>구매 지출<b>${num(spend)}</b></div>
                <div>재산세 납부<b>${num(sum('TAX-'))}</b></div>
                <div>월세<b>${num(sum('RENT-'))}</b></div>
                <div>정산 건수<b>${Object.keys(s.results).length}</b></div>
            </div>
            ${s.ledger.length ? `<div class="scroll"><table><thead><tr><th class="l">거래 키</th><th>작업일</th><th class="l">항목</th><th class="l">내용</th><th>전 잔액</th><th>증감</th><th>후 잔액</th><th>평판</th><th>미납</th></tr></thead><tbody>${rows}</tbody></table></div>` : '<p class="soft">아직 거래가 없습니다. 게시판에서 첫 계약을 골라 보세요.</p>'}
        </section>`;
    }

    // ---------- 그리기·이벤트 ----------

    function render()
    {
        renderStats();
        let tab = ui.tab;
        if (s.phase === 'field' && tab !== 'ledger')
        {
            tab = 'field';
        }
        if (s.phase === 'result')
        {
            tab = 'result';
        }
        for (const b of document.querySelectorAll('[data-tab]'))
        {
            b.toggleAttribute('aria-current', false);
            if (b.dataset.tab === ui.tab)
            {
                b.setAttribute('aria-current', 'page');
            }
            b.disabled = s.phase === 'result' || (s.phase === 'field' && b.dataset.tab !== 'ledger' && b.dataset.tab !== 'board');
        }
        const views = { board: renderBoard, base: renderBase, home: renderHome, ledger: renderLedger, field: renderField, result: renderResult };
        $('view').innerHTML = views[tab]();
    }

    function replay()
    {
        s = E.newGame();
        const steps = [['ST-01'], ['WS-01', 'DEPOT'], ['WS-01', 'GR-01', 'SH-01'], ['HM-01'], ['LS-01', 'LT-01'], ['BF-01', 'SB-01'], ['PL-01']];
        for (const [contractId, ...buys] of steps)
        {
            const r = E.accept(s, contractId, defaultLoadout(contractId));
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
        ui.tab = 'ledger';
        commit();
        toast(`도달 검산 완료 · ${s.day}일 ${num(s.gold)}금화 · 평판 ${s.rep} · 미납 ${s.arrears}`);
    }

    document.addEventListener('click', _e =>
    {
        const t = _e.target.closest('button');
        if (!t || t.disabled)
        {
            return;
        }
        if (t.dataset.tab)
        {
            ui.tab = t.dataset.tab;
            render();
            return;
        }
        if (t.dataset.contract)
        {
            ui.selected = t.dataset.contract;
            render();
            return;
        }
        if (t.dataset.buy)
        {
            const r = E.purchase(s, t.dataset.buy);
            toast(r.ok ? `${ITEMS[t.dataset.buy].name} 구매 · −${r.price}금화` : r.message);
            ui.loadout = null;
            commit();
            return;
        }
        if (t.dataset.work)
        {
            E.work(s, s.run.runId, t.dataset.work, Number(t.dataset.amt));
            commit();
            return;
        }
        if (t.dataset.pick)
        {
            ui.homePick = ui.homePick === t.dataset.pick ? null : t.dataset.pick;
            render();
            return;
        }
        if (t.dataset.cell !== undefined)
        {
            const cell = Number(t.dataset.cell);
            const here = Object.keys(s.furniture).find(id => s.furniture[id] === cell);
            if (here)
            {
                E.retrieveFurniture(s, here);
                toast(`${ITEMS[here].name}을(를) 가구함으로 회수`);
            }
            else if (ui.homePick)
            {
                const r = E.placeFurniture(s, ui.homePick, cell);
                toast(r.ok ? `${ITEMS[ui.homePick].name} 배치` : r.message);
                ui.homePick = null;
            }
            else
            {
                toast('가구함에서 놓을 가구를 먼저 고르세요');
            }
            commit();
            return;
        }
        switch (t.id)
        {
            case 'accept':
            {
                const r = E.accept(s, ui.selected, ui.loadout);
                if (!r.ok)
                {
                    toast(r.errors.join(' · '));
                }
                ui.loadout = null;
                commit();
                break;
            }
            case 'goShop':
            {
                ui.tab = 'base';
                render();
                break;
            }
            case 'useCleaner':
            {
                E.useCleaner(s, s.run.runId);
                commit();
                break;
            }
            case 'settle':
            {
                requestSettle();
                break;
            }
            case 'abandon':
            {
                ask('의뢰를 포기할까요?', '진행량과 이번 현장의 세정제 사용 내역이 사라지고 수락 직전 상태로 돌아갑니다. 작업일·세금·보상은 바뀌지 않습니다.', [
                    { label: '의뢰 포기', primary: true, run: () => { E.abandon(s, s.run.runId); ui.tab = 'board'; commit(); } },
                    { label: '계속 작업' },
                ]);
                break;
            }
            case 'closeResult':
            {
                E.closeResult(s);
                ui.tab = 'board';
                commit();
                break;
            }
            case 'reset':
            {
                ask('새 게임을 시작할까요?', '금화·평판·작업일·보유품·장부가 모두 초기값(0금화, 기본 빗자루와 천)으로 돌아갑니다.', [
                    { label: '새 게임', primary: true, run: () => { s = E.newGame(); ui.tab = 'board'; ui.loadout = null; commit(); } },
                    { label: '취소' },
                ]);
                break;
            }
            case 'replay':
            {
                ask('도달 검산을 재생할까요?', '현재 진행을 지우고 새 장부에서 ST → WS → WS → HM → LS-01 → BF → PL 7건과 중간 구매를 자동 진행합니다.', [
                    { label: '재생', primary: true, run: replay },
                    { label: '취소' },
                ]);
                break;
            }
            default:
            {
                break;
            }
        }
    });

    document.addEventListener('change', _e =>
    {
        const t = _e.target;
        if (t.dataset.load)
        {
            const set = new Set(ui.loadout.equipment);
            if (t.checked)
            {
                set.add(t.dataset.load);
            }
            else
            {
                set.delete(t.dataset.load);
            }
            ui.loadout.equipment = [...set];
            render();
        }
        if (t.id === 'ld-cleaner')
        {
            ui.loadout.cleaner = Math.max(0, Math.min(E.owned(s, 'CL-01'), Math.floor(Number(t.value) || 0)));
            render();
        }
    });

    document.addEventListener('keydown', _e =>
    {
        if (_e.key === 'Escape' && !$('dialog').hidden)
        {
            $('dialog').hidden = true;
            return;
        }
        if (_e.key === 'Enter' && s.phase === 'field' && $('dialog').hidden && !(_e.target instanceof HTMLButtonElement))
        {
            _e.preventDefault();
            requestSettle();
        }
    });

    const start = _data =>
    {
        load(_data);
        render();
    };
    window.claude?.hot?.ready ? window.claude.hot.ready(start) : start(window.claude?.hot?.data ?? {});
}
