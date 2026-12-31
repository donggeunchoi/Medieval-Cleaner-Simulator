using UniRx;
using UnityEngine;
using UnityEngine.UI;

public sealed class FieldHudView : MonoBehaviour
{
    [SerializeField] private UserManager user;
    [SerializeField] private Text gold;
    [SerializeField] private Text silver;
    [SerializeField] private Vector2 origin;
    [SerializeField] private float pixelsPerUnit;
    [SerializeField] private Transform[] targets;
    [SerializeField] private RectTransform[] pins;
    [SerializeField] private DirtSurface[] surfaces;
    [SerializeField] private Text[] percentages;
    // 층이 나뉜 현장의 한 층. height는 현장 원점에서 잰 바닥 높이다
    [System.Serializable]
    private class PlanFloor
    {
        [SerializeField] internal GameObject drawing;
        [SerializeField] internal float height;
    }

    [System.Serializable]
    private class FieldPlan
    {
        [SerializeField] internal string letterId;
        [SerializeField] internal GameObject drawing;
        [SerializeField] internal Vector2 center;
        [SerializeField] internal float scale;
        // 단층 현장은 비워 둔다. 아래층부터 순서대로 넣는다
        [SerializeField] internal PlanFloor[] floors = System.Array.Empty<PlanFloor>();
    }

    [SerializeField] private FieldPlan[] plans;
    // 의뢰 현장이 있는 씬에서만 연결한다.
    [SerializeField] private MapDebrisView debris;
    [SerializeField] private SurfaceProgressView preview;
    // 의뢰 없이 현장 하나만 여는 테스트 씬의 층
    [SerializeField] private PlanFloor[] previewFloors = System.Array.Empty<PlanFloor>();
    // 계단을 거의 다 올라 다음 층 바닥이 눈높이에 들어올 때 도면을 바꾼다
    private const float FloorMargin = 1f;
    private FieldPlan currentPlan;
    private Transform fieldRoot;
    private int shownFloor = -1;

    internal void ShowField(QuestField _field)
    {
        currentPlan = null;
        shownFloor = -1;
        fieldRoot = _field ? _field.transform : null;
        foreach (var plan in plans)
        {
            bool selected = _field && plan.letterId == QuestField.MapOf(_field.LetterId);
            if (plan.drawing.activeSelf != selected)
            {
                plan.drawing.SetActive(selected);
            }
            if (selected)
            {
                currentPlan = plan;
            }
        }
        if (currentPlan == null)
        {
            debris.Show(null, Vector2.zero, 0f);
        }
        else
        {
            debris.Show(_field, currentPlan.center, currentPlan.scale);
        }
    }

    private readonly float[] totals = new float[5];
    private readonly int[] counts = new int[5];
    private readonly int[] last = { -1, -1, -1, -1, -1 };

    [SerializeField] private Text wheelHint;

    private void OnEnable()
    {
        GameControls.Changed += RefreshControls;
        RefreshControls();
    }

    private void OnDisable()
    {
        GameControls.Changed -= RefreshControls;
    }

    private void RefreshControls()
    {
        if (wheelHint)
        {
            wheelHint.text = GameControls.Label(GameAction.Wheel) + " 유지";
        }
    }

    private void Start()
    {
        if (UserManager.Instance != null)
        {
            user = UserManager.Instance;
        }
        user.Changed.Subscribe(_ => RefreshBalance()).AddTo(this);
        RefreshBalance();
        if (preview)
        {
            debris.ShowPreview(origin, pixelsPerUnit);
            counts[0] = preview.Litter.Count + preview.PullTargets.Count;
            preview.TargetsChanged += RefreshWork;
        }
        foreach (var surface in surfaces)
        {
            if (!preview)
            {
                surface.ProgressChanged += RefreshWork;
            }
            counts[Group(surface)]++;
        }
        RefreshWork();
    }

