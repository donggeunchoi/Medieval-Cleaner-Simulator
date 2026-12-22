// ECO-01 경제 정의 데이터. 원본은 features/systems.md의 P1 계약 원장·상점과 보관·DEMO-DATA다.
// 값은 시제품 검수값이며 플레이 테스트 후 이 파일에서만 조정한다.

export const RULES = {
    taxPeriodDays: 7,
    monthDays: 28,
    rentRate: 0.10,
    carrySlots: 3,
    cartSlots: 3,
    depotSlots: [6, 12],
    homeCells: [4, 8],
    cleanerStack: 5,
    taxByTier: [20, 40],
    tierNames: ['초기 작은 집', '확장된 집'],
};

export const REGIONS = {
    village: { name: '작은 마을', minRep: 0, depot: false },
    city: { name: '대도시', minRep: 5, depot: false },
    manor: { name: '귀족 저택', minRep: 25, depot: true },
    battlefield: { name: '전쟁 후 현장', minRep: 35, depot: false },
    palace: { name: '왕궁', minRep: 50, depot: true },
};

// 등급 조건은 지역 조건과 별도 열로 관리한다. IV 등급은 왕궁 조건과 같다.
export const GRADES = {
    1: { name: 'I', minRep: 0, depot: false },
    2: { name: 'II', minRep: 0, depot: false },
    3: { name: 'III', minRep: 0, depot: false },
    4: { name: 'IV', minRep: 50, depot: true },
};

// kind: equipment(종류당 보관 1칸) · consumable(한 칸에 최대 묶음) · upgrade(1회, 칸 없음) · furniture(가구함, 장비 한도 무관)
export const ITEMS = {
    'BR-01': { name: '기본 빗자루', price: 0, kind: 'equipment', starter: true, effect: '좁은 통로·작은 면적 접근, 유효 폭 0.5m' },
    'CT-01': { name: '천', price: 0, kind: 'equipment', starter: true, effect: '가구·창틀·금속 장식 닦기' },
    'BR-02': { name: '넓은 빗자루', price: 60, kind: 'equipment', effect: '유효 폭 1m, 좁은 구역 접근 제한' },
    'RK-01': { name: '갈퀴', price: 30, kind: 'equipment', effect: '낙엽 한 묶음 수거' },
    'HB-01': { name: '말 전용 솔', price: 40, kind: 'equipment', effect: '말의 지정 부위 오염 제거' },
    'SB-01': { name: '작은 솔', price: 25, kind: 'equipment', effect: '화분 외벽·석재 얼룩' },
    'GR-01': { name: '잔디 도구', price: 65, kind: 'equipment', effect: '잔디 높이·가장자리 정돈' },
    'SH-01': { name: '전정가위', price: 75, kind: 'equipment', effect: '돌출 가지·관목 수형 다듬기' },
    'LT-01': { name: '들것', price: 90, kind: 'equipment', effect: '전사자 이송·인계' },
    'CL-01': { name: '세정제', price: 10, kind: 'consumable', effect: '석재 얼룩 1회분, 한 칸 최대 5회분' },
    CART: { name: '말과 마차', price: 180, kind: 'upgrade', effect: '현장 적재 +3칸' },
    DEPOT: { name: '거점 확장', price: 200, kind: 'upgrade', effect: '장비 보관 6 → 12칸' },
    HOME: { name: '주택 확장', price: 240, kind: 'upgrade', effect: '배치 영역 확대, 주기 세액 20 → 40' },
    BED: { name: '침대', price: 70, kind: 'furniture', effect: '생활 가구' },
    TABLE: { name: '탁자', price: 45, kind: 'furniture', effect: '생활 가구' },
    CHAIR: { name: '의자', price: 20, kind: 'furniture', effect: '생활 가구' },
    CHEST: { name: '수납장', price: 50, kind: 'furniture', effect: '생활 가구' },
    VASE: { name: '장식', price: 15, kind: 'furniture', effect: '장식품' },
};

const t = (_id, _label, _kind, _amount, _bonus) => ({ id: _id, label: _label, kind: _kind, amount: _amount, required: !_bonus, bonusGold: _bonus ? _bonus[0] : 0, bonusRep: _bonus ? _bonus[1] : 0 });

