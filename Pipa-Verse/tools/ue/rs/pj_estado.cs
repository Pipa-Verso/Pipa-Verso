using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  return $"play={Application.isPlaying} t={Time.time:F1} semGravar={PipaVerse.Demo.EstadoDemo.SemGravar} jogo={(j != null)} fps={1f / Mathf.Max(Time.smoothDeltaTime, 1e-4f):F0}"; } }
