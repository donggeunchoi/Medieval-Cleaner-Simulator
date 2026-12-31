using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ControlBindingTests
{
    private static readonly Type controls = typeof(FirstPersonPlayer).Assembly.GetType("GameControls", true);
    private const string Preference = "Player.Controls.v1";

    private static object Call(string _name, params object[] _args)
    {
        return controls.GetMethod(_name, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, _args);
    }

    [Test]
    public void BindingsAreUniqueAndBadPreferencesFallBack()
    {
        int[] original = (int[])Call("Copy", true);
        Assert.AreEqual(15, original.Distinct().Count());
        CollectionAssert.AreEqual(original, (int[])Call("Decode", "invalid"));
        foreach (int code in new[] { original[1], (int)Key.Escape, -99, 9999 })
        {
            int[] broken = (int[])original.Clone();
            broken[0] = code;
            CollectionAssert.AreEqual(original, (int[])Call("Decode", string.Join(",", broken)));
        }
    }

    [Test]
    public void DraftAndSavedBindingsSurviveReloadSeparately()
    {
        bool hadValue = PlayerPrefs.HasKey(Preference);
        string saved = PlayerPrefs.GetString(Preference);
        try
        {
            int[] draft = (int[])Call("Copy", true);
            Call("Assign", draft, 0, (int)Key.S);
            Assert.AreEqual((int)Key.W, draft[1]);
            Call("Assign", draft, 6, -3);
            Assert.AreEqual(saved, PlayerPrefs.GetString(Preference));
            Call("Apply", draft);
            Call("Reload");
            CollectionAssert.AreEqual(draft, (int[])Call("Copy", false));
            Assert.AreEqual("[휠 클릭]", Call("Hint", "[E]"));
            int[] reset = (int[])Call("Copy", true);
            Assert.AreEqual((int)Key.E, reset[6]);
            Call("Apply", reset);
            Call("Reload");
            CollectionAssert.AreEqual(reset, (int[])Call("Copy", false));
        }
        finally
        {
            if (hadValue)
            {
                PlayerPrefs.SetString(Preference, saved);
            }
            else
            {
                PlayerPrefs.DeleteKey(Preference);
            }
            PlayerPrefs.Save();
            Call("Reload");
        }
    }

    [TestCase("Lobby/LobbyUI")]
    [TestCase("GamePauseMenu")]
    public void SettingsUseTheSharedMenu(string _prefab)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/" + _prefab + ".prefab");
        var view = root.GetComponentInChildren<KeyBindingMenu>(true);
        Assert.IsNotNull(view);
        Assert.IsFalse(view.gameObject.activeSelf);
        var menu = new SerializedObject(view);
        foreach (string field in new[] { "rows", "values" })
        {
            SerializedProperty entries = menu.FindProperty(field);
            Assert.AreEqual(15, entries.arraySize);
            for (int i = 0; i < entries.arraySize; i++)
            {
                Assert.IsNotNull(entries.GetArrayElementAtIndex(i).objectReferenceValue);
            }
        }
        foreach (string field in new[] { "apply", "cancel", "reset", "modal", "message", "exchange", "reject", "list" })
        {
            Assert.IsNotNull(menu.FindProperty(field).objectReferenceValue, field);
        }
    }
}
