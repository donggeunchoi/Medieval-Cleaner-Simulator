using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 조경 실습에서 잡초를 뽑고, 풀을 베고, 모종을 심고 물을 주는 동작. 도구와 손의 자세, 식물의 움직임과 흙·물방울을 맡는다.
// 작업의 진행도로 자세를 정해 낫이 지나가는 순간과 풀이 잘리는 순간이 어긋나지 않는다.
public sealed class GardenMotions : PracticeMotions
{
    private enum EPlantMove
    {
        Pulled,
        Mown,
        Watered
    }

    // 작업이 끝난 뒤 혼자 움직이는 식물 하나
    private sealed class PlantMove
    {
        internal EPlantMove kind;
        internal Transform shape;
        internal Vector3 position;
        internal Quaternion rotation;
        internal Vector3 scale;
        internal Vector3 start;
        internal Vector3 velocity;
        internal Vector3 size;
        internal Vector3 axis;
        internal float time;
        internal bool held;
    }

    [SerializeField] private Transform sickle;
    [SerializeField] private Transform spade;
    [SerializeField] private Transform can;
    // 물이 나오는 자리
    [SerializeField] private Transform spout;
    [SerializeField] private ParticleSystem leaves;
    [SerializeField] private ParticleSystem soil;
    [SerializeField] private ParticleSystem water;
    [SerializeField, Min(0f)] private float dropsPerSecond = 160f;
    // 삽자루의 기준점에서 날 끝까지의 길이
    [SerializeField, Min(0.1f)] private float spadeLength = 0.985f;

    private const float ChainSeconds = 0.1f;
    // 뽑은 잡초를 들어 올렸다가 보자기에 놓는 순간
    private const float LiftedAt = 0.35f;
    private const float DropAt = 0.72f;
    // 보자기에 들어가도록 줄이는 크기
    private const float HeldSize = 0.55f;
    private const float BaggedSize = 0.18f;
    // 심는 자리의 흙 둔덕에 파묻히지 않는 높이
    private const float SoilHeight = 0.08f;
    // 삽날 위에 얹힌 흙덩이
    [SerializeField] private GameObject clod;
    // 삽을 내리고 모종을 가져와 심고, 흙을 두 번 모아 다진 뒤 손을 거두는 순간
    private const float PlantSeconds = 2.1f;
    private const float SpadeDownAt = 0.3f;
    private const float FetchAt = 0.25f;
    private const float HoverAt = 0.7f;
    private const float SetAt = 1.05f;
    private const float PressFrom = 1.15f;
    private const float PressedAt = 1.8f;
    private const float SpadeDrop = 1.2f;
    private const float HoverHeight = 0.28f;
    // 두 손바닥으로 모종의 밑동을 받치는 높이와 간격
    private const float StemHeight = 0.01f;
    private const float StemSpread = 0.085f;
    private const float PressWide = 0.17f;
    private const float PressNarrow = 0.1f;
    // 이보다 멀면 팔이 닿지 않아 화면에서 겹쳐 보이는 앞쪽에 둔다
    private const float PlantReach = 0.74f;
    private PlantBed bed;
    // 삽 없이 손으로 심는 동안 미리 켜 둔 모습. 다 심기 전에 손을 놓으면 다시 끈다
    private GameObject sprouting;
    private Pose seedlingRest;
    private Vector3 seedlingScale;
    private Vector3 soilScale;
    private Pose spadeFrom;
    private PracticeTarget[] weeds = System.Array.Empty<PracticeTarget>();
    private int bagged;
    private readonly List<PlantMove> moves = new List<PlantMove>();
    private bool chained;
    // 당기는 동안 기울인 잡초. 손을 놓으면 원래대로 세운다
    private Transform bent;
    private Pose bentRest;
    private Vector3 bentScale;

    private void Awake()
    {
        Remember(sickle, spade, can);
        enabled = false;
    }

    internal override void Open(IReadOnlyList<PracticeTarget> _targets)
    {
        weeds = _targets.Where(_target => !_target.MustKeep && !_target.IsDone && _target.NextWork == EPracticeWork.Weed).ToArray();
        bagged = 0;
        hands.FillBag(0);
    }

    internal override void Close()
    {
        weeds = System.Array.Empty<PracticeTarget>();
        bagged = 0;
        hands.FillBag(0);
    }

