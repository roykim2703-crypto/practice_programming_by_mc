using UnityEngine;
using UnityEngine.UI;

// 씬에 배치된 스킨 부위의 사각형을 각 좀비 위치에 그린다.
public sealed class ZombieFormation : BaseMeshEffect
{
    [SerializeField] CreativeZombieSkin crowd;
    [SerializeField] bool isShadow;
    readonly UIVertex[] original = new UIVertex[8];

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || !Application.isPlaying || !crowd) return;
        int vertices = mesh.currentVertCount;
        if (vertices == 0 || vertices > original.Length || vertices % 4 != 0) return;
        for (int v = 0; v < vertices; v++)
        {
            mesh.PopulateUIVertex(ref original[v], v);
            if (isShadow) continue;
            // 공용 렌더러의 64픽셀 기준 좌표를 이미지 좌상단을 기준으로 확대한다.
            var uv = original[v].uv0;
            uv.x *= crowd.TexelsPerPixel;
            uv.y = 1f - (1f - uv.y) * crowd.TexelsPerPixel;
            original[v].uv0 = uv;
        }
        mesh.Clear();
        Matrix4x4 local = Matrix4x4.TRS(transform.localPosition, transform.localRotation, transform.localScale);
        Matrix4x4 inverse = local.inverse;
        for (int i = 0; i < crowd.VisibleCount; i++)
        {
            Matrix4x4 placement = inverse * crowd.Placement(i, isShadow) * local;
            for (int v = 0; v < vertices; v++)
            {
                UIVertex point = original[v];
                point.position = placement.MultiplyPoint3x4(point.position);
                mesh.AddVert(point);
                if (v % 4 != 3) continue;
                int first = mesh.currentVertCount - 4;
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }

    public void Refresh() => graphic.SetVerticesDirty();
}
