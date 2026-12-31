using System;
using UnityEngine;
using UnityEngine.UI;
using Core.Managers;

public sealed class GamePauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject main;
    [SerializeField] private Button bindingsButton;
    [SerializeField] private KeyBindingMenu bindings;
    [SerializeField] private GameObject settings;
    [SerializeField] private GameObject confirmation;
    [SerializeField] private Button resume;
    [SerializeField] private Button abandon;
    [SerializeField] private Image abandonBorder;
    [SerializeField] private Text abandonLabel;
    [SerializeField] private Button options;
    [SerializeField] private Button quit;
    [SerializeField] private Button cancel;
    [SerializeField] private Button confirm;
    [SerializeField] private Button back;
    [SerializeField] private Slider volume;
    [SerializeField] private Slider sensitivity;
    [SerializeField] private Text volumeValue;
    [SerializeField] private Text sensitivityValue;
    [SerializeField] private Text question;
    [SerializeField] private Text detail;
    [SerializeField] private Text action;

    private FirstPersonPlayer player;
    private Action<bool> closed;
    private float previousTimeScale;
    private Color borderColor;
    private Color fillColor;
    private Color labelColor;
    internal const string SensitivityKey = "Player.LookSensitivity";
    private bool quitting;
    private bool warnedAboutLoss;
    private int openedFrame;

    private void Awake()
    {
        borderColor = abandonBorder.color;
        fillColor = abandon.targetGraphic.color;
        labelColor = abandonLabel.color;
        resume.onClick.AddListener(() => Close(false));
        abandon.onClick.AddListener(() => Ask(false));
        options.onClick.AddListener(ShowSettings);
        bindingsButton.onClick.AddListener(() => bindings.Open(settings, bindingsButton));
        quit.onClick.AddListener(() => Ask(true));
        cancel.onClick.AddListener(Back);
        confirm.onClick.AddListener(Confirm);
        back.onClick.AddListener(Back);
        volume.onValueChanged.AddListener(SetVolume);
        sensitivity.onValueChanged.AddListener(SetSensitivity);
    }

    internal void Open(FirstPersonPlayer _player, bool _canAbandon, Action<bool> _closed)
    {
        player = _player;
        UserManager.Instance?.RetrySave();
        closed = _closed;
        previousTimeScale = Time.timeScale;
        openedFrame = Time.frameCount;
        Time.timeScale = 0f;
        main.SetActive(true);
        settings.SetActive(false);
        confirmation.SetActive(false);
        gameObject.SetActive(true);
        abandon.interactable = _canAbandon;
        abandonBorder.color = _canAbandon ? borderColor : new Color32(104, 104, 104, 255);
        abandon.targetGraphic.color = _canAbandon ? fillColor : new Color32(54, 54, 54, 255);
        abandonLabel.color = _canAbandon ? labelColor : new Color32(185, 185, 185, 255);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        resume.Select();
    }

    internal void HandleInput(bool _escape, bool _use)
    {
        if (Time.frameCount == openedFrame)
        {
            return;
        }
        if (bindings.gameObject.activeSelf)
        {
            if (_escape)
            {
                bindings.Back();
            }
            return;
        }
        if (_escape)
        {
            Back();
        }
        else if (_use && confirmation.activeSelf)
        {
            Confirm();
        }
    }

    private void ShowSettings()
    {
        main.SetActive(false);
        settings.SetActive(true);
        volume.Select();
        volume.SetValueWithoutNotify(SoundManager.MasterPercent);
        sensitivity.SetValueWithoutNotify(player.LookSensitivity * 100f);
        volumeValue.text = $"{volume.value:0}%";
        sensitivityValue.text = $"{sensitivity.value:0}%";
    }

    private void SetVolume(float _value)
    {
        SoundManager.SetMaster(_value);
        volumeValue.text = $"{_value:0}%";
    }

    private void SetSensitivity(float _value)
    {
        player.LookSensitivity = _value / 100f;
        PlayerPrefs.SetFloat(SensitivityKey, player.LookSensitivity);
        sensitivityValue.text = $"{_value:0}%";
    }

    private void Ask(bool _quit)
    {
        if (!_quit && !abandon.interactable)
        {
            return;
        }
        quitting = _quit;
        warnedAboutLoss = false;
        question.text = _quit ? "게임을 종료하시겠습니까?" : "의뢰를 포기하시겠습니까?";
        if (_quit)
        {
            detail.text = UserManager.Instance && UserManager.Instance.SavePending
                ? "저장 실패 · 종료 시 다시 시도합니다.\n최근 진행을 잃을 수 있습니다."
                : "수락한 의뢰는 처음부터 시작합니다.\n게시판 해금 단계는 유지됩니다.";
        }
        else
        {
            detail.text = "이번 진행 상황과 보상은 남지 않습니다.\n같은 의뢰를 다시 수락할 수 있습니다.";
        }
        action.text = _quit ? "게임 종료" : "의뢰 포기";
        main.SetActive(false);
        confirmation.SetActive(true);
        cancel.Select();
    }

    private void Confirm()
    {
        if (!confirmation.activeSelf)
        {
            return;
        }
        if (quitting)
        {
            if (UserManager.Instance && UserManager.Instance.SavePending)
            {
                UserManager.Instance.RetrySave();
                if (UserManager.Instance.SavePending && !warnedAboutLoss)
                {
                    detail.text = "저장 실패 · 종료하면 최근 진행을 잃을 수 있습니다. 취소 후 다시 시도하세요.";
                    warnedAboutLoss = true;
                    action.text = "저장 없이 종료";
                    return;
                }
            }
            LobbyUIManagers.ExitGame();
            return;
        }
        Close(true);
    }

    private void Back()
    {
        if (main.activeSelf)
        {
            Close(false);
            return;
        }
        if (settings.activeSelf)
        {
            PlayerPrefs.Save();
        }
        settings.SetActive(false);
        confirmation.SetActive(false);
        main.SetActive(true);
        resume.Select();
    }

    private void Close(bool _abandon)
    {
        Action<bool> callback = closed;
        gameObject.SetActive(false);
        callback?.Invoke(_abandon);
    }

    private void OnDisable()
    {
        if (closed != null)
        {
            Time.timeScale = previousTimeScale;
            closed = null;
            player = null;
        }
    }
}
