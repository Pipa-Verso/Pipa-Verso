// o12c: fecha o "Bem-vindo de volta" (aoVoltar, como o o12d) e esconde o cartão "Clique para jogar" (HudUI.EsconderInicio) para as fotos
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; { var jj = Object.FindFirstObjectByType<PipaVerse.Jogo>(); typeof(PipaVerse.Jogo).GetField("revisaoFotos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(jj, true); }
  const BindingFlags T = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); string s = "";
  if (j != null) { var mn = typeof(PipaVerse.Jogo).GetField("menu", T)?.GetValue(j) as PipaVerse.Demo.MenuInicial;
    if (mn != null && mn.Aberto) { (typeof(PipaVerse.Demo.MenuInicial).GetField("aoVoltar", T)?.GetValue(mn) as System.Action)?.Invoke(); s += "menu fechado; "; } else s += "menu já fechado; "; }
  int n = 0; foreach (var h in Object.FindObjectsByType<PipaVerse.UI.HudUI>(FindObjectsSortMode.None)) { h.EsconderInicio = true; n++; }
  return s + $"cartão escondido em {n} HUD"; } }
