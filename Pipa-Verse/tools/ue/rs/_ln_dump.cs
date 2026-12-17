using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var cn = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas"); var sb = new System.Text.StringBuilder();
  foreach (var g in new[] { "LajeNova", "LajeNova_mais" }) foreach (Transform t in cn.Find(g)) {
    var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    sb.Append($"{g}|{b.min.x:F1}|{b.min.z:F1}|{b.max.x:F1}|{b.max.z:F1}\n"); }
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    string cam = r.name; for (var p = r.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    if (!cam.Contains("Bairro_LajeNova") || cam.Contains("Calcada") || cam.Contains("Asfalto")) continue;
    var b = r.bounds; if (b.size.x > 40 || b.size.z > 40 || b.size.y < 2) continue;
    sb.Append($"outro|{b.min.x:F1}|{b.min.z:F1}|{b.max.x:F1}|{b.max.z:F1}\n"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/predios_centro/ln_casas.txt", sb.ToString()); return "ok";
} }
