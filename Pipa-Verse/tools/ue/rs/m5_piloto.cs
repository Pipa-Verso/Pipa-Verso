using UnityEngine; using System.Reflection;
// Liga o piloto de teste contra a pipa do Digo (Disputa) ou do morador mais perto (CortarMorador); com a pipa perdida, pega (F); guardada, solta.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var p = m.pipaJogador; var tj = typeof(PipaVerse.Jogo);
    var dk = typeof(PipaVerse.Demo.Missao).GetField("digoKite", F).GetValue(m) as PipaVerse.Pipa;
    PipaVerse.Pipa alvo = dk;
    if (m.fase == PipaVerse.Demo.Missao.Fase.CortarMorador)
    {
        var lista = typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m) as System.Collections.IList; float md = 1e9f;
        foreach (var e in lista) { var k = (PipaVerse.Pipa)e.GetType().GetField("kite").GetValue(e); if (!k.Active) continue; float d = Vector3.Distance(k.position, p.position); if (d < md) { md = d; alvo = k; } }
    }
    PipaVerse.Jogo.AlvoPilotoTeste = alvo; PipaVerse.Jogo.PilotoTeste = true; PipaVerse.Jogo.PuxarTeste = null; PipaVerse.Jogo.SoltarTeste = null;
    var jog = (PipaVerse.Jogador)tj.GetField("jogador", F).GetValue(j);
    string acao = "";
    if (p.state == PipaVerse.EstadoPipa.Perdida) { jog.Teleportar(p.position + Vector3.up * 0.5f); p.Pegar(); acao = " (foi buscar e pegou a pipa)"; }
    else if (p.state == PipaVerse.EstadoPipa.Guardada && m.fase != PipaVerse.Demo.Missao.Fase.Recuperar && !m.dialogo.Ativo) { p.Lancar(jog.PosicaoMao()); tj.GetField("empinando", F).SetValue(j, true); acao = " (soltou)"; }
    if (m.dialogo.Ativo) { var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F); av.Invoke(m.dialogo, null); av.Invoke(m.dialogo, null); }
    return $"t={Time.time:F0} fase={m.fase} pipa={p.state} linha={p.lineLength:F0} desg={p.lineWear:F2} alvo={(alvo != null ? alvo.owner + " " + alvo.state + " desg " + alvo.lineWear.ToString("F2") : "-")}{acao}";
} }
