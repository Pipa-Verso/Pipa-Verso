// 18/11/2026 (T14): teleporta para o meio do quarto da casa e mede onde o jogador fica nos 3 s seguintes
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    j.StartCoroutine(Co(j)); return "ok"; }
  static IEnumerator Co(PipaVerse.Jogo j) {
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(j);
    var p = new Vector3(-801.6f, 300.02f, -742.3f); jog.Teleportar(p);
    var sb = new StringBuilder();
    for (int i = 0; i < 12; i++) { sb.Append($"{i*0.25f:F2}s {jog.transform.position:F2} | "); yield return new WaitForSecondsRealtime(0.25f); }
    Debug.Log("[t14tp] " + sb);
  } }
