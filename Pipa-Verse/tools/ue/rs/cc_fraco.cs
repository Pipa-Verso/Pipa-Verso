// 29/10/2026 (pipa-verse-cc): simula no Play a configuração do PC fraco (qualidade baixa do jogo + lodBias 0,85 do PcFraco). ARG: fraco | ultra
using System.Reflection; using UnityEngine;
public static class Script { const string ARG = "@ARG@";
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = typeof(PipaVerse.Jogo).GetMethod("Qualidade", BindingFlags.Instance | BindingFlags.NonPublic);
    if (ARG == "fraco") { m.Invoke(j, new object[] { 0 }); QualitySettings.lodBias = 0.85f; } else { m.Invoke(j, new object[] { 2 }); QualitySettings.lodBias = 2f; }
    return ARG + " lodBias=" + QualitySettings.lodBias; } }
