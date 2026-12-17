using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var jog = Object.FindFirstObjectByType<Jogador>();
  return "tela=" + typeof(Jogo).GetField("tela", F).GetValue(j) + " prologo=" + typeof(Jogo).GetField("emPrologo", F)?.GetValue(j) + " jogador=" + (jog != null ? jog.transform.position.ToString() : "null") + " fps=" + (1f / Time.smoothDeltaTime).ToString("0"); } }
