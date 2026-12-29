using System.Collections.Generic;
using UnityEngine;

// 손에 쥔 작은 천을 흐느적거리게 한다. 쥔 자리는 손을 따라가고 가장자리는 늦게 끌려오며 접힌다.
// 프리팹에 놓인 메시의 모양을 기준으로 움직이고 실행할 때 만든 사본만 고친다.
// 닦을 때는 손바닥 밑에서 유리나 벽에 눌려 붙고, 마찰 때문에 문지르는 방향으로 밀리며 주름진다.
// 도구와 창문 닦기가 손을 옮긴 뒤, 벽 앞에서 손을 당기는 HeldItemClearance보다 먼저 실행한다.
[DefaultExecutionOrder(110)]
[RequireComponent(typeof(MeshFilter))]
public sealed class WipingCloth : MonoBehaviour
{
    private struct Thread
    {
        internal int from;
        internal int to;
        internal float length;
        internal bool fold;
    }

    [SerializeField] private Transform view;
    // 메시 한 면의 한 변에 놓인 정점 수. 메시는 앞면 정점 뒤에 같은 순서의 뒷면 정점을 담는다.
    [SerializeField, Min(2)] private int side = 21;
    [Header("손에 쥔 자리")]
    [SerializeField] private Vector2 gripCenter = new Vector2(0.022f, -0.02f);
    [SerializeField, Min(0f)] private float gripRadius = 0.045f;
    [Header("움직임")]
    [SerializeField, Min(0f)] private float gravity = 1.7f;
    [SerializeField, Min(0f)] private float damping = 5f;
    // 가장자리가 펼쳐진 모양으로 돌아가려는 힘. 작을수록 더 흐느적거린다.
    [SerializeField, Min(0f)] private float spread = 75f;
    [SerializeField, Range(0f, 1f)] private float bodySway = 0.25f;
    // 유리나 벽에 닿는 앞쪽 깊이와 손 쪽으로 부풀 수 있는 깊이
    [SerializeField] private float frontDepth = 0.012f;
    [SerializeField] private float backDepth = -0.05f;

    [Header("눌러 닦을 때")]
    // 천을 누르는 손바닥 중심에서 손끝까지. 이 둘레는 손과 함께 움직인다.
    [SerializeField] private Vector2 palmStart = new Vector2(0f, -0.055f);
    [SerializeField] private Vector2 palmEnd = new Vector2(-0.024f, 0.03f);
    [SerializeField, Min(0f)] private float palmRadius = 0.03f;
    // 눌린 가장자리가 손 밑의 제자리로 돌아오는 빠르기. 작을수록 유리에 붙어 늦게 끌려온다.
    [SerializeField, Min(0f)] private float followSpeed = 9f;
    // 누르면 이만큼 오므라들어 생긴 여유가 주름이 된다.
    [SerializeField, Range(0.5f, 1f)] private float gather = 0.92f;
    // 미는 쪽 천이 뭉칠 수 있는 한계. 1이면 뭉치지 않는다.
    [SerializeField, Range(0.5f, 1f)] private float bunch = 0.8f;
    [SerializeField, Min(0f)] private float wrinkleHeight = 0.014f;
    [SerializeField, Min(0.01f)] private float pressSeconds = 0.15f;

    private const float stepTime = 1f / 120f;
    private const int maxSteps = 6;
    private const int relaxations = 5;
    // 두 칸 떨어진 정점이 이 비율보다 가까워지지 않게 해 날카롭게 꺾이지 않고 둥글게 접힌다.
    private const float softFold = 0.88f;
    // 뭉친 주름은 손을 둘러싸고, 당겨진 주름은 손에서 바깥으로 뻗는다.
    private const float bunchWidth = 0.044f;
    private const float pullFolds = 7f;
    private const float pullShare = 0.4f;
    private const float minSquare = 1e-12f;
    private const float swayLimit = 0.02f;

