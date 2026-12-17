using UnityEngine; using System.Linq; using System.Reflection; using System.Collections;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var inv = Object.FindObjectsByType<PipaVerse.Demo.Inventario>(FindObjectsSortMode.None).FirstOrDefault(i => i.isActiveAndEnabled); if (inv == null) return "sem inventario";
  var itens = (IList)typeof(PipaVerse.Demo.Inventario).GetMethod("OfertasPipas", F).Invoke(inv, null);
  var nomes = new System.Collections.Generic.List<string>(); foreach (var it in itens) nomes.Add((string)it.GetType().GetField("nome", F)?.GetValue(it) ?? it.ToString());
  var q = "@ARG@"; if (q == "lista") return string.Join(" | ", nomes.Select((n, i) => i + ":" + n));
  int k = int.Parse(q); typeof(PipaVerse.Demo.Inventario).GetMethod("Selecionar", F).Invoke(inv, new[] { itens[k] }); return "selecionado " + nomes[k]; } }
