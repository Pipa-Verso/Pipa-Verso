using UnityEngine;
// 11/11/2026 tarefa 4b: justica jogador x crianca (200 cruzamentos por modo, sementes fixas), modo de edicao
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
    static string Modo(string nome, bool puxando, int n, PipaVerse.AjustesCorteLinha aj)
    {
        Random.InitState(puxando ? 4242 : 1717);
        int jog = 0, cri = 0, nenhum = 0, porDesgaste = 0, criSerrou = 0, jogCima = 0; float tempo = 0f;
        for (int it = 0; it < n; it++)
        {
            bool serra = Random.value < aj.chanceCriancaSerrar, jogadorPorCima = Random.value < 0.5f;
            if (serra) criSerrou++; if (jogadorPorCima) jogCima++;
            var p = K("Voce", A0, A1, true, true, false, puxando ? -5f : 0f);
            var k = K("Crianca", B0, B1, aj.criancasCortam, true, true, serra ? -5f : 0f);
            k.cerol = aj.cerolCrianca;
            var ks = jogadorPorCima ? new[] { p, k } : new[] { k, p };   // cruzam no mesmo ponto: a primeira fica por cima
            var c = new PipaVerse.CombateLinha { ajustes = aj };
            bool fim = false;
            for (int i = 0; i < 1250 && !fim; i++)
                foreach (var ev in c.Update(0.02f, ks))
                {
                    if (!ev.corte || ev.loser == null) continue;
                    fim = true; tempo += (i + 1) * 0.02f; if (!ev.forcado) porDesgaste++;
                    if (ev.winner == p) jog++; else cri++;
                    break;
                }
            if (!fim) nenhum++;
            Limpar();
        }
        int cortes = jog + cri;
        return $"{nome}: jogador_venceu={jog} ({100f * jog / n:F0}%) crianca_venceu={cri} ({100f * cri / n:F0}%) sem_corte={nenhum} | por_desgaste={porDesgaste} forcados={cortes - porDesgaste} tempo_medio={(cortes > 0 ? tempo / cortes : 0f):F2}s | crianca_serrou={criSerrou} jogador_por_cima={jogCima}\n";
    }
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) return "play=True: nao roda";
        var aj = new PipaVerse.AjustesCorteLinha();
        var s = $"config: criancasCortam={aj.criancasCortam} chanceCriancaSerrar={aj.chanceCriancaSerrar} cerolCrianca={aj.cerolCrianca} tempoMaxCruzado={aj.tempoMaxCruzado}\n";
        try
        {
            s += Modo("jogador SEM puxar x crianca", false, 200, aj);
            s += Modo("jogador PUXANDO   x crianca", true, 200, aj);
            // rodada 2 do desafio: só o jogador corta (Bruninho nao corta), jogador sem puxar: a linha cede no tempo da config
            var p = K("Voce", A0, A1, true, false, false); var b = K("Bruninho", B0, B1, false, true, true);
            var c = new PipaVerse.CombateLinha { ajustes = aj, tempoMaxCruzado = aj.tempoMaxCruzadoDesafioSerrar };
            float t = -1f; for (int i = 0; i < 2000 && t < 0f; i++) foreach (var ev in c.Update(0.02f, new[] { p, b })) if (ev.corte) { t = (i + 1) * 0.02f; break; }
            s += $"desafio rodada 2 (sem puxar): Bruninho cortado aos {t:F2}s (tempo da rodada {aj.tempoMaxCruzadoDesafioSerrar}s)\n";
            Limpar();
            p = K("Voce", A0, A1, true, false, false, -5f); b = K("Bruninho", B0, B1, false, true, true);
            c = new PipaVerse.CombateLinha { ajustes = aj, tempoMaxCruzado = aj.tempoMaxCruzadoDesafioSerrar };
            t = -1f; bool forc = false; for (int i = 0; i < 2000 && t < 0f; i++) foreach (var ev in c.Update(0.02f, new[] { p, b })) if (ev.corte) { t = (i + 1) * 0.02f; forc = ev.forcado; break; }
            s += $"desafio rodada 2 (PUXANDO):  Bruninho cortado aos {t:F2}s forcado={forc}\n";
        }
        finally { Limpar(); }
        return s;
    }
}
