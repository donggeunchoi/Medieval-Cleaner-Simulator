using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class KeyBindingMenu : MonoBehaviour
{
    [SerializeField] private Button[] rows;
    [SerializeField] private Text[] values;
    [SerializeField] private Button apply;
    [SerializeField] private Button reset;
    [SerializeField] private Button cancel;
    [SerializeField] private GameObject modal;
    [SerializeField] private Text message;
    [SerializeField] private Button exchange;
    [SerializeField] private Button reject;
    [SerializeField] private CanvasGroup list;

    private static readonly string[] names =
    {
        "앞으로", "뒤로", "왼쪽", "오른쪽", "달리기", "앉기", "상호작용", "가방",
        "청소 · 집기", "도구 휠", "게시판 넘기기", "조경", "귀중품 반환", "의뢰서 닫기", "연출 건너뛰기"
    };

    private GameObject settings;
    private Button opener;
    private int[] draft;
    private int editing = -1;
    private int conflict = -1;
    private int captureFrame;

    private void Awake()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            int index = i;
            rows[i].onClick.AddListener(() => Listen(index));
        }
        apply.onClick.AddListener(() =>
        {
            GameControls.Apply(draft);
            Back();
        });
        reset.onClick.AddListener(() =>
        {
            draft = GameControls.Copy(true);
            Refresh();
        });
        cancel.onClick.AddListener(Back);
        reject.onClick.AddListener(Back);
        exchange.onClick.AddListener(() =>
        {
            GameControls.Assign(draft, editing, draft[conflict]);
            Back();
        });
    }

    internal void Open(GameObject _settings, Button _opener)
    {
        settings = _settings;
        opener = _opener;
        draft = GameControls.Copy();
        settings.SetActive(false);
        gameObject.SetActive(true);
        Refresh();
        rows[0].Select();
    }

    private void Refresh()
    {
        for (int i = 0; i < values.Length; i++)
        {
            values[i].text = GameControls.Name(draft[i]);
        }
    }

    private void Listen(int _index)
    {
        editing = _index;
        captureFrame = Time.frameCount;
        list.interactable = false;
        EventSystem.current?.SetSelectedGameObject(null);
        exchange.gameObject.SetActive(false);
        reject.gameObject.SetActive(false);
        message.text = names[editing] + "에 사용할 키나 마우스 버튼을 누르세요.\nEsc로 취소";
        modal.SetActive(true);
    }

    private void LateUpdate()
    {
        if (editing < 0 || conflict >= 0 || captureFrame == Time.frameCount || !Application.isFocused)
        {
            return;
        }
        int code = GameControls.Capture();
        if (code == 0)
        {
            return;
        }
        int other = System.Array.IndexOf(draft, code);
        if (other < 0 || other == editing)
        {
            GameControls.Assign(draft, editing, code);
            Back();
            return;
        }

        conflict = other;
        message.text = $"{GameControls.Name(code)} 키는 ‘{names[other]}’에 사용 중입니다.\n‘{names[editing]}’와 키를 교환할까요?";
        exchange.gameObject.SetActive(true);
        reject.gameObject.SetActive(true);
        reject.Select();
    }

    internal void Back()
    {
        if (editing >= 0)
        {
            int previous = editing;
            editing = -1;
            conflict = -1;
            modal.SetActive(false);
            list.interactable = true;
            Refresh();
            rows[previous].Select();
            return;
        }
        gameObject.SetActive(false);
        settings.SetActive(true);
        opener.Select();
    }

    private void OnApplicationFocus(bool _focused)
    {
        if (!_focused && editing >= 0)
        {
            Back();
        }
    }
}
