using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

// 53번의 실제 운반 기능이 연결되기 전에도 계단과 인계 동선을 검사한다.
public sealed class EastRampartTests
{
    [Test]
    public void PlayerCanReachTheStandardAndReturnToEachCartBay()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/TestScenes/EastRampart_Test.unity");
        CharacterController player = Object.FindFirstObjectByType<CharacterController>();
        Transform anchors = GameObject.Find("EastRampart/Quest53Anchors").transform;
        Physics.SyncTransforms();
        Vector3 foot = new Vector3(-19f, 0f, 0f);
        Vector3 landing = new Vector3(-6f, 3.6f, 0f);
        Vector3 top = new Vector3(8f, 7.2f, 0f);
        Walk(player, foot);
        string[] bodies = { "FlagBodySouth", "LandingBody", "FlagBodyNorth" };
        for (int i = 0; i < bodies.Length; i++)
        {
            Walk(player, landing);
            bool onDeck = i != 1;
            if (onDeck)
            {
                Walk(player, top);
            }
            Walk(player, anchors.Find(bodies[i]).position);
            if (onDeck)
            {
                Walk(player, top);
            }
            Walk(player, landing);
            Walk(player, foot);
            Walk(player, anchors.Find("CartBay" + (i + 1)).position);
            Walk(player, foot);
        }
    }

    private static void Walk(CharacterController _player, Vector3 _target)
    {
        Vector3 delta = _target - _player.transform.position;
        delta.y = 0f;
        int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 0.075f));
        for (int i = 0; i < steps; i++)
        {
            _player.Move(delta / steps + Vector3.down * 0.06f);
        }
        Assert.Less(Vector3.Distance(_target, _player.transform.position), 0.18f,
            $"목표 {_target}에 닿지 못하고 {_player.transform.position}에 멈춤");
    }
}
