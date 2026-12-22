using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class ForgeVector : MaskableGraphic
{
    [SerializeField] private Mesh geometry;

    protected override void OnPopulateMesh(VertexHelper _helper)
    {
        _helper.Clear();
        if (!geometry)
        {
            return;
        }

        Rect area = rectTransform.rect;
        Bounds bounds = geometry.bounds;
        Vector3[] vertices = geometry.vertices;
        Color32[] colors = geometry.colors32;
        int[] indices = geometry.triangles;
        for (int i = 0; i < vertices.Length; i++)
        {
            float x = Mathf.InverseLerp(bounds.min.x, bounds.max.x, vertices[i].x);
            float y = Mathf.InverseLerp(bounds.min.y, bounds.max.y, vertices[i].y);
            Vector2 point = Rect.NormalizedToPoint(area, new Vector2(x, 1f - y));
            _helper.AddVert(point, color * (Color)colors[i], Vector2.zero);
        }

        for (int i = 0; i < indices.Length; i += 3)
        {
            _helper.AddTriangle(indices[i], indices[i + 1], indices[i + 2]);
        }
    }
}
