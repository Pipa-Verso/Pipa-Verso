using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  var r = GameObject.Find("ReeloCityBairros/Bairro_Vila");
  foreach (Transform c in r.transform) {
    var rs = c.GetComponentsInChildren<Renderer>(true); var cs = c.GetComponentsInChildren<Collider>(true);
    sb.AppendLine($"{c.name} act={c.gameObject.activeSelf} filhos={c.childCount} rend={rs.Length} col={cs.Length}");
    foreach (Transform d in c) { if (d.GetSiblingIndex()>15) { sb.AppendLine("     ..."); break; }
      var r2=d.GetComponentsInChildren<Renderer>(true); sb.AppendLine($"     {d.name} filhos={d.childCount} rend={r2.Length}"); }
  }
  // nomes suspeitos em toda a cena
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var n=t.name.ToLower();
    if (n.Contains("quadra")||n.Contains("campo")||n.Contains("canteiro")||n.Contains("terra")||n.Contains("muro")||n.Contains("mureta")&&!n.StartsWith("vaomureta")) {
      var mr=t.GetComponent<Renderer>(); string bb = mr? $"{mr.bounds.min} {mr.bounds.max}":"";
      sb.AppendLine($"* {GetPath(t)} act={t.gameObject.activeInHierarchy} col={(t.GetComponent<Collider>()?t.GetComponent<Collider>().GetType().Name:"-")} {bb}");
    }
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/vila.txt", sb.ToString());
  return "ok";
}
static string GetPath(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
}