    private Mesh mesh;
    private int count;
    private Thread[] threads;
    private Vector3[] rest;
    private Vector3[] points;
    private Vector3[] previous;
    private Vector3[] normals;
    private Vector3[] vertices;
    private Vector3[] shading;
    private float[] hold;
    private float[] gripHold;
    private float[] palmHold;
    private float[] bunchFold;
    private float[] pullFold;
    private float[] folds;
    private bool pressed;
    private Vector3 lastPosition;
    private Quaternion lastRotation;
    private Matrix4x4 lastView;

    // 손을 천 위에 펴고 누른 정도. 0이면 들고 있고 1이면 완전히 눌렀다.
    internal float Pressure { get; private set; }

    internal void Press(bool _pressed)
    {
        pressed = _pressed;
    }

    private void Awake()
    {
        MeshFilter filter = GetComponent<MeshFilter>();
        mesh = filter.mesh;
        mesh.MarkDynamic();
        vertices = mesh.vertices;
        shading = new Vector3[vertices.Length];
        count = side * side;
        rest = new Vector3[count];
        points = new Vector3[count];
        previous = new Vector3[count];
        normals = new Vector3[count];
        hold = new float[count];
        gripHold = new float[count];
        palmHold = new float[count];
        bunchFold = new float[count];
        pullFold = new float[count];
        folds = new float[count];
        for (int i = 0; i < count; i++)
        {
            rest[i] = vertices[i];
            float distance = Vector2.Distance(rest[i], gripCenter);
            gripHold[i] = 1f - Mathf.SmoothStep(0f, 1f, (distance - gripRadius) / gripRadius);
            palmHold[i] = 1f - Mathf.SmoothStep(0f, 1f, (PalmDistance(rest[i]) - palmRadius) / palmRadius);
            Vector2 fromPalm = (Vector2)rest[i] - (palmStart + palmEnd) * 0.5f;
            float angle = Mathf.Atan2(fromPalm.y, fromPalm.x);
            float bend = Mathf.Sin(angle * 3f + 1f) + 0.6f * Mathf.Sin(angle * 5f);
            bunchFold[i] = 0.5f + 0.5f * Mathf.Sin(PalmDistance(rest[i]) * 2f * Mathf.PI / bunchWidth + bend);
            pullFold[i] = 0.5f + 0.5f * Mathf.Sin(angle * pullFolds + fromPalm.magnitude * 20f);
        }
        Weave();
    }

    private float PalmDistance(Vector2 _point)
    {
        Vector2 palm = palmEnd - palmStart;
        float along = Mathf.Clamp01(Vector2.Dot(_point - palmStart, palm) / palm.sqrMagnitude);
        return Vector2.Distance(_point, palmStart + palm * along);
    }

    private void SetPressure(float _pressure)
    {
        Pressure = _pressure;
        for (int i = 0; i < count; i++)
        {
            hold[i] = Mathf.Lerp(gripHold[i], palmHold[i], Pressure);
        }
    }

    // 눌린 천은 주름을 펴고 유리에 닿는 깊이에 놓인다.
    private Vector3 Shape(int _index)
    {
        Vector3 shape = rest[_index];
        Vector2 palm = (palmStart + palmEnd) * 0.5f;
        Vector2 gathered = palm + ((Vector2)shape - palm) * Mathf.Lerp(1f, gather, Pressure);
        shape.Set(gathered.x, gathered.y, Mathf.Lerp(shape.z, frontDepth, Pressure));
        return shape;
    }

    private void OnDestroy()
    {
        Destroy(mesh);
    }

    // 도구를 꺼낼 때마다 펼친 모양에서 다시 시작한다. 이전 자리에서 날아오지 않게 한다.
    private void OnEnable()
    {
        SetPressure(pressed ? 1f : 0f);
        ReadPose(out lastPosition, out lastRotation);
        lastView = view.localToWorldMatrix;
        for (int i = 0; i < count; i++)
        {
            points[i] = lastPosition + lastRotation * Shape(i);
            previous[i] = points[i];
        }
        Apply();
    }

