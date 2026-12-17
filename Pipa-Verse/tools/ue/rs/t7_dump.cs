// T7 (20/10): só leitura — lista renderers de chão (asfalto/calçada/guia/rua) na caixa da Laje Nova
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); sb.Append($"play={EditorApplication.isPlaying}\n");
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    var b = r.bounds; if (b.max.x < -190 || b.min.x > 170 || b.max.z < 200 || b.min.z > 450) continue;
    string cam = r.name; for (var p = r.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    var mats = string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name));
    var low = (cam + mats).ToLowerInvariant();
    if (!(low.Contains("asfalt") || low.Contains("calc") || low.Contains("rua") || low.Contains("guia") || low.Contains("meio") || low.Contains("muro") || low.Contains("rampa") || low.Contains("viar"))) continue;
    var mf = r.GetComponent<MeshFilter>(); int nv = mf && mf.sharedMesh ? mf.sharedMesh.vertexCount : -1;
    sb.Append($"{cam} | {mats} | v={nv} | {b.min.x:F1},{b.min.y:F2},{b.min.z:F1} .. {b.max.x:F1},{b.max.y:F2},{b.max.z:F1} | col={(r.GetComponent<Collider>()?"s":"n")}\n");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/dump.txt", sb.ToString()); return "ok";
} }
