using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var g = PipaVerse.MultidaoGenies.Instancia; var m = PipaVerse.MultidaoCidade.Instancia;
  return (g == null ? "sem grupo" : $"grupo {g.Carregados} carregados, {g.EmUso} em uso") + (m != null ? $" | multidão total {m.Total} cpu {m.MsCpu:F2} ms" : "") + $" | quadro {Time.smoothDeltaTime * 1000:F1} ms"; } }
