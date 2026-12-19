using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CanalKeeper
{
    /// <summary>
    /// Applies a clean vertical color gradient (e.g. warm white to golden amber) to a Unity UI Text mesh.
    /// </summary>
    [AddComponentMenu("UI/Effects/CanalKeeper Text Gradient")]
    public class UITextGradient : BaseMeshEffect
    {
        public Color32 topColor = new Color32(255, 252, 235, 255);
        public Color32 bottomColor = new Color32(255, 198, 56, 255);

        private readonly List<UIVertex> vertices = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0)
                return;

            vertices.Clear();
            vh.GetUIVertexStream(vertices);
            if (vertices.Count == 0)
                return;

            float minY = vertices[0].position.y;
            float maxY = minY;
            for (int i = 1; i < vertices.Count; i++)
            {
                float y = vertices[i].position.y;
                if (y > maxY) maxY = y;
                else if (y < minY) minY = y;
            }

            float height = Mathf.Max(0.001f, maxY - minY);
            for (int i = 0; i < vertices.Count; i++)
            {
                UIVertex v = vertices[i];
                float t = Mathf.Clamp01((v.position.y - minY) / height);
                v.color = Color32.Lerp(bottomColor, topColor, t);
                vertices[i] = v;
            }

            vh.Clear();
            vh.AddUIVertexTriangleStream(vertices);
        }
    }
}
