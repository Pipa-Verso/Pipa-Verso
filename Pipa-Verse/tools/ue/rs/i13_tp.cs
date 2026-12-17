// item 13 (11/11/2026): põe o jogador a ~12 m do lugar do Digo no mapa (POI "digo", Unity 8,3,31) para o ícone aparecer no minimapa
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
  var alvo = new Vector3(8f + 10f, 0f, 31f - 8f);
  if (Physics.Raycast(alvo + Vector3.up * 40f, Vector3.down, out var h, 80f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) alvo = h.point;
  j.Teleportar(alvo + Vector3.up * 0.05f);
  return "tp " + alvo.ToString("F1") + " mem " + (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576) + " MB"; } }
