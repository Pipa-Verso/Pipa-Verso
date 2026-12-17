using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var m in Object.FindObjectsByType<PipaVerse.MotoristaVeiculo>(FindObjectsSortMode.None)) {
    var av = m.GetComponentInChildren<PipaVerse.Avatares.AvatarJogador>(true);
    s += $"{m.name}: avatar={(av != null)} carregando={(av != null && av.Carregando)} raiz={(av != null && av.Raiz != null)} filhos={m.transform.childCount} | ";
  }
  var outros = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None);
  s += $" avatares na cena={outros.Length} carregando={outros.Count(a => a.Carregando)} prontos={outros.Count(a => a.Raiz != null)}";
  return s;
} }
