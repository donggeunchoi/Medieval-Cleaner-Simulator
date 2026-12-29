using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class MewsPruning : MonoBehaviour
{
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
        if (target >= 0 && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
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
        string hint = target < 0 ? "훈련장 금색 끈이 묶인 가지 다듬기" : "[F] 비행로로 뻗은 가지 다듬기";
        prompt.text = $"선택 조경   {trimmed}/{branches.Length}     {hint}";
    }

    private int FindBranch()
    {
        int best = -1;
        float alignment = 0.78f;
        for (int i = 0; i < branches.Length; i++)
        {
            if (!branches[i].gameObject.activeSelf)
                continue;
            Vector3 delta = branches[i].position - view.position;
            float score = Vector3.Dot(view.forward, delta.normalized);
            if (delta.sqrMagnitude <= 2.3f * 2.3f && score > alignment)
            {
                best = i;
                alignment = score;
            }
        }
        return best;
    }
}
