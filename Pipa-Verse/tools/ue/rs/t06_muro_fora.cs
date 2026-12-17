// 06/12 teste item 10 (sem gravar): põe o jogador FORA do muro, no vazio, para ver o resgate
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(j);
  jog.Teleportar(new Vector3(1150f, 5f, 100f)); return "jogador em " + jog.transform.position; } }
