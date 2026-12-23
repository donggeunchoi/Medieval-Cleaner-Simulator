using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
    public IEnumerator EveryCleaningToolCanBeAimedAtAndBought()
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
        CollectionAssert.AreEquivalent(new[] { "BR-02", "RK-01", "HB-01", "SB-01", "GR-01", "SH-01", "LT-01", "CL-01" }, itemIds);
        Assert.AreEqual(itemIds.Length, products.arraySize);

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
            Assert.AreEqual(2, product.GetComponentsInChildren<MeshRenderer>().Length, product.name);
            // 간판의 이름과 가격은 상품 목록과 같아야 한다
            var item = EconomyCatalog.Items[itemIds[i]];
            var labels = product.GetComponentInChildren<ShopPriceSign>().GetComponentsInChildren<Text>();
            Assert.AreEqual(2, labels.Length, product.name);
            Assert.AreEqual(item.Name, labels[0].text);
            Assert.AreEqual(item.Price + " 금화", labels[1].text);
            // 위에서 내려다보는 탁자 상품은 문이 있는 남쪽에서 다가간다
            Vector3 toward = Mathf.Abs(product.forward.y) > 0.9f ? Vector3.forward : product.forward;
            Vector3 stand = product.position - toward * 1.2f;
            stand.y = 0.05f;
            Physics.SyncTransforms();
            Assert.IsTrue(IsFree(stand, body), "설 자리가 막힘: " + itemIds[i]);
            player.transform.position = stand;
            eyes.position = stand + Vector3.up * eyeHeight;
            eyes.LookAt(product.position);
            Assert.AreEqual(i, (int)focus.Invoke(view, null), "조준한 상품이 다름: " + itemIds[i]);
        }

        // 마구간 의뢰를 마친 100금화로 시작한다
        var user = UserManager.Instance;
        var store = StoreManager.Instance;
        int gold = user.Gold;
        Assert.AreEqual(100, gold);
        Assert.IsTrue(store.Purchase("RK-01").Ok);
        Assert.IsTrue(user.Has("RK-01"));
        Assert.AreEqual(gold - EconomyCatalog.Items["RK-01"].Price, user.Gold);
        Assert.IsFalse(store.Purchase("LT-01").Ok);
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
