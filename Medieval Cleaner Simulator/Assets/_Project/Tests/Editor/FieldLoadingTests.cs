using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class FieldLoadingTests
{
    private const string ScenePath = "Assets/_Project/Scenes/TestScenes/Ballroom_Test.unity";
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    [Test]
    public void StalledActivationDoesNotCompleteOrUnlock()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var preview = Object.FindAnyObjectByType<FieldPreview>();
        var loading = preview.GetComponentInChildren<QuestLoadingView>(true);
        var letter = typeof(FieldPreview).GetMethod("ReadLetter", Hidden).Invoke(preview, null);
        System.Func<GameObject> activate = () => null;
        System.Action position = () => Assert.Fail("준비하지 못한 현장으로 이동");
        typeof(QuestLoadingView).GetMethod("Begin", Hidden).Invoke(loading, new object[] { letter, preview.transform, activate, position, false });
        var advance = typeof(QuestLoadingView).GetMethod("Advance", Hidden);
        Assert.AreEqual(false, advance.Invoke(loading, new object[] { 0.5f }));
        Assert.AreEqual(false, advance.Invoke(loading, new object[] { 60f }));
        Assert.AreEqual(true, typeof(QuestLoadingView).GetProperty("Delayed", Hidden).GetValue(loading));
        Assert.IsTrue(loading.gameObject.activeSelf);
        loading.gameObject.SetActive(false);
    }

    [UnityTest]
    public IEnumerator DisableDuringEntryRestoresControls()
    {
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        var preview = Object.FindAnyObjectByType<FieldPreview>();
        yield return null;
        var loading = preview.GetComponentInChildren<QuestLoadingView>(true);
        Assert.IsTrue(loading.gameObject.activeSelf);
        preview.enabled = false;
        Assert.IsFalse(loading.gameObject.activeSelf);
        Assert.IsTrue(Object.FindAnyObjectByType<FirstPersonPlayer>().enabled);
        Assert.IsTrue(Object.FindAnyObjectByType<PlayerHands>().enabled);
        yield return new ExitPlayMode();
    }

    [TestCase(null)]
    [TestCase("id,title")]
    [TestCase("44,short")]
    [TestCase("44,title,4,place,name,")]
    [TestCase("44,\"unfinished")]
    public void InvalidLetterKeepsFieldIdentity(string _csv)
    {
        EditorSceneManager.OpenScene(ScenePath);
        var preview = Object.FindAnyObjectByType<FieldPreview>();
        var letters = typeof(FieldPreview).GetField("letters", Hidden);
        var source = letters.GetValue(preview);
        var data = _csv == null ? null : new TextAsset(_csv);
        try
        {
            letters.SetValue(preview, data);
            LogAssert.Expect(LogType.Warning, "의뢰 44의 CSV 정보를 확인할 수 없습니다.");
            var read = typeof(FieldPreview).GetMethod("ReadLetter", Hidden);
            var letter = (QuestLetter)read.Invoke(preview, null);
            Assert.AreEqual("44", letter.Id);
            Assert.IsNotEmpty(letter.Story);
        }
        finally
        {
            letters.SetValue(preview, source);
            if (data)
            {
                Object.DestroyImmediate(data);
            }
        }
    }
}
