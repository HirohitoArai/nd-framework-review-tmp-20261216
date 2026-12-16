// PaperObjects3D.cs
// 論文の基本オブジェクト4種 (Cube / Pole / Random / Hollow) の
// ファセットデータを、Python 実験 (test_all_pairs.shapes3) の
// 厳密有理数定義から機械的に変換して埋め込んだもの。
//   Cube   : box(origin (-1,-1,-1), side (2,2,2)) — 12 ファセット
//   Pole   : box(origin (-3/10,-3/10,-2), side (3/5,3/5,4)) — 12 ファセット
//   Random : RANDOM3_PTS の凸包 (hull3_grouped) — 28 ファセット
//   Hollow : 外形 2 / 貫通穴 7/5 (z 方向) / 壁 3/10 の中空体 — 32 ファセット
// 座標と法線は有理数のまま num f/den f の形で埋め込んである。
// 法線は Python 定義の格納値そのまま (box / Hollow は単位軸ベクトル、
// Random は生の外積)。Build() は配置シフトを加えて FacetData3D[] を返す。
using UnityEngine;
using Geometry3D;

public static class PaperObjects3D
{
    public sealed class ObjectData
    {
        public string Name;
        public float[] Vertices;     // 3 floats per vertex
        public int[] FacetIndices;   // 3 ints per facet
        public float[] FacetNormals; // 3 floats per facet
        public int VertexCount { get { return Vertices.Length / 3; } }
        public int FacetCount { get { return FacetIndices.Length / 3; } }
    }

    public static FacetData3D[] Build(ObjectData obj, Vector3 shift)
    {
        var result = new FacetData3D[obj.FacetCount];
        for (int i = 0; i < obj.FacetCount; i++)
        {
            Vector3 V(int vi)
            {
                int b = vi * 3;
                return new Vector3(obj.Vertices[b], obj.Vertices[b + 1], obj.Vertices[b + 2]) + shift;
            }
            int fb = i * 3;
            var normal = new Vector3(obj.FacetNormals[fb], obj.FacetNormals[fb + 1], obj.FacetNormals[fb + 2]);
            result[i] = new FacetData3D(
                new[]{ V(obj.FacetIndices[fb]), V(obj.FacetIndices[fb + 1]), V(obj.FacetIndices[fb + 2]) },
                normal);
        }
        return result;
    }


    public static ObjectData Cube()
    {
        return new ObjectData
        {
            Name = "Cube",
            Vertices = new float[] { -1f, -1f, -1f, -1f, -1f, 1f, -1f, 1f, -1f, -1f, 1f, 1f, 1f, -1f, -1f, 1f, 1f, -1f, 1f, -1f, 1f, 1f, 1f, 1f },
            FacetIndices = new int[] { 0, 1, 2, 2, 1, 3, 4, 5, 6, 5, 7, 6, 0, 4, 1, 4, 6, 1, 2, 3, 5, 5, 3, 7, 0, 2, 4, 4, 2, 5, 1, 6, 3, 6, 7, 3 },
            FacetNormals = new float[] { -1f, 0f, 0f, -1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, 1f, 0f, 0f, 1f },
        };
    }

    public static ObjectData Pole()
    {
        return new ObjectData
        {
            Name = "Pole",
            Vertices = new float[] { -3f/10f, -3f/10f, -2f, -3f/10f, -3f/10f, 2f, -3f/10f, 3f/10f, -2f, -3f/10f, 3f/10f, 2f, 3f/10f, -3f/10f, -2f, 3f/10f, 3f/10f, -2f, 3f/10f, -3f/10f, 2f, 3f/10f, 3f/10f, 2f },
            FacetIndices = new int[] { 0, 1, 2, 2, 1, 3, 4, 5, 6, 5, 7, 6, 0, 4, 1, 4, 6, 1, 2, 3, 5, 5, 3, 7, 0, 2, 4, 4, 2, 5, 1, 6, 3, 6, 7, 3 },
            FacetNormals = new float[] { -1f, 0f, 0f, -1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, 1f, 0f, 0f, 1f },
        };
    }

