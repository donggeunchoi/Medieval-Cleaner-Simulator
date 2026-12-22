// 현장 1인칭 작업 화면 시안 (ST-01 마구간 통로, WS-01 목공방).
// 규칙 근거: features/systems.md SYS-02 · 접촉과 운반 · 입력표 · 이동과 시점.
// 이 모듈은 현장 조작과 판정만 맡고, 진척(onProgress)·정산(onSettle)·포기(onAbandon)는 호출한 쪽(mockup.js)이 경제 규칙으로 처리한다.
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { MeshoptDecoder } from 'three/addons/libs/meshopt_decoder.module.js';
import { ITEMS } from './data.js';

const CELL = 0.05;
const REACH_TOOL = 2.5;
const REACH_HAND = 2.0;
const EYE = 1.6;
const RADIUS = 0.3;
const SPEED_WALK = 3.0;
const SPEED_CARRY = 2.4;
const PITCH_LIMIT = THREE.MathUtils.degToRad(80);
const TOOL_WIDTH = { 'BR-01': 0.5, 'BR-02': 1.0 };
const TOOL_LENGTH = { 'BR-01': 1.4, 'BR-02': 1.5 };
const SWEEP_TOOLS = new Set(['BR-01', 'BR-02']);
const PX = 8;

// ---------- 절차 텍스처 ----------
function makeTexture(_w, _h, _draw, _repeat)
{
    const c = document.createElement('canvas');
    c.width = _w;
    c.height = _h;
    _draw(c.getContext('2d'), _w, _h);
    const t = new THREE.CanvasTexture(c);
    t.colorSpace = THREE.SRGBColorSpace;
    t.wrapS = t.wrapT = THREE.RepeatWrapping;
    if (_repeat)
    {
        t.repeat.set(_repeat[0], _repeat[1]);
    }
    t.anisotropy = 8;
    return t;
}

let seed = 11;
const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647);

const TEX = {};
function textures()
{
    if (TEX.planks)
    {
        return TEX;
    }
    TEX.planks = (rx, ry) => makeTexture(512, 512, (g, w, h) =>
    {
        const tones = ['#6b4a2f', '#755235', '#5f4129', '#7a5839', '#684730'];
        for (let i = 0; i < 8; i++)
        {
            g.fillStyle = tones[i % 5];
            g.fillRect(0, i * 64, w, 64);
            for (let k = 0; k < 30; k++)
            {
                g.strokeStyle = `rgba(30,18,8,${0.05 + rnd() * 0.08})`;
                g.beginPath();
                const y = i * 64 + rnd() * 64;
                g.moveTo(0, y);
                g.bezierCurveTo(170, y + rnd() * 6 - 3, 340, y + rnd() * 6 - 3, w, y);
                g.stroke();
            }
            g.fillStyle = 'rgba(20,12,6,.55)';
            g.fillRect(0, i * 64, w, 2);
            g.fillRect((i * 197) % w, i * 64, 2, 64);
        }
    }, [rx, ry]);
    TEX.plaster = (rx, ry) => makeTexture(256, 256, (g, w, h) =>
    {
        g.fillStyle = '#cdbb98';
        g.fillRect(0, 0, w, h);
        for (let i = 0; i < 2200; i++)
        {
            g.fillStyle = `rgba(${90 + rnd() * 60},${70 + rnd() * 40},${40 + rnd() * 30},${rnd() * 0.12})`;
            g.fillRect(rnd() * w, rnd() * h, 2 + rnd() * 6, 2 + rnd() * 6);
        }
    }, [rx, ry]);
    TEX.beam = (rx, ry) => makeTexture(128, 128, (g, w, h) =>
    {
        g.fillStyle = '#5a3d25';
        g.fillRect(0, 0, w, h);
        for (let i = 0; i < 40; i++)
        {
            g.strokeStyle = `rgba(20,10,4,${0.1 + rnd() * 0.15})`;
            g.beginPath();
            const x = rnd() * w;
            g.moveTo(x, 0);
            g.lineTo(x + rnd() * 6 - 3, h);
            g.stroke();
        }
    }, [rx, ry]);
    TEX.hay = (rx, ry) => makeTexture(256, 256, (g, w, h) =>
    {
        g.fillStyle = '#b8954a';
        g.fillRect(0, 0, w, h);
        for (let i = 0; i < 900; i++)
        {
            g.strokeStyle = `rgba(${200 + rnd() * 50},${160 + rnd() * 50},${60 + rnd() * 40},.8)`;
            g.lineWidth = 1 + rnd();
            g.beginPath();
            const x = rnd() * w;
            const y = rnd() * h;
            const a = rnd() * Math.PI;
            g.moveTo(x, y);
            g.lineTo(x + Math.cos(a) * 18, y + Math.sin(a) * 18);
            g.stroke();
        }
    }, [rx, ry]);
    return TEX;
}

function mat(_tex, _color, _rough = 0.85)
{
    return new THREE.MeshStandardMaterial({ map: _tex ?? null, color: _color ?? 0xffffff, roughness: _rough });
}

