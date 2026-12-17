using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var inv = Object.FindFirstObjectByType<PipaVerse.Demo.Inventario>(FindObjectsInactive.Include);
  if (inv.Aberto) typeof(PipaVerse.Demo.Inventario).GetMethod("Fechar", F)?.Invoke(inv, null);
  inv.Abrir(null); var abas = (string[])typeof(PipaVerse.Demo.Inventario).GetField("AbasBag", F|BindingFlags.Static).GetValue(null);
  if ("@ARG@" != "") { typeof(PipaVerse.Demo.Inventario).GetField("aba", F).SetValue(inv, "@ARG@"); typeof(PipaVerse.Demo.Inventario).GetMethod("Redesenhar", F).Invoke(inv, null); }
  return "bag aberta; abas " + string.Join(",", abas); } }
