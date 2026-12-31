using Core.Managers;
using UnityEngine;
using UniRx;

public sealed class ToolWheel : MonoBehaviour
{
    internal enum ETool
    {
        Empty,
        Broom,
        Mop,
        Brush,
        Cloth
    }

    internal enum ETier
    {
        Basic,
        Super,
        Ultra,
        SuperUltra
    }

    [SerializeField] private SoundManager.CleaningSounds sounds = new SoundManager.CleaningSounds();
    internal SoundManager.CleaningSounds Sounds => sounds;

    [SerializeField] private Texture2D[] faces;
    [SerializeField] private Transform mopGrip;
    [SerializeField] private MopFoam mopFoam;
    [SerializeField] private Transform brushGrip;
    [SerializeField] private Transform clothGrip;
    [SerializeField] private WipingCloth cloth;
    [SerializeField, Min(0.1f)] private float floorCleaningSeconds = 3f;
    [Header("등급 순서: 기본, 슈퍼, 울트라, 슈퍼울트라")]
    [SerializeField] private float[] tierSpeeds = { 1f, 1.5f, 2f, 3f };
    [SerializeField] private float[] tierRadii = { 0f, 0.25f, 0.4f, 0.6f };
    [SerializeField] private ToolTierLook broomLook = new ToolTierLook();
    [SerializeField] private ToolTierLook mopLook = new ToolTierLook();
    [SerializeField] private ToolTierLook brushLook = new ToolTierLook();
    [Header("빗자루로 쓸 때 날리는 먼지")]
    [SerializeField] private ParticleSystem sweepDust;
    [SerializeField, Min(0f)] private float dustPerSecond = 34f;
    [Header("지푸라기와 나뭇잎을 쓸 때 튀는 조각")]
    [SerializeField] private ParticleSystem sweepBits;
    [SerializeField, Min(0f)] private float bitsPerSecond = 26f;
    private float dustDebt;
    private float bitDebt;
    private const int maxTargets = 32;
    private readonly Collider[] nearby = new Collider[maxTargets];
    private Renderer[] broomParts;
    private const int count = 5;
    private ETool equipped;
    internal Transform ClothGrip => clothGrip;
    internal WipingCloth Cloth => cloth;
    internal bool CanWashWindow => activeGrip == null || activeGrip == clothGrip;
    private const float reach = 2.5f;
    private Transform floorGrip;
    private Vector3 floorRest;
    private Quaternion floorRotation;
    private float cycle;
    private const float strokeSpeed = 4.2f;
    // 한 번 왕복하는 동안 솔이 바닥에 닿아 쓰는 비율
    private const float sweepShare = 0.5f;
    // BroomGrip 원점에서 솔 끝까지의 길이. 등급 모델도 같다
    private const float broomHalf = 0.75f;
    private float extension;
    // 발보다 이만큼 넘게 높으면 상자나 가구 위의 오염으로 본다. 계단 한 단은 바닥에 포함한다.
    private const float floorHeight = 0.3f;
    private CharacterController body;
    private bool? scrubbedFloor;
    // 작은 솔로 바닥의 오염을 닦는 중이면 버튼을 놓을 때까지 참이다.
    internal bool ScrubbingFloor { get; private set; }

    private const float directionThreshold = 1.5f;
    // Wheel0~4.png(1536×1536)에서 원의 중심 (768, 1088)을 왼쪽 위 기준 비율로 나타낸다
    private static readonly Vector2 faceCenter = new Vector2(768f / 1536f, 1088f / 1536f);
    private Vector2 pointer;
    private Vector3 restPosition;
    private Transform activeGrip;
    private Vector3 brushStart;
    private float phase;
    internal bool IsOpen { get; private set; }
    internal ETool Selection { get; private set; }
    internal bool HasWipingTool => activeGrip != null;

    private void LateUpdate()
    {
        sounds.Release();
    }

    private void OnDisable()
    {
        sounds.Stop();
    }

    private void Awake()
    {
        body = GetComponentInParent<CharacterController>();
    }

    private const float WideBroomRadius = 0.5f;
    private bool wideBroom;
    private bool smallBrush;
    private bool rake;
    internal bool BrushEquipped => equipped == ETool.Brush;

