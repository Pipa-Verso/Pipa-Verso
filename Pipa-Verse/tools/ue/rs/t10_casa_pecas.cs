// 18/11/2026 (T10): no Play, lista as peças da sala "casa" (Interior_casa) com nome de móvel de quarto
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var salas = j.GetType().GetField("salas", F)?.GetValue(j) as IDictionary;
  var sb = new StringBuilder();
  if (salas == null) return "sem salas";
  foreach (DictionaryEntry kv in salas) sb.Append(kv.Key + ",");
  var casa = salas.Contains("casa") ? salas["casa"] as Transform : null;
  sb.Append(" | casa=" + (casa != null ? casa.name : "null") + " | ");
  if (casa != null) { int n = 0; foreach (var t in casa.GetComponentsInChildren<Transform>(true)) { n++; var s = t.name.ToLower();
    sb.Append(t.name + "; "); }
    sb.Append(" total " + n); }
  return sb.ToString(); } }
