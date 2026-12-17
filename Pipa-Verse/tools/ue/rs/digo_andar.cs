using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var d = ((PipaVerse.Demo.Missao)T.GetField("missao", F).GetValue(j)).digo;
  d.travaAnim = false; d.Ir(d.transform.position + d.transform.forward * 10f, 1.6f); return "andando"; } }
