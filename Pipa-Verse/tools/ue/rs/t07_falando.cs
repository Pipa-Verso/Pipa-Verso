// T7 12/12: no Play, se a saudação/fala solta do Digo está em andamento (digoFalando) e a distância.
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var fl = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic; var t = typeof(PipaVerse.Jogo);
  var jog = (Component)t.GetField("jogador", fl).GetValue(j); var dig = (Component)t.GetField("npcDigo", fl).GetValue(j);
  return $"falando={t.GetField("digoFalando", fl).GetValue(j)} armado={t.GetField("digoArmado", fl).GetValue(j)} dist={Vector3.Distance(jog.transform.position, dig.transform.position):F1}"; } }
