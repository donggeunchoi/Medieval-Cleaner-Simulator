using System;
using UnityEngine;

// 도구 하나의 현재 등급과 등급별 모습. 모델은 Player.prefab에 배치해 두고 여기서는 표시만 바꾼다.
[Serializable]
internal sealed class ToolTierLook
{
    [SerializeField] private ToolWheel.ETier tier;
    [SerializeField] private GameObject[] basicParts = Array.Empty<GameObject>();
    [SerializeField] private GameObject[] tierParts = Array.Empty<GameObject>();
    [SerializeField] private GameObject[] models = Array.Empty<GameObject>();

    internal ToolWheel.ETier Tier => tier;

    internal void SetTier(ToolWheel.ETier _tier)
    {
        tier = _tier;
        Apply();
    }

    internal void Apply()
    {
        bool basic = tier == ToolWheel.ETier.Basic;
        foreach (GameObject part in basicParts)
        {
            part.SetActive(basic);
        }
        foreach (GameObject part in tierParts)
        {
            part.SetActive(!basic);
        }
        for (int i = 0; i < models.Length; i++)
        {
            models[i].SetActive(i == (int)tier - 1);
        }
    }
}
