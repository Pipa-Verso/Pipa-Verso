using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var hits = new RaycastHit[16];
  foreach (var p in new[] { new Vector2(-101f, 277f), new Vector2(-98f, 280f), new Vector2(110f, 278f), new Vector2(30f, 280f), new Vector2(0f, 300f) }) {
    int n = Physics.RaycastNonAlloc(new Vector3(p.x, 50, p.y), Vector3.down, hits, 100); sb.Append($"({p.x},{p.y}):");
    for (int i = 0; i < n; i++) sb.Append($" {hits[i].collider.name}@{hits[i].point.y:F2}"); sb.Append(" | "); }
  var ch = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Chao_Nivel_Baixo"); var mf = ch.GetComponent<MeshFilter>(); var mr = ch.GetComponent<MeshRenderer>();
  sb.Append($"Chao: mesh {mf.sharedMesh.name} v{mf.sharedMesh.vertexCount} subs {mf.sharedMesh.subMeshCount} mats {string.Join(",", System.Array.ConvertAll(mr.sharedMaterials, m => m ? m.name : "null"))} bounds {mf.sharedMesh.bounds} ativo {ch.activeInHierarchy} tri0 {mf.sharedMesh.GetTriangles(0).Length}");
  return sb.ToString(); } }
