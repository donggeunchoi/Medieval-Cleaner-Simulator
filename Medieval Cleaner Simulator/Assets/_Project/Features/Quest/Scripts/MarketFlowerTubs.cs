using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class MarketFlowerTubs : MonoBehaviour, IFieldSceneBinding
{
    void IFieldSceneBinding.BindScene(Light _sun, Transform _eyes)
    {
        view = _eyes;
    }

    [SerializeField] private Transform view;
    [SerializeField] private Transform[] flowers;
    [SerializeField] private Transform[] guides;
    [SerializeField] private Text prompt;
    private int placed;
    private float hideAt;
    private int previous = -2;

    public bool IsComplete => placed == flowers.Length;

    private void Update()
    {
        if (IsComplete)
        {
            if (prompt.enabled && Time.time >= hideAt)
                prompt.enabled = false;
            return;
        }
        if (Time.timeScale == 0)
            return;

        int target = FindSpot();
        if (target >= 0 && GameControls.Down(GameAction.Plant))
        {
            guides[target].gameObject.SetActive(false);
            flowers[target].gameObject.SetActive(true);
            placed++;
            if (IsComplete)
            {
                prompt.text = "조경 완료   ·   수레 길 양옆에 꽃통을 놓았습니다";
                hideAt = Time.time + 5f;
                return;
            }
            target = FindSpot();
            previous = -2;
        }
        if (target == previous)
            return;
        previous = target;
        string hint = target < 0 ? "장터 입구 금색 원에 꽃통 놓기" : $"[{GameControls.Label(GameAction.Plant)}] 꽃통 놓기";
        prompt.text = $"선택 조경   {placed}/{flowers.Length}     {hint}";
    }

    private int FindSpot()
    {
        return QuestField.FindGardenTarget(view, flowers, 2.7f, false, _minHorizontalSquared: 0.81f);
    }
}
