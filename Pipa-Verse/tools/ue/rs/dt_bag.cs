using System.Linq; using System.Reflection; using UnityEngine; using PipaVerse; using PipaVerse.Demo;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var est = (EstadoDemo)typeof(Jogo).GetField("estado", F).GetValue(j);
  return $"coins {est.reeloCoins} | equip itens: " + string.Join(", ", est.equip.itens.Select(i => $"{i.tipo}{(i.nivel > 0 ? " n" + i.nivel : "")}@{i.local}{(string.IsNullOrEmpty(i.nome) ? "" : " '" + i.nome + "'")}")) + " | itens: " + string.Join(",", est.itens); } }
