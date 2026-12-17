using UnityEngine;
public static class Script { public static string Run() { var s = "";
  foreach (var n in new[] { "interativo_casa_entrar", "interativo_casa_sair_bike" }) { var g = GameObject.Find(n); var i = g ? g.GetComponent<PipaVerse.Demo.Interativo>() : null; s += n + "=" + (i ? i.rotulo + " ativo=" + i.ativo : "-") + " | "; }
  return s; } }
