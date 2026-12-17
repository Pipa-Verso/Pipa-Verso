using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh && r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Vitrines_vidro")).ToList();
  string s = "n=" + rs.Count + " | ";
  foreach (var r in rs.Take(6)) { var m = r.sharedMaterial; s += $"{r.transform.parent?.name}/{r.name} c={r.bounds.center:F1} mat={m?.name} sh={m?.shader.name} @{AssetDatabase.GetAssetPath(m)} ";
    if (m) { s += $"cor={(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F2") : "-")} surf={(m.HasProperty("_Surface") ? m.GetFloat("_Surface") : -1)} metal={(m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : -1)} smooth={(m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : -1)} rq={m.renderQueue} tex={(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-")}"; } s += " | "; }
  return s; } }
