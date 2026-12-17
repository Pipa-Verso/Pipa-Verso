// t25 (12/11): em Play, despeja caixas/LOD dos prédios e canteiros do Centro (só leitura) em agentes_12-11/t25_predios/dump.txt
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); int n = 0;
  var centro = GameObject.Find("ReeloCityBairros/Bairro_Centro") ?? GameObject.Find("Bairro_Centro");
  if (centro == null) return "sem Bairro_Centro";
  void Um(Transform t, string pre) {
    var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => r is MeshRenderer).ToArray(); if (rs.Length == 0) return;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var lg = t.GetComponentInChildren<LODGroup>(true);
    string lod = lg == null ? "semLOD" : "LOD" + lg.lodCount + ":" + string.Join("/", lg.GetLODs().Select(l => l.screenRelativeTransitionHeight.ToString("F3") + "x" + l.renderers.Length));
    int tri = 0; foreach (var r in rs) { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) tri += mf.sharedMesh.triangles.Length / 3; }
    sb.AppendLine($"{pre}{t.name}\tc={b.center.x:F0},{b.center.y:F0},{b.center.z:F0}\ts={b.size.x:F0},{b.size.y:F0},{b.size.z:F0}\tr={rs.Length}\ttri={tri}\t{lod}\tativo={t.gameObject.activeInHierarchy}"); n++;
  }
  foreach (Transform t in centro.transform) {
    if (t.name.StartsWith("Palmeira") || t.name.StartsWith("Arvore") || t.name.StartsWith("Poste")) continue;
    if (t.name == "PrediosNovos" || t.name == "PrediosReais") { foreach (Transform k in t) Um(k, t.name + "/"); }
    else Um(t, "");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/dump.txt", sb.ToString());
  return "dump " + n;
} }
