// 11/11/2026 (item 8): contadores do trânsito com gente (atropelamentos pelo passo, paradas por gente, raspões) e carros ativos
using UnityEngine; public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var ms = Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None); int and = 0; foreach (var m in ms) if (m.v > 1f) and++;
  return $"t={Time.time:F0} carros {ms.Length} (andando {and}) | atropelamentos pelo passo {PipaVerse.Motorista.AtropelamentosPasso} | paradas por gente {PipaVerse.Motorista.ParadasPorGente} | raspões {PipaVerse.GTA4.RegistroAtropelamento.Raspoes}"; } }