    public static ObjectData Random()
    {
        return new ObjectData
        {
            Name = "Random",
            Vertices = new float[] { 1f, 1f, 1f, -6f/5f, 1f/2f, 3f/2f, 1f, -1f, 1f, 3f/2f, 4f/5f, 1f/5f, 4f/5f, 3f/2f, -1f, -1f, 1f, 1f, 1f, 1f, -1f, 1f, -1f, -1f, -1f/2f, 6f/5f, -3f/2f, 1f/2f, -3f/2f, 4f/5f, 6f/5f, -4f/5f, 1f/2f, -1f, -1f, 1f, -4f/5f, -6f/5f, -1f/2f, -1f, -1f, -1f, -3f/2f, -1f/2f, -6f/5f, -1f, 1f, -1f },
            FacetIndices = new int[] { 0, 1, 2, 0, 2, 3, 0, 4, 5, 0, 5, 1, 0, 3, 4, 6, 7, 8, 6, 3, 7, 6, 8, 4, 6, 4, 3, 9, 7, 10, 9, 10, 2, 2, 11, 9, 2, 1, 11, 2, 10, 3, 7, 12, 13, 7, 13, 14, 7, 3, 10, 7, 9, 12, 7, 14, 8, 5, 15, 1, 5, 8, 15, 5, 4, 8, 15, 14, 1, 15, 8, 14, 12, 14, 13, 12, 11, 14, 11, 12, 9, 11, 1, 14 },
            FacetNormals = new float[] { 1f, 0f, 22f/5f, 8f/5f, 0f, 1f, 0f, 4f, 1f, 0f, 1f, 1f, 4f/5f, 29f/25f, 21f/100f, 1f, 0f, -3f, 12f/5f, 0f, -1f, 1f/4f, 1f/10f, -71f/100f, 3f/5f, 6f/25f, -21f/100f, 111f/100f, -111f/100f, 0f, 29f/100f, -29f/100f, 0f, 0f, -2f/5f, 1f, 0f, -1f, 3f, 37f/50f, -9f/100f, 13f/50f, 0f, -1f, -2f/5f, 0f, -2f/5f, -1f, 123f/50f, -51f/100f, -13f/50f, 11f/100f, -299f/100f, -4f/5f, 19f/100f, -19f/20f, -19f/4f, -1f, 2f/5f, 0f, -2f/5f, 1f, 0f, -17f/20f, 7f/2f, 11f/100f, -77f/20f, 129f/100f, -1f/20f, -79f/100f, 7f/20f, -13f/20f, -21f/100f, -21f/100f, 0f, -119f/100f, -119f/100f, 0f, -71f/100f, -221f/100f, 1f/5f, -71f/20f, -69f/100f, 13f/20f },
        };
    }

    public static ObjectData Hollow()
    {
        return new ObjectData
        {
            Name = "Hollow",
            Vertices = new float[] { 1f, -1f, -1f, 1f, 1f, -1f, 1f, 1f, 1f, 1f, -1f, 1f, -1f, 1f, -1f, -1f, 1f, 1f, -1f, -1f, -1f, -1f, -1f, 1f, -1f, 7f/10f, 1f, 1f, 7f/10f, 1f, 1f, -7f/10f, 1f, -1f, -7f/10f, 1f, -7f/10f, -7f/10f, 1f, -7f/10f, 7f/10f, 1f, 7f/10f, -7f/10f, 1f, 7f/10f, 7f/10f, 1f, -1f, 7f/10f, -1f, 1f, 7f/10f, -1f, 1f, -7f/10f, -1f, -1f, -7f/10f, -1f, -7f/10f, 7f/10f, -1f, -7f/10f, -7f/10f, -1f, 7f/10f, -7f/10f, -1f, 7f/10f, 7f/10f, -1f },
            FacetIndices = new int[] { 0, 1, 2, 0, 2, 3, 4, 2, 1, 4, 5, 2, 6, 5, 4, 6, 7, 5, 6, 0, 3, 6, 3, 7, 8, 9, 2, 8, 2, 5, 7, 3, 10, 7, 10, 11, 11, 12, 13, 11, 13, 8, 14, 10, 9, 14, 9, 15, 16, 1, 17, 16, 4, 1, 6, 18, 0, 6, 19, 18, 19, 20, 21, 19, 16, 20, 22, 17, 18, 22, 23, 17, 22, 15, 23, 22, 14, 15, 21, 20, 13, 21, 13, 12, 20, 23, 15, 20, 15, 13, 21, 14, 22, 21, 12, 14 },
            FacetNormals = new float[] { 1f, 0f, 0f, 1f, 0f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, -1f, -1f, 0f, 0f, -1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f },
        };
    }
}
