using UnityEngine;
public static class Script { public static string Run() { var c = Camera.main; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  return $"cam {c.transform.position} fwd {c.transform.forward} | jogador {j.transform.position} fwd {j.transform.forward}"; } }