// tools: 그룹 간 모두 충족, 그룹 안 하나 이상 충족
export const CONTRACTS = [
    {
        id: 'HM-01', title: '가정집 생활 청소', client: '마을 주민', region: 'village', grade: 1, minRep: 0, gold: 100, rep: 5,
        tools: [['BR-01'], ['CT-01']],
        targets: [t('soil', '바닥 흙', 'SurfaceDirt', 10), t('desk', '가구 먼지', 'SurfaceDirt', 5), t('trash', '쓰레기', 'Waste', 2), t('sill', '창틀 먼지', 'SurfaceDirt', 2, [10, 1])],
    },
    {
        id: 'ST-01', title: '마구간 통로 정리', client: '마구간지기', region: 'village', grade: 1, minRep: 0, gold: 100, rep: 5,
        tools: [['BR-01']],
        targets: [t('soil', '흙', 'SurfaceDirt', 10), t('straw', '짚', 'Waste', 1)],
    },
    {
        id: 'WS-01', title: '목공방 개점 준비', client: '목공 장인', region: 'city', grade: 2, minRep: 5, gold: 150, rep: 8,
        tools: [['BR-01', 'BR-02']],
        targets: [t('dust', '톱밥', 'SurfaceDirt', 20), t('scrap', '목재 조각', 'Waste', 2)],
    },
    {
        id: 'YD-01', title: '상인 마당 정리', client: '상인', region: 'village', grade: 1, minRep: 5, gold: 130, rep: 6,
        tools: [['RK-01'], ['BR-01']],
        targets: [t('leaf', '낙엽', 'Waste', 3), t('weed', '잡초', 'Weeding', 4), t('soil', '흙', 'SurfaceDirt', 10)],
    },
    {
        id: 'HR-01', title: '말 털 관리', client: '마구간지기', region: 'village', grade: 1, minRep: 5, gold: 120, rep: 6,
        tools: [['HB-01']],
        targets: [t('body', '말 몸통', 'Grooming', 10), t('leg', '다리', 'Grooming', 5), t('mane', '갈기', 'Grooming', 5)],
    },
    {
        id: 'GD-01', title: '정원 화분 관리', client: '정원사', region: 'village', grade: 2, minRep: 10, gold: 140, rep: 7,
        tools: [['SB-01']],
        targets: [t('pot', '화분 외벽', 'SurfaceDirt', 6), t('dry', '마른 잎', 'Weeding', 3), t('planter', '화분 정렬', 'Arrangement', 2)],
    },
    {
        id: 'PB-01', title: '마을 광장 미화', client: '집사', region: 'village', grade: 2, minRep: 15, gold: 190, rep: 9,
        tools: [['SB-01']],
        targets: [t('stain', '석재 얼룩', 'SurfaceDirt', 20), t('trash', '쓰레기', 'Waste', 5), t('planter', '화분 정렬', 'Arrangement', 3)],
    },
    {
        id: 'LS-01', title: '귀족 정원 조경', client: '귀족', region: 'manor', grade: 3, minRep: 25, gold: 300, rep: 12,
        tools: [['GR-01'], ['SH-01']],
        targets: [t('lawn', '잔디 구획', 'GrassTrimming', 10), t('edge', '가장자리', 'GrassTrimming', 4), t('hedge', '울타리 전정', 'Pruning', 8), t('globe', '구형 관목', 'Pruning', 6), t('tree', '나무 외곽 잎', 'Pruning', 4), t('flower', '꽃 배치', 'Arrangement', 4), t('stone', '경계석 배치', 'Arrangement', 6)],
    },
    {
        id: 'LS-02', title: '저택 안뜰 자유 조경', client: '정원사', region: 'manor', grade: 3, minRep: 30, gold: 240, rep: 10,
        tools: [['SH-01']],
        targets: [t('flower', '꽃 자유 배치', 'Arrangement', 4), t('stone', '경계석 자유 배치', 'Arrangement', 6), t('globe', '선택 수형 전정', 'Pruning', 6)],
    },
    {
        id: 'BF-01', title: '전쟁 후 수습', client: '집사', region: 'battlefield', grade: 3, minRep: 35, gold: 280, rep: 12,
        tools: [['LT-01'], ['BR-01']],
        targets: [t('fallen', '전사자 인계', 'Recovery', 2), t('rubble', '잔해', 'Waste', 6), t('soil', '통로 흙', 'SurfaceDirt', 20)],
    },
    {
        id: 'PL-01', title: '왕궁 대연회장', client: '귀족', region: 'palace', grade: 4, minRep: 50, gold: 350, rep: 15,
        tools: [['BR-01'], ['SB-01'], ['CT-01']],
        targets: [t('soil', '연회장 흙', 'SurfaceDirt', 20), t('stain', '석재 얼룩', 'SurfaceDirt', 20), t('brass', '금속 장식', 'SurfaceDirt', 5)],
    },
];

export const CONTRACT_BY_ID = Object.fromEntries(CONTRACTS.map(c => [c.id, c]));
