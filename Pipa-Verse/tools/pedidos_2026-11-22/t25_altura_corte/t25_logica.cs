using UnityEngine;
// T25 (22/11/2026): regra "só corta na mesma altura" no CombateLinha — pipas sintéticas, modo de edição (fora do Play)
public static class Script {
    // ---- comum aos testes T25: pipas sintéticas paradas (linha reta mão → pipa), a mesma técnica do t4_corte_novo.cs de 11/11
    const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    static readonly System.Collections.Generic.List<PipaVerse.Pipa> criadas = new System.Collections.Generic.List<PipaVerse.Pipa>();
    static PipaVerse.Pipa K(string nome, Vector3 a, Vector3 b, bool corta, bool cortavel, bool leve, bool visivel)
    {
        var p = new PipaVerse.Pipa(null, Color.white) { state = PipaVerse.EstadoPipa.Voando, position = b, slack = false, taut = 1f, owner = nome, leve = leve, canCutLines = corta, canBeCut = cortavel };
        p.requiresActivePull = false;
        Linha(p, a, b);
        if (visivel) typeof(PipaVerse.Pipa).GetMethod("SetVisible", F, null, new[] { typeof(bool) }, null).Invoke(p, new object[] { true });
        criadas.Add(p); return p;
    }
    static void Linha(PipaVerse.Pipa p, Vector3 a, Vector3 b)
    {
        var pts = (Vector3[])typeof(PipaVerse.Pipa).GetField("linePts", F).GetValue(p);
        for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(a, b, i / (float)(pts.Length - 1));
        p.position = b; typeof(PipaVerse.Pipa).GetField("anchor", F).SetValue(p, a);
        p.lineLength = Vector3.Distance(a, b);
        var lr = p.Linha; if (lr != null) { lr.positionCount = pts.Length; lr.SetPositions(pts); }
        var km = typeof(PipaVerse.Pipa).GetField("kiteMesh", F).GetValue(p) as Transform;
        if (km != null) { km.position = b; km.rotation = Quaternion.LookRotation((b - a).normalized, Vector3.up) * Quaternion.Euler(-60f, 0f, 0f); }
    }
    static void Limpar()
    {
        foreach (var p in criadas) { try { p.Destruir(); } catch { } var r = typeof(PipaVerse.Pipa).GetField("raiz", F).GetValue(p) as GameObject; if (r != null) Object.DestroyImmediate(r); }
        criadas.Clear();
    }
    // Duas linhas que se cruzam exatamente no ponto C: A vem do oeste e sobe 15 m até a pipa A (C + (20, 15, 0));
    // B vem do sul e a pipa B fica <dif> m mais alta que a A (C + (0, 15 + dif, 20)). As duas linhas passam por C.
    static PipaVerse.Pipa[] Par(Vector3 C, float dif, string na, string nb, bool visivel, bool jogadorXcrianca)
    {
        var a = K(na, C - new Vector3(20f, 15f, 0f), C + new Vector3(20f, 15f, 0f), true, true, !jogadorXcrianca, visivel);
        var hb = new Vector3(0f, 15f + dif, 20f);
        var b = K(nb, C - hb, C + hb, true, true, true, visivel);
        return new[] { a, b };
    }
    // roda o combate <seg> s (passo fixo 0,02 s, como o jogo) e mede
    static string Rodar(string nome, PipaVerse.Pipa[] ks, float seg, PipaVerse.AjustesCorteLinha aj, System.Action<int> passo = null)
    {
        var c = new PipaVerse.CombateLinha { ajustes = aj };
        const float dt = 0.02f;
        int n = Mathf.RoundToInt(seg / dt), cortes = 0, contatos = 0; float primeiro = -1f; string quem = "";
        int pedidos0 = PipaVerse.Audio.SomLinhaCortando.Pedidos;
        float dif0 = PipaVerse.CombateLinha.DifAltura(ks[0], ks[1]);
        for (int i = 0; i < n; i++)
        {
            passo?.Invoke(i);
            foreach (var ev in c.Update(dt, ks))
            {
                if (!ev.corte || ev.loser == null) continue;
                cortes++;
                if (primeiro < 0f) primeiro = (i + 1) * dt;
                quem += $" [{(i + 1) * dt:F2}s cortada={ev.loser.owner} por={ev.winner.owner} forcado={ev.forcado} dif_no_corte={PipaVerse.CombateLinha.DifAltura(ks[0], ks[1]):F2}m]";
            }
            if (c.EmContato(ks[0])) contatos++;
        }
        int vivas = 0; foreach (var k in ks) if (k.Active) vivas++;
        return $"{nome}: pipaA.y={ks[0].position.y:F2} pipaB.y={ks[1].position.y:F2} dif_inicio={dif0:F2}m limite={aj.difAlturaCorte:F1}m | "
             + $"cortes={cortes} 1o_corte={(primeiro < 0 ? "NUNCA" : primeiro.ToString("F2") + "s")} quadros_em_contato={contatos}/{n} vivas={vivas}/2 "
             + $"saidas_por_altura={c.SaidasAltura} sons_pedidos={PipaVerse.Audio.SomLinhaCortando.Pedidos - pedidos0}{quem}\n";
    }
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) return "play=True: nao roda";
        var s = $"json difAlturaCorte={PipaVerse.AjustesCorteLinha.Carregar().difAlturaCorte} rotuloMetros={PipaVerse.AjustesCorteLinha.Carregar().rotuloMetros}\n";
        var aj = PipaVerse.AjustesCorteLinha.Carregar();
        var C = new Vector3(0f, 40f, 0f);
        try
        {
            s += Rodar("A dif 3 m (praca x praca)", Par(C, 3f, "Leo", "Bia", false, false), 20f, aj); Limpar();
            s += Rodar("B dif 10 m (praca x praca)", Par(C, 10f, "Leo", "Bia", false, false), 20f, aj); Limpar();
            s += Rodar("C dif 3 m (jogador x crianca)", Par(C, 3f, "Voce", "Luna", false, true), 20f, aj); Limpar();
            s += Rodar("D dif 10 m (jogador x crianca)", Par(C, 10f, "Voce", "Luna", false, true), 20f, aj); Limpar();
            s += Rodar("E dif 5,0 m (no limite)", Par(C, 5f, "Leo", "Bia", false, false), 20f, aj); Limpar();
            s += Rodar("F dif 5,5 m (logo acima)", Par(C, 5.5f, "Leo", "Bia", false, false), 20f, aj); Limpar();
            { // G: cruzou a 3 m e em 1 s a pipa B sobe para 10 m acima (a linha continua passando no mesmo ponto): solta sem corte
                var ks = Par(C, 3f, "Leo", "Bia", false, false); var b = ks[1];
                s += Rodar("G 3 m -> 10 m em 1 s", ks, 20f, aj, i => { if (i == 50) { var hb = new Vector3(0f, 25f, 20f); Linha(b, C - hb, C + hb); } }); Limpar();
            }
            { // H: limite 0 = sem limite (como antes): 10 m corta
                var aj0 = PipaVerse.AjustesCorteLinha.Carregar(); aj0.difAlturaCorte = 0f;
                s += Rodar("H dif 10 m com limite desligado (0)", Par(C, 10f, "Leo", "Bia", false, false), 20f, aj0); Limpar();
            }
        }
        finally { Limpar(); }
        return s;
    }
}
