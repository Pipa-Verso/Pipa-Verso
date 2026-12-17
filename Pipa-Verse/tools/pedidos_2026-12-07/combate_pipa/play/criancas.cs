using UnityEngine; using System.Linq; using System.Reflection; using PipaVerse;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { Jogo.PilotoTeste = false; var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var jog = Object.FindFirstObjectByType<Jogador>();
  var l = ((System.Collections.IEnumerable)mis.GetType().GetField("praca_", F).GetValue(mis)).Cast<object>().ToList();
  int no = 0, perto = 0; string s = "";
  foreach (var e in l) { var k = (Pipa)e.GetType().GetField("kite", F).GetValue(e); if (k == null) continue; float d = Vector3.Distance(k.position, jog.transform.position); if (k.Active) no++; if (k.Active && d < 150f) { perto++; if (perto <= 5) s += $" {e.GetType().GetField("nome", F).GetValue(e)}:{d:0}m/linha{k.lineLength:0}/n{k.nivelLinha}"; } }
  return $"t={Time.time:0} crianças={l.Count} no ar={no} perto(<150m)={perto} |{s} | livre={Object.FindFirstObjectByType<Jogo>().MundoLivrePerseguicao}"; } }
