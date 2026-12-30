using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class RoyalBasil : MonoBehaviour
{
    [SerializeField] private Transform view;
    [SerializeField] private Transform[] herbs;
    [SerializeField] private Text prompt;
    private int planted;
    private float hideAt;
    private int previous = -2;

    public bool IsComplete => planted == herbs.Length;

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

        int target = FindBed();
        if (target >= 0 && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            herbs[target].gameObject.SetActive(true);
            planted++;
            if (IsComplete)
            {
                prompt.text = "조경 완료   ·   화단 세 곳에 바질을 심었습니다";
                hideAt = Time.time + 5f;
                return;
            }
            target = FindBed();
            previous = -2;
        }
        if (target == previous)
            return;
        previous = target;
        string hint = target < 0 ? "안뜰 화단에 수프용 바질 심기" : "[F] 바질 심기";
        prompt.text = $"선택 조경   {planted}/{herbs.Length}     {hint}";
    }

    private int FindBed()
    {
        int best = -1;
        float alignment = 0.78f;
        for (int i = 0; i < herbs.Length; i++)
        {
            if (herbs[i].gameObject.activeSelf)
                continue;
            Vector3 delta = herbs[i].position - view.position;
            float score = Vector3.Dot(view.forward, delta.normalized);
            if (delta.sqrMagnitude <= 2.55f * 2.55f && score > alignment)
            {
                best = i;
                alignment = score;
            }
        }
        return best;
    }
}