// ---------- 현장 정의 ----------
// 좌표: x 좌우, z 앞뒤(입구가 +z), 바닥 y=0. colliders는 이동 차단용 수평 직사각형.
const SITES = {
    ST: {
        title: '마구간 통로',
        size: [4.4, 9],
        start: [0, 3.6, 0],
        dirt: { target: 'soil', x0: -0.9, z0: -2.0, cols: 36, rows: 84, color: [92, 64, 38], fill: 0.5, seed: 5 },
        waste: [{ id: 'ST-01.straw.01', target: 'straw', kind: 'straw', pos: [0.75, -2.9] }],
        cart: [1.45, 3.4, 0],
        build: buildStable,
    },
    WS: {
        title: '목공방',
        size: [5.2, 5.2],
        start: [0, 2.0, 0],
        dirt: { target: 'dust', x0: -1.0, z0: -1.0, cols: 40, rows: 40, color: [214, 176, 118], fill: 1.0, seed: 9 },
        waste: [
            { id: 'WS-01.scrap.01', target: 'scrap', kind: 'scrap', pos: [1.65, 0.7] },
            { id: 'WS-01.scrap.02', target: 'scrap', kind: 'scrap', pos: [-1.55, -0.6] },
        ],
        cart: [-1.7, 2.0, Math.PI / 2],
        build: buildWorkshop,
    },
};

function addBox(_ctx, _x, _y, _z, _w, _h, _d, _material, _solid = true, _ry = 0)
{
    const m = new THREE.Mesh(new THREE.BoxGeometry(_w, _h, _d), _material);
    m.position.set(_x, _y, _z);
    m.rotation.y = _ry;
    m.castShadow = true;
    m.receiveShadow = true;
    _ctx.scene.add(m);
    _ctx.blockers.push(m);
    if (_solid && _y - _h / 2 < 1.2)
    {
        const hw = (_ry ? _d : _w) / 2;
        const hd = (_ry ? _w : _d) / 2;
        _ctx.colliders.push({ minX: _x - hw, maxX: _x + hw, minZ: _z - hd, maxZ: _z + hd });
    }
    return m;
}

function buildShell(_ctx, _w, _d, _wallTex)
{
    const T = textures();
    const floor = new THREE.Mesh(new THREE.PlaneGeometry(_w, _d), mat(T.planks(_w / 2, _d / 2)));
    floor.rotation.x = -Math.PI / 2;
    floor.receiveShadow = true;
    floor.userData.floor = true;
    _ctx.scene.add(floor);
    _ctx.floor = floor;
    const wall = mat(_wallTex, 0xffffff, 0.95);
    const H = 3;
    addBox(_ctx, 0, H / 2, -_d / 2 - 0.1, _w + 0.4, H, 0.2, wall);
    addBox(_ctx, 0, H / 2, _d / 2 + 0.1, _w + 0.4, H, 0.2, wall);
    addBox(_ctx, -_w / 2 - 0.1, H / 2, 0, 0.2, H, _d, wall);
    addBox(_ctx, _w / 2 + 0.1, H / 2, 0, 0.2, H, _d, wall);
    const beam = mat(T.beam(1, 4));
    for (let z = -_d / 2 + 1; z < _d / 2; z += 2)
    {
        addBox(_ctx, 0, H - 0.15, z, _w, 0.25, 0.25, beam, false);
    }
    const ceiling = new THREE.Mesh(new THREE.PlaneGeometry(_w, _d), mat(null, 0x3a2a1c));
    ceiling.rotation.x = Math.PI / 2;
    ceiling.position.y = H;
    _ctx.scene.add(ceiling);
}

function buildStable(_ctx)
{
    const T = textures();
    buildShell(_ctx, 4.4, 9, T.beam(2, 2));
    const wood = mat(T.beam(1, 1));
    const hay = mat(T.hay(1, 1));
    // 양쪽 마구간 칸막이와 짚 바닥
    for (const side of [-1, 1])
    {
        for (let z = -3.5; z <= 2.5; z += 2)
        {
            addBox(_ctx, side * 1.65, 0.65, z - 1, 1.1, 1.3, 0.1, wood);
        }
        addBox(_ctx, side * 1.12, 0.55, -0.5, 0.06, 1.1, 6.2, wood);
        const bed = new THREE.Mesh(new THREE.BoxGeometry(1.0, 0.08, 6.2), hay);
        bed.position.set(side * 1.7, 0.04, -0.5);
        bed.receiveShadow = true;
        _ctx.scene.add(bed);
        _ctx.blockers.push(bed);
        _ctx.colliders.push({ minX: side > 0 ? 1.1 : -2.2, maxX: side > 0 ? 2.2 : -1.1, minZ: -3.6, maxZ: 2.6 });
    }
    // 통로 끝 건초 더미
    addBox(_ctx, -0.6, 0.35, -4.1, 1.0, 0.7, 0.6, hay);
    addBox(_ctx, 0.5, 0.3, -4.15, 0.8, 0.6, 0.5, hay, true, 0.2);
}

function buildWorkshop(_ctx)
{
    const T = textures();
    buildShell(_ctx, 5.2, 5.2, T.plaster(2, 1));
    const wood = mat(T.beam(1, 1));
    const top = mat(T.planks(1, 0.3));
    // 작업대 두 개와 목재 더미
    addBox(_ctx, 0, 0.85, -2.25, 2.4, 0.1, 0.7, top);
    for (const x of [-1.1, 1.1])
    {
        addBox(_ctx, x, 0.4, -2.25, 0.1, 0.8, 0.6, wood);
    }
    addBox(_ctx, 2.25, 0.85, -0.6, 0.7, 0.1, 1.8, top);
    addBox(_ctx, 2.25, 0.4, -0.6, 0.6, 0.8, 0.1, wood);
    for (let i = 0; i < 5; i++)
    {
        addBox(_ctx, -2.2, 0.1 + i * 0.12, -1.6 + (i % 2) * 0.05, 0.5, 0.1, 1.6, wood);
    }
    addBox(_ctx, -2.35, 1.2, 0.6, 0.2, 2.4, 0.15, wood);
}

