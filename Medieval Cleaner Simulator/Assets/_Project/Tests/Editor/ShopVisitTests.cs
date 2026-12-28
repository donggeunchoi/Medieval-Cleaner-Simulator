using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Main의 집에서 E 입력으로 상점에 가서 상인과 거래하고 집으로 돌아온다.
public sealed class ShopVisitTests
{
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const float Limit = 10f;

    // 실행 중 다른 창을 눌러 입력이 막힌 경우를 기능 실패와 구분한다.
    private static void RequireFocus()
    {
        Assume.That(Application.isFocused && Cursor.lockState == CursorLockMode.Locked, $"게임 화면의 포커스를 잃었다 (포커스 {Application.isFocused}, 커서 {Cursor.lockState})");
    }

    // EditMode 테스트의 yield 한 번은 게임의 한 프레임과 일치하지 않으므로 실제 프레임이 지날 때까지 기다린다.
    private static IEnumerator Frames()
    {
        int end = Time.frameCount + 3;
        while (Time.frameCount < end)
        {
            yield return null;
        }
    }

    private static IEnumerator PressE()
    {
        Keyboard keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        RequireFocus();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        yield return Frames();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return Frames();
    }

    private static IEnumerator WaitForControl(FirstPersonPlayer _player)
    {
        float limit = Time.realtimeSinceStartup + Limit;
        while (!_player.enabled && Time.realtimeSinceStartup < limit)
        {
            yield return null;
        }
        Assert.IsTrue(_player.enabled, "이동이 끝나면 다시 움직일 수 있다");
    }

    private static void StandBefore(FirstPersonPlayer _player, Vector3 _spot, Vector3 _target)
    {
        var body = _player.GetComponent<CharacterController>();
        body.enabled = false;
        // 시점은 이동 코드가 매 프레임 다시 정하므로 몸의 방향으로 조준한다.
        Vector3 look = new Vector3(_target.x - _spot.x, 0f, _target.z - _spot.z);
        _player.transform.SetPositionAndRotation(new Vector3(_spot.x, _player.transform.position.y, _spot.z), Quaternion.LookRotation(look));
        body.enabled = true;
        Physics.SyncTransforms();
    }

    [UnityTest]
    public IEnumerator PressE_VisitsShopTalksAndReturnsHome()
    {
        if (Application.isBatchMode)
        {
            Assert.Ignore("E 입력은 게임 화면 포커스와 커서 잠금이 필요하다. -batchmode 없이 실행한다.");
        }
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        InputSettings input = InputSystem.settings;
        InputSettings.EditorInputBehaviorInPlayMode editorBehavior = input.editorInputBehaviorInPlayMode;
        InputSettings.BackgroundBehavior backgroundBehavior = input.backgroundBehavior;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        yield return WaitForControl(player);
        // 바닥 청소를 끝낸 뒤의 HUD를 켠다.
        Object.FindAnyObjectByType<FirstMorning>().enabled = false;
        var hud = Object.FindAnyObjectByType<HomeEntrance>(FindObjectsInactive.Include);
        hud.gameObject.SetActive(true);
        yield return Frames();
        var data = new SerializedObject(hud);
        var place = (Text)data.FindProperty("placeName").objectReferenceValue;
        var prompt = (Text)data.FindProperty("promptText").objectReferenceValue;
        var sign = (Transform)data.FindProperty("shopSign").objectReferenceValue;
        var door = (Transform)data.FindProperty("shopDoor").objectReferenceValue;

        StandBefore(player, sign.position - sign.forward * 1.3f, sign.position);
        yield return Frames();
        RequireFocus();
        Assert.IsTrue(prompt.gameObject.activeInHierarchy);
        Assert.AreEqual("[E]  상점으로 가기", prompt.text);
        yield return PressE();
        yield return WaitForControl(player);
        Assert.AreEqual("도구 상점", place.text);

        var interaction = new SerializedObject(Object.FindAnyObjectByType<VillageInteractionView>());
        var panel = (GameObject)interaction.FindProperty("panel").objectReferenceValue;
        Assert.IsFalse(panel.activeSelf, "입장 직후에는 상품 설명이 진열대를 가리지 않는다");

        var spot = GameObject.Find("Keeper spot").transform;
        StandBefore(player, spot.position + Vector3.back * 1.8f, spot.position + Vector3.up * 1.4f);
        yield return Frames();
        yield return PressE();
        var screen = Object.FindAnyObjectByType<ShopScreen>();
        Assert.IsTrue(screen.IsOpen, "대사 없이 상점 화면이 열린다");
        Assert.IsFalse(Object.FindAnyObjectByType<NpcTalkView>().transform.Find("Subtitle").gameObject.activeSelf);
        screen.Close();
        yield return WaitForControl(player);
        Assert.AreEqual("도구 상점", place.text);

        StandBefore(player, door.position - door.forward * 1.3f, door.position);
        yield return Frames();
        Assert.AreEqual("[E]  집으로 돌아가기", prompt.text);
        yield return PressE();
        yield return WaitForControl(player);
        Assert.AreEqual("내 집", place.text);
        input.editorInputBehaviorInPlayMode = editorBehavior;
        input.backgroundBehavior = backgroundBehavior;
        yield return new ExitPlayMode();
    }
}
