using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  int n = 0; var t = PipaVerse.Pipa.Todas; for (int i = 0; i < t.Count; i++) if (t[i].state == PipaVerse.EstadoPipa.Voando) n++;
  var tc = Object.FindFirstObjectByType<PipaVerse.Demo.TelaCarregando>();
  return $"voando={n} total={t.Count} carregando={(tc != null && tc.isActiveAndEnabled)}";
} }