// ---------- 소품 ----------
function makeStraw()
{
    const T = textures();
    const g = new THREE.Group();
    const bundle = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.14, 0.55, 12), mat(T.hay(1, 1)));
    bundle.rotation.z = Math.PI / 2;
    bundle.position.y = 0.13;
    g.add(bundle);
    const tie = new THREE.Mesh(new THREE.TorusGeometry(0.13, 0.015, 6, 16), mat(null, 0x6b4a2f));
    tie.rotation.y = Math.PI / 2;
    tie.position.y = 0.13;
    g.add(tie);
    return g;
}

function makeScrap(_i)
{
    const T = textures();
    const g = new THREE.Group();
    const a = new THREE.Mesh(new THREE.BoxGeometry(0.5, 0.05, 0.1), mat(T.beam(1, 1), 0xd8b47c));
    a.position.y = 0.025;
    a.rotation.y = 0.3 + _i;
    g.add(a);
    const b = new THREE.Mesh(new THREE.BoxGeometry(0.3, 0.04, 0.08), mat(T.beam(1, 1), 0xc9a06a));
    b.position.set(0.05, 0.07, 0.03);
    b.rotation.y = -0.4 + _i;
    g.add(b);
    return g;
}

function makeCart()
{
    const T = textures();
    const wood = mat(T.beam(1, 1), 0xb08a5a);
    const g = new THREE.Group();
    const box = (w, h, d, x, y, z) =>
    {
        const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), wood);
        m.position.set(x, y, z);
        m.castShadow = m.receiveShadow = true;
        g.add(m);
    };
    box(1.0, 0.06, 0.7, 0, 0.45, 0);
    box(1.0, 0.35, 0.05, 0, 0.62, 0.33);
    box(1.0, 0.35, 0.05, 0, 0.62, -0.33);
    box(0.05, 0.35, 0.7, 0.48, 0.62, 0);
    box(0.05, 0.35, 0.7, -0.48, 0.62, 0);
    box(0.9, 0.04, 0.04, 0.85, 0.5, 0.25);
    box(0.9, 0.04, 0.04, 0.85, 0.5, -0.25);
    for (const z of [-0.4, 0.4])
    {
        const w = new THREE.Mesh(new THREE.CylinderGeometry(0.28, 0.28, 0.05, 16), mat(null, 0x4a3220));
        w.rotation.x = Math.PI / 2;
        w.position.set(-0.2, 0.28, z);
        w.castShadow = true;
        g.add(w);
    }
    return g;
}

// ---------- 오염 마스크: 0.05m 칸마다 남은 통과 횟수. 표시와 판정에 같은 값을 쓴다 ----------
function makeDirt(_ctx, _def)
{
    const { x0, z0, cols, rows } = _def;
    const remain = new Uint8Array(cols * rows);
    seed = _def.seed * 977;
    // 덩어리 모양: 낮은 해상도 잡음을 겹쳐 흙 무더기를 만든다(톱밥은 균일)
    const blobs = Array.from({ length: 14 }, () => [rnd() * cols, rnd() * rows, 6 + rnd() * 10]);
    for (let r = 0; r < rows; r++)
    {
        for (let c = 0; c < cols; c++)
        {
            let on = _def.fill >= 1;
            if (!on)
            {
                const v = blobs.reduce((a, [bx, by, br]) => a + Math.max(0, 1 - Math.hypot(c - bx, r - by) / br), 0) + rnd() * 0.25;
                on = v > 0.55;
            }
            remain[r * cols + c] = on ? 1 : 0;
        }
    }
    const initial = remain.reduce((a, v) => a + v, 0);
    const canvas = document.createElement('canvas');
    canvas.width = cols * PX;
    canvas.height = rows * PX;
    const g = canvas.getContext('2d');
    const [cr, cg, cb] = _def.color;
    for (let r = 0; r < rows; r++)
    {
        for (let c = 0; c < cols; c++)
        {
            if (!remain[r * cols + c])
            {
                continue;
            }
            // 칸을 옅게 채워 이웃 칸과 이어진 층으로 보이게 하고, 그 위에 알갱이를 뿌린다
            g.fillStyle = `rgba(${cr},${cg},${cb},${0.45 + rnd() * 0.15})`;
            g.fillRect(c * PX, r * PX, PX, PX);
            for (let k = 0; k < 6; k++)
            {
                const j = rnd() * 50 - 25;
                g.fillStyle = `rgba(${cr + j},${cg + j},${cb + j},${0.55 + rnd() * 0.4})`;
                // 점은 자기 칸 안에만 그린다(지운 칸 이웃에 잔상이 남지 않게: 표시와 판정이 같은 값)
                const sz = 1 + rnd() * 2.5;
                g.fillRect(c * PX + rnd() * (PX - sz), r * PX + rnd() * (PX - sz), sz, sz);
            }
        }
    }
    const tex = new THREE.CanvasTexture(canvas);
    tex.colorSpace = THREE.SRGBColorSpace;
    const plane = new THREE.Mesh(new THREE.PlaneGeometry(cols * CELL, rows * CELL), new THREE.MeshStandardMaterial({ map: tex, transparent: true, roughness: 1, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -2 }));
    plane.rotation.x = -Math.PI / 2;
    plane.position.set(x0 + cols * CELL / 2, 0.003, z0 + rows * CELL / 2);
    plane.receiveShadow = true;
    _ctx.scene.add(plane);
    return { ..._def, remain, initial, left: initial, canvas, g, tex };
}

