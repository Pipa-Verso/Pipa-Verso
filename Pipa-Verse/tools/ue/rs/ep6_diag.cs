using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
  return $"t={Time.time:0} ts={Time.timeScale} paused={UnityEditor.EditorApplication.isPaused} trafego={PipaVerse.TrafegoCidade.Montando} animais={PipaVerse.AnimaisCidade.Montando} fila={PipaVerse.FilaCarga.Vazia} sh={PipaVerse.Mundo.AquecerShaders.Progresso:0.00} montando={(mis!=null?mis.MontandoMundo.ToString():"null")} tela={j.GetType().GetField("tela",F)?.GetValue(j)} fps={1f/Time.unscaledDeltaTime:0}";
} }
