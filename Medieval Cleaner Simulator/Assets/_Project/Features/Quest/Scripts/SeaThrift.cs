using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class SeaThrift : MonoBehaviour
{
    [SerializeField] private Transform view;
    [SerializeField] private Transform[] flowers;
    [SerializeField] private Text prompt;
    private int planted;
    private float hideAt;
    private int previous = -2;

    public bool IsComplete => planted == flowers.Length;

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

        int target = FindPot();
        if (target >= 0 && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            flowers[target].gameObject.SetActive(true);
            planted++;
            if (IsComplete)
            {
                prompt.text = "조경 완료   ·   토분 세 곳에 아르메리아를 심었습니다";
                hideAt = Time.time + 5f;
                return;
            }
            target = FindPot();
            previous = -2;
        }
        if (target == previous)
            return;
        previous = target;
        string hint = target < 0 ? "방파제 오른쪽 토분에 아르메리아 심기" : "[F] 아르메리아 심기";
        prompt.text = $"선택 조경   {planted}/{flowers.Length}     {hint}";
    }

    private int FindPot()
    {
        int best = -1;
        float alignment = 0.78f;
        for (int i = 0; i < flowers.Length; i++)
        {
            if (flowers[i].gameObject.activeSelf)
                continue;
            Vector3 delta = flowers[i].position - view.position;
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
