using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class RoyalBasil : MonoBehaviour, IFieldSceneBinding
{
    void IFieldSceneBinding.BindScene(Light _sun, Transform _eyes)
    {
        view = _eyes;
    }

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
        if (target >= 0 && GameControls.Down(GameAction.Plant))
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
        string hint = target < 0 ? "안뜰 화단에 수프용 바질 심기" : $"[{GameControls.Label(GameAction.Plant)}] 바질 심기";
        prompt.text = $"선택 조경   {planted}/{herbs.Length}     {hint}";
    }

    private int FindBed()
    {
        return QuestField.FindGardenTarget(view, herbs, 2.55f, false);
    }
}
