// o12b: estado da Missao (crianças criadas) e Empinador_ ativos/inativos
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (m == null) return "sem Missao";
  int at = 0, inat = 0; foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (p.name.StartsWith("Empinador_")) { if (p.gameObject.activeInHierarchy) at++; else inat++; }
  var t = typeof(PipaVerse.Demo.Missao); var F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
  return $"fase={m.fase} criadas={m.CriancasCriadas} montando={m.MontandoMundo} pracaMontada={t.GetField("pracaMontada", F)?.GetValue(m)} bairros={t.GetField("bairrosMontados", F)?.GetValue(m)} empinadores ativos={at} inativos={inat}"; } }
