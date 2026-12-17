using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = j.transform.position + j.transform.forward * 5f; j.Teleportar(p); return "teleportado 5 m"; } }
