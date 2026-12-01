using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CardShop.Cards.EditorTools
{
    /// <summary>
    /// 카드 메시: 실제 TCG 크기(63 × 88mm, 두께 1.2mm)의 둥근 모서리 판. 서브메시 0 앞면 · 1 뒷면 · 2 옆면.
    /// 12-01: CardPrefabBuilder(400줄 넘음)에서 떼어 냄.
    /// </summary>
    public static class CardMeshBuilder
    {
        const float Width = CardView.Width, Height = CardView.Height, Thickness = CardView.Thickness;
        const float CornerRadius = 0.0035f;
        const int CornerSegments = 6;

        /// <summary>둥근 모서리 판 메시. 서브메시 0 앞면(-Z), 1 뒷면(+Z), 2 옆면.</summary>
        public static Mesh Create()
        {
            var outline = new List<Vector2>();
            float hw = Width / 2f, hh = Height / 2f, r = CornerRadius;
            Vector2[] centers =
            {
                new Vector2(hw - r, -hh + r), new Vector2(hw - r, hh - r),
                new Vector2(-hw + r, hh - r), new Vector2(-hw + r, -hh + r),
            };
            for (int c = 0; c < 4; c++)
            {
                float start = -90f + 90f * c;
                for (int s = 0; s <= CornerSegments; s++)
                {
                    float a = (start + 90f * s / CornerSegments) * Mathf.Deg2Rad;
                    outline.Add(centers[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            }

            int n = outline.Count;
            float zf = -Thickness / 2f, zb = Thickness / 2f;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var front = new List<int>();
            var back = new List<int>();
            var side = new List<int>();

            Vector2 Uv(Vector2 p) => new Vector2(p.x / Width + 0.5f, p.y / Height + 0.5f);

            // 앞면 (부채꼴, -Z를 바라봄)
            int fc = verts.Count;
            verts.Add(new Vector3(0, 0, zf)); normals.Add(Vector3.back); uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(outline[i].x, outline[i].y, zf)); normals.Add(Vector3.back); uvs.Add(Uv(outline[i]));
            }
            for (int i = 0; i < n; i++)
            {
                front.Add(fc); front.Add(fc + 1 + (i + 1) % n); front.Add(fc + 1 + i);
            }

            // 뒷면 (+Z를 바라봄, 뒤에서 봤을 때 바로 읽히도록 u 반전)
            int bc = verts.Count;
            verts.Add(new Vector3(0, 0, zb)); normals.Add(Vector3.forward); uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < n; i++)
            {
                Vector2 uv = Uv(outline[i]);
                verts.Add(new Vector3(outline[i].x, outline[i].y, zb)); normals.Add(Vector3.forward); uvs.Add(new Vector2(1f - uv.x, uv.y));
            }
            for (int i = 0; i < n; i++)
            {
                back.Add(bc); back.Add(bc + 1 + i); back.Add(bc + 1 + (i + 1) % n);
            }

            // 옆면
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = outline[i], p1 = outline[(i + 1) % n];
                Vector2 d = p1 - p0;
                Vector3 nrm = new Vector3(d.y, -d.x, 0f).normalized;
                int s = verts.Count;
                verts.Add(new Vector3(p0.x, p0.y, zf));
                verts.Add(new Vector3(p1.x, p1.y, zf));
                verts.Add(new Vector3(p1.x, p1.y, zb));
                verts.Add(new Vector3(p0.x, p0.y, zb));
                for (int k = 0; k < 4; k++) { normals.Add(nrm); uvs.Add(new Vector2(0.5f, 0.5f)); }
                side.Add(s); side.Add(s + 1); side.Add(s + 2);
                side.Add(s); side.Add(s + 2); side.Add(s + 3);
            }

            var mesh = new Mesh { name = "CardMesh", subMeshCount = 3 };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(front, 0);
            mesh.SetTriangles(back, 1);
            mesh.SetTriangles(side, 2);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>메시를 만들어 path에 저장 (이미 있으면 내용만 바꿔 GUID 유지)</summary>
        public static Mesh BuildAndSave(string path)
        {
            Mesh mesh = Create();
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing); // GUID 유지
            Object.DestroyImmediate(mesh);
            return existing;
        }
    }
}
