// ARG = "aba" (ex.: rabiolas, linhas) — abre a Reelo Pipas (Jogo.AbrirLoja("pipas")) e vai para a aba; "fechar" fecha
using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var inv = Object.FindFirstObjectByType<PipaVerse.Demo.Inventario>(FindObjectsInactive.Include);
  if ("@ARG@" == "fechar") { var mf = typeof(PipaVerse.Demo.Inventario).GetMethod("Fechar", F); mf?.Invoke(inv, mf.GetParameters().Length == 0 ? null : new object[mf.GetParameters().Length]); return "fechou"; }
  var est = typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j); est.GetType().GetField("introConcluida", F)?.SetValue(est, true);
  if (!inv.Aberto) typeof(PipaVerse.Jogo).GetMethod("AbrirLoja", F).Invoke(j, new object[] { "pipas" });
  typeof(PipaVerse.Demo.Inventario).GetField("aba", F).SetValue(inv, "@ARG@");
  typeof(PipaVerse.Demo.Inventario).GetField("selecionado", F)?.SetValue(inv, null);
  typeof(PipaVerse.Demo.Inventario).GetMethod("Redesenhar", F).Invoke(inv, null);
  return "loja aba @ARG@ aberto=" + inv.Aberto; } }
