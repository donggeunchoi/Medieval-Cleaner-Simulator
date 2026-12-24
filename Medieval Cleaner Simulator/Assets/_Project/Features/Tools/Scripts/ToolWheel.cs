using UnityEngine;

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

    [SerializeField] private Texture2D[] faces;
    [SerializeField] private Transform mopGrip;
    [SerializeField] private Transform brushGrip;
    [SerializeField] private Transform clothGrip;
    [SerializeField, Min(0.1f)] private float floorCleaningSeconds = 3f;
    [Header("등급 순서: 기본, 슈퍼, 울트라, 슈퍼울트라")]
    [SerializeField] private float[] tierSpeeds = { 1f, 1.5f, 2f, 3f };
    [SerializeField] private float[] tierRadii = { 0f, 0.25f, 0.4f, 0.6f };
    [SerializeField] private ToolTierLook broomLook = new ToolTierLook();
    [SerializeField] private ToolTierLook mopLook = new ToolTierLook();
    [SerializeField] private ToolTierLook brushLook = new ToolTierLook();
    private const int maxTargets = 32;
    private readonly Collider[] nearby = new Collider[maxTargets];
    private Renderer[] broomParts;
    private const int count = 5;
    private ETool equipped;
    internal Transform ClothGrip => clothGrip;
    internal bool CanWashWindow => activeGrip == null || activeGrip == clothGrip;
    private const float reach = 2.5f;
    private Transform floorGrip;
    private Vector3 floorRest;
    private Quaternion floorRotation;
    private float cycle;
    private float extension;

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

    internal void Open(bool _broom)
    {
        Selection = _broom ? ETool.Broom : equipped;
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

        cycle += Time.deltaTime * 4.2f;
        float stroke = Mathf.Sin(cycle);
        float push = 0.5f - 0.5f * Mathf.Cos(cycle);
        float weight = Mathf.SmoothStep(0f, 1f, extension);
        // 빗자루도 대걸레와 같은 동작으로 앞으로 밀었다 당긴다.
        Vector3 offset = new Vector3(0.012f * stroke, 0.06f + 0.14f * push, 0.04f + 0.24f * push);
        _grip.localPosition = floorRest + offset * weight;
        _grip.localRotation = Quaternion.AngleAxis(-stroke * 2f * weight, Vector3.forward) * floorRotation;

        if (!_use || extension < 0.5f)
        {
            return;
        }

        CleanFloor(mop ? ETool.Mop : ETool.Broom);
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
        float radius = tierRadii[(int)TierOf(_tool)];
        if (radius <= 0f)
        {
            if (TryGetFloorTarget(out FloorDirt dirt))
            {
                dirt.Clean(_tool, amount);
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
            aimed.Clean(_tool, amount);
        }

        int found = Physics.OverlapSphereNonAlloc(hit.point, radius, nearby, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < found; i++)
        {
            if (nearby[i].TryGetComponent(out FloorDirt dirt) && dirt != aimed && CanReach(nearby[i], hit.point))
            {
                dirt.Clean(_tool, amount);
            }
        }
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
            CleanFloor(equipped);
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
