using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var mis = (PipaVerse.Demo.Missao)T.GetField("missao", F).GetValue(j);
  var d = mis.digo; if (d == null) return "sem digo"; d.gameObject.SetActive(true);
  var m = typeof(PipaVerse.UI.BalaoCartoon).GetMethod("Cabeca", F); var h = (Transform)m.Invoke(null, new object[] { d.transform });
  Bounds? b = null; foreach (var r in d.GetComponentsInChildren<Renderer>()) { if (!r.enabled) continue; if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; } }
  string s = $"digo={d.transform.position} cabeca={(h ? h.name + " " + h.position + " ativo=" + h.gameObject.activeInHierarchy + " pai=" + h.root.name : "null")} topo_desenho={(b.HasValue ? b.Value.max.y.ToString("F2") : "-")} ";
  var av = d.GetComponentInChildren<PipaVerse.Avatares.AvatarJogador>(true); s += " avatar=" + (av ? av.name + " visivel=" + (av.AnimatorVisivel ? av.AnimatorVisivel.name : "-") : "nenhum");
  return s; } }