    private void Start()
    {
        UserManager user = UserManager.Instance;
        if (!user)
        {
            return;
        }
        RefreshEquipment(user);
        user.Changed.Subscribe(_ => RefreshEquipment(user)).AddTo(this);
    }

    private void RefreshEquipment(UserManager _user)
    {
        rake = _user.Has("RK-01");
        bool boughtBroom = _user.Has("BR-02");
        bool boughtBrush = _user.Has("SB-01");
        if (wideBroom != boughtBroom)
        {
            wideBroom = boughtBroom;
            SetTier(ETool.Broom, wideBroom ? ETier.Super : ETier.Basic);
        }
        if (smallBrush != boughtBrush)
        {
            smallBrush = boughtBrush;
            SetTier(ETool.Brush, smallBrush ? ETier.Super : ETier.Basic);
        }
    }

    private ToolTierLook LookOf(ETool _tool)
    {
        return _tool switch
        {
            ETool.Broom => broomLook,
            ETool.Mop => mopLook,
            ETool.Brush => brushLook,
            _ => null
        };
    }

    internal ETier TierOf(ETool _tool)
    {
        ToolTierLook look = LookOf(_tool);
        return look == null ? ETier.Basic : look.Tier;
    }

    // 상점이나 저장 기능에서 도구 등급을 올릴 때 부른다. 천과 빈손에는 등급이 없다.
    internal void SetTier(ETool _tool, ETier _tier)
    {
        ToolTierLook look = LookOf(_tool);
        if (look == null)
        {
            return;
        }
        look.SetTier(_tier);
        ShowBroomParts();
    }

    // 기본 빗자루는 씬에 놓인 물건이라 손에 든 뒤에 그 모습을 등급 모델로 바꾼다.
    internal void HoldBroom(Renderer[] _parts)
    {
        broomParts = _parts;
        broomLook.Apply();
        ShowBroomParts();
    }

    private void ShowBroomParts()
    {
        if (broomParts == null)
        {
            return;
        }
        foreach (Renderer part in broomParts)
        {
            part.enabled = broomLook.Tier == ETier.Basic;
        }
    }

    private float CleaningSeconds(ETool _tool)
    {
        return floorCleaningSeconds / tierSpeeds[(int)TierOf(_tool)];
    }

    // 빗자루는 손에 든 물건으로 관리하고 나머지 도구는 휠에 저장한다.
    internal ETool CurrentTool(bool _broom) => _broom ? ETool.Broom : equipped;

    internal void Open(bool _broom)
    {
        Selection = CurrentTool(_broom);
        EndStroke();
        pointer = Vector2.zero;
        IsOpen = true;
    }

    internal void Select(Vector2 _delta, float _scroll)
    {
        if (_scroll != 0f)
        {
            int step = _scroll > 0f ? 1 : -1;
            Selection = (ETool)(((int)Selection + step + count) % count);
            pointer = Vector2.zero;
            return;
        }

        pointer = Vector2.ClampMagnitude(pointer + _delta, directionThreshold * 3f);
        if (pointer.sqrMagnitude >= directionThreshold * directionThreshold)
        {
            float angle = Mathf.Atan2(pointer.x, pointer.y) * Mathf.Rad2Deg;
            Selection = (ETool)((Mathf.RoundToInt(angle / (360f / count)) + count) % count);
        }
    }

    internal void Close()
    {
        IsOpen = false;
    }

    internal void Equip(ETool _tool)
    {
        if (activeGrip != null)
        {
            activeGrip.localPosition = restPosition;
            cloth.Press(false);
            activeGrip.gameObject.SetActive(false);
        }

        EndStroke();
        equipped = _tool == ETool.Broom ? ETool.Empty : _tool;
        activeGrip = equipped switch
        {
            ETool.Mop => mopGrip,
            ETool.Brush => brushGrip,
            ETool.Cloth => clothGrip,
            _ => null
        };
        phase = 0f;
        LookOf(equipped)?.Apply();
        if (activeGrip != null)
        {
            restPosition = activeGrip.localPosition;
            activeGrip.gameObject.SetActive(true);
        }
    }

    internal void EndStroke()
    {
        if (floorGrip != null)
        {
            floorGrip.localPosition = floorRest;
            floorGrip.localRotation = floorRotation;
            floorGrip = null;
        }
        extension = 0f;
        cycle = 0f;
        ScrubbingFloor = false;
    }

