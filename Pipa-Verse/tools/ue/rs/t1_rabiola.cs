using UnityEngine;
// T1 (12/12/2026) etapa 4 (Fatear §6, só provar): corte só da rabiola. EM PLAY, pipas sintéticas a 400 m de altura (sem cenário).
// (1) uma pipa voa 4 s com rabiola; a linha do jogador atravessa SÓ a rabiola (a 0,6 m da ponta de baixo da pipa, longe da linha
//     principal) com e sem puxão. Espera: com puxão corta a rabiola (RabiolasCortadas), sem puxão não; nos dois casos a pipa segue
//     Voando e nenhum corte de linha (Cortes = 0).
// (2) estabilidade com 100/75/50/25/0 % de rabiola: voa 8 s e mede a amplitude do balanço (desvio do rumo, graus).
public static class Script {
    const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    static readonly System.Type T = typeof(PipaVerse.Pipa);
    static readonly System.Collections.Generic.List<PipaVerse.Pipa> criadas = new System.Collections.Generic.List<PipaVerse.Pipa>();
    static PipaVerse.Vento V() => new PipaVerse.Vento { rajadas = 0f, velocidade = 7f };
    static PipaVerse.Pipa Voar(Vector3 mao, float seg, out PipaVerse.ControlesPipa ctl) {
        var p = new PipaVerse.Pipa(V(), Color.white) { owner = "Alvo", leve = false, canCutLines = true, canBeCut = true };
        criadas.Add(p); ctl = new PipaVerse.ControlesPipa();
        p.Lancar(mao);
        for (int i = 0; i < seg * 60; i++) p.Update(1f / 60f, mao, ctl);
        return p;
    }
    static void Linha(PipaVerse.Pipa p, Vector3 a, Vector3 b) {
        var pts = (Vector3[])T.GetField("linePts", F).GetValue(p);
        for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(a, b, i / (float)(pts.Length - 1));
        p.position = b; T.GetField("anchor", F).SetValue(p, a); p.lineLength = Vector3.Distance(a, b);
    }
    static string Travessia(bool puxao) {
        var mao = new Vector3(0f, 400f, 0f);
        var c = Voar(mao, 4f, out var ctl);
        var rb = new Vector3[32]; int nr = c.PontosRabiola(rb);
        if (c.state != PipaVerse.EstadoPipa.Voando || nr < 3) return $"alvo {c.state}, rabiola {nr} pontos";
        int iq = Mathf.Clamp(2, 1, nr - 2); var P = rb[iq];   // perto do começo da rabiola (~0,6 m da pipa)
        var d = (rb[iq + 1] - rb[iq - 1]).normalized; var x = Vector3.Cross(d, Vector3.up).normalized; if (x.sqrMagnitude < 0.5f) x = Vector3.right;
        var u = Vector3.Cross(d, x).normalized;
        var k = new PipaVerse.Pipa(V(), Color.white) { state = PipaVerse.EstadoPipa.Voando, slack = false, taut = 1f, owner = "Jogador", leve = false, canCutLines = true, canBeCut = true };
        criadas.Add(k); k.requiresActivePull = false;
        var comb = new PipaVerse.CombateLinha();
        int antes = comb.RabiolasCortadas; float fr0 = c.FracaoRabiola; float dLinhaMin = 1e9f;
        var lc = new Vector3[33];
        for (int st = 0; st <= 90; st++) {
            var X = P + x * (-1.5f + 3f * st / 90f);
            Linha(k, X - u * 25f + x * 0f, X + u * 3f);
            T.GetField("puxaoT", F).SetValue(k, puxao ? 0f : 99f);
            comb.Update(1f / 60f, new[] { k, c });
            int nl = c.PontosLinha(lc); var kl = new Vector3[33]; int nk = k.PontosLinha(kl);
            for (int i = 0; i + 1 < nl; i++) for (int j = 0; j + 1 < nk; j++) { PipaVerse.ObstaculosPipa.PontosMaisPerto(lc[i], lc[i + 1], kl[j], kl[j + 1], out var a, out var b, out _); dLinhaMin = Mathf.Min(dLinhaMin, Vector3.Distance(a, b)); }
        }
        return $"{(puxao ? "COM" : "SEM")} puxão: rabiolas_cortadas={comb.RabiolasCortadas - antes} rabiola {fr0:P0}→{c.FracaoRabiola:P0} alvo={c.state} cortes_de_linha={comb.Cortes} dist_min_linha_principal={dLinhaMin:F2}m";
    }
    static string Balanco(float fracao) {
        var mao = new Vector3(200f * fracao, 400f, 0f);
        var c = Voar(mao, 3f, out var ctl);
        if (fracao < 1f) { int nl = ((PipaVerse.Rabiola)T.GetField("rabiola", F).GetValue(c)).Lacos; c.CortarRabiola(Mathf.Clamp(Mathf.RoundToInt(nl * fracao), 0, nl - 1)); }
        float soma = 0f, soma2 = 0f; int n = 0;
        for (int i = 0; i < 8 * 60; i++) {
            c.Update(1f / 60f, mao, ctl);
            var d = c.position - mao; float rumo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; soma += rumo; soma2 += rumo * rumo; n++;
        }
        float media = soma / n, desv = Mathf.Sqrt(Mathf.Max(0f, soma2 / n - media * media));
        float est = (float)T.GetProperty("EstabilidadeEf", F).GetValue(c);
        return $"{fracao:P0}: rabiola_real={c.FracaoRabiola:P0} estabilidade={est:F2} balanço_desvio={desv:F2}° estado={c.state}";
    }
    public static string Run() {
        string s = "";
        try {
            s += Travessia(true) + " || " + Travessia(false) + " || ";
            foreach (var f in new[] { 1f, 0.75f, 0.5f, 0.25f, 0f }) s += Balanco(f) + " | ";
        } catch (System.Exception e) { s += "ERRO " + e.GetType().Name + ": " + e.Message + " " + e.StackTrace.Split('\n')[0]; }
        finally { foreach (var p in criadas) { try { p.Sumir(); p.Destruir(); } catch { } var r = T.GetField("raiz", F).GetValue(p) as GameObject; if (r != null) Object.Destroy(r); } criadas.Clear(); }
        return s;
    }
}
