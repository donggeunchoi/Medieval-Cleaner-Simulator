using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class HerbTransplant : MonoBehaviour
{
    [SerializeField] private Transform view;
    [SerializeField] private Transform[] starts;
    [SerializeField] private Transform[] pots;
    [SerializeField] private Text prompt;
    private static readonly string[] Names = { "박하", "라벤더", "금잔화" };
    private int held = -1;
    private int planted;
    private float hideAt;
    private int previous = -2;
    public bool IsComplete => planted == pots.Length;

    private void Update()
    {
        if (Time.timeScale == 0) return;
        if (IsComplete)
        {
            if (Time.time >= hideAt) prompt.enabled = false;
            return;
        }
        var targets = held < 0 ? starts : pots;
        int target = -1;
        float best = .82f;
        for (int i = 0; i < targets.Length; i++)
        {
            if (pots[i].gameObject.activeSelf) continue;
            Vector3 delta = targets[i].position - view.position;
            float alignment = Vector3.Dot(view.forward, delta.normalized);
            if (delta.sqrMagnitude <= 2.5f * 2.5f && alignment > best)
            {
                best = alignment;
                target = i;
            }
        }
        if (target >= 0 && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            if (held < 0)
            {
                starts[target].gameObject.SetActive(false);
                held = target;
            }
            else if (target == held)
            {
                pots[held].gameObject.SetActive(true);
                held = -1;
                planted++;
                if (IsComplete)
                {
                    prompt.text = "조경 완료   ·   약초 세 종류를 모두 옮겨 심었습니다";
                    hideAt = Time.time + 5f;
                    return;
                }
            }
            previous = -2;
            target = -1;
        }
        if (previous == target) return;
        previous = target;
        string hint;
        if (held < 0)
            hint = target < 0 ? "빗물받이 옆 마당의 묘상에서 모종 가져오기" : $"[F] {Names[target]} 모종 들기";
        else if (target == held)
            hint = $"[F] {Names[held]} 옮겨 심기";
        else
            hint = $"들고 있는 모종  {Names[held]}   ·   입구의 흰 띠 {held + 1}개 화분 찾기";
        prompt.text = $"선택 조경   {planted}/{pots.Length}     {hint}";
    }
}