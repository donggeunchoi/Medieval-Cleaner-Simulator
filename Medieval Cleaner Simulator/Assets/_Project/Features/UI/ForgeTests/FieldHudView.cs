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
        foreach (var surface in surfaces)
        {
            surface.ProgressChanged += RefreshWork;
            counts[Group(surface)]++;
        }
        RefreshWork();
    }

    private void OnDestroy()
    {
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
        for (int i = 0; i < percentages.Length; i++)
        {
            if (counts[i] == 0)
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
            Vector2 point = (new Vector2(world.x, world.z) - origin) * pixelsPerUnit;
            pins[i].anchoredPosition = new Vector2(Mathf.Clamp(point.x, -159, 159), Mathf.Clamp(point.y, -105, 105));
            if (i == 0)
            {
                pins[i].localRotation = Quaternion.Euler(0, 0, -target.eulerAngles.y);
            }
        }
    }
}