    internal override bool Plays(EPracticeWork _work)
    {
        return _work == EPracticeWork.Weed || _work == EPracticeWork.Mow || _work == EPracticeWork.Dig || _work == EPracticeWork.Water || _work == EPracticeWork.Plant;
    }

    internal override bool StaysLow => phase == EPhase.Follow && target != null && !target.Raised && (work == EPracticeWork.Weed || work == EPracticeWork.Dig);
    internal override bool HandsFree => phase == EPhase.Follow && work == EPracticeWork.Dig;

    internal override void Stow()
    {
        LetGo();
        Cover();
        bed = null;
        clod.SetActive(false);
        base.Stow();
    }

    protected override void Begin(EPhase _previous, EPracticeWork _previousWork)
    {
        chained = _previous == EPhase.Follow && _previousWork == EPracticeWork.Mow && time < ChainSeconds;
    }

    protected override void Leave()
    {
        Unbend();
        clod.SetActive(false);
        if (sprouting != null)
        {
            Cover();
            bed = null;
            sprouting.SetActive(false);
        }
        sprouting = null;
    }

    // 왼손은 보자기를 들고 있으므로 오른손만 거둔다
    protected override void Withdraw(float _delta)
    {
        Pluck(HandsAway, _delta);
    }

    protected override void Perform(float _progress, float _delta)
    {
        switch (work)
        {
            case EPracticeWork.Weed:
            {
                Tug(_progress, _delta);
                break;
            }
            case EPracticeWork.Mow:
            {
                Sweep(_progress, _delta);
                break;
            }
            case EPracticeWork.Dig:
            {
                Dig(_progress, _delta);
                break;
            }
            case EPracticeWork.Water:
            {
                Pour(_progress, _delta);
                break;
            }
            case EPracticeWork.Plant:
            {
                if (sprouting == null)
                {
                    sprouting = target.After;
                    sprouting.SetActive(true);
                    BeginPlanting(sprouting.GetComponent<PlantBed>());
                }
                Plant(_progress * PlantSeconds);
                break;
            }
        }
    }

    // 작업을 마친 순간. 도구는 휘두른 힘을 이어 가고 식물은 따로 움직인다
    internal override void Complete(EPracticeWork _work, PracticeTarget _target, GameObject _before, GameObject _after)
    {
        if (_work == EPracticeWork.Plant)
        {
            Cover();
            bed = null;
            sprouting = null;
        }
        base.Complete(_work, _target, _before, _after);
        switch (_work)
        {
            case EPracticeWork.Weed:
            {
                Burst(soil, _target.transform.position + Vector3.up * SoilHeight, 24);
                Add(EPlantMove.Pulled, _before).held = true;
                break;
            }
            case EPracticeWork.Mow:
            {
                Mow(_target, _before);
                break;
            }
            case EPracticeWork.Dig:
            {
                Burst(soil, _target.transform.position + Vector3.up * SoilHeight, 10);
                BeginPlanting(_after.GetComponent<PlantBed>());
                break;
            }
            case EPracticeWork.Water:
            {
                Add(EPlantMove.Watered, _after);
                break;
            }
        }
    }

    // 낫이 지나간 자리의 풀이 휘두른 쪽으로 쓰러진다
    internal void Mow(PracticeTarget _target, GameObject _before)
    {
        Burst(leaves, _target.transform.position + Vector3.up * 0.12f, 5);
        PlantMove move = Add(EPlantMove.Mown, _before);
        Vector3 left = Vector3.ProjectOnPlane(-hands.transform.right, Vector3.up).normalized;
        move.velocity = left;
        move.axis = Vector3.Cross(Vector3.up, left);
    }

    protected override void Finished()
    {
        LetGo();
        if (work == EPracticeWork.Dig)
        {
            Cover();
            bed = null;
            hands.Arms.Release();
            // 내려놓은 삽을 다시 들 때 아래에서 올라오게 한다
            phase = EPhase.None;
        }
        if (work == EPracticeWork.Weed && weeds.All(_weed => _weed.IsDone))
        {
            hands.HoldsBag = false;
        }
    }

    protected override float FollowSeconds(EPracticeWork _work)
    {
        switch (_work)
        {
            case EPracticeWork.Weed:
            {
                return 0.6f;
            }
            case EPracticeWork.Mow:
            {
                return 0.3f;
            }
            case EPracticeWork.Dig:
            {
                return PlantSeconds;
            }
            default:
            {
                return 0.3f;
            }
        }
    }

