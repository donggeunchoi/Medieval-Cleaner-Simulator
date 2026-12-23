using System.IO;
using UnityEditor;
using UnityEngine;

internal static class EnsureSearchIndex
{
    // Unity 6000.4.0f1은 새 사본에서 기본 인덱스를 만들기 전에 검색을 시작할 수 있다.
    [InitializeOnLoadMethod]
    private static void EnsureDefaultIndex()
    {
        const string directory = "UserSettings";
        const string destination = directory + "/Search.index";
        if (File.Exists(destination))
        {
            return;
        }

        string template = Path.Combine(Application.dataPath, "_Project/Editor/DefaultSearchIndex.json");
        Directory.CreateDirectory(directory);
        File.Copy(template, destination, false);
    }
}
