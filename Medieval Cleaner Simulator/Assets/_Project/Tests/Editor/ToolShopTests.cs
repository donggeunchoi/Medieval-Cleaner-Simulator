using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class ToolShopTests
{
    private const string Interior = "Assets/_Project/Scenes/TestScenes/ToolShopInterior_Test.unity";
    private const string Exterior = "Assets/_Project/Scenes/TestScenes/ToolShop_Test.unity";

    [Test]
    public void TestScenesStayOutOfTheBuild()
    {
        var paths = EditorBuildSettings.scenes.Select(_scene => _scene.path);
        Assert.That(paths, Does.Not.Contain(Interior));
        Assert.That(paths, Does.Not.Contain(Exterior));
    }

    [UnityTest]
    public IEnumerator OnlyBroomAndBrushAreForSale()
    {
        EditorSceneManager.OpenScene(Interior);
        yield return new EnterPlayMode();
        yield return null;
        var view = Object.FindAnyObjectByType<VillageInteractionView>();
        var data = new SerializedObject(view);
        var products = data.FindProperty("products");
        var ids = data.FindProperty("itemIds");
        // Play 전환 뒤에는 람다로 지역 변수를 잡지 않는다 (docs/troubleshooting/unity-test-domain-reload-closure.md)
        var itemIds = new string[ids.arraySize];
        for (int i = 0; i < itemIds.Length; i++)
        {
            itemIds[i] = ids.GetArrayElementAtIndex(i).stringValue;
        }
        CollectionAssert.AreEquivalent(new[] { "BR-02", "SB-01" }, itemIds);
        Assert.AreEqual(itemIds.Length, products.arraySize);
        var center = (Transform)data.FindProperty("mopDisplay").objectReferenceValue;
        Assert.AreEqual(-2.13f, center.localPosition.x, 0.01f);
        Assert.AreEqual(2.91f, center.localPosition.z, 0.01f);
        Assert.IsNull(GameObject.Find("Display table"));

        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var body = player.GetComponent<CharacterController>();
        var eyes = player.GetComponentInChildren<Camera>().transform;
        float eyeHeight = eyes.position.y - player.transform.position.y;
        player.enabled = false;
        body.enabled = false;
        var focus = typeof(VillageInteractionView).GetMethod("FocusedTarget", BindingFlags.Instance | BindingFlags.NonPublic);
        for (int i = 0; i < itemIds.Length; i++)
        {
            var product = (Transform)products.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.AreEqual("Display " + itemIds[i], product.name);
            Assert.IsNotEmpty(product.GetComponentsInChildren<MeshRenderer>());
            Assert.IsNull(product.GetComponentInChildren<ShopPriceSign>());
            Assert.AreEqual(itemIds[i] == "BR-02" ? -3.48f : -0.78f, product.localPosition.x, 0.01f);
            Assert.AreEqual(2.90f, product.localPosition.z, 0.03f);
            Vector3 stand = product.position - product.forward * 1.2f;
            stand.y = 0.05f;
            Physics.SyncTransforms();
            Assert.IsTrue(IsFree(stand, body), "설 자리가 막힘: " + itemIds[i]);
            player.transform.position = stand;
            eyes.position = stand + Vector3.up * eyeHeight;
            eyes.LookAt(product.position);
            Assert.AreEqual(i, (int)focus.Invoke(view, null), "조준한 상품이 다름: " + itemIds[i]);
            if (itemIds[i] == "BR-02")
            {
                // 기존 상점과 같은 거리에서 솔 부분과 손잡이를 각각 조준한다.
                eyes.position = new Vector3(stand.x, 1.6f, stand.z);
                eyes.LookAt(product.position + Vector3.down * 0.65f);
                Assert.AreEqual(i, (int)focus.Invoke(view, null), "빗자루 하단");
                eyes.LookAt(product.position + Vector3.up * 0.55f);
                Assert.AreEqual(i, (int)focus.Invoke(view, null), "빗자루 손잡이");
            }
        }

        // 의뢰 보상 100은화로 시작한다
        var user = UserManager.Instance;
        var store = StoreManager.Instance;
        int silver = user.Silver;
        Assert.AreEqual(100, silver);
        Assert.IsTrue(store.Purchase("BR-02").Ok);
        Assert.IsTrue(user.Has("BR-02"));
        Assert.AreEqual(silver - EconomyCatalog.Items["BR-02"].SilverPrice, user.Silver);
        Assert.IsTrue(store.Purchase("SB-01").Ok);
        Assert.IsTrue(user.Has("SB-01"));
        Assert.AreEqual(15, user.Silver);
        Assert.IsFalse(store.Purchase("LT-01").Ok);
        yield return new ExitPlayMode();
    }

    // 실제 키 입력이 구매까지 이어지는지 확인한다
    [UnityTest]
    public IEnumerator PressingEBuysTheToolInView()
    {
        if (Application.isBatchMode)
        {
            Assert.Ignore("구매 키는 게임 화면 포커스와 커서 잠금이 필요하다. -batchmode 없이 실행한다.");
        }
        EditorSceneManager.OpenScene(Interior);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var eyes = player.GetComponentInChildren<Camera>().transform;
        float eyeHeight = eyes.position.y - player.transform.position.y;
        player.enabled = false;
        player.GetComponent<CharacterController>().enabled = false;
        var product = GameObject.Find("Display BR-02").transform;
        Vector3 stand = product.position - product.forward * 1.2f;
        stand.y = 0.05f;
        player.transform.position = stand;
        eyes.position = stand + Vector3.up * eyeHeight;
        eyes.LookAt(product.position);
        Physics.SyncTransforms();

        InputSettings input = InputSystem.settings;
        InputSettings.EditorInputBehaviorInPlayMode editorBehavior = input.editorInputBehaviorInPlayMode;
        InputSettings.BackgroundBehavior backgroundBehavior = input.backgroundBehavior;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Cursor.lockState = CursorLockMode.Locked;
        yield return null;
        int silver = UserManager.Instance.Silver;
        var view = Object.FindAnyObjectByType<VillageInteractionView>();
        var data = new SerializedObject(view);
        var mop = (Transform)data.FindProperty("mopDisplay").objectReferenceValue;
        player.transform.position = mop.position - mop.forward * 1.2f + Vector3.up * (0.05f - mop.position.y);
        eyes.position = player.transform.position + Vector3.up * eyeHeight;
        eyes.LookAt(mop.position);
        yield return null;
        yield return null;
        Assert.AreEqual("대걸레", ((Text)data.FindProperty("title").objectReferenceValue).text);
        StringAssert.DoesNotContain("[E]", ((Text)data.FindProperty("action").objectReferenceValue).text);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        yield return null;
        yield return null;
        Assert.AreEqual(silver, UserManager.Instance.Silver);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        player.transform.position = stand;
        eyes.position = stand + Vector3.up * eyeHeight;
        eyes.LookAt(product.position);
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        yield return null;
        yield return null;
        bool bought = UserManager.Instance.Has("BR-02");
        int spent = silver - UserManager.Instance.Silver;
        InputSystem.RemoveDevice(keyboard);
        input.editorInputBehaviorInPlayMode = editorBehavior;
        input.backgroundBehavior = backgroundBehavior;
        Assert.IsTrue(bought);
        Assert.AreEqual(EconomyCatalog.Items["BR-02"].SilverPrice, spent);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator PlayerCanWalkFromTheDoorToTheCounter()
    {
        EditorSceneManager.OpenScene(Interior);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var body = player.GetComponent<CharacterController>();
        player.enabled = false;
        foreach (Vector3 goal in new[] { new Vector3(-2.2f, 0f, 0.2f), new Vector3(1.6f, 0f, 0.35f), new Vector3(3.5f, 0f, 0.6f), new Vector3(3.45f, 0f, 2f), new Vector3(1.6f, 0f, 2.35f) })
        {
            for (int step = 0; step < 200; step++)
            {
                Vector3 offset = goal - body.transform.position;
                offset.y = 0f;
                if (offset.magnitude < 0.05f)
                {
                    break;
                }
                body.Move(Vector3.ClampMagnitude(offset, 0.05f) + Vector3.down * 0.02f);
            }
            Vector3 rest = goal - body.transform.position;
            rest.y = 0f;
            Assert.Less(rest.magnitude, 0.1f, "길이 막힘: " + goal);
            Assert.Less(Mathf.Abs(body.transform.position.y), 0.15f);
        }

        // 상점 주인이 설 자리는 계산대 뒤에 비어 있어야 한다
        var keeper = GameObject.Find("ToolShopInterior").transform.Find("Keeper spot");
        body.enabled = false;
        Physics.SyncTransforms();
        Assert.IsTrue(IsFree(keeper.position + Vector3.up * 0.05f, body));
        yield return new ExitPlayMode();
    }

    private static bool IsFree(Vector3 _feet, CharacterController _body)
    {
        float radius = _body.radius;
        return !Physics.CheckCapsule(_feet + Vector3.up * radius, _feet + Vector3.up * (_body.height - radius), radius, ~0, QueryTriggerInteraction.Ignore);
    }
}