    protected override void Follow(float _amount, float _delta)
    {
        switch (work)
        {
            case EPracticeWork.Weed:
            {
                // 뽑은 잡초를 들어 올려 왼손의 보자기에 넣는다
                Vector3 lifted = new Vector3(0.1f, -0.06f, 0.6f);
                Vector3 above = hands.transform.InverseTransformPoint(hands.BagMouth) + new Vector3(0.12f, 0.16f, -0.02f);
                Vector3 goal = Vector3.Lerp(Vector3.Lerp(fromCenter, lifted, Ease(_amount / LiftedAt)), above, Ease((_amount - LiftedAt) / (DropAt - LiftedAt)));
                Pluck(Vector3.Lerp(goal, HandsAway, Ease((_amount - DropAt - 0.05f) / (0.95f - DropAt))), _delta);
                if (_amount >= DropAt)
                {
                    LetGo();
                }
                break;
            }
            case EPracticeWork.Mow:
            {
                float side = _amount < 0.4f ? -EaseOut(_amount / 0.4f) : -1f + Ease((_amount - 0.4f) / 0.6f);
                Place(sickle, SickleAt(side, 1f - Ease((_amount - 0.4f) / 0.6f)), _delta);
                break;
            }
            case EPracticeWork.Dig:
            {
                float time = _amount * PlantSeconds;
                spade.SetLocalPositionAndRotation(spadeFrom.position + Vector3.down * (SpadeDrop * Ease(time / SpadeDownAt)), spadeFrom.rotation);
                Plant(time);
                break;
            }
            case EPracticeWork.Water:
            {
                Place(can, Blend(PourPose(0f), rests[can], Ease(_amount)), _delta);
                break;
            }
        }
    }

    private void BeginPlanting(PlantBed _bed)
    {
        bed = _bed;
        seedlingRest = new Pose(bed.Seedling.localPosition, bed.Seedling.localRotation);
        seedlingScale = bed.Seedling.localScale;
        soilScale = bed.Soil.localScale;
        spadeFrom = new Pose(spade.localPosition, spade.localRotation);
        bed.Hole.SetActive(true);
        bed.Soil.gameObject.SetActive(false);
        bed.Seedling.gameObject.SetActive(false);
        center = HandsAway;
    }

    // 두 손으로 모종을 구덩이에 넣은 뒤 양옆의 흙을 모아 다진다
    private void Plant(float _time)
    {
        Transform view = hands.transform;
        float fetched = Ease((_time - FetchAt) / (HoverAt - FetchAt));
        float lowered = Ease((_time - HoverAt) / (SetAt - HoverAt));
        Vector3 root = bed.Seedling.parent.TransformPoint(seedlingRest.position) + Vector3.up * (HoverHeight * (1f - lowered));
        Vector3 stem = view.InverseTransformPoint(root + Vector3.up * StemHeight);
        // 시선을 따라 당겨 온 만큼 작게 그리면 제자리에 있는 것처럼 보인다
        float near = Mathf.Min(1f, PlantReach / stem.magnitude);
        Vector3 held = Vector3.Lerp(HandsAway, stem * near, fetched);
        if (_time < SetAt)
        {
            hands.Arms.Cup(held, StemSpread);
            bed.Seedling.gameObject.SetActive(_time >= FetchAt);
            bed.Seedling.position = view.TransformPoint(held + (view.InverseTransformPoint(root) - stem) * near);
            bed.Seedling.localScale = seedlingScale * near;
            return;
        }
        if (bed.Hole.activeSelf)
        {
            Burst(soil, root + Vector3.up * SoilHeight, 14);
        }
        Cover(Mathf.Lerp(0.7f, 1f, Ease((_time - PressFrom) / (PressedAt - PressFrom))));
        float press = Mathf.Clamp01((_time - PressFrom) / (PressedAt - PressFrom));
        float together = Mathf.Abs(Mathf.Sin(press * 2f * Mathf.PI));
        float away = Ease((_time - PressedAt) / (PlantSeconds - PressedAt));
        float open = Ease((_time - SetAt) / (PressFrom - SetAt));
        hands.Arms.Cup(Vector3.Lerp(stem * near, HandsAway, away), Mathf.Lerp(StemSpread, Mathf.Lerp(PressWide, PressNarrow, together), open));
    }

