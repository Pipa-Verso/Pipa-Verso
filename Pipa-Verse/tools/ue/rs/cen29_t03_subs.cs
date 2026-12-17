// 29/10/2026 (cenário T03): SÓ LEITURA — submalhas da Preenchimento_frestas (render e colisor): material, nº de triângulos, limites
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder(); var go = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas");
    var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>(); var m = mf.sharedMesh; var v = m.vertices;
    sb.AppendLine($"render {m.name} {AssetDatabase.GetAssetPath(m)} v={m.vertexCount} mats={mr.sharedMaterials.Length}");
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); if (t.Length == 0) { sb.AppendLine($" sub{s} vazio mat={mr.sharedMaterials.ElementAtOrDefault(s)?.name}"); continue; }
      var b = new Bounds(v[t[0]], Vector3.zero); int mn = int.MaxValue, mx = 0; foreach (var i in t) { b.Encapsulate(v[i]); mn = Mathf.Min(mn, i); mx = Mathf.Max(mx, i); }
      var mat = mr.sharedMaterials.ElementAtOrDefault(s);
      sb.AppendLine($" sub{s} mat={mat?.name} ({AssetDatabase.GetAssetPath(mat)}) tris={t.Length / 3} idx {mn}..{mx} b=({b.min.x:F1},{b.min.y:F2},{b.min.z:F1})..({b.max.x:F1},{b.max.y:F2},{b.max.z:F1})"); }
    var mc = go.GetComponent<MeshCollider>(); var cm = mc.sharedMesh; sb.AppendLine($"colisor {cm.name} {AssetDatabase.GetAssetPath(cm)} v={cm.vertexCount} sub={cm.subMeshCount} tris={cm.triangles.Length / 3}");
    var ar = AssetDatabase.GetAssetPath(m); sb.AppendLine("modificado " + System.IO.File.GetLastWriteTime(ar.Replace("Assets/", Application.dataPath + "/")));
    return sb.ToString();
  }
}
