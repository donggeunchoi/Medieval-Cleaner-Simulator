using UnityEngine;

// 모종을 심은 자리의 모습. 손으로 심는 동안 구덩이, 모종, 덮은 흙을 따로 보여 준다.
public sealed class PlantBed : MonoBehaviour
{
    [SerializeField] private GameObject hole;
    [SerializeField] private Transform soil;
    [SerializeField] private Transform seedling;

    internal GameObject Hole => hole;
    internal Transform Soil => soil;
    internal Transform Seedling => seedling;
}