    // 모종을 제자리에 두고 흙을 덮는다
    private void Cover(float _soil = 1f)
    {
        if (bed == null)
        {
            return;
        }
        bed.Hole.SetActive(false);
        bed.Seedling.gameObject.SetActive(true);
        bed.Seedling.SetLocalPositionAndRotation(seedlingRest.position, seedlingRest.rotation);
        bed.Seedling.localScale = seedlingScale;
        bed.Soil.gameObject.SetActive(true);
        bed.Soil.localScale = soilScale * _soil;
    }

    // 세 번 당긴다. 갈수록 세게 당기고 마지막에는 그대로 뽑아 올린다
    private void Tug(float _progress, float _delta)
    {
        const int heaves = 3;
        float turn = _progress * heaves;
        int heave = Mathf.Min((int)turn, heaves - 1);
        float part = turn - heave;
        float pull = heave == heaves - 1 ? Ease(part) : Mathf.Sin(part * Mathf.PI) * (0.45f + 0.25f * heave);
        Transform view = hands.transform;
        Vector3 root = view.InverseTransformPoint(target.transform.position + Vector3.up * 0.08f);
        Vector3 goal = root.normalized * Mathf.Min(root.magnitude, 0.74f);
        Pluck(goal + view.InverseTransformDirection(Vector3.up) * (0.08f * pull) + Vector3.back * (0.1f * pull), _delta);
        if (bent == null)
        {
            bent = target.Before.transform;
            bentRest = new Pose(bent.localPosition, bent.localRotation);
            bentScale = bent.localScale;
        }
        Vector3 toward = Vector3.ProjectOnPlane(-view.forward, Vector3.up).normalized;
        Vector3 axis = bent.parent.InverseTransformDirection(Vector3.Cross(Vector3.up, toward));
        float shiver = Mathf.Sin(Time.time * 55f) * 1.5f * pull;
        bent.localRotation = Quaternion.AngleAxis(14f * pull + shiver, axis) * bentRest.rotation;
        bent.localPosition = bentRest.position + Vector3.up * (0.035f * pull);
        bent.localScale = Vector3.Scale(bentScale, new Vector3(1f - 0.06f * pull, 1f + 0.1f * pull, 1f - 0.06f * pull));
        if (Reached(0.5f / heaves, _progress) || Reached(1.5f / heaves, _progress))
        {
            Burst(soil, target.transform.position + Vector3.up * SoilHeight, 8);
        }
    }

    // 오른쪽으로 당겼다가 왼쪽으로 후려친다. 가운데를 지날 때 풀이 잘린다
    private void Sweep(float _progress, float _delta)
    {
        float windUp = chained ? 0.25f : 0f;
        const float swing = 0.68f;
        float side;
        if (_progress < windUp)
        {
            side = -EaseOut(_progress / windUp);
        }
        else if (_progress < swing)
        {
            side = Mathf.Lerp(chained ? -1f : 0f, 1f, Ease((_progress - windUp) / (swing - windUp)));
        }
        else
        {
            float part = (_progress - swing) / (1f - swing);
            side = 1f - part * part;
        }
        Place(sickle, SickleAt(side, chained ? 1f : Ease(_progress / 0.5f)), _delta);
    }

    // 옆으로 벌릴수록 들리고 가운데에서 낮고 멀게 지나간다
    private Pose SickleAt(float _side, float _reach)
    {
        Pose rest = rests[sickle];
        float middle = 1f - Mathf.Abs(_side);
        Vector3 offset = new Vector3(-0.16f + 0.28f * _side, 0.03f + 0.05f * middle, 0.02f + 0.18f * middle);
        Quaternion turn = Quaternion.Euler(8f * middle, 52f * _side, -10f * _side);
        return new Pose(rest.position + offset * _reach, Quaternion.Slerp(Quaternion.identity, turn, _reach) * rest.rotation);
    }

    // 삽질의 순간마다 날 끝의 위치(오른쪽, 위, 앞), 자루를 눕힌 각도, 날을 뒤집은 각도
    private static readonly (float at, Vector3 tip, float lean, float roll)[] DigKeys =
    {
        (0f, new Vector3(0.06f, 0.3f, -0.1f), 52f, 0f),
        (0.14f, new Vector3(0f, 0.34f, -0.04f), 44f, 0f),
        (0.24f, new Vector3(0f, -0.05f, 0f), 42f, 0f),
        (0.36f, new Vector3(0f, -0.17f, 0.02f), 44f, 0f),
        (0.54f, new Vector3(0f, -0.08f, 0.04f), 66f, 0f),
        (0.7f, new Vector3(0.04f, 0.32f, -0.06f), 68f, 0f),
        (0.82f, new Vector3(0.42f, 0.34f, -0.04f), 64f, 35f),
        (0.9f, new Vector3(0.46f, 0.28f, -0.04f), 62f, 115f),
        (1f, new Vector3(0.2f, 0.26f, -0.04f), 58f, 20f)
    };
    private const float StabAt = 0.24f;
    private const float PressAt = 0.36f;
    private const float ScoopAt = 0.5f;
    private const float DumpAt = 0.87f;
    private const float SpadeReach = 0.95f;

