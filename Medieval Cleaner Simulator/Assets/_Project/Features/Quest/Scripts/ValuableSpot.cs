using UnityEngine;

// 현장의 고정 후보지. 오염의 원래 위치에 남겨 두고 청소 후에만 한 모델을 보여 준다.
public sealed class ValuableSpot : MonoBehaviour
{
    [SerializeField] private FloorDirt cover;
    [SerializeField] private GameObject[] models;

    internal bool Reveal(int _tier)
    {
        if (cover.Progress < 1f || models[_tier].activeSelf)
        {
            return false;
        }
        models[_tier].SetActive(true);
        return true;
    }
}
