// 29/10/2026 (pipa-verse-cc, perfil da CPU): o mesmo que a MedicaoAutomatica do .exe faz, só na memória (SemGravar): Prólogo feito,
// sem missão, "Continuar explorando" → jogador na entrada da cidade, HUD de início escondido. O save NÃO é gravado.
using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var est = typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
    var camp = est.GetType().GetField("campanha", F).GetValue(est);
    camp.GetType().GetField("prologoConcluido", F).SetValue(camp, true); camp.GetType().GetField("missao", F).SetValue(camp, "");
    est.GetType().GetField("introConcluida", F).SetValue(est, true);
    var dlg = typeof(PipaVerse.Jogo).GetField("dialogo", F)?.GetValue(j); dlg?.GetType().GetMethod("Fechar", F, null, System.Type.EmptyTypes, null)?.Invoke(dlg, null);
    typeof(PipaVerse.Jogo).GetMethod("ContinuarExplorando", F).Invoke(j, null);
    var hud = typeof(PipaVerse.Jogo).GetField("hud", F)?.GetValue(j); hud?.GetType().GetProperty("EsconderInicio", F)?.SetValue(hud, true);
    return "cidade: " + typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j); } }