    internal void Sweep(Transform _grip, bool _use)
    {
        if (!_use && floorGrip == null)
        {
            return;
        }

        if (floorGrip != _grip)
        {
            EndStroke();
            floorGrip = _grip;
            floorRest = _grip.localPosition;
            floorRotation = _grip.localRotation;
        }

        const float raiseSpeed = 3.3f;
        bool mop = _grip == mopGrip;
        extension = Mathf.MoveTowards(extension, _use ? 1f : 0f, Time.deltaTime * raiseSpeed);
        if (extension <= 0f)
        {
            EndStroke();
            return;
        }

        cycle += Time.deltaTime * strokeSpeed;
        float weight = Mathf.SmoothStep(0f, 1f, extension);
        float push = 0f;
        if (mop)
        {
            push = PushMop(_grip, weight);
        }
        else
        {
            SwingBroom(_grip, weight);
        }

        if (!_use || extension < 0.5f)
        {
            return;
        }

        if (mop && TryAim(out RaycastHit hit))
        {
            bool onDirt = hit.collider.TryGetComponent(out FloorDirt dirt) && dirt.RequiredTool == ETool.Mop;
            mopFoam.Rub(hit.point, transform.forward, push, tierRadii[(int)TierOf(ETool.Mop)], onDirt);
        }
        CleanFloor(mop ? ETool.Mop : ETool.Broom);
    }

    private float PushMop(Transform _grip, float _weight)
    {
        float stroke = Mathf.Sin(cycle);
        float push = 0.5f - 0.5f * Mathf.Cos(cycle);
        Vector3 offset = new Vector3(0.012f * stroke, 0.06f + 0.14f * push, 0.04f + 0.24f * push);
        _grip.localPosition = floorRest + offset * _weight;
        _grip.localRotation = Quaternion.AngleAxis(-stroke * 2f * _weight, Vector3.forward) * floorRotation;
        return push;
    }

