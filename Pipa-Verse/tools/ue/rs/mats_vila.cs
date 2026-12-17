using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var g = GameObject.Find("ReeloCityBairros/Bairro_Vila").GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials.Select(m => (m, r))).Where(x => x.m).GroupBy(x => x.m).OrderByDescending(x => x.Count()).Take(45);
  return string.Join("\n", g.Select(x => $"{x.Key.name} x{x.Count()} tex={(x.Key.HasProperty("_BaseMap") && x.Key.GetTexture("_BaseMap") ? x.Key.GetTexture("_BaseMap").name : "-")} cor={(x.Key.HasProperty("_BaseColor") ? x.Key.GetColor("_BaseColor").ToString() : "")} ex={x.First().r.name}"));
} }
