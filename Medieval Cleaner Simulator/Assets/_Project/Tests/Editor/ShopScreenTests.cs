using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Shop_Test 씬을 Play하고 화면의 실제 위치를 눌러 상점을 시험한다. 다른 UI에 가려진 버튼은 누를 수 없다.
public sealed class ShopScreenTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/Shop_Test.unity";

    private static Component Find(string _name)
    {
        return Object.FindObjectsByType<RectTransform>().Single(_rect => _rect.name == _name);
    }

    private static string TextOf(string _name)
    {
        return Find(_name).GetComponent<Text>().text;
    }

    private static void Click(string _name)
    {
        Canvas.ForceUpdateCanvases();
        RectTransform target = (RectTransform)Find(_name);
        PointerEventData pointer = new PointerEventData(EventSystem.current) { position = target.TransformPoint(target.rect.center) };
        List<RaycastResult> hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Assert.IsNotEmpty(hits, $"{_name} 위치에 누를 수 있는 UI가 없습니다. {pointer.position}, {Screen.width}x{Screen.height}, depth={target.GetComponent<Graphic>()?.depth}");
        GameObject clicked = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
        Assert.AreEqual(target.gameObject, clicked, $"{_name} 버튼이 {hits[0].gameObject.name}에 가려져 있습니다. {pointer.position}, {target.rect}");
        ExecuteEvents.Execute(clicked, pointer, ExecuteEvents.pointerClickHandler);
    }

    [UnityTest]
    public IEnumerator BuyThroughScreen_ShowsReasonThenPurchases()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        UserManager user = UserManager.Instance;
        Assert.AreEqual("은화  0", TextOf("Silver"));
        Assert.AreEqual("넓은 빗자루", TextOf("DetailName"));
        Assert.IsFalse(Find("BuyButton").GetComponent<Button>().interactable);
        Assert.AreEqual("은화 부족 (부족액 60)", TextOf("Message"));

        Click("EarnButton");
        Assert.AreEqual("은화  100", TextOf("Silver"));
        Assert.AreEqual("40 은화", TextOf("Balance"));
        Click("BuyButton");
        Assert.IsTrue(user.Has("BR-02"));
        Assert.AreEqual(40, user.Silver);
        Assert.AreEqual("넓은 빗자루 구매 완료", TextOf("Message"));
        Assert.AreEqual("3 / 6칸", TextOf("Depot"));
        Assert.IsFalse(Find("BuyButton").GetComponent<Button>().interactable);
        Click("BuyButton");
        Assert.AreEqual(40, user.Silver);

        Click("Card-CL-01");
        Click("BuyButton");
        Click("BuyButton");
        Assert.AreEqual(2, user.CountOf("CL-01"));
        Assert.AreEqual("2 / 5", TextOf("Owned"));

        Click("Tab-가구");
        yield return null;
        Click("Card-CHAIR");
        Click("BuyButton");
        Assert.IsTrue(user.Has("CHAIR"));
        yield return null;
        Click("SellButton");
        Assert.AreEqual(0, user.Furniture["CHAIR"]);
        yield return null;
        Click("SellButton");
        Assert.IsNull(user.Furniture["CHAIR"]);
        Assert.AreEqual(0, user.Silver);

        Click("Tab-확장");
        yield return null;
        Assert.AreEqual("은화 부족 (부족액 180)", TextOf("Message"));

        Click("CloseButton");
        Assert.IsFalse(Object.FindAnyObjectByType<ShopScreen>().IsOpen);
        Click("OpenButton");
        Assert.IsTrue(Object.FindAnyObjectByType<ShopScreen>().IsOpen);

        // 자동 시험에는 초점이 있는 Game 창이 없어 키 입력을 게임으로 직접 보낸다
        InputSettings input = InputSystem.settings;
        InputSettings.EditorInputBehaviorInPlayMode editorBehavior = input.editorInputBehaviorInPlayMode;
        InputSettings.BackgroundBehavior backgroundBehavior = input.backgroundBehavior;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        yield return null;
        yield return null;
        Assert.IsFalse(Object.FindAnyObjectByType<ShopScreen>().IsOpen);
        InputSystem.RemoveDevice(keyboard);
        input.editorInputBehaviorInPlayMode = editorBehavior;
        input.backgroundBehavior = backgroundBehavior;
        yield return new ExitPlayMode();
    }

    // 목록에 빠진 상품이나 잘못된 상품 번호가 있으면 실패한다
    [Test]
    public void EveryItemForSale_HasOneCard()
    {
        EditorSceneManager.OpenScene(TestScene);
        ShopItemCard[] cards = Object.FindObjectsByType<ShopItemCard>(FindObjectsInactive.Include);
        Object.FindAnyObjectByType<StoreManager>().StartNewGame();
        IEnumerable<string> forSale = EconomyCatalog.ItemList.Where(_item => !_item.Starter).Select(_item => _item.Id);
        CollectionAssert.AreEquivalent(forSale, cards.Select(_card => _card.ItemId).Where(EconomyCatalog.Items.ContainsKey));
        foreach (IGrouping<string, string> license in cards.Select(_card => _card.ItemId).Where(EconomyCatalog.Licenses.ContainsKey).GroupBy(_id => _id))
        {
            Assert.AreEqual(2, license.Count(), "구매와 관리 탭에 한 장씩 있다: " + license.Key);
        }
        Assert.AreEqual(EconomyCatalog.LicenseList.Length * 2, cards.Count(_card => EconomyCatalog.Licenses.ContainsKey(_card.ItemId)));
    }
}
