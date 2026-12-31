using Core.Managers;
using UnityEngine;

internal sealed class WindowCleaning
{
    private const float transitionTime = 0.32f;
    private const float clothRadius = 0.1f;
    private const float reach = 2.5f;
    private readonly SoundManager.CleaningSounds sounds;
    private readonly Camera view;
    private readonly Transform cloth;
    private readonly WipingCloth fabric;
    private readonly Transform holder;
    private WindowDirt pane;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Vector3 closePosition;
    private Quaternion closeRotation;
    private Vector3 restPosition;
    private bool wasEquipped;
    private bool returning;
    private bool touching;
    private float blend;
    private Vector2 point;
    internal bool Active { get; private set; }
    internal WindowDirt Pane => pane;

    internal WindowCleaning(Camera _view, Transform _cloth, WipingCloth _fabric, SoundManager.CleaningSounds _sounds)
    {
        sounds = _sounds;
        view = _view;
        cloth = _cloth;
        fabric = _fabric;
        holder = cloth.parent;
    }

    internal bool TryBegin()
    {
        Transform camera = view.transform;
        if (!Physics.Raycast(camera.position, camera.forward, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            !hit.collider.TryGetComponent(out WindowDirt target) || target.IsClean)
        {
            return false;
        }

        pane = target;
        Transform glass = pane.transform;
        startPosition = camera.position;
        startRotation = camera.rotation;
        Vector3 normal = Vector3.Dot(startPosition - glass.position, glass.forward) > 0f ? glass.forward : -glass.forward;
        closeRotation = Quaternion.LookRotation(-normal, glass.up);

        // 양쪽 면과 화면 비율에 상관없이 유리 네 모서리를 모두 보여 준다.
        const float coverage = 0.78f;
        Vector3 size = glass.lossyScale;
        float height = Mathf.Max(size.y, size.x / view.aspect) / coverage;
        float distance = height * 0.5f / Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * 0.5f);
        closePosition = glass.position + normal * distance;
        restPosition = cloth.localPosition;
        wasEquipped = cloth.gameObject.activeSelf;
        cloth.gameObject.SetActive(false);
        cloth.SetParent(camera, false);
        // 창문 앞에서는 문지르지 않을 때도 손바닥을 유리에서 떼지 않는다.
        fabric.Press(true);
        point = Vector2.zero;
        blend = 0f;
        touching = false;
        returning = false;
        Active = true;
        return true;
    }

    internal void Tick(Vector2 _delta, bool _pressed, bool _cancel)
    {
        if (pane == null)
        {
            Restore();
            return;
        }

        if (_cancel || pane.IsClean)
        {
            returning = true;
            cloth.gameObject.SetActive(false);
        }

        blend = Mathf.MoveTowards(blend, returning ? 0f : 1f, Time.deltaTime / transitionTime);
        float t = Mathf.SmoothStep(0f, 1f, blend);
        view.transform.SetPositionAndRotation(Vector3.Lerp(startPosition, closePosition, t), Quaternion.Slerp(startRotation, closeRotation, t));
        if (returning && blend <= 0f)
        {
            Restore();
            return;
        }
        if (returning || blend < 1f)
        {
            return;
        }

        Vector2 previous = point;
        Transform glass = pane.transform;
        float horizontal = Mathf.Sign(Vector3.Dot(view.transform.right, glass.right));
        const float sensitivity = 0.018f;
        point.x = Mathf.Clamp(point.x + _delta.x * horizontal * sensitivity * glass.lossyScale.y / glass.lossyScale.x, -0.5f, 0.5f);
        point.y = Mathf.Clamp(point.y + _delta.y * sensitivity, -0.5f, 0.5f);
        Vector3 local = view.transform.InverseTransformPoint(glass.TransformPoint(point));
        Vector3 fabricCenter = new Vector3(-0.042f, 0.043f, 0.08f);
        cloth.localPosition = local * ((restPosition.z + fabricCenter.z) / local.z) - fabricCenter;
        cloth.gameObject.SetActive(true);
        if (_pressed)
        {
            float before = pane.Progress;
            pane.Wipe(touching ? previous : point, point, clothRadius);
            if (pane.Progress > before)
            {
                sounds.Window();
            }
        }
        touching = _pressed;
    }

    internal void Restore()
    {
        if (!Active)
        {
            return;
        }

        view.transform.SetPositionAndRotation(startPosition, startRotation);
        fabric.Press(false);
        cloth.SetParent(holder, false);
        cloth.localPosition = restPosition;
        cloth.gameObject.SetActive(wasEquipped);
        Active = false;
        pane = null;
    }

    internal void DrawProgress()
    {
        if (pane == null || returning || blend < 1f)
        {
            return;
        }

        float width = Screen.width * 0.25f;
        Rect bar = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.95f, width, 6f);
        Color previous = GUI.color;
        GUI.color = new Color(0.06f, 0.1f, 0.12f, 0.85f);
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = new Color(0.44f, 0.78f, 0.39f);
        bar.width *= Mathf.Clamp01(pane.Progress);
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
