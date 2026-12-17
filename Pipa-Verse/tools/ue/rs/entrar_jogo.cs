// Em Play: entra no jogo pelo mesmo caminho do botão Continuar (não reinicia nada).
using UnityEngine; using System.Reflection; public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play"; var demo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); Application.runInBackground = true;
  demo.GetType().GetMethod("ContinuarExplorando", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(demo, null); return "no jogo"; } }
