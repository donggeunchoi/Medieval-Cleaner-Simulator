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
    [System.Serializable]
    private class FieldPlan
    {
        [SerializeField] internal QuestField source;
        [SerializeField] internal GameObject drawing;
        [SerializeField] internal Vector2 center;
        [SerializeField] internal float scale;
    }

    [SerializeField] private FieldPlan[] plans;
    // 의뢰 현장이 있는 씬에서만 연결한다.
    [SerializeField] private MapDebrisView debris;
    [SerializeField] private SurfaceProgressView preview;
    private FieldPlan currentPlan;
    private Transform fieldRoot;

    internal void ShowField(QuestField _field)
    {
        currentPlan = null;
        fieldRoot = _field ? _field.transform : null;
        foreach (var plan in plans)
        {
            bool selected = _field && plan.source.LetterId == _field.LetterId;
            plan.drawing.SetActive(selected);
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
            if (counts[i] == 0)
            {
                continue;
            }
            int percent = Mathf.FloorToInt(100f * totals[i] / counts[i]);
            if (preview)
            {
                percent = 100 - percent;
            }
            if (last[i] != percent)
            {
                last[i] = percent;
                percentages[i].text = $"{percent}%";
            }
        }
    }

    private void LateUpdate()
    {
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
            pins[i].anchoredPosition = new Vector2(Mathf.Clamp(point.x, -159, 159), Mathf.Clamp(point.y, -105, 105));
            if (i == 0)
            {
                pins[i].localRotation = Quaternion.Euler(0, 0, (fieldRoot ? fieldRoot.eulerAngles.y : 0f) - target.eulerAngles.y);
            }
        }
    }
}