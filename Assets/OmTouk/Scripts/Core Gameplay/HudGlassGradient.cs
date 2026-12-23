using UnityEngine;
using UnityEngine.UI;

namespace OmTouk.Gameplay
{
    [AddComponentMenu("")]
    public sealed class HudGlassGradient : BaseMeshEffect
    {
        static readonly Color32 Top = new Color32(71, 101, 124, 185);
        static readonly Color32 Bottom = new Color32(13, 25, 40, 214);

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive()) return;

            Rect rect = graphic.rectTransform.rect;
            UIVertex vertex = default;
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                float height = Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y);
                Color32 tint = Color32.Lerp(Bottom, Top, height);
                tint.a = (byte)(tint.a * vertex.color.a / 255);
                vertex.color = tint;
                vertices.SetUIVertex(vertex, i);
            }
        }
    }
}
