using System;
using System.Collections.Generic;
using Core.Managers;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public sealed class QuestLoadingView : MonoBehaviour
{
    [Serializable]
    private sealed class Location
    {
        [SerializeField] internal string letterId;
        [SerializeField] internal GameObject seal;
        [SerializeField] internal Texture2D first;
        [SerializeField] internal Texture2D second;
    }

    private enum Step { Departing, Activating, Preparing, Rendering, Ready }

    [SerializeField] private AudioSource departure;
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private RawImage background;
    [SerializeField] private Location[] locations;
    [SerializeField] private Text heading;
    [SerializeField] private Text place;
    [SerializeField] private Text story;
    [SerializeField] private Text client;
    [SerializeField] private Text status;
    [SerializeField] private Text percent;
    [SerializeField] private RectTransform fill;

    // 첫 아침과 정식 의뢰의 화면이 달라도 같은 현장은 직전 구도와 교대한다.
    private static readonly Dictionary<string, bool> lastView = new Dictionary<string, bool>();
    private FieldAssets assets;
    private int lastPercent;
    private const float FadeDuration = 0.4f;
    private Transform eyes;
    private Func<GameObject> activate;
    private Action position;
    private Step step;
    private float elapsed;
    private bool preview;
    private bool rendered;
    private const float StallSeconds = 45f;
    private float stalled;
    internal bool Delayed => stalled >= StallSeconds;

    internal void ReportDelay()
    {
        if (Delayed)
        {
            return;
        }
        stalled = StallSeconds;
        status.text = preview ? "준비 지연 · R 재시도" : "준비 지연 · Esc 복귀";
    }

    internal void Begin(QuestLetter _letter, Transform _eyes, Func<GameObject> _activate, Action _position, bool _preview = false)
    {
        assets ??= new FieldAssets();
        lastPercent = -1;
        rendered = false;
        preview = _preview;
        eyes = _eyes;
        activate = _activate;
        position = _position;
        heading.text = $"의뢰서  ·  {_letter.Id}";
        place.text = _letter.Place;
        int end = _letter.Story.IndexOf('\n');
        string excerpt = end < 0 ? _letter.Story : _letter.Story.Substring(0, end);
        story.text = $"“{excerpt}”";
        client.text = $"— {_letter.Client}";
        foreach (Location location in locations)
        {
            bool matches = location.letterId == QuestField.MapOf(_letter.Id);
            location.seal.SetActive(matches);
            if (matches)
            {
                bool alternate = lastView.TryGetValue(_letter.Id, out bool previous) && !previous;
#if UNITY_EDITOR
                // 테스트 씬은 Play를 다시 시작해도 같은 에디터 세션에서 다음 배경을 사용한다.
                if (preview)
                {
                    string key = "QuestLoadingView.Next." + _letter.Id;
                    alternate = UnityEditor.SessionState.GetBool(key, false);
                    UnityEditor.SessionState.SetBool(key, !alternate);
                }
#endif
                lastView[_letter.Id] = alternate;
                background.texture = alternate ? location.second : location.first;
            }
        }
        elapsed = 0f;
        panel.alpha = preview ? 1f : 0f;
        SetStep(Step.Departing, "의뢰지로 이동 중");
        ShowProgress();
        gameObject.SetActive(true);
        if (!preview)
        {
            SoundManager.PlayUiEffect(departure);
        }
    }

    internal bool Advance(float _delta)
    {
        // 지연은 복구 선택지만 열고, 준비 완료 판정은 그대로 유지한다.
        if (step != Step.Ready && !Delayed)
        {
            if (stalled + _delta >= StallSeconds)
            {
                ReportDelay();
            }
            else
            {
                stalled += _delta;
            }
        }
        switch (step)
        {
            case Step.Departing:
            {
                elapsed += _delta;
                panel.alpha = preview ? 1f : Mathf.SmoothStep(0f, 1f, elapsed / FadeDuration);
                if (elapsed >= FadeDuration)
                {
                    SetStep(Step.Activating, "현장 준비 중");
                }
                break;
            }
            case Step.Activating:
            {
                GameObject root = activate();
                if (!root)
                {
                    break;
                }
                position();
                assets.Collect(root);
                SetStep(Step.Preparing, "현장 자원 준비 중");
                break;
            }
            case Step.Preparing:
            {
                int previous = assets.Prepared;
                bool ready = assets.Prepare();
                if (assets.Failed)
                {
                    ReportDelay();
                }
                else if (!Delayed && assets.Prepared != previous)
                {
                    stalled = 0f;
                }
                ShowProgress();
                if (ready)
                {
                    SetStep(Step.Rendering, "첫 화면 렌더링 중");
                    RenderPipelineManager.endCameraRendering += OnCameraRendered;
                }
                break;
            }
            case Step.Rendering:
            {
#if UNITY_EDITOR
                if (UnityEditor.ShaderUtil.anythingCompiling)
                {
                    rendered = false;
                    break;
                }
#endif
                // 창 없는 검사는 Game 뷰가 자동으로 그려지지 않는다.
                if (!rendered && Application.isBatchMode && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    eyes.GetComponent<Camera>().Render();
                }
                if (rendered || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                {
                    RenderPipelineManager.endCameraRendering -= OnCameraRendered;
                    rendered = true;
                    ShowProgress();
                    elapsed = 0f;
                    SetStep(Step.Ready, "현장 준비 완료");
                }
                break;
            }
            case Step.Ready:
            {
                elapsed += _delta;
                panel.alpha = Mathf.SmoothStep(1f, 0f, elapsed / FadeDuration);
                if (elapsed >= FadeDuration)
                {
                    gameObject.SetActive(false);
                    return true;
                }
                break;
            }
        }
        return false;
    }

    private void SetStep(Step _step, string _message)
    {
        stalled = 0f;
        step = _step;
        status.text = _message;
    }

    private void ShowProgress()
    {
        // 마지막 한 건은 플레이어 카메라의 실제 렌더다. 올림으로 100%가 먼저 뜨지 않게 한다.
        int value = rendered ? 100 : assets.Prepared * 100 / (assets.Total + 1);
        if (lastPercent == value)
        {
            return;
        }
        lastPercent = value;
        fill.anchorMax = new Vector2(value / 100f, 1f);
        percent.text = $"{value}%";
    }

    private void OnCameraRendered(ScriptableRenderContext _context, Camera _camera)
    {
        if (_camera.transform != eyes)
        {
            return;
        }
#if UNITY_EDITOR
        if (UnityEditor.ShaderUtil.anythingCompiling)
        {
            return;
        }
#endif
        rendered = true;
    }

    private void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -= OnCameraRendered;
        assets?.Clear();
        eyes = null;
        activate = null;
        position = null;
    }
}
