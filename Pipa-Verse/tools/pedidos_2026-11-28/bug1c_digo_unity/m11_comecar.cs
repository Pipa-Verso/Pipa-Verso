using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
 public static string Run() { var T = typeof(PipaVerse.Jogo); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var h = (PipaVerse.Historia.MotorHistoria)T.GetField("historia", F).GetValue(j); h.Continuar(); return "Continuar t=" + Time.time.ToString("F2"); } }