// 선분(a→b)에서 반폭 안에 중심이 드는 칸을 한 번만 차감한다. 이번 획에서 이미 센 칸은 건너뛴다.
function sweepSegment(_dirt, _ax, _az, _bx, _bz, _half, _touched)
{
    const { x0, z0, cols, rows } = _dirt;
    const minC = Math.max(0, Math.floor((Math.min(_ax, _bx) - _half - x0) / CELL));
    const maxC = Math.min(cols - 1, Math.floor((Math.max(_ax, _bx) + _half - x0) / CELL));
    const minR = Math.max(0, Math.floor((Math.min(_az, _bz) - _half - z0) / CELL));
    const maxR = Math.min(rows - 1, Math.floor((Math.max(_az, _bz) + _half - z0) / CELL));
    const dx = _bx - _ax;
    const dz = _bz - _az;
    const len2 = dx * dx + dz * dz || 1e-9;
    let removed = 0;
    for (let r = minR; r <= maxR; r++)
    {
        for (let c = minC; c <= maxC; c++)
        {
            const i = r * cols + c;
            if (_touched.has(i))
            {
                continue;
            }
            const cx = x0 + (c + 0.5) * CELL;
            const cz = z0 + (r + 0.5) * CELL;
            const t = Math.max(0, Math.min(1, ((cx - _ax) * dx + (cz - _az) * dz) / len2));
            const d = Math.hypot(cx - (_ax + t * dx), cz - (_az + t * dz));
            if (d > _half)
            {
                continue;
            }
            _touched.add(i);
            if (_dirt.remain[i] > 0)
            {
                _dirt.remain[i] -= 1;
                if (_dirt.remain[i] === 0)
                {
                    _dirt.g.clearRect(c * PX, r * PX, PX, PX);
                }
                removed++;
            }
        }
    }
    _dirt.left -= removed;
    return removed;
}

