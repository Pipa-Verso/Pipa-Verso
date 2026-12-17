using System.Linq; using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() {
  var g = Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>(); if (!g) return "sem GPS";
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var pois = (System.Collections.IList)g.GetType().GetField("pois", F).GetValue(g); string s = "";
  foreach (var p in pois) { var id = (string)p.GetType().GetField("id").GetValue(p); if (id.Contains("diaria") || id.Contains("cida")) s += $"{id} '{p.GetType().GetField("nome").GetValue(p)}' {(Vector3)p.GetType().GetField("pos").GetValue(p):F1}; "; }
  return s == "" ? "nenhum marcador de diária" : s; } }
