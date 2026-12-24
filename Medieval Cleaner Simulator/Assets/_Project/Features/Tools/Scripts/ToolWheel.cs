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

    [SerializeField] private Texture2D[] faces;
    [SerializeField] private Transform mopGrip;
    [SerializeField] private Transform brushGrip;
    [SerializeField] private Transform clothGrip;
    [SerializeField, Min(0.1f)] private float floorCleaningSeconds = 1.85f;
    private const float wheelLiftRatio = 0.05f;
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
    private Vector2 pointer;
    private Vector3 restPosition;
    private Transform activeGrip;
    private Vector3 brushStart;
    private float phase;
    internal bool IsOpen { get; private set; }
    internal ETool Selection { get; private set; }
    internal bool HasWipingTool => activeGrip != null;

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

    internal bool TryGetFloorTarget(out FloorDirt _target)
    {
        _target = null;
        return Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, reach,
                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) &&
               hit.collider.TryGetComponent(out _target);
    }

    private void CleanFloor(ETool _tool)
    {
        if (TryGetFloorTarget(out FloorDirt dirt))
        {
            dirt.Clean(_tool, Time.deltaTime / floorCleaningSeconds);
        }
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
        float angle = Mathf.Max(0f, phase - approachTime) * passes * 2f * Mathf.PI / floorCleaningSeconds;
        Vector3 contact = new Vector3(0.07f + Mathf.Sin(angle) * halfWidth, 0.018f, restPosition.z + 0.2f);
        activeGrip.localPosition = Vector3.Lerp(brushStart, contact, t);
        if (phase >= approachTime)
        {
            CleanFloor(equipped);
        }
    }

    private void OnGUI()
    {
        if (!IsOpen || Event.current.type != EventType.Repaint)
        {
            return;
        }

        float size = Mathf.Min(Screen.width, Screen.height) * 0.72f;
        Rect area = new Rect((Screen.width - size) * 0.5f, (Screen.height - size) * 0.5f - Screen.height * wheelLiftRatio, size, size);
        GUI.DrawTexture(area, faces[(int)Selection]);
    }
}
