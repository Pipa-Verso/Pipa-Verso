using System.Reflection; using UnityEngine; using PipaVerse; using PipaVerse.Demo;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { var j = Object.FindFirstObjectByType<Jogo>(); var e = typeof(Jogo).GetField("espacoPipa", F).GetValue(j) as ControleEspacoPipa;
    var mis = Object.FindFirstObjectByType<Missao>();

    string dlg = ""; foreach (var n in new[] { "dialogo", "emDialogo", "falando" }) { var f = typeof(Jogo).GetField(n, F); if (f != null) dlg += n + "=" + f.GetValue(j) + " "; }
    return $"espacoPipa={(e == null ? "null" : e.Estado.ToString())} empinando={typeof(Jogo).GetField("empinando", F).GetValue(j)} {dlg} cursor={Cursor.lockState} focoGame={Application.isFocused}"; } }
