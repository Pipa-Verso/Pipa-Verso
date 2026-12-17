using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var est = (PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
  var p = PipaVerse.Demo.Equip.PipaEquipada(est.equip);
  return p == null ? "sem pipa" : $"pipa {p.nome} rabiola='{p.rabiola}' coins={est.reeloCoins}"; } }
