using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class HandItem : MonoBehaviour, IMess
{
    public enum EKind
    {
        Litter,
        Crate,
        Broom,
        Furniture,
        Body,
        Cart,
        Bundle
    }

    [SerializeField] private EKind kind;
    // 수레에 미리 놓아 둔 천에 감싼 시신. 개수가 실을 수 있는 수다.
    [SerializeField] private GameObject[] wrappedBodies = { };
    [SerializeField] private Transform cargo;
    // 어깨에 걸쳐 늘어진 모양. 드는 동안에만 누운 모양과 바꾼다.
    [SerializeField] private Mesh carriedMesh;
    // 벽이나 의자에 기댄 시신을 바닥에 내려놓을 때의 모양과 충돌 범위. 처음부터 누워 있으면 비워 둔다.
    [SerializeField] private Mesh floorMesh;
    [SerializeField] private Bounds floorShape;
    internal bool IsCargo => kind == EKind.Body || kind == EKind.Bundle;
    public EKind Kind => kind;
    internal bool UsesPlacement => kind == EKind.Crate || kind == EKind.Furniture;
    internal Renderer[] Parts { get; private set; }
    Renderer[] IMess.Parts => Parts;
    bool IMess.NeedsCleaning => kind == EKind.Litter && !IsCollected;
    bool IMess.IsPainted => false;
    float IMess.Gap => 0.05f;
    // 보자기에 담긴 쓰레기나 수레에 실은 시신. 다시 꺼내지 않는다.
    internal bool IsCollected { get; private set; }
    // 던져서 아직 멈추지 않은 물건은 집지 않는다.
    internal bool InFlight { get; private set; }
    // 담기거나 실렸을 때, 시신이나 보따리를 다른 자리에 내려놓았을 때 알린다
    internal event System.Action Changed;

    private const float clearance = 0.002f;
    private const float dropDepth = 3f;
    private const float floorTolerance = 0.05f;
    private const float minFloorNormal = 0.7f;
    private const float floorGap = 0.03f;
    private static readonly float[] dropDistances = { 1f, 1.4f };
    private static readonly float[] dropAngles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 180f };
    private static readonly Vector3 carriedBundle = new Vector3(-0.29f, -0.38f, 0.64f);
    private readonly List<BoxCollider> movingParts = new List<BoxCollider>();
    private Transform startParent;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Bounds footprint;
    private MeshFilter body;
    private Mesh restMesh;

    private void Awake()
    {
        Parts = GetComponentsInChildren<Renderer>(true);
        MeasureFootprint();
    }

    private void MeasureFootprint()
    {
        // 상판의 피벗이 아니라 모든 다리의 최하단을 바닥에 맞춘다.
        BoxCollider[] boxes = GetComponents<BoxCollider>();
        footprint = new Bounds(boxes[0].center, boxes[0].size);
        foreach (BoxCollider box in boxes)
        {
            footprint.Encapsulate(new Bounds(box.center, box.size));
        }
    }

    internal void Collect()
    {
        gameObject.SetActive(false);
        IsCollected = true;
        Changed?.Invoke();
    }

    public void Hold(Transform _holder)
    {
        startParent = transform.parent;
        startPosition = transform.position;
        startRotation = transform.rotation;

        // 함께 이동하는 상판 위 물건도 조준과 겹침 검사에서 제외한다.
        GetComponentsInChildren(false, movingParts);
        foreach (BoxCollider part in movingParts)
        {
            part.enabled = false;
        }

        if (kind == EKind.Body)
        {
            transform.SetParent(_holder, false);
            if (carriedMesh != null)
            {
                body = GetComponent<MeshFilter>();
                restMesh = body.sharedMesh;
                body.sharedMesh = carriedMesh;
            }
            // 엉덩이를 왼쪽 어깨에 얹고 다리는 화면 안쪽 앞으로 뻗게 한다.
            transform.localPosition = new Vector3(-0.4f, -0.36f, 0.12f);
            transform.localRotation = Quaternion.Euler(0f, -79f, 0f);
        }
        else if (kind == EKind.Bundle)
        {
            transform.SetParent(_holder, false);
            transform.localPosition = carriedBundle;
            transform.localRotation = Quaternion.identity;
        }
        else if (kind == EKind.Broom)
        {
            transform.SetParent(_holder, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
        else
        {
            transform.SetParent(null, true);
        }
    }

    // 던질 힘을 모으는 동안 보따리를 손과 함께 뒤로 당긴다.
    internal void SwingBundle(Vector3 _offset)
    {
        transform.localPosition = carriedBundle + _offset;
    }

    internal bool CanReceive(HandItem _item)
    {
        if (kind != EKind.Cart)
        {
            return false;
        }
        if (_item.Kind == EKind.Bundle)
        {
            return cargo != null;
        }
        return _item.Kind == EKind.Body && FreeSlot() != null;
    }

    private GameObject FreeSlot()
    {
        return System.Array.Find(wrappedBodies, _body => !_body.activeSelf);
    }

    internal bool TryDeliverTo(HandItem _cart)
    {
        if (_cart == null || !_cart.CanReceive(this))
        {
            return false;
        }

        if (kind == EKind.Bundle)
        {
            Transform rack = _cart.cargo;
            int slot = rack.childCount;
            transform.SetParent(rack, false);
            transform.localPosition = new Vector3(0.36f * (slot % 5), 0.34f * (slot / 5), 0f);
            transform.localRotation = Quaternion.identity;
            movingParts.Clear();
            return true;
        }

        Restore();
        gameObject.SetActive(false);
        _cart.FreeSlot().SetActive(true);
        IsCollected = true;
        Changed?.Invoke();
        return true;
    }

    public void Restore()
    {
        Finish(startParent, startPosition, startRotation);
    }

    private void Finish(Transform _parent, Vector3 _position, Quaternion _rotation)
    {
        if (restMesh != null)
        {
            body.sharedMesh = restMesh;
            restMesh = null;
        }
        transform.SetParent(_parent, true);
        transform.SetPositionAndRotation(_position, _rotation);
        foreach (BoxCollider part in movingParts)
        {
            part.enabled = true;
        }
        movingParts.Clear();
    }

    private Vector3 PlacementPosition(RaycastHit _hit, Quaternion _rotation)
    {
        Vector3 center = _hit.point;
        if (_hit.collider != null)
        {
            center.y += footprint.extents.y + clearance;
        }
        return center - _rotation * footprint.center;
    }

    public bool Preview(RaycastHit _hit, float _turn)
    {
        Quaternion rotation = Quaternion.AngleAxis(_turn, Vector3.up) * transform.rotation;
        Vector3 position = PlacementPosition(_hit, rotation);
        transform.SetPositionAndRotation(position, rotation);
        return CanPlace(_hit, position, rotation);
    }

    private bool CanPlace(RaycastHit _hit, Vector3 _position, Quaternion _rotation)
    {
        if (_hit.collider == null || _hit.normal.y < 0.99f)
        {
            return false;
        }

        if (_hit.collider.TryGetComponent(out HandItem support))
        {
            if (kind == EKind.Furniture || support.Kind != EKind.Furniture || !(_hit.collider is BoxCollider top))
            {
                return false;
            }

            // 회전한 물건도 네 모서리가 모두 상판 안에 있어야 한다.

            Vector3 offset = support.transform.InverseTransformPoint(_hit.point) - top.center;
            Quaternion relative = Quaternion.Inverse(support.transform.rotation) * _rotation;
            Vector3 x = relative * Vector3.right * footprint.extents.x;
            Vector3 z = relative * Vector3.forward * footprint.extents.z;
            if (Mathf.Abs(offset.x) + Mathf.Abs(x.x) + Mathf.Abs(z.x) > top.size.x * 0.5f ||
                Mathf.Abs(offset.z) + Mathf.Abs(x.z) + Mathf.Abs(z.z) > top.size.z * 0.5f)
            {
                return false;
            }
        }

        Vector3 center = _position + _rotation * footprint.center;
        if (Physics.CheckBox(center, footprint.extents, _rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        foreach (BoxCollider part in movingParts)
        {
            if (part.transform != transform && Physics.CheckBox(part.transform.TransformPoint(part.center), part.size * 0.5f, part.transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
        }
        return true;
    }

    // 기댈 곳이 없는 바닥에서는 앉은 모양 대신 누운 모양으로 자리를 찾는다.
    private void LieDown()
    {
        if (floorMesh == null)
        {
            return;
        }
        restMesh = floorMesh;
        floorMesh = null;
        BoxCollider box = GetComponent<BoxCollider>();
        box.center = floorShape.center;
        box.size = floorShape.size;
        MeasureFootprint();
    }

    // 바라보는 쪽 바닥부터 빈자리를 찾아 눕힌다. 벽 너머에는 놓지 않는다.
    internal bool TryDrop(Transform _view)
    {
        LieDown();
        Vector3 forward = Vector3.ProjectOnPlane(_view.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.ProjectOnPlane(_view.up, Vector3.up);
        }

        Quaternion facing = Quaternion.LookRotation(forward, Vector3.up);
        foreach (float angle in dropAngles)
        {
            Quaternion rotation = Quaternion.AngleAxis(angle, Vector3.up) * facing;
            Vector3 direction = rotation * Vector3.forward;
            foreach (float distance in dropDistances)
            {
                if (Physics.Raycast(_view.position, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    break;
                }

                Vector3 above = _view.position + direction * distance;
                if (Physics.Raycast(above, Vector3.down, out RaycastHit hit, dropDepth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && HasFloor(hit, rotation) && TryPlace(hit, rotation))
                {
                    Changed?.Invoke();
                    return true;
                }
            }
        }
        return false;
    }

    // 턱이나 좁은 상자 위에서 일부가 허공에 뜨지 않도록 네 귀퉁이의 바닥을 확인한다.
    private bool HasFloor(RaycastHit _hit, Quaternion _rotation)
    {
        Vector3 center = PlacementPosition(_hit, _rotation) + _rotation * footprint.center;
        for (int i = 0; i < 4; i++)
        {
            float x = (i & 1) == 0 ? -footprint.extents.x : footprint.extents.x;
            float z = (i & 2) == 0 ? -footprint.extents.z : footprint.extents.z;
            Vector3 corner = center + _rotation * new Vector3(x, 0f, z);
            if (!Physics.Raycast(corner, Vector3.down, footprint.extents.y + floorTolerance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
        }
        return true;
    }

    internal void Fly(Vector3 _position, Quaternion _rotation)
    {
        Finish(null, _position, _rotation);
        InFlight = true;
    }

    internal void Land()
    {
        InFlight = false;
    }

    // 던진 물건이 바닥 기울기에 맞춰 끼지 않고 온전히 놓일 자리를 구한다.
    internal bool TryFindRest(RaycastHit _hit, Quaternion _facing, out Vector3 _position, out Quaternion _rotation, out Transform _support)
    {
        _rotation = Quaternion.FromToRotation(Vector3.up, _hit.normal) * _facing;
        _position = _hit.point + _hit.normal * (footprint.extents.y + clearance) - _rotation * footprint.center;
        _support = null;
        if (_hit.collider.TryGetComponent(out HandItem support))
        {
            // 상자나 다른 보따리는 나중에 들려 나가면 위에 있던 것이 허공에 남는다.
            if (support.Kind != EKind.Furniture)
            {
                return false;
            }
            _support = support.transform;
        }
        if (_hit.normal.y < minFloorNormal || !HasFloor(_hit, _rotation))
        {
            return false;
        }

        // 고르지 않은 바닥에 살짝 닿는 것은 겹침으로 보지 않는다.
        Vector3 extents = footprint.extents;
        extents.y -= floorGap * 0.5f;
        Vector3 center = _position + _rotation * footprint.center + _hit.normal * (floorGap * 0.5f);
        return !Physics.CheckBox(center, extents, _rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
    }

    public bool TryPlace(RaycastHit _hit)
    {
        return TryPlace(_hit, transform.rotation);
    }

    private bool TryPlace(RaycastHit _hit, Quaternion _rotation)
    {
        Vector3 position = PlacementPosition(_hit, _rotation);
        if (!CanPlace(_hit, position, _rotation))
        {
            return false;
        }

        Transform parent = _hit.collider.TryGetComponent(out HandItem support) ? support.transform : null;
        Finish(parent, position, _rotation);
        return true;
    }
}