    // 삽을 세워 꽂고 밟아 넣은 뒤, 자루를 젖혀 흙을 떠서 옆에 쏟는다
    private void Dig(float _progress, float _delta)
    {
        int next = 1;
        while (next < DigKeys.Length - 1 && _progress > DigKeys[next].at)
        {
            next++;
        }
        var a = DigKeys[next - 1];
        var b = DigKeys[next];
        float part = Mathf.Clamp01((_progress - a.at) / (b.at - a.at));
        // 꽂을 때는 갈수록 빨라지고 나머지는 부드럽게 이어진다
        float share = b.at == StabAt ? part * part : Ease(part);
        Pose pose = SpadeAt(Vector3.Lerp(a.tip, b.tip, share), Mathf.Lerp(a.lean, b.lean, share), Mathf.Lerp(a.roll, b.roll, share));
        Place(spade, Blend(rests[spade], pose, Ease(_progress / DigKeys[1].at)), _delta);
        clod.SetActive(_progress >= ScoopAt && _progress < DumpAt);
        Vector3 ground = target.transform.position + Vector3.up * SoilHeight;
        if (Reached(StabAt, _progress))
        {
            Burst(soil, ground, 12);
        }
        if (Reached(PressAt, _progress))
        {
            Burst(soil, ground, 8);
        }
        if (Reached(0.56f, _progress))
        {
            Burst(soil, ground, 20);
        }
        if (Reached(DumpAt, _progress))
        {
            Burst(soil, clod.transform.position, 30);
        }
    }

