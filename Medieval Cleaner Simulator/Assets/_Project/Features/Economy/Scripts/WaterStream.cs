using UnityEngine;

// 쏟아지는 물줄기 하나. 시작점에서 떨어지는 곳까지 휘어진 관을 만들고, 매 프레임 같은 메시를 고쳐 쓴다.
// 시점과 함께 흔들리지 않도록 카메라 아래가 아닌 씬에 바로 둔다.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class WaterStream : MonoBehaviour
{
    [SerializeField, Min(0f)] private float topRadius = 0.045f;
    [SerializeField, Min(0f)] private float bottomRadius = 0.022f;

    private const int Rings = 12;
    private const int Sides = 10;
    // 물결이 아래로 흘러내리는 것처럼 굵기를 흔든다
    private const float RippleShare = 0.16f;
    private const float RippleWaves = 14f;
    private const float RippleSpeed = 26f;

    private readonly Vector3[] vertices = new Vector3[Rings * Sides];
    private Mesh mesh;
    private MeshRenderer shape;

    private void Awake()
    {
        shape = GetComponent<MeshRenderer>();
        shape.enabled = false;
        mesh = new Mesh { name = "Water stream" };
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        int[] triangles = new int[(Rings - 1) * Sides * 6];
        int next = 0;
        for (int ring = 0; ring < Rings - 1; ring++)
        {
            for (int side = 0; side < Sides; side++)
            {
                int a = ring * Sides + side;
                int b = ring * Sides + (side + 1) % Sides;
                triangles[next++] = a;
                triangles[next++] = b;
                triangles[next++] = a + Sides;
                triangles[next++] = b;
                triangles[next++] = b + Sides;
                triangles[next++] = a + Sides;
            }
        }
        mesh.triangles = triangles;
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    private void OnDestroy()
    {
        Destroy(mesh);
    }

    // _reached만큼 내려온 물줄기를 _thickness 굵기로 그린다
    internal void Show(Vector3 _start, Vector3 _end, float _reached, float _thickness)
    {
        transform.SetPositionAndRotation(_start, Quaternion.identity);
        Vector3 fall = _end - _start;
        for (int ring = 0; ring < Rings; ring++)
        {
            float share = _reached * ring / (Rings - 1f);
            // 옆으로는 고르게, 아래로는 갈수록 빠르게 떨어진다
            Vector3 center = new Vector3(fall.x * share, fall.y * share * share, fall.z * share);
            Vector3 along = fall;
            along.y *= 2f * share;
            Quaternion turn = Quaternion.FromToRotation(Vector3.down, along.normalized);
            float ripple = 1f + RippleShare * Mathf.Sin(share * RippleWaves - Time.time * RippleSpeed);
            float radius = Mathf.Lerp(topRadius, bottomRadius, Mathf.Sqrt(share)) * ripple * _thickness;
            for (int side = 0; side < Sides; side++)
            {
                float angle = side * 2f * Mathf.PI / Sides;
                vertices[ring * Sides + side] = center + turn * new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }
        }
        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        shape.enabled = true;
    }

    internal void Hide()
    {
        shape.enabled = false;
    }
}