    private void LateUpdate()
    {
        if (Time.deltaTime > 0f)
        {
            Simulate(Time.deltaTime);
        }
    }

    private void Simulate(float _time)
    {
        SetPressure(Mathf.MoveTowards(Pressure, pressed ? 1f : 0f, _time / pressSeconds));
        SwayWithBody();
        ReadPose(out Vector3 position, out Quaternion rotation);
        int steps = Mathf.Clamp(Mathf.CeilToInt(_time / stepTime), 1, maxSteps);
        float step = Mathf.Min(_time / steps, stepTime * 2f);
        Vector3 fall = view.InverseTransformDirection(Vector3.down) * (gravity * step * step);
        for (int s = 1; s <= steps; s++)
        {
            float t = (float)s / steps;
            Step(Vector3.Lerp(lastPosition, position, t), Quaternion.Slerp(lastRotation, rotation, t), fall, step);
        }
        lastPosition = position;
        lastRotation = rotation;
        Apply();
    }

    // 천은 카메라 기준 좌표에서 움직인다. 걷거나 뛰어도 손에서 멀리 뒤처지지 않는다.
    private void ReadPose(out Vector3 _position, out Quaternion _rotation)
    {
        _position = view.InverseTransformPoint(transform.position);
        _rotation = Quaternion.Inverse(view.rotation) * transform.rotation;
    }

    // 걷거나 시선을 돌린 만큼의 일부만 관성으로 남긴다.
    private void SwayWithBody()
    {
        Matrix4x4 change = view.worldToLocalMatrix * lastView;
        lastView = view.localToWorldMatrix;
        for (int i = 0; i < count; i++)
        {
            Vector3 lag = Vector3.ClampMagnitude((change.MultiplyPoint3x4(points[i]) - points[i]) * (bodySway * (1f - Pressure)), swayLimit);
            points[i] += lag * (1f - hold[i]);
        }
    }

    private void Step(Vector3 _position, Quaternion _rotation, Vector3 _fall, float _time)
    {
        // 눌리면 마찰이 관성과 중력을 이기므로 펄럭이지 않고 손에 끌려가기만 한다.
        float loose = 1f - Pressure;
        float keep = Mathf.Exp(-damping * _time) * loose;
        float loosePull = Mathf.Lerp(spread * _time * _time, 1f - Mathf.Exp(-followSpeed * _time), Pressure);
        Vector3 fall = _fall * loose;
        float back = Mathf.Lerp(backDepth, frontDepth, Pressure);
        for (int i = 0; i < count; i++)
        {
            Vector3 target = _position + _rotation * Shape(i);
            Vector3 current = points[i];
            Vector3 next = current + (current - previous[i]) * keep + fall + (target - current) * loosePull;
            previous[i] = current;
            points[i] = Vector3.Lerp(next, target, hold[i]);
        }

        // 눌린 천은 늘어나지 않지만 뭉칠 수는 있다.
        float least = Mathf.Lerp(1f, bunch, Pressure);
        float leastFold = softFold * least;
        for (int k = 0; k < relaxations; k++)
        {
            foreach (Thread thread in threads)
            {
                Tie(thread, thread.fold ? leastFold : least);
            }
        }

        Vector3 forward = _rotation * Vector3.forward;
        for (int i = 0; i < count; i++)
        {
            float depth = Vector3.Dot(points[i] - _position, forward);
            points[i] += forward * (Mathf.Clamp(depth, back, frontDepth) - depth);
        }
    }

