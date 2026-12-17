using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var avs = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None);
  int prontos = avs.Count(a => a.Pronto), npc = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Length;
  int vida = Object.FindObjectsByType<PipaVerse.VidaNpc>(FindObjectsSortMode.None).Count(v => v.ficha != null);
  int novos = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Count(m => m.name.StartsWith("Morador da cidade") && int.TryParse(m.name.Substring(18), out var n) && n > 36);
  int ag = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None).Length;
  return $"moradores {npc} (novos {novos}) | avatares {avs.Length}, prontos {prontos} | com ficha {vida} | agendas {ag} | grupos: {PipaVerse.GruposCidade.Resumo} | mem textura {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576} MB"; } }
