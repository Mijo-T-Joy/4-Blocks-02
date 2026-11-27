using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Procedural UI Gradient effect that tints UI vertices without requiring any image texture.
/// Attach this component to any UI Image (even a blank default Image) to create a smooth gradient.
///
/// Features:
/// - Zero texture memory (no image file required)
/// - Works live in the Unity Scene View ([ExecuteAlways])
/// - Supports Vertical, Horizontal, and 4-Corner color modes
/// - Fully responsive to any screen size or aspect ratio
/// </summary>
[ExecuteAlways]
[AddComponentMenu("UI/Effects/UI Gradient")]
[RequireComponent(typeof(Graphic))]
public class UIGradient : BaseMeshEffect
{
    public enum GradientMode
    {
        Vertical,
        Horizontal,
        FourCorner
    }

    // ──────────────────────────────────────────────
    //  INSPECTOR FIELDS
    // ──────────────────────────────────────────────
    [Header("Gradient Settings")]
    [Tooltip("The direction of the gradient blend.")]
    [SerializeField] private GradientMode mode = GradientMode.Vertical;

    [Tooltip("Top color for Vertical gradient, or Left color for Horizontal.")]
    [SerializeField] private Color colorTop = new Color(0.16f, 0.22f, 0.35f, 1f);

    [Tooltip("Bottom color for Vertical gradient, or Right color for Horizontal.")]
    [SerializeField] private Color colorBottom = new Color(0.06f, 0.08f, 0.14f, 1f);

    [Header("Four-Corner Colors (Only if mode is FourCorner)")]
    [Tooltip("Top-Left vertex color.")]
    [SerializeField] private Color topLeft = new Color(0.18f, 0.24f, 0.38f, 1f);

    [Tooltip("Top-Right vertex color.")]
    [SerializeField] private Color topRight = new Color(0.14f, 0.20f, 0.32f, 1f);

    [Tooltip("Bottom-Left vertex color.")]
    [SerializeField] private Color bottomLeft = new Color(0.06f, 0.08f, 0.14f, 1f);

    [Tooltip("Bottom-Right vertex color.")]
    [SerializeField] private Color bottomRight = new Color(0.04f, 0.06f, 0.10f, 1f);

    // ──────────────────────────────────────────────
    //  PROPERTIES
    // ──────────────────────────────────────────────
    public GradientMode Mode
    {
        get => mode;
        set { mode = value; Refresh(); }
    }

    public Color ColorTop
    {
        get => colorTop;
        set { colorTop = value; Refresh(); }
    }

    public Color ColorBottom
    {
        get => colorBottom;
        set { colorBottom = value; Refresh(); }
    }

    // ──────────────────────────────────────────────
    //  MESH MODIFIER
    // ──────────────────────────────────────────────
    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount == 0) return;

        List<UIVertex> vertices = new List<UIVertex>();
        vh.GetUIVertexStream(vertices);

        if (vertices.Count == 0) return;

        // Calculate bounding box of the graphic
        float minX = vertices[0].position.x;
        float maxX = vertices[0].position.x;
        float minY = vertices[0].position.y;
        float maxY = vertices[0].position.y;

        for (int i = 1; i < vertices.Count; i++)
        {
            float x = vertices[i].position.x;
            float y = vertices[i].position.y;
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }

        float width = maxX - minX;
        float height = maxY - minY;

        if (float.IsNaN(width) || float.IsInfinity(width) || float.IsNaN(height) || float.IsInfinity(height) || width <= 0f || height <= 0f)
            return;

        // Color each vertex based on its normalized position
        for (int i = 0; i < vertices.Count; i++)
        {
            UIVertex vertex = vertices[i];
            float u = width > 0.001f ? (vertex.position.x - minX) / width : 0f;
            float v = height > 0.001f ? (vertex.position.y - minY) / height : 0f;

            Color targetColor;
            switch (mode)
            {
                case GradientMode.Vertical:
                    targetColor = Color.Lerp(colorBottom, colorTop, v);
                    break;

                case GradientMode.Horizontal:
                    targetColor = Color.Lerp(colorTop, colorBottom, u);
                    break;

                case GradientMode.FourCorner:
                    Color topBlend = Color.Lerp(topLeft, topRight, u);
                    Color bottomBlend = Color.Lerp(bottomLeft, bottomRight, u);
                    targetColor = Color.Lerp(bottomBlend, topBlend, v);
                    break;

                default:
                    targetColor = Color.Lerp(colorBottom, colorTop, v);
                    break;
            }

            // Multiply with base graphic color for flexibility
            vertex.color = targetColor * (graphic != null ? graphic.color : Color.white);
            vertices[i] = vertex;
        }

        vh.Clear();
        vh.AddUIVertexTriangleStream(vertices);
    }

    private void Refresh()
    {
        if (graphic != null)
        {
            graphic.SetVerticesDirty();
        }
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        Refresh();
    }
#endif
}