    // 오른쪽에서 왼쪽으로 바닥을 쓸고, 솔을 든 채 처음 자리로 돌아온다.
    private void SwingBroom(Transform _grip, float _weight)
    {
        const float swingWidth = 0.36f;
        const float arc = 0.1f;
        const float liftHeight = 0.16f;
        const float handShift = 0.07f;
        float turn = Mathf.Repeat(cycle / (Mathf.PI * 2f), 1f);
        bool sweeping = turn < sweepShare;
        float along = sweeping ? turn / sweepShare : (turn - sweepShare) / (1f - sweepShare);
        float side = Mathf.SmoothStep(1f, -1f, along);
        float lift = 0f;
        if (!sweeping)
        {
            side = -side;
            lift = Mathf.Sin(along * Mathf.PI);
        }

        Vector3 right = transform.right;
        Vector3 ahead = Vector3.Cross(right, Vector3.up);
        Vector3 swing = right * (side * swingWidth) - ahead * (side * side * arc);
        // 솔은 바닥에 두고 자루는 가슴 앞의 손까지 세운다.
        Vector3 head = FloorAhead(ahead) + swing + Vector3.up * (lift * liftHeight);
        Vector3 hand = transform.position + right * (0.16f + side * handShift) + ahead * 0.29f + Vector3.down * 0.37f;
        // 천장 구석의 거미줄처럼 높은 곳을 볼 때는 솔을 위로 뻗는다.
        float raised = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.3f, 0f, transform.forward.y));
        head = Vector3.Lerp(head, transform.TransformPoint(new Vector3(side * swingWidth * 0.5f, -0.05f, 1.2f)), raised);
        hand = Vector3.Lerp(hand, transform.TransformPoint(new Vector3(0.12f, -0.75f, 0.1f)), raised);

        Vector3 shaft = (hand - head).normalized;
        // 솔의 넓은 면이 쓸리는 쪽을 향하게 조금 튼다.
        const float faceAngle = 35f;
        Vector3 width = Quaternion.AngleAxis(-faceAngle, Vector3.up) * right;
        Quaternion pose = Quaternion.LookRotation(Vector3.Cross(width, shaft), shaft);
        // 벽 앞에서 손 전체를 줄이는 HeldItemClearance의 영향을 받지 않도록 부모 대신 눈을 기준으로 바꾼다.
        Quaternion toView = Quaternion.Inverse(transform.rotation);
        _grip.localPosition = Vector3.Lerp(floorRest, toView * (head + shaft * broomHalf - transform.position), _weight);
        _grip.localRotation = Quaternion.Slerp(floorRotation, toView * pose, _weight);
    }

    // 조준한 바닥에 솔을 둔다. 두 손이 닿지 않는 거리면 그 방향의 닿는 곳에 둔다.
    private Vector3 FloorAhead(Vector3 _ahead)
    {
        const float nearest = 0.75f;
        const float farthest = 1.2f;
        const float eyeHeight = 1.62f;
        const float flat = 0.7f;
        const float bristleGap = 0.03f;
        float height = transform.position.y - eyeHeight;
        float distance = farthest;
        // 오염 더미의 윗면이 아니라 그 아래 바닥이나 상판에 솔을 댄다.
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            distance = Vector3.Dot(hit.point - transform.position, _ahead);
            if (hit.normal.y > flat)
            {
                height = hit.point.y;
            }
        }
        Vector3 point = transform.position + _ahead * Mathf.Clamp(distance, nearest, farthest);
        point.y = height + bristleGap;
        return point;
    }

    internal bool TryAim(out RaycastHit _hit)
    {
        return Physics.Raycast(transform.position, transform.forward, out _hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
    }

    internal bool TryGetFloorTarget(out FloorDirt _target)
    {
        _target = null;
        return TryAim(out RaycastHit hit) && hit.collider.TryGetComponent(out _target);
    }

    private void CleanFloor(ETool _tool)
    {
        float amount = Time.deltaTime / CleaningSeconds(_tool);
        float radius = _tool == ETool.Broom && wideBroom ? WideBroomRadius : tierRadii[(int)TierOf(_tool)];
        if (radius <= 0f)
        {
            if (TryAim(out RaycastHit touched) && touched.collider.TryGetComponent(out FloorDirt dirt))
            {
                Clean(dirt, _tool, amount);
                KickUpDust(_tool, dirt);
            }
            return;
        }

        if (!Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            return;
        }

        hit.collider.TryGetComponent(out FloorDirt aimed);
        if (aimed != null)
        {
            Clean(aimed, _tool, amount);
            KickUpDust(_tool, aimed);
        }

        int found = Physics.OverlapSphereNonAlloc(hit.point, radius, nearby, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < found; i++)
        {
            if (nearby[i].TryGetComponent(out FloorDirt dirt) && dirt != aimed && CanReach(nearby[i], hit.point))
            {
                Clean(dirt, _tool, amount);
            }
        }
    }

    // 솔이 바닥을 쓰는 동안 솔 끝에서 쓸리는 쪽으로 날린다. 상한에 이르면 입자만 생략된다.
    private void KickUpDust(ETool _tool, FloorDirt _dirt)
    {
        if (_tool != ETool.Broom || floorGrip == null || !_dirt.IsPile || Mathf.Repeat(cycle / (Mathf.PI * 2f), 1f) >= sweepShare)
        {
            return;
        }

        if (_dirt.TryGetBits(out int mesh, out Color from, out Color to))
        {
            bitDebt += bitsPerSecond * Time.deltaTime;
            while (bitDebt >= 1f)
            {
                bitDebt -= 1f;
                ParticleSystem.EmitParams bit = Kick(1.1f, 1.1f);
                bit.startColor = Color.Lerp(from, to, Random.value);
                bit.meshIndex = mesh;
                sweepBits.Emit(bit, 1);
            }
            return;
        }

        dustDebt += dustPerSecond * Time.deltaTime;
        while (dustDebt >= 1f)
        {
            dustDebt -= 1f;
            ParticleSystem.EmitParams grain = Kick(0.9f, 0.5f);
            grain.startColor = _dirt.Powder;
            sweepDust.Emit(grain, 1);
        }
    }

    private ParticleSystem.EmitParams Kick(float _pushSpeed, float _riseSpeed)
    {
        const float spread = 0.12f;
        const float drift = 0.18f;
        const float slowest = 0.4f;
        const float floorGap = 0.03f;
        Vector3 ahead = (Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized * 0.4f - transform.right).normalized;
        Vector2 around = Random.insideUnitCircle * spread;
        ParticleSystem.EmitParams kicked = new ParticleSystem.EmitParams();
        kicked.position = floorGrip.TransformPoint(Vector3.down * broomHalf) + new Vector3(around.x, floorGap, around.y);
        kicked.velocity = ahead * (_pushSpeed * Random.Range(slowest, 1f)) + Vector3.up * (_riseSpeed * Random.Range(slowest, 1f)) + Random.insideUnitSphere * drift;
        return kicked;
    }

    private void Clean(FloorDirt _dirt, ETool _tool, float _amount)
    {
        // 다 닦인 오염은 꺼져서 윤곽을 읽을 수 없으므로 닦기 전에 확인한다.
        if (scrubbedFloor == null && _tool == ETool.Brush && _dirt.RequiredTool == _tool)
        {
            scrubbedFloor = IsOnFloor(_dirt);
        }
        bool useRake = rake && _dirt.IsLeaves && _tool == ETool.Broom;
        float before = _dirt.Progress;
        _dirt.Clean(_tool, useRake ? 1f : _amount);
        if (_dirt.Progress > before)
        {
            sounds.Floor(_tool, wideBroom, useRake);
        }
    }

    // 벽에 붙은 오염과 가구 위의 오염은 서서 닦는다.
    private bool IsOnFloor(FloorDirt _dirt)
    {
        // 평면 그림과 입체 모델은 앞면의 축이 달라 회전 대신 윤곽이 납작한지로 구분한다.
        Bounds bounds = _dirt.GetComponent<Collider>().bounds;
        bool flat = bounds.size.y < Mathf.Min(bounds.size.x, bounds.size.z);
        return flat && bounds.min.y - body.bounds.min.y < floorHeight;
    }

    // 넓은 도구라도 벽 너머나 가구 뒤의 얼룩까지 닦지 않는다.
    private bool CanReach(Collider _dirt, Vector3 _contact)
    {
        const float surfaceGap = 0.05f;
        Vector3 offset = _dirt.bounds.ClosestPoint(_contact) - transform.position;
        float distance = offset.magnitude - surfaceGap;
        return distance <= 0f || !Physics.Raycast(transform.position, offset, out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider == _dirt;
    }

    internal void Wipe(bool _use)
    {
        if (activeGrip == mopGrip)
        {
            Sweep(mopGrip, _use);
            return;
        }

        cloth.Press(_use && activeGrip == clothGrip);
        const float approachTime = 0.15f;
        const float returnSpeed = 0.8f;
        if (!_use)
        {
            phase = 0f;
            EndStroke();
            activeGrip.localPosition = Vector3.MoveTowards(activeGrip.localPosition, restPosition, returnSpeed * Time.deltaTime);
            return;
        }

        if (phase == 0f)
        {
            brushStart = activeGrip.localPosition;
        }
        phase += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, phase / approachTime);
        const float halfWidth = 0.075f;
        const float passes = 2f;
        float angle = Mathf.Max(0f, phase - approachTime) * passes * 2f * Mathf.PI / CleaningSeconds(equipped);
        Vector3 contact = new Vector3(0.07f + Mathf.Sin(angle) * halfWidth, 0.018f, restPosition.z + 0.2f);
        activeGrip.localPosition = Vector3.Lerp(brushStart, contact, t);
        if (phase >= approachTime)
        {
            scrubbedFloor = null;
            CleanFloor(equipped);
            // 한 곳을 다 닦고 다음 곳으로 옮기는 동안에는 자세를 유지한다.
            ScrubbingFloor = scrubbedFloor ?? ScrubbingFloor;
        }
    }

    // 그림 안에서 원의 중심은 아래로 치우쳐 있다. 원의 중심을 화면 가운데의 마우스 핀에 맞춘다
    internal static Rect WheelArea(float _width, float _height)
    {
        const float sizeRatio = 0.72f;
        float size = Mathf.Min(_width, _height) * sizeRatio;
        return new Rect(_width * 0.5f - size * faceCenter.x, _height * 0.5f - size * faceCenter.y, size, size);
    }

    private void OnGUI()
    {
        if (!IsOpen || Event.current.type != EventType.Repaint)
        {
            return;
        }

        GUI.DrawTexture(WheelArea(Screen.width, Screen.height), faces[(int)Selection]);
    }
}