    // 이웃한 정점과 대각선 정점은 천의 길이를, 두 칸 떨어진 정점은 둥근 접힘을 지킨다.
    private void Weave()
    {
        List<Thread> woven = new List<Thread>();
        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++)
            {
                AddThread(woven, x, y, 1, 0, false);
                AddThread(woven, x, y, 0, 1, false);
                AddThread(woven, x, y, 1, 1, false);
                AddThread(woven, x, y, -1, 1, false);
                AddThread(woven, x, y, 2, 0, true);
                AddThread(woven, x, y, 0, 2, true);
            }
        }
        threads = woven.ToArray();
    }

    private void AddThread(List<Thread> _woven, int _x, int _y, int _right, int _up, bool _fold)
    {
        int x = _x + _right;
        int y = _y + _up;
        if (x < 0 || x >= side || y >= side)
        {
            return;
        }

        int from = _y * side + _x;
        int to = y * side + x;
        _woven.Add(new Thread { from = from, to = to, length = Vector3.Distance(rest[from], rest[to]), fold = _fold });
    }

    // 처음 길이보다 늘어나거나 _least배보다 짧아지지 않게 한다. 접힘을 지키는 실은 짧아질 때만 벌린다.
    // 한 프레임에 수만 번 실행하므로 벡터 연산 대신 성분을 직접 계산한다.
    private void Tie(in Thread _thread, float _least)
    {
        ref Vector3 from = ref points[_thread.from];
        ref Vector3 to = ref points[_thread.to];
        float x = to.x - from.x;
        float y = to.y - from.y;
        float z = to.z - from.z;
        float square = x * x + y * y + z * z;
        float shortest = _thread.length * _least;
        bool tooShort = square < shortest * shortest;
        if (square < minSquare || (!tooShort && (_thread.fold || square <= _thread.length * _thread.length)))
        {
            return;
        }

        float freeFrom = 1f - hold[_thread.from];
        float freeTo = 1f - hold[_thread.to];
        float free = freeFrom + freeTo;
        if (free <= 0f)
        {
            return;
        }

        float length = Mathf.Sqrt(square);
        float share = (length - (tooShort ? shortest : _thread.length)) / (length * free);
        float moveFrom = share * freeFrom;
        float moveTo = share * freeTo;
        from.x += x * moveFrom;
        from.y += y * moveFrom;
        from.z += z * moveFrom;
        to.x -= x * moveTo;
        to.y -= y * moveTo;
        to.z -= z * moveTo;
    }

    // 눌린 천의 주름을 유리에서 손 쪽으로 세운다. 많이 뭉친 자리일수록 높다.
    private void RaiseFolds()
    {
        for (int i = 0; i < count; i++)
        {
            int right = i % side + 1 < side ? i + 1 : i - 1;
            int up = i / side + 1 < side ? i + side : i - side;
            float across = Vector2.Distance(vertices[i], vertices[right]) / Vector2.Distance(rest[i], rest[right]);
            float along = Vector2.Distance(vertices[i], vertices[up]) / Vector2.Distance(rest[i], rest[up]);
            float bunched = Mathf.InverseLerp(gather, bunch, Mathf.Min(across, along));
            folds[i] = Mathf.Lerp(pullFold[i] * pullShare, bunchFold[i], bunched) * wrinkleHeight * (1f - palmHold[i]) * Pressure;
        }
        for (int i = 0; i < count; i++)
        {
            vertices[i].z -= folds[i];
        }
    }

    private void Apply()
    {
        Quaternion toLocal = Quaternion.Inverse(lastRotation);
        for (int i = 0; i < count; i++)
        {
            vertices[i] = toLocal * (points[i] - lastPosition);
        }
        RaiseFolds();
        for (int i = 0; i < count; i++)
        {
            int x = i % side;
            int y = i / side;
            Vector3 across = vertices[x + 1 < side ? i + 1 : i] - vertices[x > 0 ? i - 1 : i];
            Vector3 along = vertices[y + 1 < side ? i + side : i] - vertices[y > 0 ? i - side : i];
            normals[i] = Vector3.Cross(along, across).normalized;
        }
        for (int i = 0; i < count; i++)
        {
            vertices[i + count] = vertices[i];
            shading[i] = normals[i];
            shading[i + count] = -normals[i];
        }
        mesh.SetVertices(vertices);
        mesh.SetNormals(shading);
        mesh.RecalculateBounds();
    }
}
