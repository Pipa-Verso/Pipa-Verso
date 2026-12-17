// T7 12/12: no Play, estado do Digo na Praça do Vento (só NPC: saudação + fala solta) e do jogador.
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var fl = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static; var t = typeof(PipaVerse.Jogo);
  object V(string n) { var f = t.GetField(n, fl); if (f != null) return f.GetValue(j); var p = t.GetProperty(n, fl); return p != null ? p.GetValue(j) : "?"; }
  var jog = (Component)V("jogador"); var dig = V("npcDigo") as Component;
  var livre = t.GetMethod("DigoLivreParaPraca", fl)?.Invoke(j, null);
  string pos(Component c) => c == null ? "null" : c.transform.position.ToString("F1");
  float d = (jog != null && dig != null) ? Vector3.Distance(jog.transform.position, dig.transform.position) : -1;
  return $"tela={V("tela")} EmCena={PipaVerse.Jogo.EmCena} jogador={pos(jog)} digo={pos(dig)} ativo={(dig != null && dig.gameObject.activeInHierarchy)} dist={d:F1} DigoLivreParaPraca={livre} rodaMissao={V("rodaMissao")}"; } }
