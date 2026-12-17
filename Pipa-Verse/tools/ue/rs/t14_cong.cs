// 18/11/2026 (T14): por que o jogador está congelado (corpo físico, bike, diálogo, cena)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  var corpo = jog.GetComponentInChildren<PipaVerse.GTA4.CorpoAtivo>(true) ?? jog.GetComponent<PipaVerse.GTA4.CorpoAtivo>();
  var emp = jog.GetComponent<PipaVerse.BikeEmpurrar>();
  var dlg = typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(j) as PipaVerse.Demo.Dialogo;
  return $"pos {jog.transform.position:F2} congelado={jog.congelado} poseFixa={jog.poseFixa} corpo={(corpo != null ? corpo.Estado + " ocupado=" + corpo.Ocupado : "-")} empurrar={(emp != null ? emp.Ocupado.ToString() : "-")} dialogo={(dlg != null && dlg.Ativo)} cena={PipaVerse.Historia.MotorHistoria.EmCena} cenaLoja={typeof(PipaVerse.Jogo).GetField("cenaLoja", F)?.GetValue(j) != null} interior={typeof(PipaVerse.Jogo).GetField("interiorAtual", F).GetValue(j)}";
} }
