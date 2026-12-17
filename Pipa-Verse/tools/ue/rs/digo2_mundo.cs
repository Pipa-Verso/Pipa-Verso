// 30/10/2026 — teste do Digo novo: entra no mundo livre como a MedicaoAutomatica (JogoDemo.cs) — Prólogo dado como feito só na
// memória (o save não é gravado: EstadoDemo.SemGravar), sol de volta (LuzDeDentro(false)). Rodar logo depois do play_on.
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    Application.runInBackground = true;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var T = typeof(PipaVerse.Jogo);
    if (T.GetField("jogador", B).GetValue(j) == null) return $"t={Time.time:F1} jogador ainda nulo";
    var sem = T.Assembly.GetType("PipaVerse.EstadoDemo")?.GetField("SemGravar", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
    sem?.SetValue(null, true);
    var est = T.GetField("estado", B).GetValue(j);
    var camp = est.GetType().GetField("campanha").GetValue(est);
    camp.GetType().GetField("prologoConcluido").SetValue(camp, true);
    camp.GetType().GetField("missao").SetValue(camp, "");
    est.GetType().GetField("introConcluida").SetValue(est, true);
    T.GetMethod("ContinuarExplorando", B).Invoke(j, null);
    T.GetMethod("LuzDeDentro", B)?.Invoke(j, new object[] { false });
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    return $"t={Time.time:F1} mundo livre (semGravar={(sem != null ? sem.GetValue(null) : "?")})";
} }
