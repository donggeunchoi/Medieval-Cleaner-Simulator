using UnityEngine;

// 현장에 귀중품을 숨겨 둘 자리. 의뢰를 시작할 때 뽑힌 자리에만 모델 하나를 보여 준다.
// 걷는 데 걸리지 않도록 충돌체를 두지 않으므로 모델이 차지하는 범위로 조준을 판단한다.
public sealed class ValuableSpot : MonoBehaviour
{
    [SerializeField] private GameObject[] models;
    // 작은 물건도 쉽게 고르도록 조준 범위를 넓힌다
    [SerializeField, Min(0f)] private float aimMargin = 0.08f;

    private GameObject shown;
    private Renderer body;

    internal void Show(int _tier)
    {
        shown = models[_tier];
        body = shown.GetComponentInChildren<Renderer>(true);
        shown.SetActive(true);
    }

    internal bool IsAimed(Ray _ray, float _reach)
    {
        Bounds bounds = body.bounds;
        bounds.Expand(aimMargin * 2f);
        return bounds.IntersectRay(_ray, out float distance) && distance <= _reach
            && !Physics.Raycast(_ray, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    // 손으로 가져갈 수 있게 모델을 내준다. 받은 쪽이 다 쓴 뒤 지운다
    internal Transform Take()
    {
        return shown.transform;
    }
}
