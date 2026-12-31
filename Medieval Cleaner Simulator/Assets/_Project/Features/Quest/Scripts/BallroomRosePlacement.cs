using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BallroomRosePlacement : MonoBehaviour, IFieldSceneBinding
{
    void IFieldSceneBinding.BindScene(Light _sun, Transform _eyes)
    {
        view = _eyes;
    }

    [SerializeField] private Transform view;
    [SerializeField] private Transform[] pots;
    [SerializeField] private Transform[] starts;
    [SerializeField] private Transform[] windows;
    [SerializeField] private Text prompt;

    private readonly bool[] filled = new bool[2];
    private int carrying = -1;
    private int placed;
    private float hideAt;

    public bool IsComplete => placed == 2;

    private void Update()
    {
        if (IsComplete)
        {
            if (prompt.enabled && Time.time >= hideAt)
                prompt.enabled = false;
            return;
        }
        if (Time.timeScale == 0 || Keyboard.current == null)
            return;

        int index = Target();
        if (GameControls.Down(GameAction.Page) && carrying >= 0)
            ReturnPot();
        else if (GameControls.Down(GameAction.Plant) && index >= 0)
            Interact(index);

        string action = carrying < 0
            ? (Target() >= 0 ? $"[{GameControls.Label(GameAction.Plant)}] 장미 화분 들기" : "입구 양옆의 장미 화분을 양쪽 창가로 옮기세요")
            : (Target() >= 0 ? $"[{GameControls.Label(GameAction.Plant)}] 창가에 놓기" : $"빈 창가 받침대로 이동   [{GameControls.Label(GameAction.Page)}] 화분 돌려놓기");
        prompt.text = IsComplete ? "조경 완료   ·   양쪽 창가에 장미 화분을 놓았습니다" : $"선택 조경   {placed}/2     {action}";
    }

    // 화분을 든 채 현장을 떠나면 화분이 플레이어 카메라에 남는다
    private void OnDestroy()
    {
        if (carrying >= 0 && pots[carrying] != null)
            Destroy(pots[carrying].gameObject);
    }

    private int Target()
    {
        Transform[] anchors = carrying < 0 ? starts : windows;
        for (int i = 0; i < anchors.Length; i++)
        {
            if (carrying < 0 ? pots[i].parent != starts[i] : filled[i])
                continue;
            Vector3 offset = anchors[i].position + Vector3.up * 0.24f - view.position;
            if (offset.sqrMagnitude <= 5.76f && Vector3.Dot(view.forward, offset.normalized) > 0.66f)
                return i;
        }
        return -1;
    }

    private void ReturnPot()
    {
        SetPot(starts[carrying], Vector3.zero, 1f);
        carrying = -1;
    }

    private void Interact(int _index)
    {
        if (carrying < 0)
        {
            carrying = _index;
            SetPot(view, new Vector3(0.29f, -0.5f, 0.68f), 0.34f);
            return;
        }
        SetPot(windows[_index], Vector3.zero, 1f);
        carrying = -1;
        filled[_index] = true;
        placed++;
        if (IsComplete)
            hideAt = Time.time + 5f;
    }

    private void SetPot(Transform _anchor, Vector3 _offset, float _scale)
    {
        Transform pot = pots[carrying];
        pot.SetParent(_anchor, false);
        pot.localPosition = _offset;
        pot.localRotation = Quaternion.identity;
        pot.localScale = Vector3.one * _scale;
    }
}
