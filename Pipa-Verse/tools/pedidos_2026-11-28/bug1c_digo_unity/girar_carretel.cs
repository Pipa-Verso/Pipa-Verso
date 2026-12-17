// BUG1C (2º): no quarto do Prólogo, gira o carretel pelo mesmo método que o E do carretel chama (Jogo.GirarCarretel -> GirarCarretelNaMao, 1ª pessoa)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var T = typeof(PipaVerse.Jogo); var dlg = (PipaVerse.Demo.Dialogo)T.GetField("dialogo", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(j); if (dlg.Ativo) dlg.Cancelar();
  T.GetMethod("GirarCarretel", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(j, null); return "girando carretel=" + T.GetProperty("CorpoNoCarretel").GetValue(j); } }
