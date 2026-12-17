using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  var c = GameObject.Find("Cachorro_Mandado"); var p = c.transform.position + Vector3.right * 2.5f; jog.Teleportar(p); return "jogador perto do cachorro " + p.ToString("F1"); } }
