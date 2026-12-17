// 18/11/2026 (T14): teleporta para o quarto e registra quadro a quadro (posição + quem pode puxar o jogador)
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo"; j.StartCoroutine(Co(j)); return "ok"; }
  static IEnumerator Co(PipaVerse.Jogo j) {
    var F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    var emp = jog.GetComponent<PipaVerse.BikeEmpurrar>();
    var sb = new StringBuilder($"congelado={jog.congelado} empurrar={(emp != null ? emp.Ocupado.ToString() : "-")} emTransicao={typeof(PipaVerse.Jogo).GetField("emTransicao", F).GetValue(j)} | ");
    jog.Teleportar(new Vector3(-801.6f, 300.02f, -742.3f));
    for (int i = 0; i < 8; i++) { yield return null; sb.Append($"q{i} {jog.transform.position:F2}; "); }
    Debug.Log("[t14tp2] " + sb);
  } }
