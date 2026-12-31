using System;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 조준한 NPC에게 E로 말을 걸고 대사 한 줄을 자막으로 보여 준다. 이동과 시점은 막지 않는다.
// 상인이면 대사 없이 상점 화면을 바로 연다.
public sealed class NpcTalkView : MonoBehaviour
{
    [SerializeField] private Transform eyes;
    [SerializeField] private FirstPersonPlayer movement;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private ToolWheel wheel;
    [SerializeField] private GameObject prompt;
    [SerializeField] private GameObject subtitle;
    [SerializeField] private Text action;
    [SerializeField] private Text promptKey;
    // 상점 화면이 없는 씬에서는 비워 둔다. 상인도 대사로 대답한다
    [SerializeField] private ShopVisit shop;
    [SerializeField] private Text speaker;
    [SerializeField] private Text line;
    [SerializeField, Min(0f)] private float reach = 2.2f;
    [SerializeField, Min(0f)] private float subtitleSeconds = 3f;

    private readonly SerialDisposable hideTimer = new SerialDisposable();

    private void Update()
    {
        NpcTalk target = CanTalk() ? AimedNpc() : null;
        prompt.SetActive(target != null);
        if (target == null)
        {
            return;
        }
        bool trading = shop != null && target.KeepsShop;
        promptKey.text = $"[{GameControls.Label(GameAction.Interact)}]";
        action.text = trading ? "거래하기" : "말 걸기";
        if (Keyboard.current == null || !GameControls.Down(GameAction.Interact))
        {
            return;
        }
        if (trading)
        {
            shop.Open();
            return;
        }
        Say(target);
    }

    private bool CanTalk()
    {
        return Application.isFocused && Cursor.lockState == CursorLockMode.Locked && movement.enabled && hands.enabled && !wheel.IsOpen && !hands.Window.Active;
    }

    internal bool IsAimingAtNpc => isActiveAndEnabled && AimedNpc() != null;

    private NpcTalk AimedNpc()
    {
        if (!Physics.Raycast(eyes.position, eyes.forward, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return null;
        }
        return hit.collider.TryGetComponent(out NpcTalk npc) ? npc : null;
    }

    private void Say(NpcTalk _npc)
    {
        speaker.text = _npc.SpeakerName;
        line.text = _npc.NextLine();
        subtitle.SetActive(true);
        // 다시 말을 걸면 이전 타이머를 버리고 새 대사의 표시 시간을 처음부터 센다.
        hideTimer.Disposable = Observable.Timer(TimeSpan.FromSeconds(subtitleSeconds)).Subscribe(_ => subtitle.SetActive(false));
    }

    private void OnDisable()
    {
        hideTimer.Disposable = Disposable.Empty;
        prompt.SetActive(false);
        subtitle.SetActive(false);
    }

    private void OnDestroy()
    {
        hideTimer.Dispose();
    }
}
