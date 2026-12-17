using UnityEngine; using System.Reflection;
// Leva a missão direto ao tutorial da pipa (praça, diálogo pulado) e mostra objetivo/dica.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    Application.runInBackground = true;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    if (m == null) return "sem missao";
    var t = typeof(PipaVerse.Demo.Missao);
    if (m.fase == PipaVerse.Demo.Missao.Fase.Inativa) return "missao inativa (rodar inicio primeiro)";
    m.jogador.Teleportar(m.praca + new Vector3(-2f, 0, -2f));
    m.digo.agente.Warp(m.praca + new Vector3(3f, 0, 2f));
    t.GetMethod("GarantirPracaViva", F).Invoke(m, null);
    m.fase = PipaVerse.Demo.Missao.Fase.EsperaFalar;
    t.GetMethod("ComecarTutorialPipa", F).Invoke(m, null);
    var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F);
    for (int i = 0; i < 20 && m.dialogo.Ativo; i++) av.Invoke(m.dialogo, null);
    return $"fase={m.fase} passo={t.GetField("passoTutorial", F).GetValue(m)} dialogo={m.dialogo.Ativo}";
} }
