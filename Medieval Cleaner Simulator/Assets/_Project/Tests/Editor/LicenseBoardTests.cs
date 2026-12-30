using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// 집 벽의 자격증 게시판이 얻은 자격만 증서로 걸고, 기존 게시판과 창을 가리지 않는지 확인한다.
public sealed class LicenseBoardTests
{
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/LicenseBoard_Test.unity";

    [UnityTearDown]
    public IEnumerator LeavePlayMode()
    {
        if (Application.isPlaying)
        {
            yield return new ExitPlayMode();
        }
    }

    [Test]
    public void BoardHangsOnTheEmptyHomeWall()
    {
        EditorSceneManager.OpenScene(Main);
        LicenseBoard[] boards = Object.FindObjectsByType<LicenseBoard>(FindObjectsInactive.Include);
        Assert.AreEqual(1, boards.Length);
        LicenseBoard board = boards[0];
        Assert.IsTrue(board.gameObject.activeInHierarchy);
        Bounds bounds = BoundsOf(board.gameObject);
        Transform home = board.transform.parent;
        foreach (string other in new[] { "Home board surface", "Home board backing", "Home quest papers", "Shop sign" })
        {
            foreach (Renderer renderer in home.Find(other).GetComponentsInChildren<Renderer>(true))
            {
                Assert.IsFalse(bounds.Intersects(renderer.bounds), other);
            }
        }
        // 창틀은 서쪽 벽 메시에 합쳐져 있다. 창 기둥이 시작되는 z=-1.65보다 앞에서 끝나야 창을 가리지 않는다.
        const float WindowPost = -1.6f;
        Assert.Less(bounds.max.z, WindowPost);
        Assert.Less(bounds.min.x, -4.3f, "벽에 붙어 있다");
        Assert.Less(bounds.max.x, -4.1f, "지나다니는 길로 튀어나오지 않는다");
        Assert.IsEmpty(board.GetComponentsInChildren<Collider>(true), "플레이어를 막지 않는다");
        // 기존 의뢰 게시판을 2.35m 안에서 조준하는 선을 가리지 않는다
        Vector3 questBoard = home.Find("Home board surface").position;
        Assert.IsFalse(bounds.IntersectRay(new Ray(new Vector3(-2.55f, -28.4f, -1f), questBoard - new Vector3(-2.55f, -28.4f, -1f))));
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [Test]
    public void EverySlotIsAssignedAndMatchesTheCatalog()
    {
        EditorSceneManager.OpenScene(TestScene);
        var store = Object.FindAnyObjectByType<StoreManager>();
        string csv = ((TextAsset)new SerializedObject(store).FindProperty("licenseData").objectReferenceValue).text;
        typeof(EconomyCatalog).GetMethod("LoadLicenses", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { csv });
        SerializedProperty slots = new SerializedObject(Object.FindAnyObjectByType<LicenseBoard>()).FindProperty("slots");
        string[] ids = Enumerable.Range(0, slots.arraySize).Select(_index => slots.GetArrayElementAtIndex(_index).FindPropertyRelative("licenseId").stringValue).ToArray();
        CollectionAssert.AreEqual(EconomyCatalog.LicenseList.Select(_license => _license.Id), ids, "라이선스마다 자리가 하나씩 있다");
        for (int i = 0; i < slots.arraySize; i++)
        {
            foreach (string field in new[] { "certificate", "certificateName", "certificateWork", "vacancy" })
            {
                Assert.IsNotNull(slots.GetArrayElementAtIndex(i).FindPropertyRelative(field).objectReferenceValue, ids[i] + " " + field);
            }
        }
    }

    // 산 것만으로는 걸리지 않고, 마지막 실습을 마친 순간 걸린다
    [UnityTest]
    public IEnumerator CertificateAppearsOnlyAfterTheLastLesson()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        AssertShown();
        foreach (LicenseDef license in EconomyCatalog.LicenseList)
        {
            string[] before = EconomyCatalog.LicenseList.Where(_other => UserManager.Instance.HasLicense(_other.Id)).Select(_other => _other.Id).ToArray();
            LicenseBoardTest.Advance(UserManager.Instance, license);
            AssertShown(before);
            for (int step = 1; step < license.Steps.Count; step++)
            {
                LicenseBoardTest.Advance(UserManager.Instance, license);
                AssertShown(before);
            }
            LicenseBoardTest.Advance(UserManager.Instance, license);
            Assert.IsTrue(UserManager.Instance.HasLicense(license.Id));
            AssertShown(before.Append(license.Id).ToArray());
            Assert.AreEqual(license.Name, SlotOf(license.Id).Find("Certificate/Text/Name").GetComponent<Text>().text);
        }
        StoreManager.Instance.StartNewGame();
        yield return null;
        AssertShown();
    }

