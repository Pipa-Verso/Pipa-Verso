using UnityEngine; using PipaVerse;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<Jogo>(); var p = (Pipa)typeof(Jogo).GetField("pipa", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(j);
  Jogo.SoltarTeste = null; Jogo.PuxarTeste = null; Jogo.RecolherSegurandoTeste = null; Jogo.PilotoTeste = false; if (p.state != EstadoPipa.Guardada) p.Guardar(); return "pipa " + p.state; } }
