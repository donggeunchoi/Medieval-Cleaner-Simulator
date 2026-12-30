using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class ClockIvy : MonoBehaviour
{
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
        if (target >= 0 && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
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
        string hint = target < 0 ? "돌계단 위 전망대에서 담쟁이 다듬기" : "[F] 난간을 가린 담쟁이 다듬기";
        prompt.text = $"선택 조경   {trimmed}/{vines.Length}     {hint}";
    }

    private int FindVine()
    {
        int best = -1;
        float alignment = 0.78f;
        for (int i = 0; i < vines.Length; i++)
        {
            if (!vines[i].gameObject.activeSelf)
                continue;
            Vector3 delta = vines[i].position - view.position;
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
