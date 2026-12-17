// item 4: põe o jogador encostado no cão do mandado (fim da perseguição)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(j);
  var c = GameObject.Find("Cachorro_Mandado"); if (c == null) return "sem cao";
  jog.Teleportar(c.transform.position + c.transform.forward * 0.5f); return "jogador no cao " + c.transform.position; } }