    // 자격을 얻고 저장한 뒤 다시 켜면 게시판에 그대로 걸려 있다
    [UnityTest]
    public IEnumerator SavedLicenseIsShownAfterReopening()
    {
        string directory = Path.Combine(Path.GetTempPath(), "LicenseBoardTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        SessionState.SetString(nameof(LicenseBoardTests), directory);
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        OpenSave();
        LicenseDef first = EconomyCatalog.LicenseList[0];
        while (!UserManager.Instance.HasLicense(first.Id))
        {
            LicenseBoardTest.Advance(UserManager.Instance, first);
        }
        yield return new ExitPlayMode();
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        AssertShown();
        OpenSave();
        yield return null;
        AssertShown(EconomyCatalog.LicenseList[0].Id);
        yield return new ExitPlayMode();
        Directory.Delete(SessionState.GetString(nameof(LicenseBoardTests), string.Empty), true);
    }

    [UnityTest]
    public IEnumerator HomeInMainShowsEarnedLicense()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        AssertShown();
        LicenseDef license = EconomyCatalog.LicenseList[0];
        while (!UserManager.Instance.HasLicense(license.Id))
        {
            LicenseBoardTest.Advance(UserManager.Instance, license);
        }
        AssertShown(license.Id);
        AssertVisibleFrom(new Vector3(-1.9f, -28.33f, -1.9f));
    }

    // 테스트 씬의 집 크기가 본 게임과 달라 게시판이 벽 너머에 걸린 적이 있다
    [Test]
    public void TestSceneStartsInFrontOfTheVisibleBoard()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Camera eyes = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponentInChildren<Camera>();
        AssertVisibleFrom(eyes.transform.position);
        Vector3 point = eyes.WorldToViewportPoint(Object.FindAnyObjectByType<LicenseBoard>().transform.position);
        Assert.Greater(point.z, 0f);
        Assert.That(point.x, Is.InRange(0.2f, 0.8f));
        Assert.That(point.y, Is.InRange(0.2f, 0.8f));
    }

    // 서쪽 벽의 충돌체는 창틀 두께까지 감싸는 상자라 게시판 바로 앞에서 닿는다. 그보다 멀리서 막히면 가려진 것이다.
    private static void AssertVisibleFrom(Vector3 _eye)
    {
        const float WallBoxDepth = 0.4f;
        foreach (Transform slot in Object.FindAnyObjectByType<LicenseBoard>().transform)
        {
            if (Physics.Linecast(_eye, slot.position, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                Assert.Less(Vector3.Distance(hit.point, slot.position), WallBoxDepth, slot.name + " ← " + hit.collider.name);
            }
        }
    }

    private static void OpenSave()
    {
        string directory = SessionState.GetString(nameof(LicenseBoardTests), string.Empty);
        typeof(UserManager).GetMethod("OpenProgress", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(UserManager.Instance, new object[] { directory, QuestManager.Instance.Letters });
    }

    private static Transform SlotOf(string _licenseId)
    {
        return Object.FindAnyObjectByType<LicenseBoard>().transform.Find("Slot " + _licenseId);
    }

    private static void AssertShown(params string[] _earned)
    {
        foreach (LicenseDef license in EconomyCatalog.LicenseList)
        {
            bool earned = _earned.Contains(license.Id);
            Assert.AreEqual(earned, SlotOf(license.Id).Find("Certificate").gameObject.activeSelf, license.Name + " 증서");
            Assert.AreEqual(!earned, SlotOf(license.Id).Find("Vacancy").gameObject.activeSelf, license.Name + " 빈자리");
            string[] texts = SlotOf(license.Id).Find("Vacancy").GetComponentsInChildren<Text>(true).Select(_text => _text.text).ToArray();
            CollectionAssert.AreEqual(new[] { "?" }, texts, license.Name + " 빈자리에는 물음표만 있다");
        }
    }

    private static Bounds BoundsOf(GameObject _target)
    {
        Renderer[] renderers = _target.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }
        return bounds;
    }
}
