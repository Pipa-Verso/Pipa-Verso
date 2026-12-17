// 16/10/2026: simula "cortaram sua pipa" e a pipa caída há 5 min (teste; o save é devolvido depois)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var T = typeof(PipaVerse.Jogo); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  T.GetMethod("AoCortaremMinhaPipa", F).Invoke(j, null);
  var pipa = (PipaVerse.Pipa)T.GetField("pipa", F).GetValue(j);
  typeof(PipaVerse.Pipa).GetField("state", F).SetValue(pipa, PipaVerse.EstadoPipa.Perdida);
  T.GetField("pipaCaidaDesde", F).SetValue(j, Time.time - 301f);
  var est = (PipaVerse.Demo.EstadoDemo)T.GetField("estado", F).GetValue(j); est.reeloCoins = 300; est.Salvar();
  return "cortada; linha agora " + PipaVerse.Demo.Equip.LinhaNoCarretel(est.equip, PipaVerse.Demo.Equip.CarretelEquipado(est.equip)).metros; } }
