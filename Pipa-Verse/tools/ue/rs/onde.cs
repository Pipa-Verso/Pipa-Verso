using UnityEngine; public static class Script { public static string Run() { if (!Application.isPlaying) return "fora"; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var c = Camera.main;
  return $"jogador {j.transform.position} cam {c.transform.position} olha {c.transform.forward} timeScale {Time.timeScale} cam.enabled {c.enabled} cullMask {c.cullingMask}"; } }
