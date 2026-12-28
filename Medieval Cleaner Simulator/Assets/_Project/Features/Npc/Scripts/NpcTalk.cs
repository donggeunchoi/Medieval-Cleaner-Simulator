using UnityEngine;

// NPC가 할 말을 보관하고 다음에 말할 한 줄을 고른다. 조준 판정용 충돌체와 같은 오브젝트에 둔다.
[RequireComponent(typeof(Collider))]
public sealed class NpcTalk : MonoBehaviour
{
    [SerializeField] private string speakerName;
    [SerializeField] private string greeting;
    [SerializeField] private string[] lines;
    // 대사 대신 상점 화면을 여는 상인
    [SerializeField] private bool keepsShop;

    private const int None = -1;
    private bool greeted;
    private int last = None;

    public string SpeakerName => speakerName;
    public bool KeepsShop => keepsShop;

    public string NextLine()
    {
        if (!greeted || lines.Length == 0)
        {
            greeted = true;
            return greeting;
        }

        // 직전 대사를 뺀 나머지에서 골라 같은 말이 이어지지 않게 한다.
        bool skipLast = last != None && lines.Length > 1;
        int next = Random.Range(0, skipLast ? lines.Length - 1 : lines.Length);
        if (skipLast && next >= last)
        {
            next++;
        }
        last = next;
        return lines[last];
    }
}
