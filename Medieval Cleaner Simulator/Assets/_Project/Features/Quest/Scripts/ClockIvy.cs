using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class ClockIvy : MonoBehaviour, IFieldSceneBinding
{
    void IFieldSceneBinding.BindScene(Light _sun, Transform _eyes)
    {
        view = _eyes;
    }

    [SerializeField] private Transform view;
    [SerializeField] private Transform[] vines;
    [SerializeField] private Text prompt;
    private int trimmed;
    private float hideAt;
    private int previous = -2;

    public bool IsComplete => trimmed == vines.Length;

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

        int target = FindVine();
        if (target >= 0 && GameControls.Down(GameAction.Plant))
        {
            vines[target].gameObject.SetActive(false);
            trimmed++;
            if (IsComplete)
            {
                prompt.text = "조경 완료   ·   전망대 난간의 담쟁이를 정리했습니다";
                hideAt = Time.time + 5f;
                return;
            }
            target = FindVine();
            previous = -2;
        }
        if (target == previous)
            return;
        previous = target;
        string hint = target < 0 ? "돌계단 위 전망대에서 담쟁이 다듬기" : $"[{GameControls.Label(GameAction.Plant)}] 난간을 가린 담쟁이 다듬기";
        prompt.text = $"선택 조경   {trimmed}/{vines.Length}     {hint}";
    }

    private int FindVine()
    {
        return QuestField.FindGardenTarget(view, vines, 2.3f, true);
    }
}
