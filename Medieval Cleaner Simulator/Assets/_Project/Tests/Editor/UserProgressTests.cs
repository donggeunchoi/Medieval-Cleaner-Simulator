using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;

public sealed class UserProgressTests
{
    private const string DirectoryKey = "MedievalCleaner.TestSaveDirectory";
    private const string Lobby = "Assets/_Project/Scenes/Lobby.unity";
    private const string Prefab = "Assets/_Project/Prefabs/Managers/EconomyManagers.prefab";
    private GameObject root;
    private UserManager user;
    private QuestManager quest;
    private StoreManager store;

    internal static string UseTestDirectory()
    {
        string directory = SessionState.GetString(DirectoryKey, "");
        if (directory.Length == 0)
        {
            directory = Path.Combine(Application.temporaryCachePath, "UserProgressTests-" + Guid.NewGuid().ToString("N"));
            SessionState.SetString(DirectoryKey, directory);
        }
        return directory;
    }

    internal static void ReleaseTestDirectory()
    {
        string directory = SessionState.GetString(DirectoryKey, "");
        SessionState.EraseString(DirectoryKey);
        if (string.IsNullOrEmpty(directory))
        {
            return;
        }
        string parent = Path.GetDirectoryName(Path.GetFullPath(directory));
        if (parent == Path.GetFullPath(Application.temporaryCachePath) && Path.GetFileName(directory).StartsWith("UserProgressTests-") && Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }

    [TearDown]
    public void TearDown()
    {
        Close();
        ReleaseTestDirectory();
    }

    private void Close()
    {
        if (root == null)
        {
            return;
        }
        // EditMode에서 직접 연 파일은 Play 수명 주기의 OnDestroy가 호출되기 전에 닫아 준다.
        var file = typeof(UserManager).GetProperty("ProgressFile", BindingFlags.NonPublic | BindingFlags.Instance);
        (file.GetValue(user) as IDisposable)?.Dispose();
        UnityEngine.Object.DestroyImmediate(root);
    }

    private void Open()
    {
        Close();
        root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
        user = root.GetComponent<UserManager>();
        quest = root.GetComponent<QuestManager>();
        store = root.GetComponent<StoreManager>();
        typeof(QuestManager).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(quest, null);
        store.StartNewGame();
        typeof(UserManager).GetMethod("OpenProgress", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(user, new object[] { UseTestDirectory(), quest.Letters });
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ValuableChoicePaysOnceAndSurvivesRestart(bool _return)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        Open();
        quest.SetFields(new[] { "13" });
        Assert.IsTrue(quest.Accept("13").Ok);
        Assert.IsTrue(quest.BeginWork());
        int before = user.Silver;
        int reputation = user.Reputation;
        var type = typeof(QuestManager).Assembly.GetType("QuestValuables");
        // 금화 하나가 나온 상태를 고정한다. 실제 배치 지점의 완료 전후를 각각 검사한다.
        var make = type.GetConstructor(hidden, null, new[] { typeof(int), typeof(int) }, null);
        var plan = Enumerable.Range(0, 200).Select(_seed => make.Invoke(new object[] { 1, _seed }))
            .First(_p => ((int[])type.GetField("tiers", hidden).GetValue(_p)).SequenceEqual(new[] { 0 }));
        typeof(QuestManager).GetProperty("Finds", hidden).SetValue(quest, plan);
        var instance = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("QuestFields/Field13"));
        try
        {
            var field = instance.GetComponent<QuestField>();
            typeof(QuestField).GetMethod("PrepareValuables", hidden).Invoke(field, new[] { plan });
            var reveal = typeof(QuestField).GetMethod("RevealValuables", hidden);
            Assert.IsNull(reveal.Invoke(field, new[] { plan }));
            foreach (FloorDirt floor in instance.GetComponentsInChildren<FloorDirt>(true))
            {
                typeof(FloorDirt).GetField("progress", hidden).SetValue(floor, 1f);
            }
            Assert.AreEqual("왕실 문장 금화", reveal.Invoke(field, new[] { plan }));
            Assert.IsNull(reveal.Invoke(field, new[] { plan }));
            Assert.IsFalse(quest.Settle().Ok);
            Assert.AreEqual(before, user.Silver);
            Assert.IsTrue(quest.ReportFieldClean());
            type.GetProperty("Settlement", hidden).SetValue(plan, _return ? EFindSettlement.Return : EFindSettlement.Keep);
            Assert.IsTrue(quest.Settle().Ok);
            Assert.IsFalse(quest.Settle().Ok);
            Open();
            Assert.AreEqual(before + 15, user.Silver);
            Assert.AreEqual(_return ? 0 : 1, user.CountOf("VA-01"));
            Assert.AreEqual(reputation + (_return ? 1 : 0), user.Reputation);
            Assert.AreEqual(2, store.Ledger.Count);
            Assert.AreEqual(store.Ledger[0].Key, store.Ledger[1].Key);
            Assert.AreEqual(2, store.Ledger[1].Seq);
            Assert.AreEqual(user.Silver, store.Ledger[1].After);
            StringAssert.Contains("왕실 문장 금화", store.Ledger[1].Note);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
        }
    }

    [Test]
    public void EditorLevelUpPersistsAndPreservesExperience()
    {
        Open();
        user.AddEXP(25.5d);
        Assert.IsNull(user.RaiseLevelForEditor(10));
        Assert.AreEqual(10, user.Level);
        Assert.AreEqual(25.5d, user.GetEXP());
        Assert.IsNotNull(user.RaiseLevelForEditor(10));
        Assert.IsNotNull(user.RaiseLevelForEditor(0));
        Assert.AreEqual(10, user.Level);
        Open();
        Assert.AreEqual(10, user.Level);
        Assert.AreEqual(25.5d, user.GetEXP());
        Assert.IsNull(user.RaiseLevelForEditor(int.MaxValue));
        Assert.AreEqual(int.MaxValue, user.Level);
        Assert.IsNotNull(user.RaiseLevelForEditor(int.MaxValue));
    }

    [Test]
    public void InterruptedTravelRetainsAcceptanceWithoutReward()
    {
        Open();
        quest.SetFields(new[] { "13" });
        Assert.IsTrue(quest.Accept("13").Ok);
        int silver = user.Silver;
        typeof(QuestManager).GetMethod("CancelTravel", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(quest, null);
        Assert.AreEqual(EQuestPhase.Board, quest.Phase);
        Assert.IsNull(quest.Current);
        Assert.AreEqual("13", user.QuestLetters.Single().Id);
        Assert.AreEqual(silver, user.Silver);
        Assert.IsTrue(quest.Accept("13").Ok);
        Assert.AreEqual(1, user.QuestLetters.Count);
    }

    [Test]
    public void CompletedLettersAndLedgerSurviveRestartWithoutReusingKeys()
    {
        Open();
        quest.SetFields(new[] { "13", "03" });
        Assert.IsTrue(quest.Accept("13").Ok);
        Assert.IsTrue(quest.BeginWork());
        Assert.IsTrue(quest.ReportFieldClean());
        Assert.IsTrue(quest.Settle().Ok);
        string firstKey = store.Ledger.Single().Key;
        Open();
        quest.SetFields(new[] { "13", "03" });
        Assert.IsTrue(quest.IsCompleted("13"));
        Assert.AreEqual("03", quest.BoardLetters().Single().Id);
        Assert.AreEqual(firstKey, store.Ledger.Single().Key);
        Assert.IsTrue(quest.Accept("03").Ok);
        Assert.IsTrue(quest.BeginWork());
        Assert.IsTrue(quest.ReportFieldClean());
        Assert.IsTrue(quest.Settle().Ok);
        Assert.AreEqual(2, store.Ledger.Select(_row => _row.Key).Distinct().Count());
        Open();
        Assert.AreEqual(2, store.Ledger.Count);
        store.StartNewGame();
        Open();
        Assert.IsFalse(quest.IsCompleted("13"));
        Assert.IsEmpty(store.Ledger);
    }

    [Test]
    public void LegacyProgressMigratesWithOriginalBackup()
    {
        Open();
        user.AddEXP(25d);
        string path = Path.Combine(UseTestDirectory(), "user-progress.xml");
        Close();
        XElement legacy = XElement.Load(path);
        legacy.SetAttributeValue("schemaVersion", 1);
        XElement data = legacy.Element("user");
        data.Attribute("day").Remove();
        data.Attribute("tutorial").Remove();
        data.Element("ledger").Remove();
        data.Element("completed").Remove();
        legacy.Save(path);
        Open();
        Assert.AreEqual(25d, user.GetEXP());
        user.AddEXP(2d);
        Assert.AreEqual(3, (int)XElement.Load(path).Attribute("schemaVersion"));
        Assert.AreEqual(1, (int)XElement.Load(path + ".bak").Attribute("schemaVersion"));
        Open();
        Assert.AreEqual(27d, user.GetEXP());
    }

    [Test]
    public void DuplicateLedgerRowRestoresBackup()
    {
        Open();
        quest.SetFields(new[] { "13" });
        Assert.IsTrue(quest.Accept("13").Ok);
        Assert.IsTrue(quest.BeginWork());
        Assert.IsTrue(quest.ReportFieldClean());
        Assert.IsTrue(quest.Settle().Ok);
        double previous = user.GetEXP();
        user.AddEXP(1d);
        string path = Path.Combine(UseTestDirectory(), "user-progress.xml");
        Close();
        XElement data = XElement.Load(path);
        XElement ledger = data.Element("user").Element("ledger");
        ledger.Add(new XElement(ledger.Elements("row").Single()));
        data.Save(path);
        Open();
        Assert.AreEqual(previous, user.GetEXP());
        Assert.AreEqual(1, store.Ledger.Count);
        Assert.IsTrue(quest.IsCompleted("13"));
    }

    [Test]
    public void BrokenXmlDoesNotReplaceGoodBackupOnNextSave()
    {
        Open();
        user.AddEXP(10d);
        user.AddEXP(5d);
        string path = Path.Combine(UseTestDirectory(), "user-progress.xml");
        Close();
        byte[] backup = File.ReadAllBytes(path + ".bak");
        File.WriteAllText(path, "<progress>");
        Open();
        Assert.AreEqual(10d, user.GetEXP());
        user.AddEXP(2d);
        Close();
        CollectionAssert.AreEqual(backup, File.ReadAllBytes(path + ".bak"));
        Open();
        Assert.AreEqual(12d, user.GetEXP());
    }

    [Test]
    public void InvalidQuestCannotEnterSave()
    {
        Open();
        Assert.IsFalse(user.AddQuestLetter(null).Ok);
        var invalid = new QuestLetter();
        typeof(QuestLetter).GetProperty("Id").SetValue(invalid, "unknown");
        Assert.IsFalse(user.AddQuestLetter(invalid).Ok);
        Assert.IsEmpty(user.QuestLetters);
        user.AddEXP(1d);
        Open();
        Assert.AreEqual(1d, user.GetEXP());
        Assert.IsEmpty(user.QuestLetters);
    }

    [Test]
    public void InvalidStackFallsBackToPreviousProgress()
    {
        Open();
        user.AddEXP(10d);
        user.AddEXP(5d);
        string path = Path.Combine(UseTestDirectory(), "user-progress.xml");
        Close();
        XElement data = XElement.Load(path);
        data.Element("user").Element("items").Elements("item").First().SetAttributeValue("count", 2);
        data.Save(path);
        Open();
        Assert.AreEqual(10d, user.GetEXP());
    }

    [Test]
    public void FailedNewGamePreservesPreviousSessionAndDisk()
    {
        Open();
        user.AddEXP(25d);
        string temporary = Path.Combine(UseTestDirectory(), "user-progress.xml.tmp");
        using (File.Open(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            Assert.Throws<IOException>(() => store.StartNewGame());
            Assert.AreEqual(25d, user.GetEXP());
        }
        Open();
        Assert.AreEqual(25d, user.GetEXP());
    }

    [Test]
    public void RestartRestoresInventoryTrainingAndResumableLetters()
    {
        Open();
        typeof(UserManager).GetProperty("Gold").SetValue(user, 41);
        typeof(UserManager).GetProperty("Silver").SetValue(user, 3000);
        user.AddEXP(423.125d);
        foreach (string item in new[] { "HOME", "DEPOT", "CART", "BED", "CHAIR", "CL-01", "CL-01" })
        {
            Assert.IsTrue(store.Purchase(item).Ok, item);
        }
        Assert.IsTrue(user.PlaceFurniture("BED", 6).Ok);
        Assert.IsTrue(store.PurchaseLicense("LC-01").Ok);
        Assert.IsTrue(store.PurchaseLicense("LC-02").Ok);
        for (int i = 0; i < EconomyCatalog.Licenses["LC-01"].Steps.Count; i++)
        {
            Assert.IsTrue(user.CompleteTrainingStep("LC-01", i));
        }
        Assert.IsTrue(user.CompleteTrainingStep("LC-02", 2));
        Assert.IsTrue(user.AddQuestLetter(quest.Letters.First(_letter => _letter.Id == "03")).Ok);
        Assert.IsTrue(user.AddQuestLetter(quest.Letters.First(_letter => _letter.Id == "13")).Ok);
        user.LearnControl("sweep");
        int silver = user.Silver;
        int rows = store.Ledger.Count;
        Open();
        Assert.AreEqual(rows, store.Ledger.Count);
        Assert.AreEqual(41, user.Gold);
        Assert.AreEqual(silver, user.Silver);
        Assert.AreEqual(4, user.Reputation);
        Assert.AreEqual(23.125d, user.GetEXP());
        Assert.AreEqual(1, user.HomeTier);
        Assert.AreEqual(1, user.DepotLevel);
        Assert.IsTrue(user.HasCart);
        Assert.AreEqual(2, user.CountOf("CL-01"));
        Assert.AreEqual(6, user.Furniture["BED"]);
        Assert.IsNull(user.Furniture["CHAIR"]);
        Assert.IsTrue(user.HasLicense("LC-01"));
        Assert.IsTrue(user.OwnsLicense("LC-02"));
        Assert.IsFalse(user.HasLicense("LC-02"));
        Assert.IsTrue(user.IsStepTrained("LC-02", 2));
        Assert.IsTrue(user.KnowsControl("sweep"));
        CollectionAssert.AreEqual(new[] { "03", "13" }, user.QuestLetters.Select(_letter => _letter.Id));
        quest.SetFields(new[] { "13", "03" });
        Assert.AreEqual(EQuestPhase.Board, quest.Phase);
        Assert.IsNull(quest.Current);
        Assert.AreEqual("03", quest.BoardLetters()[0].Id);
        Assert.IsTrue(quest.Accept("03").Ok);
        Assert.IsTrue(quest.BeginWork());
        Assert.IsFalse(quest.Settle().Ok);
        Assert.IsTrue(quest.ReportFieldClean());
        Assert.IsTrue(quest.Settle().Ok);
        Open();
        Assert.AreEqual(silver + quest.Letters.First(_letter => _letter.Id == "03").RewardSilver, user.Silver);
        Assert.AreEqual("13", user.QuestLetters.Single().Id);
        quest.SetFields(new[] { "13" });
        Assert.IsTrue(quest.Accept("13").Ok);
        Assert.IsTrue(quest.BeginWork());
        var abandon = typeof(QuestManager).GetMethod("Abandon", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.AreEqual(true, abandon.Invoke(quest, null));
        Open();
        Assert.IsEmpty(user.QuestLetters);
        Assert.AreEqual(silver + quest.Letters.First(_letter => _letter.Id == "03").RewardSilver, user.Silver);
        store.StartNewGame();
        Open();
        Assert.AreEqual(0d, user.GetEXP());
        Assert.AreEqual(0, user.Silver);
        Assert.IsEmpty(user.QuestLetters);
        Assert.IsTrue(user.Has("BR-01"));
    }

    [Test]
    public void DamagedPrimaryUsesBackupAndFutureVersionIsPreserved()
    {
        Open();
        user.AddEXP(12.25d);
        user.AddEXP(8d);
        string path = Path.Combine(UseTestDirectory(), "user-progress.xml");
        File.WriteAllText(path, "<truncated");
        Open();
        Assert.AreEqual(12.25d, user.GetEXP());
        user.AddEXP(1d);
        Assert.AreEqual(12.25d, (double)XElement.Load(path + ".bak").Element("user").Attribute("experience"));
        XElement future = XElement.Load(path);
        future.SetAttributeValue("schemaVersion", 99);
        future.Save(path);
        byte[] before = File.ReadAllBytes(path);
        Open();
        user.AddEXP(10d);
        CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
    }

    [UnityTest]
    public IEnumerator LobbyReloadsFractionalExperienceAcrossPlaySessions()
    {
        UseTestDirectory();
        EditorSceneManager.OpenScene(Lobby);
        yield return new EnterPlayMode();
        yield return null;
        UserManager.Instance.AddEXP(135.375d);
        QuestManager first = QuestManager.Instance;
        first.SetFields(new[] { "13" });
        Assert.IsTrue(first.Accept("13").Ok);
        Assert.IsTrue(first.BeginWork());
        yield return new ExitPlayMode();
        yield return new EnterPlayMode();
        yield return null;
        Assert.AreEqual(1, UserManager.Instance.Reputation);
        Assert.AreEqual(35.375d, UserManager.Instance.GetEXP());
        SceneManager.LoadScene("Main");
        yield return null;
        yield return null;
        QuestManager resumed = QuestManager.Instance;
        Assert.AreEqual(EQuestPhase.Board, resumed.Phase);
        Assert.AreEqual("13", resumed.BoardLetters().First().Id);
        Assert.IsTrue(resumed.Accept("13").Ok);
        float deadline = Time.realtimeSinceStartup + 20f;
        while (resumed.Phase == EQuestPhase.Traveling && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.AreEqual(EQuestPhase.Working, resumed.Phase);
        QuestField field = UnityEngine.Object.FindObjectsByType<QuestField>().Single(_field => _field.LetterId == "13");
        var progress = typeof(QuestField).GetProperty("Progress", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.AreEqual(0f, progress.GetValue(field));
        yield return new ExitPlayMode();
    }
}
