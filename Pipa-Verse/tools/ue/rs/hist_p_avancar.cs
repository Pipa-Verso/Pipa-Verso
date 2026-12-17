using System.Linq; using System.Reflection; using UnityEngine;
// avança TODAS as falas abertas (como apertar E) e, se pedir, aciona o interativo do prólogo mais perto
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  var dlg = (PipaVerse.Demo.Dialogo)typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(j);
  var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F); int n = 0; var lidas = "";
  for (int k = 0; k < 40 && dlg.Ativo && !dlg.Perguntando; k++) { lidas += (string)typeof(PipaVerse.Demo.Dialogo).GetField("textoCompleto", F).GetValue(dlg) + " / "; av.Invoke(dlg, null); av.Invoke(dlg, null); n++; }
  return $"falas avançadas {n}: {lidas}".Replace("\"", "'"); } }
