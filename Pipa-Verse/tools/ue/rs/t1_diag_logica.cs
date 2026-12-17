using UnityEngine;
// T1 (12/12/2026) etapa 0: diagnóstico C1–C4 do defeito "linha grudando / travada / recolher vem pra cima" — modo de edição, pipas
// sintéticas (técnica do t25_logica.cs). Só lê o código atual; não grava nada na cena (as pipas criadas são destruídas).
public static class Script {
    const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    static readonly System.Collections.Generic.List<PipaVerse.Pipa> criadas = new System.Collections.Generic.List<PipaVerse.Pipa>();
    static readonly PipaVerse.Vento VentoK = new PipaVerse.Vento { rajadas = 0f };
    static PipaVerse.Pipa K(string nome, Vector3 a, Vector3 b, bool leve)
    {
        var p = new PipaVerse.Pipa(VentoK, Color.white) { state = PipaVerse.EstadoPipa.Voando, position = b, slack = false, taut = 1f, owner = nome, leve = leve, canCutLines = true, canBeCut = true };
        p.requiresActivePull = false; Linha(p, a, b); criadas.Add(p); return p;
    }
    static void Linha(PipaVerse.Pipa p, Vector3 a, Vector3 b)
    {
        var pts = (Vector3[])typeof(PipaVerse.Pipa).GetField("linePts", F).GetValue(p);
        for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(a, b, i / (float)(pts.Length - 1));
        p.position = b; typeof(PipaVerse.Pipa).GetField("anchor", F).SetValue(p, a); p.lineLength = Vector3.Distance(a, b);
    }
    static void Limpar()
    {
        foreach (var p in criadas) { try { p.Destruir(); } catch { } var r = typeof(PipaVerse.Pipa).GetField("raiz", F).GetValue(p) as GameObject; if (r != null) Object.DestroyImmediate(r); }
        criadas.Clear();
    }
    static float Dist(PipaVerse.Pipa a, PipaVerse.Pipa b)
    {
        var x = new Vector3[14]; var y = new Vector3[14]; int na = a.PontosLinha(x), nb = b.PontosLinha(y); float best = 1e9f;
        for (int i = 0; i + 1 < na; i++) for (int j = 0; j + 1 < nb; j++) { PipaVerse.ObstaculosPipa.PontosMaisPerto(x[i], x[i + 1], y[j], y[j + 1], out var p, out var q, out _); best = Mathf.Min(best, Vector3.Distance(p, q)); }
        return best;
    }
    // C1: par cruzado (sem nó: o cruzamento fica a 1,5 m da pipa B) e a linha B SOBE devagar até 20 m acima da A
    static string C1(PipaVerse.AjustesCorteLinha aj, float sobe)
    {
        var C = new Vector3(0f, 40f, 0f);
        var a = K("A", C - new Vector3(20f, 15f, 0f), C + new Vector3(20f, 15f, 0f), true);
        var hb = new Vector3(0f, 15f, 20f).normalized;
        var b0 = C - hb * 25f; var b1 = C + hb * 1.5f;
        var b = K("B", b0, b1, true);
        a.nivelLinha = b.nivelLinha = 1; 
        var c = new PipaVerse.CombateLinha { ajustes = aj };
        const float dt = 0.02f; string s = $"C1 (B {(sobe > 0 ? "sobe" : "desce")} {Mathf.Abs(sobe)} m/s): ";
        float maxDcruz = 0f, distInicio = -1f, tCruz = 0f; int cortes = 0; float dCorte = -1f; bool registrou = false;
        for (int i = 0; i < 1500; i++)
        {
            if (i > 10) { var up = Vector3.up * sobe * dt; Linha(b, b.Ancora + up, b.position + up); }
            // Medir no estado de entrada do passo: Update pode destruir a linha ao emitir o corte,
            // então medir depois do evento retorna o sentinela 1e9 e não a distância do contato.
            float distEntrada = Dist(a, b);
            foreach (var ev in c.Update(dt, new[] { a, b })) if (ev.corte) { cortes++; if (dCorte < 0) dCorte = distEntrada; }
            if (!a.Active || !b.Active) break;
            if (c.Cruzamentos > 0) { float d = Dist(a, b); if (!registrou) distInicio = d; registrou = true; tCruz += dt; maxDcruz = Mathf.Max(maxDcruz, d); }
        }
        s += $"registrou={registrou} dist_inicio={distInicio:F3}m tempo_cruzado={tCruz:F1}s dist_max_ainda_cruzado={maxDcruz:F1}m empurroes={c.EmpurroesContato} cortes={cortes} dist_no_corte={(dCorte < 0 ? "-" : dCorte.ToString("F1"))}m engate={(b.EngateEm != null ? "B" : a.EngateEm != null ? "A" : "-")} desgasteA={a.lineWear:F2} desgasteB={b.lineWear:F2}\n";
        Limpar(); return s;
    }
    // C2: duas linhas PARALELAS a 1,0 m de lado (nunca se cruzam); a B tremula ±5 cm de altura (rajada) — entra no cruzamento?
    static string C2(PipaVerse.AjustesCorteLinha aj, float lado)
    {
        var a = K("A", new Vector3(0f, 1.5f, 0f), new Vector3(0f, 30f, 40f), true);
        var b = K("B", new Vector3(lado, 1.5f, 0f), new Vector3(lado, 30f, 40f), true);
        var c = new PipaVerse.CombateLinha { ajustes = aj };
        const float dt = 0.02f; float t1 = -1f; int engates = 0;
        for (int i = 0; i < 300; i++)
        {
            float h = (i & 1) == 0 ? 0.05f : -0.05f;
            Linha(b, new Vector3(lado, 1.5f + h, 0f), new Vector3(lado, 30f + h, 40f));
            c.Update(dt, new[] { a, b });
            if (c.Cruzamentos > 0 && t1 < 0) t1 = i * dt;
            if (a.EngateEm != null || b.EngateEm != null) engates++;
        }
        var s = $"C2 (paralelas a {lado:F1} m, nunca se cruzam): entrou_no_cruzamento={(t1 >= 0 ? "SIM em " + t1.ToString("F2") + "s" : "nao")} passos_engatada={engates}/300 desgasteA={a.lineWear:F2} desgasteB={b.lineWear:F2} ativas={(a.Active ? 1 : 0) + (b.Active ? 1 : 0)}/2\n";
        Limpar(); return s;
    }
    // C3/C4: pipa com física (Pipa.Update) engatada com forcar numa linha a 8 m dela; depois a linha de cima anda; depois recolher
    static string C34()
    {
        var vento = new PipaVerse.Vento { velocidade = 7f, direcao = 0f, rajadas = 0f };
        var p = new PipaVerse.Pipa(vento, Color.red) { owner = "Voce", leve = false };
        criadas.Add(p);
        var mao = new Vector3(0f, 301.5f, 0f);
        p.maxLine = 60f; p.Lancar(mao);
        var ctl = new PipaVerse.ControlesPipa();
        const float dt = 1f / 60f;
        ctl.release = true; for (int i = 0; i < 60 * 12; i++) { vento.Update(dt); p.Update(dt, mao, ctl); if (p.lineLength >= 35f) break; }
        ctl.release = false; for (int i = 0; i < 60 * 4; i++) { vento.Update(dt); p.Update(dt, mao, ctl); }
        var s = $"C3 voo: linha={p.lineLength:F1} m pos={p.position} estado={p.state}\n";
        // linha de cima: atravessa o caminho mão→pipa a 60% e passa 8 m ao lado da linha
        var meio = Vector3.Lerp(mao, p.position, 0.6f); var lat = Vector3.Cross(p.position - mao, Vector3.up).normalized;
        var top = K("Clara", meio + lat * 8f - new Vector3(0f, 20f, 25f), meio + lat * 8f + new Vector3(0f, 20f, 25f), true);
        float fTop = 0.5f;
        bool eng = p.Engatar(top, fTop, true);
        var noTop = top.PontoNaLinha(fTop, out _);
        s += $"C3 Engatar(forcar) a {Vector3.Distance(noTop, Vector3.Lerp(mao, p.position, 0.6f)):F1} m da linha: engatou={eng} engateSobra={p.engateSobra:F1} m (limite sem forcar={PipaVerse.Pipa.SOBRA_MAX_ENGATE})\n";
        // a linha da Clara anda 6 m de lado em 3 s: a pipa do jogador vai junto?
        var p0 = p.position; float maxSalto = 0f;
        for (int i = 0; i < 180; i++)
        {
            var m = lat * (6f / 180f); Linha(top, top.Ancora + m, top.position + m);
            var antes = p.position; vento.Update(dt); p.Update(dt, mao, ctl); maxSalto = Mathf.Max(maxSalto, Vector3.Distance(antes, p.position));
        }
        s += $"C3 a linha da Clara andou 6 m: pipa andou {Vector3.Distance(p0, p.position):F1} m (lado {Vector3.Dot(p.position - p0, lat):F1} m) ainda engatada={p.EngateEm != null} sobra={p.engateSobra:F1}\n";
        // C4: recolher (Espaço) engatada
        p.Recolher(); var log = ""; float salto = 0f; float tSolta = -1f; int queda = 0; float dMao0 = Vector3.Distance(mao, p.position);
        for (int i = 0; i < 60 * 15 && p.Active; i++)
        {
            var antes = p.position; bool engAntes = p.EngateEm != null; float dAntes = Vector3.Distance(mao, antes);
            vento.Update(dt); p.Update(dt, mao, ctl);
            float sl = Vector3.Distance(antes, p.position); if (sl > salto) salto = sl;
            float vMao = (dAntes - Vector3.Distance(mao, p.position)) / dt;
            if (engAntes && p.EngateEm == null) { tSolta = i * dt; log += $"   soltou o engate em {tSolta:F2}s: salto no passo={sl:F2} m, aproximação da mão={vMao:F1} m/s (recolher={p.VelRecolher:F1} m/s)\n"; }
            if (vMao > p.VelRecolher * 1.5f && sl > 0.3f && queda < 5) { queda++; log += $"   t={i * dt:F2}s aproximou {vMao:F1} m/s (> 1,5x recolher), deslocamento bruto da pipa/passo {sl:F2} m (não é o salto de vértice B1.2), alt={p.position.y - mao.y:F1} m engatada={p.EngateEm != null}\n"; }
        }
        s += $"C4 recolher engatada (diagnóstico de trajetória; sem corte): dist_mao_inicio={dMao0:F1} m maior_deslocamento_bruto_da_pipa_por_passo={salto:F2} m; não avalia B1.2 (que mede vértices antes/depois do corte). estado_final={p.state}\n" + log;
        Limpar(); return s;
    }
    // C4b: desgaste com o par preso: B recolhendo × B voando (os puxões do recolher)
    static string C4b(PipaVerse.AjustesCorteLinha aj, bool recolhe)
    {
        var C = new Vector3(0f, 40f, 0f);
        var a = K("A", C - new Vector3(20f, 15f, 0f), C + new Vector3(20f, 15f, 0f), true);
        var hb = new Vector3(0f, 15f, 20f); var b = K("B", C - hb, C + hb, true);
        if (recolhe) b.state = PipaVerse.EstadoPipa.Recolhendo;
        var c = new PipaVerse.CombateLinha { ajustes = aj }; float t = -1f; string quem = "";
        for (int i = 0; i < 1000 && t < 0; i++) foreach (var ev in c.Update(0.02f, new[] { a, b })) if (ev.corte) { t = i * 0.02f; quem = ev.loser.owner; }
        var s = $"C4b par preso, B {(recolhe ? "RECOLHENDO" : "voando")}: 1o corte em {(t < 0 ? "nunca(20s)" : t.ToString("F2") + "s")} perdeu={quem} recolherPuxoesPorSeg={aj.recolherPuxoesPorSeg}\n";
        Limpar(); return s;
    }
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) return "play=True: nao roda";
        var aj = PipaVerse.AjustesCorteLinha.Carregar(); string s = "";
        try { s += C1(aj, 1f); s += C1(aj, -1f); s += C2(aj, 1.0f); s += C2(aj, 0.6f); s += C34(); s += C4b(aj, false); s += C4b(aj, true); }
        catch (System.Exception e) { s += "ERRO " + e; }
        finally { Limpar(); }
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t1_linha_fatear/antes/diag_logica_ANTES.txt", s);
        return s;
    }
}
