using UnityEngine; using System.Reflection;
// Da missão 1 até a 2 pelo fluxo: pula a conversa de chegada, põe o jogador na estátua, espera e pula a fala dela.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F);
    for (int i = 0; i < 12 && m.dialogo.Ativo; i++) av.Invoke(m.dialogo, null);
    if (m.fase == PipaVerse.Demo.Missao.Fase.IrArena) { var e = GameObject.Find("Estatua_Digo"); var f = e.transform.forward; f.y = 0; m.jogador.Teleportar(m.pontoEstatua + f.normalized * 3f + Vector3.up * 0.3f); }
    return "fase=" + m.fase;
} }
