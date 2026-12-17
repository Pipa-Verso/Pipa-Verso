using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  var tipo = typeof(PipaVerse.Planador).GetField("puloDuplo"); var seg = typeof(PipaVerse.Intencao).GetField("pularSegurando");
  return $"compilando={EditorApplication.isCompiling} falhou={EditorUtility.scriptCompilationFailed} play={Application.isPlaying} puloDuplo={(tipo!=null)} pularSegurando={(seg!=null)}"; } }