// ---------- 공개 진입점 ----------
export function openField(_opt)
{
    const { root, contract, runId, equipment, siteId } = _opt;
    const site = SITES[siteId];
    const $ = _sel => root.querySelector(_sel);
    root.hidden = false;
    root.innerHTML = `
      <canvas class="fcanvas"></canvas>
      <div class="fhud">
        <section class="fgoals"><p class="feyebrow">${contract.id} · ${site.title} · 수락 #${runId}</p><h2>${contract.title}</h2><ul class="fgoal-list"></ul><p class="fsettle">Enter · 정산</p></section>
        <section class="ftools"><ol class="fslots"></ol></section>
        <div class="fcross" aria-hidden="true"></div>
        <p class="fprompt" aria-live="polite"></p>
        <p class="fnote" role="status" aria-live="polite"></p>
        <div class="fstart"><div class="fsheet"><h2>${site.title}</h2><p>${contract.client}: ${_opt.request}</p>
          <dl class="fkeys"><dt>WASD</dt><dd>이동</dd><dt>마우스</dt><dd>시선</dd><dt>좌클릭 유지</dt><dd>쓸기</dd><dt>E</dt><dd>집기 · 수레에 넣기 · 내려놓기</dd><dt>1~3</dt><dd>도구 고르기</dd><dt>Enter</dt><dd>정산</dd><dt>Esc</dt><dd>메뉴</dd></dl>
          <button class="fgo">클릭해서 작업 시작</button></div></div>
        <div class="fpause" hidden><div class="fsheet"><h2>잠시 멈춤</h2><p>현장 진행은 정산하기 전까지 저장되지 않습니다.</p>
          <button class="fresume">계속 작업</button><button class="fabandon">의뢰 포기</button>
          <div class="fconfirm" hidden><p>의뢰를 포기할까요? 이번 현장 진행이 모두 사라지고 금화·작업일은 그대로입니다.</p><button class="fno">취소</button><button class="fyes">포기하고 거점으로</button></div></div></div>
      </div>`;

    const canvas = $('.fcanvas');
    const renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
    renderer.setPixelRatio(Math.min(devicePixelRatio, 1.5));
    renderer.setSize(1600, 1000, false);
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    renderer.outputColorSpace = THREE.SRGBColorSpace;
    renderer.toneMapping = THREE.ACESFilmicToneMapping;

    const scene = new THREE.Scene();
    scene.background = new THREE.Color(0x1a130d);
    scene.fog = new THREE.Fog(0x1a130d, 8, 16);
    const camera = new THREE.PerspectiveCamera(65, 1.6, 0.05, 40);
    scene.add(camera);
    scene.add(new THREE.HemisphereLight(0xf1e2c4, 0x3a2a1c, 0.75));
    const sun = new THREE.DirectionalLight(0xffdcb0, 1.6);
    sun.position.set(-3, 6, 4);
    sun.castShadow = true;
    sun.shadow.mapSize.set(2048, 2048);
    sun.shadow.camera.left = sun.shadow.camera.bottom = -6;
    sun.shadow.camera.right = sun.shadow.camera.top = 6;
    sun.shadow.bias = -0.0005;
    scene.add(sun);
    const lamp = new THREE.PointLight(0xffb36b, 6, 9, 1.6);
    lamp.position.set(0, 2.5, 0);
    scene.add(lamp);

    const ctx = { scene, blockers: [], colliders: [], floor: null };
    site.build(ctx);
    const dirt = makeDirt(ctx, site.dirt);
    const target = Object.fromEntries(contract.targets.map(t => [t.id, t]));

    // 수레(수거 구역)
    const cart = makeCart();
    cart.position.set(site.cart[0], 0, site.cart[1]);
    cart.rotation.y = site.cart[2];
    scene.add(cart);
    cart.traverse(o =>
    {
        if (o.isMesh)
        {
            o.userData.cart = true;
            ctx.blockers.push(o);
        }
    });
    ctx.colliders.push({ minX: site.cart[0] - 0.75, maxX: site.cart[0] + 0.75, minZ: site.cart[1] - 0.75, maxZ: site.cart[1] + 0.75 });

    // 폐기물: 현장 → 운반 중 → 처리 완료. 처리된 ID는 다시 활성화하지 않는다.
    const wastes = site.waste.map((w, i) =>
    {
        const obj = w.kind === 'straw' ? makeStraw() : makeScrap(i);
        obj.position.set(w.pos[0], 0, w.pos[1]);
        obj.traverse(o =>
        {
            if (o.isMesh)
            {
                o.castShadow = true;
                o.userData.waste = w.id;
            }
        });
        scene.add(obj);
        return { ...w, obj, state: 'field' };
    });
    const doneCount = {};

    // ---------- 손에 든 도구 ----------
    const slots = equipment.slice(0, 3);
    let active = Math.max(0, slots.findIndex(id => SWEEP_TOOLS.has(id)));
    const hand = new THREE.Group();
    camera.add(hand);
    const toolModels = {};
    const loader = new GLTFLoader().setMeshoptDecoder(MeshoptDecoder);
    for (const id of slots)
    {
        loader.load(`models/${id}.glb`, gltf =>
        {
            const m = gltf.scene;
            const box = new THREE.Box3().setFromObject(m);
            const size = box.getSize(new THREE.Vector3());
            m.scale.setScalar((TOOL_LENGTH[id] ?? 0.4) / Math.max(size.x, size.y, size.z));
            const holder = new THREE.Group();
            holder.add(m);
            pose(id, holder);
            toolModels[id] = holder;
            hand.add(holder);
            showTool();
        }, undefined, () =>
        {
            // 모델을 못 읽으면 막대 모양으로 대신한다
            const holder = new THREE.Group();
            const stick = new THREE.Mesh(new THREE.CylinderGeometry(0.015, 0.015, 1.2), mat(null, 0x7a5532));
            stick.position.y = 0.6;
            holder.add(stick);
            toolModels[id] = holder;
            hand.add(holder);
            showTool();
        });
    }
    let carried = null;

    // 쥐는 자세: 빗자루는 솔(모델 원점)을 앞쪽 바닥에, 자루 끝을 화면 오른쪽 아래 손 쪽으로 둔다. 그 밖의 도구는 손 앞에 작게 든다.
    function pose(_id, _holder)
    {
        if (SWEEP_TOOLS.has(_id))
        {
            const bristle = new THREE.Vector3(0.1, -0.72, -1.55);
            const grip = new THREE.Vector3(0.55, -0.5, -0.3);
            _holder.position.copy(bristle);
            _holder.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), grip.sub(bristle).normalize());
        }
        else
        {
            _holder.position.set(0.36, -0.42, -0.7);
            _holder.rotation.set(0.3, 0.4, 0.2);
        }
    }

    function showTool()
    {
        for (const [id, h] of Object.entries(toolModels))
        {
            h.visible = !carried && id === slots[active];
        }
    }

    // ---------- 상태 ----------
    const player = { x: site.start[0], z: site.start[1], yaw: site.start[2], pitch: -0.35 };
    const keys = new Set();
    let mouseDown = false;
    let stroke = null;
    let running = false;
    let closed = false;
    let lastNote = 0;
    let swing = 0;
    const ray = new THREE.Raycaster();
    const particles = [];

    function note(_text, _bad = false)
    {
        const n = $('.fnote');
        n.textContent = _text;
        n.classList.toggle('bad', _bad);
        n.classList.add('show');
        clearTimeout(note.t);
        note.t = setTimeout(() => n.classList.remove('show'), 2200);
    }

    // 목표 진척: 표면은 요구량 × 제거 비율(잔여 0이면 정확히 요구량), 폐기물은 처리한 고유 개수
    function progressOf(_id)
    {
        if (_id === dirt.target)
        {
            const t = target[_id];
            return dirt.left === 0 ? t.amount : t.amount * (dirt.initial - dirt.left) / dirt.initial;
        }
        return doneCount[_id] ?? 0;
    }

    function renderGoals()
    {
        const list = contract.targets.map(t =>
        {
            const v = progressOf(t.id);
            const done = v >= t.amount;
            const unit = t.kind === 'SurfaceDirt' ? '단위' : '개';
            const shown = t.kind === 'SurfaceDirt' ? (Math.floor(v * 10) / 10).toFixed(1) : String(v);
            return `<li class="${done ? 'done' : ''}"><span>${t.label}${t.required ? '' : ' (추가)'}</span><b>${shown} / ${t.amount}${unit}</b><i style="width:${Math.min(100, v / t.amount * 100)}%"></i></li>`;
        });
        $('.fgoal-list').innerHTML = list.join('');
        const ready = contract.targets.every(t => !t.required || progressOf(t.id) >= t.amount);
        $('.fsettle').classList.toggle('ready', ready);
        $('.fsettle').textContent = ready ? 'Enter · 정산 가능' : 'Enter · 필수 목표가 남았습니다';
    }

    function renderSlots()
    {
        $('.fslots').innerHTML = [0, 1, 2].map(i =>
        {
            const id = slots[i];
            return `<li class="${i === active ? 'on' : ''}${id ? '' : ' empty'}"><kbd>${i + 1}</kbd>${id ? `<img src="mockup/thumbs/${id}.webp" alt=""><span>${ITEMS[id].name}</span>` : '<span>빈 칸</span>'}</li>`;
        }).join('');
    }

    function report(_id)
    {
        _opt.onProgress(_id, progressOf(_id));
        renderGoals();
    }

    // ---------- 조준 ----------
    function aim(_far)
    {
        // 방금 옮긴 물체(내려놓은 짚 등)도 같은 프레임 안에서 조준되도록 위치를 먼저 갱신한다
        scene.updateMatrixWorld();
        ray.setFromCamera(new THREE.Vector2(0, 0), camera);
        ray.far = _far;
        const hits = ray.intersectObjects([ctx.floor, ...ctx.blockers, ...wastes.filter(w => w.state === 'field').map(w => w.obj)], true);
        return hits[0] ?? null;
    }

    function wasteOf(_hit)
    {
        let o = _hit?.object;
        while (o && !o.userData.waste)
        {
            o = o.parent;
        }
        return o ? wastes.find(w => w.id === o.userData.waste) : null;
    }

    function updatePrompt()
    {
        const p = $('.fprompt');
        const hit = aim(REACH_HAND);
        if (carried)
        {
            if (hit?.object.userData.cart)
            {
                p.textContent = `E · ${carried.kind === 'straw' ? '짚' : '목재 조각'}을 수레에 넣기`;
            }
            else if (hit?.object === ctx.floor)
            {
                p.textContent = 'E · 내려놓기 (수레가 아니면 처리되지 않음)';
            }
            else
            {
                p.textContent = '들고 있음 · 수레를 조준하세요';
            }
            return;
        }
        const w = wasteOf(hit);
        if (w)
        {
            p.textContent = `E · ${w.kind === 'straw' ? '짚' : '목재 조각'} 집기`;
            return;
        }
        const tool = slots[active];
        p.textContent = SWEEP_TOOLS.has(tool) ? `좌클릭 유지 · ${ITEMS[tool].name}로 쓸기` : '';
    }

    function interact()
    {
        const hit = aim(REACH_HAND);
        if (carried)
        {
            if (hit?.object.userData.cart)
            {
                carried.state = 'done';
                hand.remove(carried.obj);
                doneCount[carried.target] = (doneCount[carried.target] ?? 0) + 1;
                note(`${carried.kind === 'straw' ? '짚' : '목재 조각'}을 수레에 넣었습니다`);
                const id = carried.target;
                carried = null;
                showTool();
                report(id);
                return;
            }
            if (hit?.object === ctx.floor)
            {
                // 수거 구역 밖에 내려놓으면 현장 상태로 돌아간다
                hand.remove(carried.obj);
                scene.add(carried.obj);
                carried.obj.position.set(hit.point.x, 0, hit.point.z);
                carried.obj.rotation.set(0, 0, 0);
                carried.obj.scale.setScalar(1);
                carried.state = 'field';
                note('내려놓았습니다 · 수레에 넣어야 처리됩니다');
                carried = null;
                showTool();
                return;
            }
            note('여기에는 내려놓을 수 없습니다', true);
            return;
        }
        const w = wasteOf(hit);
        if (w)
        {
            w.state = 'carry';
            scene.remove(w.obj);
            hand.add(w.obj);
            w.obj.position.set(0.05, -0.32, -0.6);
            w.obj.rotation.set(0.2, 0.3, 0);
            carried = w;
            showTool();
            stroke = null;
        }
    }

    // 좌클릭 유지: 직전 유효점과 현재 점 사이를 도구 폭의 1/4 간격으로 보간해 쓴다
    function sweep()
    {
        const tool = slots[active];
        if (carried || !SWEEP_TOOLS.has(tool))
        {
            stroke = null;
            return;
        }
        const hit = aim(REACH_TOOL);
        if (!hit || hit.object !== ctx.floor)
        {
            // 벽·물건에 가리거나 범위 밖이면 획을 끊는다
            stroke = null;
            return;
        }
        const half = TOOL_WIDTH[tool] / 2;
        const p = hit.point;
        if (!stroke)
        {
            stroke = { x: p.x, z: p.z, touched: new Set() };
        }
        const dist = Math.hypot(p.x - stroke.x, p.z - stroke.z);
        const steps = Math.max(1, Math.ceil(dist / (TOOL_WIDTH[tool] / 4)));
        let removed = 0;
        let px = stroke.x;
        let pz = stroke.z;
        for (let s = 1; s <= steps; s++)
        {
            const nx = stroke.x + (p.x - stroke.x) * s / steps;
            const nz = stroke.z + (p.z - stroke.z) * s / steps;
            removed += sweepSegment(dirt, px, pz, nx, nz, half, stroke.touched);
            px = nx;
            pz = nz;
        }
        stroke.x = p.x;
        stroke.z = p.z;
        if (removed > 0)
        {
            dirt.tex.needsUpdate = true;
            puff(p, removed);
            report(dirt.target);
        }
        else if (dist > 0.05 && performance.now() - lastNote > 2500)
        {
            // 제거량 0: 진척·입자 없이 안내만 한다
            lastNote = performance.now();
            const inside = p.x >= dirt.x0 && p.x <= dirt.x0 + dirt.cols * CELL && p.z >= dirt.z0 && p.z <= dirt.z0 + dirt.rows * CELL;
            note(inside || dirt.left === 0 ? '이미 깨끗한 바닥입니다' : '여기는 청소 구역이 아닙니다');
        }
    }

    const puffGeo = new THREE.SphereGeometry(0.008, 4, 4);
    const puffMat = new THREE.MeshStandardMaterial({ color: new THREE.Color(`rgb(${dirt.color.join(',')})`), transparent: true, roughness: 1 });
    function puff(_p, _n)
    {
        for (let i = 0; i < Math.min(6, 1 + Math.floor(_n / 4)); i++)
        {
            const m = new THREE.Mesh(puffGeo, puffMat.clone());
            m.position.set(_p.x + (Math.random() - 0.5) * 0.4, 0.02, _p.z + (Math.random() - 0.5) * 0.4);
            m.userData.v = new THREE.Vector3((Math.random() - 0.5) * 0.6, 0.4 + Math.random() * 0.6, (Math.random() - 0.5) * 0.6);
            m.userData.life = 0.7;
            scene.add(m);
            particles.push(m);
        }
    }

    // ---------- 이동: 수평 입력 길이 최대 1, 장애물은 원-직사각형 밀어내기 ----------
    function move(_dt)
    {
        let fx = 0;
        let fz = 0;
        if (keys.has('KeyW'))
        {
            fz -= 1;
        }
        if (keys.has('KeyS'))
        {
            fz += 1;
        }
        if (keys.has('KeyA'))
        {
            fx -= 1;
        }
        if (keys.has('KeyD'))
        {
            fx += 1;
        }
        const len = Math.hypot(fx, fz);
        if (len > 0)
        {
            fx /= len;
            fz /= len;
            const speed = carried ? SPEED_CARRY : SPEED_WALK;
            const s = Math.sin(player.yaw);
            const c = Math.cos(player.yaw);
            player.x += (fx * c + fz * s) * speed * _dt;
            player.z += (-fx * s + fz * c) * speed * _dt;
        }
        const [w, d] = site.size;
        player.x = Math.max(-w / 2 + RADIUS, Math.min(w / 2 - RADIUS, player.x));
        player.z = Math.max(-d / 2 + RADIUS, Math.min(d / 2 - RADIUS, player.z));
        for (const b of ctx.colliders)
        {
            const nx = Math.max(b.minX, Math.min(b.maxX, player.x));
            const nz = Math.max(b.minZ, Math.min(b.maxZ, player.z));
            const dx = player.x - nx;
            const dz = player.z - nz;
            const dist = Math.hypot(dx, dz);
            if (dist < RADIUS)
            {
                if (dist > 1e-6)
                {
                    player.x = nx + dx / dist * RADIUS;
                    player.z = nz + dz / dist * RADIUS;
                }
                else
                {
                    player.z = b.maxZ + RADIUS;
                }
            }
        }
    }

    // ---------- 입력 ----------
    const onMouseMove = _e =>
    {
        if (!running)
        {
            return;
        }
        player.yaw -= _e.movementX * 0.0022;
        player.pitch = Math.max(-PITCH_LIMIT, Math.min(PITCH_LIMIT, player.pitch - _e.movementY * 0.0022));
    };
    const onMouseDown = _e =>
    {
        if (running && _e.button === 0)
        {
            mouseDown = true;
        }
    };
    const onMouseUp = _e =>
    {
        if (_e.button === 0)
        {
            mouseDown = false;
            stroke = null;
        }
    };
    const onKeyDown = _e =>
    {
        if (!running)
        {
            return;
        }
        if (['KeyW', 'KeyA', 'KeyS', 'KeyD'].includes(_e.code))
        {
            keys.add(_e.code);
        }
        else if (_e.code === 'KeyE' && !_e.repeat)
        {
            interact();
        }
        else if (/^Digit[123]$/.test(_e.code))
        {
            const i = Number(_e.code.slice(-1)) - 1;
            // 빈 칸은 무시하고, 운반 중에는 도구를 바꾸지 않는다
            if (slots[i] && !carried)
            {
                active = i;
                stroke = null;
                showTool();
                renderSlots();
            }
        }
        else if (_e.code === 'Enter' || _e.code === 'NumpadEnter')
        {
            requestSettle();
        }
    };
    const onKeyUp = _e => keys.delete(_e.code);
    const onLockChange = () =>
    {
        const locked = document.pointerLockElement === canvas;
        if (locked)
        {
            running = true;
            $('.fstart').hidden = true;
            $('.fpause').hidden = true;
        }
        else if (!closed)
        {
            // 메뉴·포커스 상실: 이동·작업 중단, 직전 접촉점 해제. 운반물은 유지
            running = false;
            mouseDown = false;
            stroke = null;
            keys.clear();
            if ($('.fstart').hidden)
            {
                $('.fpause').hidden = false;
                $('.fconfirm').hidden = true;
                $('.fresume').focus();
            }
        }
    };

    function lock()
    {
        canvas.requestPointerLock?.();
        // 포인터 잠금을 지원하지 않는 환경(자동 검사 등)에서도 작업은 시작한다
        setTimeout(() =>
        {
            if (document.pointerLockElement !== canvas && !closed)
            {
                running = true;
                $('.fstart').hidden = true;
                $('.fpause').hidden = true;
            }
        }, 150);
    }

    function requestSettle()
    {
        const missing = contract.targets.filter(t => t.required && progressOf(t.id) < t.amount);
        if (missing.length > 0)
        {
            note(`남은 목표: ${missing.map(t => `${t.label} ${t.kind === 'SurfaceDirt' ? (Math.floor(progressOf(t.id) * 10) / 10).toFixed(1) : progressOf(t.id)}/${t.amount}`).join(', ')}`, true);
            return;
        }
        if (carried)
        {
            note('들고 있는 물건을 먼저 수레에 넣거나 내려놓으세요', true);
            return;
        }
        close();
        _opt.onSettle();
    }

    root.addEventListener('mousedown', onMouseDown);
    document.addEventListener('mouseup', onMouseUp);
    document.addEventListener('mousemove', onMouseMove);
    document.addEventListener('keydown', onKeyDown);
    document.addEventListener('keyup', onKeyUp);
    document.addEventListener('pointerlockchange', onLockChange);
    $('.fgo').addEventListener('click', lock);
    $('.fresume').addEventListener('click', lock);
    $('.fabandon').addEventListener('click', () =>
    {
        $('.fconfirm').hidden = false;
        $('.fno').focus();
    });
    $('.fno').addEventListener('click', () => ($('.fconfirm').hidden = true));
    $('.fyes').addEventListener('click', () =>
    {
        close();
        _opt.onAbandon();
    });

    // ---------- 루프 ----------
    let last = performance.now();
    function frame(_now)
    {
        if (closed)
        {
            return;
        }
        const dt = Math.min(0.05, (_now - last) / 1000);
        last = _now;
        if (running)
        {
            move(dt);
            if (mouseDown)
            {
                sweep();
            }
        }
        camera.position.set(player.x, EYE, player.z);
        camera.rotation.set(player.pitch, player.yaw, 0, 'YXZ');
        // 쓸 때 도구가 좌우로 흔들린다(판정은 화면 중앙 조준점 기준이 먼저다)
        swing = mouseDown && running && !carried ? swing + dt * 9 : swing * 0.85;
        hand.position.set(Math.sin(swing) * 0.14, Math.abs(Math.sin(swing)) * 0.02, 0);
        hand.rotation.set(0, Math.sin(swing) * 0.08, 0);
        for (let i = particles.length - 1; i >= 0; i--)
        {
            const m = particles[i];
            m.userData.life -= dt;
            m.userData.v.y -= 2.5 * dt;
            m.position.addScaledVector(m.userData.v, dt);
            m.material.opacity = Math.max(0, m.userData.life / 0.7);
            if (m.userData.life <= 0)
            {
                scene.remove(m);
                particles.splice(i, 1);
            }
        }
        if (running)
        {
            updatePrompt();
        }
        renderer.render(scene, camera);
        requestAnimationFrame(frame);
    }

    function close()
    {
        if (closed)
        {
            return;
        }
        closed = true;
        if (document.pointerLockElement === canvas)
        {
            document.exitPointerLock();
        }
        root.removeEventListener('mousedown', onMouseDown);
        document.removeEventListener('mouseup', onMouseUp);
        document.removeEventListener('mousemove', onMouseMove);
        document.removeEventListener('keydown', onKeyDown);
        document.removeEventListener('keyup', onKeyUp);
        document.removeEventListener('pointerlockchange', onLockChange);
        renderer.dispose();
        root.hidden = true;
        root.innerHTML = '';
    }

    renderGoals();
    renderSlots();
    requestAnimationFrame(frame);
    $('.fgo').focus();

    // 자동 검사용 조작 손잡이(화면에는 쓰이지 않는다)
    return {
        close,
        debug: {
            player, dirt, wastes, site,
            aimAt(_x, _z, _y = 0) { player.yaw = Math.atan2(-(_x - player.x), -(_z - player.z)); player.pitch = Math.atan2(_y - EYE, Math.hypot(_x - player.x, _z - player.z)); camera.position.set(player.x, EYE, player.z); camera.rotation.set(player.pitch, player.yaw, 0, 'YXZ'); camera.updateMatrixWorld(true); },
            goTo(_x, _z) { player.x = _x; player.z = _z; },
            sweepNow() { const was = running; running = true; sweep(); running = was; },
            endStroke() { stroke = null; },
            interact,
            requestSettle,
            progress: progressOf,
            start: () => { running = true; $('.fstart').hidden = true; },
        },
    };
}

export const FIELD_SITES = { 'ST-01': 'ST', 'WS-01': 'WS' };
