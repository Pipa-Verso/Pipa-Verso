#if UNITY_EDITOR
using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEngine; using UnityMeshSimplifier;
namespace PipaVerse.Web
{
    public static class WebTeste2
    {
        public static void Config()
        {
            var sb = new StringBuilder();
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/B49_edificio_abandonado.glb");
            var m = pf.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh).OrderByDescending(x => x.vertexCount).First();
            int tri0 = m.triangles.Length / 3;
            // componentes: vértices na mesma posição
            var pos = m.vertices; int unicos = pos.Select(v => new Vector3Int(Mathf.RoundToInt(v.x * 1000), Mathf.RoundToInt(v.y * 1000), Mathf.RoundToInt(v.z * 1000))).Distinct().Count();
            sb.AppendLine($"{m.name}: {m.vertexCount} v, {tri0} tri, {unicos} posições únicas, submalhas {m.subMeshCount}, uv2 {m.uv2?.Length}");
            var cfgs = new (string, SimplificationOptions)[] {
                ("atual", new SimplificationOptions { PreserveBorderEdges = false, PreserveUVSeamEdges = false, PreserveUVFoldoverEdges = true, EnableSmartLink = true, VertexLinkDistance = 0.001, MaxIterationCount = 100, Agressiveness = 7 }),
                ("sem foldover", new SimplificationOptions { PreserveBorderEdges = false, PreserveUVSeamEdges = false, PreserveUVFoldoverEdges = false, EnableSmartLink = true, VertexLinkDistance = 0.001, MaxIterationCount = 100, Agressiveness = 7 }),
                ("link 1cm agr10", new SimplificationOptions { PreserveBorderEdges = false, PreserveUVSeamEdges = false, PreserveUVFoldoverEdges = false, EnableSmartLink = true, VertexLinkDistance = 0.01, MaxIterationCount = 300, Agressiveness = 10 }),
            };
            var uvs = new System.Collections.Generic.List<Vector2>(); m.GetUVs(0, uvs); var nn = m.normals;
            sb.AppendLine($"  só pos+uv0: {Enumerable.Range(0, m.vertexCount).Select(i => (pos[i], uvs.Count > 0 ? uvs[i] : default)).Distinct().Count()}  pos+uv0+normal: {Enumerable.Range(0, m.vertexCount).Select(i => (pos[i], uvs.Count > 0 ? uvs[i] : default, nn[i])).Distinct().Count()}");
            foreach (float q in new[] { 0.01f, 0.05f, 0.15f })
                sb.AppendLine($"  normal arredondada {q}: {Enumerable.Range(0, m.vertexCount).Select(i => (pos[i], uvs.Count > 0 ? uvs[i] : default, new Vector3Int(Mathf.RoundToInt(nn[i].x / q), Mathf.RoundToInt(nn[i].y / q), Mathf.RoundToInt(nn[i].z / q)))).Distinct().Count()}");
            var w = WebMalhas.Soldar(m); sb.AppendLine($"  soldada: {w.vertexCount} v, {w.triangles.Length / 3} tri");
            foreach (var (n, o) in cfgs)
            {
                var s = new MeshSimplifier { SimplificationOptions = o }; s.Initialize(w); s.SimplifyMesh(0.3f); var r = s.ToMesh();
                sb.AppendLine($"  {n}: {r.vertexCount} v, {r.triangles.Length / 3} tri");
            }
            File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/web/prints/config.txt", sb.ToString());
        }
    }
}
#endif
