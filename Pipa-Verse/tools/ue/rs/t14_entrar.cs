// 18/11/2026 (T14): entra na casa (sem mais nada) e registra a cada 0,5 s posição, congelado e o estado do corpo físico
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo"; j.StartCoroutine(Co(j)); return "ok"; }
  static IEnumerator Co(PipaVerse.Jogo j) {
    var F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    var corpo = jog.GetComponentInChildren<PipaVerse.GTA4.CorpoAtivo>(true);
    var sb = new StringBuilder();
    typeof(PipaVerse.Jogo).GetMethod("EntrarInterior", F).Invoke(j, new object[] { "casa" });
    for (int i = 0; i < 24; i++) { sb.Append($"{i*0.5f:F1}s {jog.transform.position:F2} cong={jog.congelado} corpo={(corpo != null ? corpo.Estado.ToString() : "-")} seg={PipaVerse.Mundo.StreamingSetores.Segurando}\n"); yield return new WaitForSecondsRealtime(0.5f); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/t14_casa_guarda_roupa/entrada_casa.txt", sb.ToString());
  } }
