// o12c: teleporta o jogador para 12 m de um estacionado (@ARG@), do lado da rua
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var c = GameObject.Find("PovoamentoCidade/@ARG@"); if (c == null) return "sem @ARG@";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
  var p = c.transform.position + new Vector3(12f, 0f, 12f); return "@ARG@ " + mi.Invoke(j, new object[] { new Vector3(p.x, float.NaN, p.z) }); } }
