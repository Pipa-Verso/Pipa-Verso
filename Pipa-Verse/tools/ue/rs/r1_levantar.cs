// R1 (20/10): SÓ LEITURA, fora do Play — lista todo renderer/colisor na caixa da Laje Nova
using UnityEngine; using UnityEditor; using System.Linq; using System.IO; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var sb = new StringBuilder("caminho\tativo\tmesh\tnv\tmats\tminx\tminy\tminz\tmaxx\tmaxy\tmaxz\tcol\tasset\n");
  int n=0;
  foreach (var mr in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var b = mr.bounds; if (b.max.x < -215 || b.min.x > 190 || b.max.z < 185 || b.min.z > 470) continue;
    var t = mr.transform; string cam = t.name; var p = t.parent; while (p) { cam = p.name + "/" + cam; p = p.parent; }
    var mf = mr.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
    var col = mr.GetComponent<Collider>();
    sb.Append($"{cam}\t{mr.gameObject.activeInHierarchy&&mr.enabled}\t{(m?m.name:"")}\t{(m?m.vertexCount:0)}\t{string.Join("|", mr.sharedMaterials.Select(x => x ? x.name : "null"))}\t{b.min.x:F2}\t{b.min.y:F2}\t{b.min.z:F2}\t{b.max.x:F2}\t{b.max.y:F2}\t{b.max.z:F2}\t{(col?col.GetType().Name:"")}\t{(m?AssetDatabase.GetAssetPath(m):"")}\n"); n++;
  }
  File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/saida/cena_ln.tsv", sb.ToString());
  return "ok " + n;
} }