    // 날 끝을 심는 자리에서 _tip만큼 떨어진 곳에 두고 자루를 몸 쪽으로 _lean도 눕힌다. 멀면 팔이 닿는 데까지만 뻗는다
    private Pose SpadeAt(Vector3 _tip, float _lean, float _roll)
    {
        Transform view = hands.transform;
        Vector3 ahead = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, ahead);
        Vector3 along = Quaternion.AngleAxis(-_lean, side) * Vector3.down;
        // 날의 넓은 면이 위를 보게 한 뒤 자루를 축으로 뒤집는다
        Vector3 face = Quaternion.AngleAxis(-_roll, along) * Vector3.Cross(along, side);
        Quaternion turn = Quaternion.LookRotation(Vector3.Cross(face, -along), -along);
        Vector3 tip = target.transform.position + side * _tip.x + Vector3.up * _tip.y + ahead * _tip.z;
        Vector3 grip = view.InverseTransformPoint(tip - along * spadeLength);
        return new Pose(Vector3.ClampMagnitude(grip, SpadeReach), Quaternion.Inverse(view.rotation) * turn);
    }

    private void Pour(float _progress, float _delta)
    {
        const float tilt = 0.2f;
        Place(can, Blend(rests[can], PourPose(_progress), Ease(_progress / tilt)), _delta);
        if (_progress < tilt)
        {
            return;
        }
        Vector2 spread = Random.insideUnitCircle * 0.13f;
        Drip(water, spout.position, 0.012f, target.transform.position + new Vector3(spread.x, 0.03f, spread.y), dropsPerSecond, _delta);
    }

    // 기울인 채로 작게 원을 그려 고루 뿌린다
    private Pose PourPose(float _progress)
    {
        Pose rest = rests[can];
        float turn = _progress * 2f * Mathf.PI;
        Vector3 offset = new Vector3(-0.1f + 0.025f * Mathf.Sin(turn), 0.06f, 0.06f + 0.02f * Mathf.Cos(turn));
        return new Pose(rest.position + offset, rest.rotation * Quaternion.Euler(-42f + 3f * Mathf.Sin(turn), 0f, 0f));
    }

    protected override Transform Model(EPracticeWork _work)
    {
        return _work == EPracticeWork.Mow ? sickle : _work == EPracticeWork.Dig ? spade : _work == EPracticeWork.Water ? can : null;
    }

    private void Unbend()
    {
        if (bent != null)
        {
            bent.SetLocalPositionAndRotation(bentRest.position, bentRest.rotation);
            bent.localScale = bentScale;
        }
        bent = null;
    }

    private PlantMove Add(EPlantMove _kind, GameObject _shape)
    {
        Transform shape = _shape.transform;
        var move = new PlantMove { kind = _kind, shape = shape, position = shape.localPosition, rotation = shape.localRotation, scale = shape.localScale, start = shape.position };
        _shape.SetActive(true);
        moves.Add(move);
        enabled = true;
        Step(move, 0f);
        return move;
    }

    // 손에 든 잡초를 놓아 보자기로 떨어뜨린다
    private void LetGo()
    {
        foreach (PlantMove move in moves.Where(_move => _move.held))
        {
            move.held = false;
            move.time = 0f;
            move.start = hands.transform.InverseTransformPoint(move.shape.position);
            move.size = move.shape.localScale;
            bagged++;
        }
    }

    // 왼손은 보자기를 들고 오른손만 뻗는다
    private void Pluck(Vector3 _center, float _delta)
    {
        center = Vector3.Lerp(fromCenter, _center, Fade(_delta));
        hands.Arms.GrabRight(center);
    }

    // 손이 자리를 잡은 뒤에 식물을 따라 옮긴다
    private void LateUpdate()
    {
        for (int i = moves.Count - 1; i >= 0; i--)
        {
            // 실습이 끝나면 배치와 함께 지워진다
            if (moves[i].shape == null || Step(moves[i], Time.deltaTime))
            {
                moves.RemoveAt(i);
            }
        }
        enabled = moves.Count > 0;
    }

    // 다 움직였으면 참을 돌려준다
    private bool Step(PlantMove _move, float _delta)
    {
        _move.time += _delta;
        Transform shape = _move.shape;
        switch (_move.kind)
        {
            case EPlantMove.Pulled:
            {
                if (_move.held)
                {
                    Vector3 grip = hands.transform.TransformPoint(center) - Vector3.up * 0.06f;
                    shape.position = Vector3.Lerp(_move.start, grip, Ease(_move.time / 0.16f));
                    shape.localScale = _move.scale * Mathf.Lerp(1f, HeldSize, Ease(_move.time / 0.2f));
                    return false;
                }
                // 걸으면서 넣어도 보자기를 따라간다
                float fall = Mathf.Clamp01(_move.time / 0.18f);
                Vector3 inside = hands.BagMouth - hands.transform.up * 0.08f;
                shape.position = Vector3.Lerp(hands.transform.TransformPoint(_move.start), inside, fall * fall);
                shape.localScale = Vector3.Lerp(_move.size, _move.scale * BaggedSize, fall);
                if (_move.time >= 0.18f)
                {
                    hands.FillBag(bagged);
                }
                return Finish(_move, 0.18f, false);
            }
            case EPlantMove.Mown:
            {
                float lean = Mathf.Clamp01(_move.time / 0.28f);
                lean *= lean;
                shape.rotation = Quaternion.AngleAxis(82f * lean, _move.axis) * shape.parent.rotation * _move.rotation;
                shape.position = _move.start + _move.velocity * (0.2f * lean) + Vector3.up * (0.05f * Mathf.Sin(lean * Mathf.PI));
                shape.localScale = _move.scale * (1f - Ease((_move.time - 0.4f) / 0.25f));
                return Finish(_move, 0.65f, false);
            }
            default:
            {
                float part = Mathf.Clamp01(_move.time / 0.5f);
                float bounce = Mathf.Sin(part * 3f * Mathf.PI) * 0.09f * (1f - part);
                shape.localScale = Vector3.Scale(_move.scale, new Vector3(1f - bounce * 0.5f, 1f + bounce, 1f - bounce * 0.5f));
                return Finish(_move, 0.5f, true);
            }
        }
    }

    private static bool Finish(PlantMove _move, float _seconds, bool _stays)
    {
        if (_move.time < _seconds)
        {
            return false;
        }
        _move.shape.SetLocalPositionAndRotation(_move.position, _move.rotation);
        _move.shape.localScale = _move.scale;
        // 물을 주면 앞 모습은 이미 꺼져 있다. 남는 모습의 표시는 작업 대상이 정한다
        if (!_stays)
        {
            _move.shape.gameObject.SetActive(false);
        }
        return true;
    }
}
