using UnityEngine;

// 빈손으로 붙잡고 좌클릭을 유지하면 조금씩 걷히는 물건. 천막, 꽃줄, 덮개, 솔잎과 퍼내는 재가 쓴다.
// 걷히는 모양은 메시의 첫 번째 블렌드 셰이프가 정하고, 다 걷은 뒤에도 정리된 모습으로 남는다.
// 두 번째 블렌드 셰이프가 있으면 중간에 들어 올려 아래 물건을 뚫지 않게 한다.
[RequireComponent(typeof(BoxCollider))]
public sealed class PullAway : MonoBehaviour, IMess
{
    [SerializeField] private string prompt;
    [SerializeField, Min(0.1f)] private float seconds = 1.8f;
    [SerializeField] private SkinnedMeshRenderer shape;
    [Header("막힌 물 (없으면 비워 둔다)")]
    [SerializeField] private Transform blockedWater;
    [SerializeField, Min(0.1f)] private float drainSeconds = 1.6f;

    [Header("퍼 담기 (한 번에 걷으면 0)")]
    [SerializeField, Min(0)] private int scoops;
    [SerializeField] private Transform container;
    [SerializeField, Min(0f)] private float containerRise = 0.16f;

    private const float fullWeight = 100f;
    // 통은 아래가 좁아 담긴 것도 바닥에서는 좁게 보여 준다
    private const float containerBottomWidth = 0.72f;
    private Vector3 containerRest;
    private Vector3 waterScale;
    private float drained;

    internal event System.Action ProgressChanged;
    public string Prompt => prompt;
    public float Progress { get; private set; }
    public bool IsCleared => Progress >= 1f;
    internal Renderer[] Parts { get; private set; }
    Renderer[] IMess.Parts => Parts;
    bool IMess.NeedsCleaning => !IsCleared;
    bool IMess.IsPainted => false;
    float IMess.Gap => 0.1f;

    private void Awake()
    {
        Parts = new Renderer[] { shape };
        // 막힌 것이 빠진 뒤 물이 내려가는 동안에만 Update를 돌린다.
        enabled = false;
        if (blockedWater != null)
        {
            waterScale = blockedWater.localScale;
        }
        if (container != null)
        {
            containerRest = container.localPosition;
            container.gameObject.SetActive(false);
        }
    }

    // 손을 떼거나 시선을 돌려도 걷은 만큼 유지된다. 이번 호출로 다 걷었으면 true를 돌려준다.
    internal bool Pull(float _deltaTime)
    {
        if (IsCleared)
        {
            return false;
        }

        Progress = Mathf.Clamp01(Progress + _deltaTime / seconds);
        float cleared = Cleared();
        shape.SetBlendShapeWeight(0, fullWeight * cleared);
        if (container != null)
        {
            Fill(cleared);
        }
        if (shape.sharedMesh.blendShapeCount > 1)
        {
            shape.SetBlendShapeWeight(1, IsCleared ? 0f : fullWeight * Mathf.Sin(Progress * Mathf.PI));
        }
        ProgressChanged?.Invoke();
        if (!IsCleared)
        {
            return false;
        }

        GetComponent<BoxCollider>().enabled = false;
        enabled = blockedWater != null;
        if (scoops > 0)
        {
            shape.enabled = false;
        }
        return true;
    }

    // 퍼내는 더미는 한 삽씩 끊어서 줄어든다
    private float Cleared()
    {
        if (scoops == 0)
        {
            return Mathf.SmoothStep(0f, 1f, Progress);
        }

        float scooped = Progress * scoops;
        int whole = Mathf.FloorToInt(scooped);
        return (whole + Mathf.SmoothStep(0f, 1f, scooped - whole)) / scoops;
    }

    private void Fill(float _amount)
    {
        float width = Mathf.Lerp(containerBottomWidth, 1f, _amount);
        container.gameObject.SetActive(_amount > 0f);
        container.localPosition = containerRest + Vector3.up * (containerRise * _amount);
        container.localScale = new Vector3(width, 1f, width);
    }

    private void Update()
    {
        drained = Mathf.Clamp01(drained + Time.deltaTime / drainSeconds);
        float left = 1f - Mathf.SmoothStep(0f, 1f, drained);
        blockedWater.localScale = new Vector3(waterScale.x * left, waterScale.y, waterScale.z * left);
        if (drained >= 1f)
        {
            blockedWater.gameObject.SetActive(false);
            enabled = false;
        }
    }
}
