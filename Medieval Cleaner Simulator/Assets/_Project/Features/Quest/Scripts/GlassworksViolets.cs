using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class GlassworksViolets : MonoBehaviour, IFieldSceneBinding
{
    void IFieldSceneBinding.BindScene(Light _sun, Transform _eyes)
    {
        view = _eyes;
    }

    [SerializeField] private Transform view;
    [SerializeField] private Transform[] wilted;
    [SerializeField] private Transform[] violets;
    [SerializeField] private Text prompt;
    private int planted;
    private float hideAt;
    private int previous = -2;

    public bool IsComplete => planted == violets.Length;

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
        if (target >= 0 && GameControls.Down(GameAction.Plant))
        {
            if (wilted[target].gameObject.activeSelf)
                wilted[target].gameObject.SetActive(false);
            else
            {
                violets[target].gameObject.SetActive(true);
                planted++;
                if (IsComplete)
                {
                    prompt.text = "조경 완료   ·   창가에 제비꽃을 모두 심었습니다";
                    hideAt = Time.time + 5f;
                    return;
                }
                target = FindPot();
            }
            previous = -2;
        }
        if (target == previous)
            return;
        previous = target;
        string hint = target < 0 ? "오른쪽 창가 화분에 제비꽃 심기" :
            wilted[target].gameObject.activeSelf ? $"[{GameControls.Label(GameAction.Plant)}] 시든 꽃 뽑기" : $"[{GameControls.Label(GameAction.Plant)}] 제비꽃 심기";
        prompt.text = $"선택 조경   {planted}/{violets.Length}     {hint}";
    }

    private int FindPot()
    {
        return QuestField.FindGardenTarget(view, violets, 2.3f, false);
    }
}
