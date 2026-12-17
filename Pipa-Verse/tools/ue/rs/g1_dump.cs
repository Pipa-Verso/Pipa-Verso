// G1 (20/10/2026): leitura pura. Lista renderers da Laje Nova (raiz Bairro_LajeNova + tudo cujo bounds cai na caixa do bairro) e quem usa LN_piso.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var sb = new StringBuilder(); var usa = new StringBuilder();
  var ln = GameObject.Find("ReeloCityBairros/Bairro_LajeNova") ?? GameObject.Find("Bairro_LajeNova");
  Bounds bb = new Bounds(); bool tem = false;
  if (ln) foreach (var r in ln.GetComponentsInChildren<Renderer>(true)) { if (!tem) { bb = r.bounds; tem = true; } else bb.Encapsulate(r.bounds); }
  sb.AppendLine("LN=" + (ln ? Caminho(ln.transform) : "null") + " bounds=" + bb.min + " " + bb.max);
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var mats = string.Join("|", r.sharedMaterials.Select(m => m ? m.name : "null"));
    if (mats.Contains("LN_piso")) usa.AppendLine(Caminho(r.transform) + "\t" + mats);
    var c = r.bounds.center; if (!tem || c.x < bb.min.x || c.x > bb.max.x || c.z < bb.min.z || c.z > bb.max.z) continue;
    var b = r.bounds; if (b.size.x < 8 && b.size.z < 8) continue;
    int tri = 0; var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) tri = (int)(mf.sharedMesh.triangles.Length / 3);
    sb.AppendLine($"{Caminho(r.transform)}\t{r.gameObject.activeInHierarchy}\t{mats}\t{b.min.x:F1},{b.min.y:F1},{b.min.z:F1}\t{b.max.x:F1},{b.max.y:F1},{b.max.z:F1}\ttri={tri}");
  }
  var d = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/G1/dados/";
  System.IO.File.WriteAllText(d + "dump_ln.tsv", sb.ToString()); System.IO.File.WriteAllText(d + "usa_ln_piso.tsv", usa.ToString());
  var mat = AssetDatabase.FindAssets("LN_piso t:Material").Select(AssetDatabase.GUIDToAssetPath).ToArray();
  return "ok " + string.Join(";", mat);
}
static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
