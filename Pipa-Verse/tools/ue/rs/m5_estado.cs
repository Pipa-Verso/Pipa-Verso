using UnityEngine; using System.Reflection; using UnityEngine.UI;
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var lista = typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m) as System.Collections.IList;
    int voando = 0; if (lista != null) foreach (var e in lista) { var k = (PipaVerse.Pipa)e.GetType().GetField("kite").GetValue(e); if (k.Active) voando++; }
    var h = m.hud; string Txt(string n) { var x = h.GetType().GetField(n, F)?.GetValue(h) as Text; return x != null ? x.text : "?"; }
    var est = typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
    return $"t={Time.time:F0} fase={m.fase} jog={m.jogador.Posicao} digo={m.digo.transform.position} agente={(m.digo.agente != null && m.digo.agente.enabled && m.digo.agente.isOnNavMesh)} moradores={lista?.Count} voando={voando} coins={est.GetType().GetField("reloCoin").GetValue(est)} intro={est.GetType().GetField("introConcluida").GetValue(est)} dialogo={m.dialogo.Ativo}\nOBJ: {Txt("objetivoTxt")}\nDICA: {Txt("dicaTxt")}";
} }
