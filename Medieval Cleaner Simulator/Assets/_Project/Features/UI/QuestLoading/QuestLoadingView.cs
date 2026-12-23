using System;
using System.Collections.Generic;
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

    private enum Step { Departing, Activating, Positioning, Rendering, Ready }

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
    private const float RenderTimeout = 15f;
    private const float FadeDuration = 0.4f;
    private Transform eyes;
    private Action activate;
    private Action position;
    private Step step;
    private float elapsed;
    private bool preview;
    private bool rendered;

    internal void Begin(QuestLetter _letter, Transform _eyes, Action _activate, Action _position, bool _preview = false)
    {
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
            bool matches = location.letterId == _letter.Id;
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
        gameObject.SetActive(true);
    }

    internal bool Advance(float _delta)
    {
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
                activate();
                SetStep(Step.Positioning, "도착 위치 설정 중");
                break;
            }
            case Step.Positioning:
            {
                position();
                elapsed = 0f;
                rendered = false;
                SetStep(Step.Rendering, "첫 화면 렌더링 중");
                RenderPipelineManager.endCameraRendering += OnCameraRendered;
                break;
            }
            case Step.Rendering:
            {
                elapsed += Time.unscaledDeltaTime;
                if (rendered || Application.isBatchMode)
                {
                    elapsed = 0f;
                    SetStep(Step.Ready, "현장 준비 완료");
                }
                else if (elapsed >= RenderTimeout)
                {
                    // 렌더 콜백 누락 시 완료를 가장하지 않고 조작을 복구한다.
                    Debug.LogWarning("첫 화면 렌더 확인 시간 초과. 로딩 화면을 닫습니다.", this);
                    gameObject.SetActive(false);
                    return true;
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
        step = _step;
        float fraction = (float)_step / (int)Step.Ready;
        fill.anchorMax = new Vector2(fraction, 1f);
        status.text = _message;
        percent.text = $"{Mathf.RoundToInt(fraction * 100f)}%";
    }

    private void OnCameraRendered(ScriptableRenderContext _context, Camera _camera)
    {
        if (_camera.transform == eyes)
        {
#if UNITY_EDITOR
            if (preview && UnityEditor.ShaderUtil.anythingCompiling)
            {
                return;
            }
#endif
            rendered = true;
            RenderPipelineManager.endCameraRendering -= OnCameraRendered;
        }
    }

    private void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -= OnCameraRendered;
        eyes = null;
        activate = null;
        position = null;
    }
}
