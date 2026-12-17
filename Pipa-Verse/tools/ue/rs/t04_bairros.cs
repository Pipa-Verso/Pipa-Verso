using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  var r = GameObject.Find("ReeloCityBairros");
  foreach (Transform c in r.transform) {
    var rs = c.GetComponentsInChildren<Renderer>(true); var cs = c.GetComponentsInChildren<Collider>(true);
    Bounds b = rs.Length>0? rs[0].bounds : new Bounds(c.position, Vector3.zero); foreach (var x in rs) b.Encapsulate(x.bounds);
    sb.AppendLine($"{c.name} act={c.gameObject.activeSelf} filhos={c.childCount} rend={rs.Length} col={cs.Length} min={b.min} max={b.max}");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/bairros.txt", sb.ToString());
  return "ok";
}}
