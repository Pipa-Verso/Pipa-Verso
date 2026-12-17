using UnityEngine;
// 11/11/2026 tarefa 4: codigo novo: linhas sinteticas cruzadas em modo de edicao (sempre termina em corte + som pedido)
public static class Script {
    const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    static readonly System.Collections.Generic.List<PipaVerse.Pipa> criadas = new System.Collections.Generic.List<PipaVerse.Pipa>();
    // linha sintética reta (mão = a, pipa = b), parada (sem vento: Pipa.Update não roda)
    static PipaVerse.Pipa K(string nome, Vector3 a, Vector3 b, bool corta, bool cortavel, bool leve, float rate = 0f)
    {
        var p = new PipaVerse.Pipa(null, Color.white) { state = PipaVerse.EstadoPipa.Voando, position = b, lineRate = rate, slack = false, taut = 1f, owner = nome, leve = leve, canCutLines = corta, canBeCut = cortavel };
        p.requiresActivePull = !leve;
        typeof(PipaVerse.Pipa).GetField("anchor", F).SetValue(p, a);
        p.lineLength = Vector3.Distance(a, b);
        Linha(p, a, b);
        criadas.Add(p); return p;
    }
    static void Linha(PipaVerse.Pipa p, Vector3 a, Vector3 b)
    {
        var pts = (Vector3[])typeof(PipaVerse.Pipa).GetField("linePts", F).GetValue(p);
        for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(a, b, i / (float)(pts.Length - 1));
        p.position = b; typeof(PipaVerse.Pipa).GetField("anchor", F).SetValue(p, a);
    }
    static void Limpar()
    {
        foreach (var p in criadas) { var r = typeof(PipaVerse.Pipa).GetField("raiz", F).GetValue(p) as GameObject; if (r != null) Object.DestroyImmediate(r); }
        criadas.Clear();
    }
    // A: (-10,10,0)->(10,12,0) e B: (0,9,-10)->(0,13,10) se cruzam em (0,11,0)
    static readonly Vector3 A0 = new Vector3(-10, 10, 0), A1 = new Vector3(10, 12, 0), B0 = new Vector3(0, 9, -10), B1 = new Vector3(0, 13, 10);
    static readonly Vector3 C0 = new Vector3(-8, 9, -8), C1 = new Vector3(8, 13, 8);
    static string Rodar(string nome, PipaVerse.Pipa[] ks, float seg, System.Action<PipaVerse.CombateLinha, int> passo = null)
    {
        var c = new PipaVerse.CombateLinha { ajustes = new PipaVerse.AjustesCorteLinha() };
        const float dt = 0.02f;
        int n = Mathf.RoundToInt(seg / dt), cortes = 0; float primeiro = -1f; string quem = "";
        int pedidos0 = PipaVerse.Audio.SomLinhaCortando.Pedidos;
        for (int i = 0; i < n; i++)
        {
            passo?.Invoke(c, i);
            foreach (var ev in c.Update(dt, ks))
            {
                if (!ev.corte || ev.loser == null) continue;
                cortes++;
                if (primeiro < 0f) primeiro = (i + 1) * dt;
                quem += $" [{(i + 1) * dt:F2}s cortada={ev.loser.owner} por={ev.winner.owner} forcado={ev.forcado} ponto={ev.ponto}]";
            }
        }
        int vivas = 0; foreach (var k in ks) if (k.Active) vivas++;
        int engatadas = 0; foreach (var k in ks) if (k.EngateEm != null) engatadas++;
        return $"{nome}: cortes={cortes} 1o_corte={(primeiro < 0 ? "NUNCA" : primeiro.ToString("F2") + "s")} vivas={vivas}/{ks.Length} engatadas_no_fim={engatadas} sons_pedidos={PipaVerse.Audio.SomLinhaCortando.Pedidos - pedidos0} ultimo_ponto={PipaVerse.Audio.SomLinhaCortando.UltimoPonto} com_jogador={PipaVerse.Audio.SomLinhaCortando.UltimoComJogador}{quem}\n";
    }
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) return "play=True: nao roda";
        var s = "";
        try
        {
            // 1. molecada dos bairros entre si (ninguém tem canCutLines; as duas podem ser cortadas) — o caso da Luna
            s += Rodar("1 bairro x bairro", new[] { K("Luna", A0, A1, false, true, true), K("Gui", B0, B1, false, true, true) }, 20f);
            // 2. jogador (só corta puxando) x criança do bairro (não corta), jogador SEM puxar
            s += Rodar("2 jogador(parado) x bairro", new[] { K("Voce", A0, A1, true, true, false), K("Luna", B0, B1, false, true, true) }, 20f);
            // 3. molecada da praça (as duas cortam)
            s += Rodar("3 praca x praca", new[] { K("Leo", A0, A1, true, true, true), K("Bia", B0, B1, true, true, true) }, 20f);
            // 4. cruzou e a linha de baixo sai (desengata e sobe 6 m, longe da outra) no passo 50 (1 s)
            {
                var a = K("Kaua", A0, A1, false, true, true); var b = K("Nina", B0, B1, false, true, true);
                s += Rodar("4 descruzou em 1s", new[] { a, b }, 20f, (c, i) => { if (i == 50) { b.SoltarEngate(); a.SoltarEngate(); Linha(b, B0 + Vector3.up * 6f, B1 + Vector3.up * 6f); } });
            }
            // 5. cruzou e um recolhe (F / chuva) no passo 50
            {
                var a = K("Rafa", A0, A1, false, true, true); var b = K("Duda", B0, B1, false, true, true);
                s += Rodar("5 recolheu em 1s", new[] { a, b }, 20f, (c, i) => { if (i == 50) { a.Recolher(); b.Recolher(); } });
            }
            // 6. tres linhas no mesmo ponto
            s += Rodar("6 tres linhas", new[] { K("Theo", A0, A1, false, true, true), K("Lara", B0, B1, false, true, true), K("Davi", C0, C1, false, true, true) }, 20f);
            // 7. missao com corte desligado (ninguem corta nem pode ser cortado): fica como antes, sem corte
            s += Rodar("7 corte desligado", new[] { K("Voce", A0, A1, false, false, false), K("Bruninho", B0, B1, false, false, true) }, 20f);
            // 8. desafio: jogador (pode ser cortado) x criança da vila (nao corta nem e cortavel): ninguém pode cortar ninguém
            s += Rodar("8 jogador x vila", new[] { K("Voce", A0, A1, true, true, false), K("Vila", B0, B1, false, false, true) }, 20f);
        }
        finally { Limpar(); }
        return s;
    }
}
