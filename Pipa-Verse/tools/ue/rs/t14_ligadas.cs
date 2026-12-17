// 18/11/2026 (T14): o que o PecasDaSala ligou em cada sala + por que o guarda-roupa da casa não abre
using System.Reflection; using System.Text; using UnityEngine;
public static class Script { public static string Run() {
  var F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  var sb = new StringBuilder();
  var raiz = GameObject.Find("Interiores");
  foreach (Transform s in raiz.transform) { var l = PipaVerse.Mundo.PecasDaSala.Ligadas(s); sb.Append($"{s.name} ({l.Count}): "); foreach (var t in l) if (t != null) sb.Append($"{t.name}@{t.position:F1} "); sb.Append(" || "); }
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var T = typeof(PipaVerse.Jogo);
  var dlg = T.GetField("dialogo", F).GetValue(j) as PipaVerse.Demo.Dialogo;
  var inv = T.GetField("inventario", F).GetValue(j) as PipaVerse.Demo.Inventario;
  var av = T.GetField("avatarJogador", F)?.GetValue(j);
  var pronto = av != null ? av.GetType().GetProperty("Pronto")?.GetValue(av) : "sem campo";
  sb.Append($"tela={T.GetField("tela", F).GetValue(j)} dialogo={(dlg != null && dlg.Ativo)} inv={inv.Aberto} avatarPronto={pronto} grAberto={T.GetField("guardaRoupaAberto", F).GetValue(j)} criacao={(T.GetField("criacaoGenies", F).GetValue(j) != null)}");
  return sb.ToString(); } }