    private void OnDestroy()
    {
        if (preview)
        {
            preview.TargetsChanged -= RefreshWork;
        }
        foreach (var surface in surfaces)
        {
            surface.ProgressChanged -= RefreshWork;
        }
    }

    private static int Group(DirtSurface _surface)
    {
        return _surface is FloorDirt floor ? (int)floor.RequiredTool : 0;
    }

    private void RefreshBalance()
    {
        gold.text = $"{user.Gold:N0} 금화";
        silver.text = $"{user.Silver:N0} 은화";
    }

    private void RefreshWork()
    {
        System.Array.Clear(totals, 0, totals.Length);
        foreach (var surface in surfaces)
        {
            totals[Group(surface)] += surface.Progress;
        }
        if (preview)
        {
            foreach (var item in preview.Litter)
            {
                totals[0] += item.IsCollected ? 1f : 0f;
            }
            foreach (var pull in preview.PullTargets)
            {
                totals[0] += pull.Progress;
            }
        }
        for (int i = 0; i < percentages.Length; i++)
        {
            // 단독 현장은 해당 도구의 숫자 칸만 배치할 수 있다. 전체 청결도는 별도로 집계한다.
            if (counts[i] == 0 || !percentages[i])
            {
                continue;
            }
            int percent = Mathf.FloorToInt(100f * totals[i] / counts[i]);
            if (last[i] != percent)
            {
                last[i] = percent;
                percentages[i].text = $"{percent}%";
            }
        }
    }

    // 위아래 층의 오염이 한 도면에 겹치지 않게 플레이어가 있는 층만 보여 준다
    private void ShowFloor()
    {
        PlanFloor[] floors = currentPlan == null ? previewFloors : currentPlan.floors;
        if (floors.Length == 0 || (currentPlan == null && !preview))
        {
            return;
        }
        Vector3 player = targets[0].position;
        float height = fieldRoot ? fieldRoot.InverseTransformPoint(player).y : player.y;
        int floor = 0;
        for (int i = 1; i < floors.Length; i++)
        {
            if (height >= floors[i].height - FloorMargin)
            {
                floor = i;
            }
        }
        if (floor == shownFloor)
        {
            return;
        }
        shownFloor = floor;
        for (int i = 0; i < floors.Length; i++)
        {
            floors[i].drawing.SetActive(i == floor);
        }
        float lowest = floor == 0 ? float.NegativeInfinity : floors[floor].height - FloorMargin;
        float highest = floor == floors.Length - 1 ? float.PositiveInfinity : floors[floor + 1].height - FloorMargin;
        debris.ShowBetween(lowest, highest);
    }

    private void LateUpdate()
    {
        ShowFloor();
        for (int i = 0; i < targets.Length; i++)
        {
            Transform target = targets[i];
            bool visible = target && target.gameObject.activeInHierarchy;
            if (pins[i].gameObject.activeSelf != visible)
            {
                pins[i].gameObject.SetActive(visible);
            }
            if (!visible)
            {
                continue;
            }
            Vector3 world = target.position;
            // 현장 사본은 마을 바깥에 배치되므로 원본 도면의 로컬 좌표로 환산한다.
            Vector3 position = fieldRoot ? fieldRoot.InverseTransformPoint(world) : world;
            Vector2 center = currentPlan == null ? origin : currentPlan.center;
            float scale = currentPlan == null ? pixelsPerUnit : currentPlan.scale;
            Vector2 point = (new Vector2(position.x, position.z) - center) * scale;
            var anchor = new Vector2(Mathf.Clamp(point.x, -159, 159), Mathf.Clamp(point.y, -105, 105));
            if (!pins[i].anchoredPosition.Equals(anchor))
            {
                pins[i].anchoredPosition = anchor;
            }
            if (i == 0)
            {
                pins[i].localRotation = Quaternion.Euler(0, 0, (fieldRoot ? fieldRoot.eulerAngles.y : 0f) - target.eulerAngles.y);
            }
        }
    }
}