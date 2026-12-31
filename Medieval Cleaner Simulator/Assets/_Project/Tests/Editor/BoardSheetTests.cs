using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

// Main의 집과 마을 게시판 앞에서 R 키로 의뢰서 장을 넘긴다.
public sealed class BoardSheetTests
{
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string FirstSheet = "03,04,13,16,18,19,21,22,32,64,65,66";
    private const string SecondSheet = "05,06,07,09,11,12,23,24,25,40,53,59";
    private const string ThirdSheet = "08,26,27,28,29,30,31,44,46,47,48,52";
    private const string FourthSheet = "33,34,35,36,37,38,39,56,57,58,70,71";
    private const string FifthSheet = "41,42,44G,47G,48G,56G,57G,60,67,68,70G,71G";
    private const string SixthSheet = "58G,60G";
    private const float Limit = 15f;
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    private static IEnumerator Frames()
    {
        int end = Time.frameCount + 3;
        while (Time.frameCount < end)
        {
            yield return null;
        }
    }

    private static IEnumerator Press(Keyboard _keyboard, Key _key)
    {
        Assume.That(Application.isFocused && Cursor.lockState == CursorLockMode.Locked, "게임 화면의 포커스를 잃었다");
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState(_key));
        yield return Frames();
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
        yield return Frames();
    }

    private static string Visible(Transform _board)
    {
        return string.Join(",", _board.Cast<Transform>().Where(_child => _child.gameObject.activeSelf && _child.name.StartsWith("Letter ")).Select(_child => _child.name.Substring(7)).OrderBy(_id => _id));
    }

    [UnityTest]
    public IEnumerator PressR_TurnsTheSheetOnTheHomeBoard()
    {
        if (Application.isBatchMode)
        {
            Assert.Ignore("R 입력은 게임 화면 포커스와 커서 잠금이 필요하다. -batchmode 없이 실행한다.");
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
        float limit = Time.realtimeSinceStartup + Limit;
        while (!player.enabled && Time.realtimeSinceStartup < limit)
        {
            yield return null;
        }
        Assert.IsTrue(player.enabled);
        // 게시판은 첫 바닥 청소를 끝내야 켜진다. 한 걸음 움직이고 바닥을 닦은 뒤 의뢰 두 건을 끝낸 상태로 만든다.
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.position += Vector3.right;
        body.enabled = true;
        yield return Frames();
        var mud = (FloorDirt)typeof(FirstMorning).GetField("mud", Hidden).GetValue(Object.FindAnyObjectByType<FirstMorning>());
        object mop = System.Enum.Parse(typeof(ToolWheel).GetNestedType("ETool", BindingFlags.NonPublic), "Mop");
        typeof(FloorDirt).GetMethod("Clean", Hidden).Invoke(mud, new object[] { mop, 1f });
        yield return Frames();
        player.enabled = false;
        var quest = QuestManager.Instance;
        var completed = (HashSet<string>)typeof(QuestManager).GetProperty("completed", Hidden).GetValue(quest);
        completed.Add("13");
        completed.Add("03");
        typeof(QuestManager).GetMethod("NotifyProgress", Hidden).Invoke(quest, null);
        Keyboard keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        Cursor.lockState = CursorLockMode.Locked;
        var eyes = player.GetComponentInChildren<Camera>().transform;
        var popup = Object.FindAnyObjectByType<QuestDetails>(FindObjectsInactive.Include).gameObject;
        foreach (string name in new[] { "Home quest papers" })
        {
            Transform board = GameObject.Find(name).transform;
            eyes.position = board.position - board.forward * 1.4f;
            eyes.LookAt(board.Find("Letter 03").position);
            yield return Frames();
            Assert.AreEqual(FirstSheet, Visible(board), name);
            yield return Press(keyboard, Key.R);
            Assert.AreEqual(SecondSheet, Visible(board), name + ": R을 누르면 다음 장이 보인다");

            eyes.LookAt(board.Find("Letter 40").position);
            yield return Frames();
            yield return Press(keyboard, Key.E);
            Assert.IsTrue(popup.activeSelf, name + ": 둘째 장의 의뢰서도 E로 열린다");
            yield return Press(keyboard, Key.R);
            Assert.AreEqual(SecondSheet, Visible(board), name + ": 상세보기 중에는 넘어가지 않는다");
            yield return Press(keyboard, Key.Escape);
            Assert.IsFalse(popup.activeSelf);
            // 상세보기를 닫으면 조작이 돌아오며 카메라도 몸 위치로 돌아가므로, 다시 끄고 게시판 앞에 세운다
            player.enabled = false;
            eyes.position = board.position - board.forward * 1.4f;
            Cursor.lockState = CursorLockMode.Locked;
            yield return Frames();

            eyes.rotation = Quaternion.LookRotation(-board.forward);
            yield return Press(keyboard, Key.R);
            Assert.AreEqual(SecondSheet, Visible(board), name + ": 게시판을 등지면 넘어가지 않는다");
            eyes.rotation = Quaternion.LookRotation(board.forward);
            yield return Press(keyboard, Key.R);
            Assert.AreEqual(ThirdSheet, Visible(board), name + ": 셋째 장이 이어진다");
            yield return Press(keyboard, Key.R);
            Assert.AreEqual(FourthSheet, Visible(board), name + ": 넷째 장이 이어진다");
            yield return Press(keyboard, Key.R);
            Assert.AreEqual(FifthSheet, Visible(board), name + ": 다섯째 장이 이어진다");
            yield return Press(keyboard, Key.R);
            Assert.AreEqual(SixthSheet, Visible(board), name + ": 여섯째 장이 이어진다");
            yield return Press(keyboard, Key.R);
            Assert.AreEqual(FirstSheet, Visible(board), name + ": 마지막 장 다음은 첫 장이다");
        }
        input.editorInputBehaviorInPlayMode = editorBehavior;
        input.backgroundBehavior = backgroundBehavior;
        yield return new ExitPlayMode();
    }
}
