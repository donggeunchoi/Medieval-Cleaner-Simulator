// VARCO로 생성한 상점 품목 GLB를 나무 바닥 위에 진열하고 실시간 그림자로 비춘다.
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { MeshoptDecoder } from 'three/addons/libs/meshopt_decoder.module.js';
import { ITEMS } from './data.js';

{
    // 줄별 진열 순서와 실제 크기(가장 긴 변, m). 0.7m 미만은 나무 받침대 위에 올린다.
    const ROWS = [
        { z: -3.2, ids: ['BR-01', 'BR-02', 'RK-01', 'LT-01', 'GR-01', 'SH-01'] },
        { z: -0.4, ids: ['CT-01', 'HB-01', 'SB-01', 'CL-01', 'VASE'] },
        { z: 3.0, ids: ['BED', 'TABLE', 'CHAIR', 'CHEST', 'CART'] },
    ];
    const SIZE = { 'BR-01': 1.4, 'BR-02': 1.5, 'CT-01': 0.45, 'RK-01': 1.6, 'HB-01': 0.28, 'SB-01': 0.22, 'GR-01': 0.5, 'SH-01': 0.6, 'LT-01': 2.1, 'CL-01': 0.26, CART: 3.4, BED: 2.1, TABLE: 1.2, CHAIR: 1.1, CHEST: 1.0, VASE: 0.36 };
    const GAP = 0.7;
    const PLINTH_H = 0.45;
    const PLINTH_LIMIT = 0.7;
    const ORDER = ROWS.flatMap(r => r.ids);

    const $ = _id => document.getElementById(_id);
    const canvas = $('view');
    const stage = $('stage');

    const renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
    renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = 1.05;
    renderer.outputColorSpace = THREE.SRGBColorSpace;

    const scene = new THREE.Scene();
    scene.background = new THREE.Color('#2b2722');
    scene.fog = new THREE.Fog('#2b2722', 14, 30);

    const camera = new THREE.PerspectiveCamera(40, 1, 0.05, 100);
    camera.position.set(0, 7.5, 11);
    const controls = new OrbitControls(camera, canvas);
    controls.enableDamping = true;
    controls.maxPolarAngle = Math.PI * 0.49;
    controls.minDistance = 0.4;
    controls.maxDistance = 22;
    controls.target.set(0, 0.4, 0);

    // 조명: 하늘·바닥 반사광 + 창으로 드는 따뜻한 해 (그림자 담당)
    scene.add(new THREE.HemisphereLight('#f1e6d2', '#3a2c1e', 0.9));
    const sun = new THREE.DirectionalLight('#ffe2b8', 2.6);
    sun.position.set(-7, 11, 6);
    sun.castShadow = true;
    sun.shadow.mapSize.set(2048, 2048);
    sun.shadow.camera.left = -10;
    sun.shadow.camera.right = 10;
    sun.shadow.camera.top = 9;
    sun.shadow.camera.bottom = -9;
    sun.shadow.camera.near = 1;
    sun.shadow.camera.far = 40;
    sun.shadow.bias = -0.0004;
    sun.shadow.normalBias = 0.02;
    scene.add(sun);
    const fill = new THREE.DirectionalLight('#9fb6d6', 0.35);
    fill.position.set(6, 5, -6);
    scene.add(fill);

    // 나무 마룻바닥: 캔버스로 판자 무늬를 그려 반복한다
    function plankTexture()
    {
        const c = document.createElement('canvas');
        c.width = 512;
        c.height = 512;
        const g = c.getContext('2d');
        const tones = ['#6b4a2f', '#755235', '#5f4129', '#7a5839', '#684730'];
        const plank = 64;
        for (let i = 0; i < 512 / plank; i++)
        {
            g.fillStyle = tones[i % tones.length];
            g.fillRect(0, i * plank, 512, plank);
            for (let k = 0; k < 40; k++)
            {
                g.strokeStyle = `rgba(30,18,8,${0.05 + Math.random() * 0.08})`;
                g.beginPath();
                const y = i * plank + Math.random() * plank;
                g.moveTo(0, y);
                g.bezierCurveTo(170, y + Math.random() * 6 - 3, 340, y + Math.random() * 6 - 3, 512, y);
                g.stroke();
            }
            g.fillStyle = 'rgba(20,12,6,.55)';
            g.fillRect(0, i * plank, 512, 2);
            const seam = (i * 197) % 512;
            g.fillRect(seam, i * plank, 2, plank);
        }
        const tex = new THREE.CanvasTexture(c);
        tex.wrapS = THREE.RepeatWrapping;
        tex.wrapT = THREE.RepeatWrapping;
        tex.repeat.set(8, 8);
        tex.colorSpace = THREE.SRGBColorSpace;
        tex.anisotropy = 8;
        return tex;
    }

    const floor = new THREE.Mesh(new THREE.PlaneGeometry(40, 40), new THREE.MeshStandardMaterial({ map: plankTexture(), roughness: 0.85 }));
    floor.rotation.x = -Math.PI / 2;
    floor.receiveShadow = true;
    scene.add(floor);

    const plinthMat = new THREE.MeshStandardMaterial({ color: '#8a6440', roughness: 0.8 });

    // 각 품목의 진열 위치 계산 (줄 가운데 정렬)
    const slots = {};
    for (const row of ROWS)
    {
        const width = row.ids.reduce((a, id) => a + SIZE[id], 0) + GAP * (row.ids.length - 1);
        let x = -width / 2;
        for (const id of row.ids)
        {
            slots[id] = { x: x + SIZE[id] / 2, z: row.z, lift: SIZE[id] < PLINTH_LIMIT ? PLINTH_H : 0 };
            x += SIZE[id] + GAP;
            if (slots[id].lift)
            {
                const box = new THREE.Mesh(new THREE.BoxGeometry(SIZE[id] + 0.25, PLINTH_H, SIZE[id] + 0.25), plinthMat);
                box.position.set(slots[id].x, PLINTH_H / 2, row.z);
                box.castShadow = true;
                box.receiveShadow = true;
                scene.add(box);
            }
        }
    }

    // ---------- 목록 ----------
    const state = {};
    const list = $('list');
    list.innerHTML = ORDER.map(id => `<li><button data-id="${id}" aria-pressed="false"><span>${ITEMS[id].name} <small>${id}</small></span><span class="st" id="st-${id}">불러오는 중</span></button></li>`).join('');

    // ---------- 모델 불러오기 ----------
    // 모델은 gltf-transform으로 텍스처 1K WebP, 메시 meshopt 압축을 적용해 두었다.
    const loader = new GLTFLoader().setMeshoptDecoder(MeshoptDecoder);
    let loaded = 0;
    let failed = 0;

    function place(_id, _root)
    {
        const box = new THREE.Box3().setFromObject(_root);
        const size = box.getSize(new THREE.Vector3());
        const scale = SIZE[_id] / Math.max(size.x, size.y, size.z);
        _root.scale.setScalar(scale);
        const fitted = new THREE.Box3().setFromObject(_root);
        const center = fitted.getCenter(new THREE.Vector3());
        const slot = slots[_id];
        _root.position.x += slot.x - center.x;
        _root.position.z += slot.z - center.z;
        _root.position.y += slot.lift - fitted.min.y;
        _root.traverse(o =>
        {
            if (o.isMesh)
            {
                o.castShadow = true;
                o.receiveShadow = true;
            }
        });
        scene.add(_root);
        state[_id] = { root: _root, box: new THREE.Box3().setFromObject(_root) };
    }

    function progress()
    {
        $('load').textContent = `3D 모델을 불러오는 중… ${loaded + failed} / ${ORDER.length}`;
        if (loaded + failed === ORDER.length)
        {
            $('load').remove();
        }
    }

    for (const id of ORDER)
    {
        loader.load(`models/${id}.glb`, gltf =>
        {
            place(id, gltf.scene);
            loaded += 1;
            $(`st-${id}`).textContent = ITEMS[id].price ? `${ITEMS[id].price}금화` : '시작 지급';
            progress();
        }, undefined, () =>
        {
            failed += 1;
            $(`st-${id}`).textContent = '모델 없음';
            progress();
        });
    }

    // ---------- 카메라 이동 ----------
    const fly = { from: null, to: null, t: 1 };
    const HOME = { pos: new THREE.Vector3(0, 7.5, 11), target: new THREE.Vector3(0, 0.4, 0) };

    function flyTo(_pos, _target)
    {
        fly.from = { pos: camera.position.clone(), target: controls.target.clone() };
        fly.to = { pos: _pos, target: _target };
        fly.t = matchMedia('(prefers-reduced-motion: reduce)').matches ? 0.999 : 0;
    }

    function focus(_id)
    {
        for (const b of list.querySelectorAll('button'))
        {
            b.setAttribute('aria-pressed', String(b.dataset.id === _id));
        }
        const item = ITEMS[_id];
        $('info').innerHTML = `<p>${_id} · ${{ equipment: '장비', consumable: '소모품', upgrade: '확장', furniture: '가구' }[item.kind]}</p><h2>${item.name}</h2><span class="price">${item.price ? `${item.price}금화` : '시작 지급'}</span><p>${item.effect}</p>`;
        const s = state[_id];
        if (!s)
        {
            return;
        }
        const center = s.box.getCenter(new THREE.Vector3());
        const dist = SIZE[_id] * 1.9 + 0.5;
        flyTo(new THREE.Vector3(center.x - dist * 0.55, center.y + dist * 0.6, center.z + dist * 0.85), center);
    }

    list.addEventListener('click', _e =>
    {
        const b = _e.target.closest('button');
        if (b)
        {
            focus(b.dataset.id);
        }
    });
    $('all').addEventListener('click', () =>
    {
        for (const b of list.querySelectorAll('button'))
        {
            b.setAttribute('aria-pressed', 'false');
        }
        $('info').innerHTML = '<h2>전체 진열</h2><p>목록에서 품목을 고르면 가까이 다가갑니다.</p>';
        flyTo(HOME.pos.clone(), HOME.target.clone());
    });
    $('spin').addEventListener('click', _e =>
    {
        controls.autoRotate = !controls.autoRotate;
        _e.currentTarget.setAttribute('aria-pressed', String(controls.autoRotate));
    });
    $('shadow').addEventListener('click', _e =>
    {
        sun.castShadow = !sun.castShadow;
        _e.currentTarget.setAttribute('aria-pressed', String(sun.castShadow));
    });

    // ---------- 그리기 ----------
    const resizer = new ResizeObserver(() =>
    {
        const w = stage.clientWidth;
        const h = stage.clientHeight;
        renderer.setSize(w, h, false);
        camera.aspect = w / Math.max(h, 1);
        camera.updateProjectionMatrix();
    });
    resizer.observe(stage);

    const ease = _t => 1 - (1 - _t) ** 3;
    renderer.setAnimationLoop(() =>
    {
        if (fly.t < 1)
        {
            fly.t = Math.min(1, fly.t + 0.025);
            const k = ease(fly.t);
            camera.position.lerpVectors(fly.from.pos, fly.to.pos, k);
            controls.target.lerpVectors(fly.from.target, fly.to.target, k);
        }
        controls.update();
        renderer.render(scene, camera);
    });
}
