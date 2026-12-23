using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Shopkeeper_Test 씬을 Play하고 E 입력으로 상인에게 말을 거는 과정을 시험한다.
public sealed class ShopkeeperTalkTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/Shopkeeper_Test.unity";
    private const string Greeting = "어서 와요. 천천히 둘러봐요.";

    // 실행 중 다른 창을 눌러 입력이 막힌 경우를 기능 실패와 구분한다.
    private static void RequireFocus()
    {
        Assume.That(Application.isFocused && Cursor.lockState == CursorLockMode.Locked, $"게임 화면의 포커스를 잃었다 (포커스 {Application.isFocused}, 커서 {Cursor.lockState})");
    }

    // EditMode 테스트의 yield 한 번은 게임의 한 프레임과 일치하지 않으므로 실제 프레임이 지날 때까지 기다린다.
    private static IEnumerator Frames()
    {
        int end = Time.frameCount + 2;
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
        RequireFocus();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return Frames();
    }

    // EditMode 테스트의 yield는 WaitForSeconds를 기다리지 않으므로 게임 시간을 직접 잰다.
    private static IEnumerator Wait(float _seconds)
    {
        float end = Time.time + _seconds;
        while (Time.time < end)
        {
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator PressE_ShowsGreetingThenVariedLinesAndHides()
    {
        if (Application.isBatchMode)
        {
            Assert.Ignore("말 걸기는 게임 화면 포커스와 커서 잠금이 필요하다. -batchmode 없이 실행한다.");
        }
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        InputSettings input = InputSystem.settings;
        InputSettings.EditorInputBehaviorInPlayMode editorBehavior = input.editorInputBehaviorInPlayMode;
        InputSettings.BackgroundBehavior backgroundBehavior = input.backgroundBehavior;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Transform ui = Object.FindAnyObjectByType<NpcTalkView>().transform;
        GameObject prompt = ui.Find("Prompt").gameObject;
        GameObject subtitle = ui.Find("Subtitle").gameObject;
        Text line = ui.Find("Subtitle/Line").GetComponent<Text>();
        Transform player = Object.FindAnyObjectByType<FirstPersonPlayer>().transform;
        // Play 직후에는 창 포커스와 커서 잠금이 자리 잡는 데 몇 프레임이 걸릴 수 있다.
        int firstFrame = Time.frameCount;
        float limit = Time.time + 1f;
        while (!prompt.activeSelf && Time.time < limit)
        {
            yield return null;
        }
        string state = $"프레임 {Time.frameCount - firstFrame}, 포커스 {Application.isFocused}, 커서 {Cursor.lockState}, 시선 {Camera.main.transform.eulerAngles}";
        Assume.That(Quaternion.Angle(Camera.main.transform.rotation, Quaternion.identity) < 1f, "실행 중 마우스가 움직여 시선이 돌아갔다 (" + state + ")");
        Assert.IsTrue(prompt.activeSelf, "상인을 조준하면 안내가 보인다 (" + state + ")");
        Assert.IsFalse(subtitle.activeSelf);

        yield return PressE();
        Assert.IsTrue(subtitle.activeSelf);
        Assert.AreEqual(Greeting, line.text, "첫마디는 인사다");
        Assert.AreEqual("상점 주인", ui.Find("Subtitle/Speaker").GetComponent<Text>().text);

        HashSet<string> heard = new HashSet<string>();
        string before = line.text;
        for (int i = 0; i < 40; i++)
        {
            yield return PressE();
            Assert.AreNotEqual(before, line.text, "같은 대사가 이어지지 않는다");
            Assert.LessOrEqual(line.preferredWidth, line.rectTransform.rect.width, line.text + " 대사가 틀을 넘는다");
            before = line.text;
            heard.Add(before);
        }
        Assert.AreEqual(6, heard.Count);
        Assert.IsFalse(heard.Contains(Greeting));

        yield return Wait(2f);
        yield return PressE();
        Assert.AreNotEqual(before, line.text, "표시 중에 다시 말을 걸면 대사가 바뀐다");
        yield return Wait(2f);
        Assert.IsTrue(subtitle.activeSelf, "다시 말을 걸면 표시 시간을 새로 센다");
        yield return Wait(1.3f);
        Assert.IsFalse(subtitle.activeSelf, "3초 뒤 사라진다");

        string last = line.text;
        player.rotation = Quaternion.Euler(0f, 180f, 0f);
        yield return Frames();
        Assert.IsFalse(prompt.activeSelf, "다른 곳을 보면 안내가 사라진다");
        yield return PressE();
        Assert.IsFalse(subtitle.activeSelf);
        Assert.AreEqual(last, line.text);

        CharacterController body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.SetPositionAndRotation(new Vector3(0f, player.position.y, -4f), Quaternion.identity);
        body.enabled = true;
        yield return Frames();
        Assert.IsFalse(prompt.activeSelf, "멀리서는 말을 걸 수 없다");
        input.editorInputBehaviorInPlayMode = editorBehavior;
        input.backgroundBehavior = backgroundBehavior;
        yield return new ExitPlayMode();
    }
}
