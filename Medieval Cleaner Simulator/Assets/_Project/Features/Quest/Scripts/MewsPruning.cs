using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class MewsPruning : MonoBehaviour, IFieldSceneBinding
{
    void IFieldSceneBinding.BindScene(Light _sun, Transform _eyes)
    {
        view = _eyes;
    }

    [SerializeField] private Transform view;
    [SerializeField] private Transform[] branches;
    [SerializeField] private Text prompt;
    private int trimmed;
    private float hideAt;
    private int previous = -2;

    public bool IsComplete => trimmed == branches.Length;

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

        int target = FindBranch();
        if (target >= 0 && GameControls.Down(GameAction.Plant))
        {
            branches[target].gameObject.SetActive(false);
            trimmed++;
            if (IsComplete)
            {
                prompt.text = "조경 완료   ·   매의 비행로가 확보되었습니다";
                hideAt = Time.time + 5f;
                return;
            }
            target = FindBranch();
            previous = -2;
        }
        if (target == previous)
            return;
        previous = target;
        string hint = target < 0 ? "훈련장 금색 끈이 묶인 가지 다듬기" : $"[{GameControls.Label(GameAction.Plant)}] 비행로로 뻗은 가지 다듬기";
        prompt.text = $"선택 조경   {trimmed}/{branches.Length}     {hint}";
    }

    private int FindBranch()
    {
        return QuestField.FindGardenTarget(view, branches, 2.3f, true);
    }
}
