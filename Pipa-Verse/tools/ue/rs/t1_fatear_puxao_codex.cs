using UnityEngine;
// T1 (12/12/2026) etapa 3 (Fatear §5): pipas sintéticas, rodar EM PLAY (o som do corte cria objetos; no Play eles somem ao sair).
// Uma cortada parada com linha solta comprida; a linha do jogador (não leve) atravessa a linha solta 3 vezes, de lado, a 3 m/s e
// 90°, em 3 pontos (80%, 50% e 25% da linha solta). ARG = "puxao" (puxão ativo: espera 3 [Fatear]) ou "sem" (espera enrosco).
// Mede: eventos por travessia (um contato = um evento), comprimento da linha solta depois de cada corte (esperado = q × antes),
// salto do ponto da pipa (0) e se a cortada continua cortada. Destrói o que criou.
public static class Script {
    const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    static readonly System.Type T = typeof(PipaVerse.Pipa);
    static void Linha(PipaVerse.Pipa p, Vector3 a, Vector3 b) {
        var pts = (Vector3[])T.GetField("linePts", F).GetValue(p);
        for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(a, b, i / (float)(pts.Length - 1));
        p.position = b; T.GetField("anchor", F).SetValue(p, a); p.lineLength = Vector3.Distance(a, b);
    }
    static float Sobra(PipaVerse.Pipa p) => (float)T.GetField("sobraComp", F).GetValue(p);
    public static string Run() {
        int pedidosSomAntes = PipaVerse.Audio.SomLinhaCortando.Pedidos;
        int toquesSomAntes = PipaVerse.Audio.SomLinhaCortando.Toques;
        bool puxao = "puxao" == "puxao";
        var vento = new PipaVerse.Vento { rajadas = 0f };
        var a = new Vector3(0f, 400f, 0f); var b = a + new Vector3(0f, 35f, 50f);
        var c = new PipaVerse.Pipa(vento, Color.white) { state = PipaVerse.EstadoPipa.Voando, position = b, slack = false, taut = 1f, owner = "Cortada", leve = true, canCutLines = true, canBeCut = true };
        var k = new PipaVerse.Pipa(vento, Color.white) { state = PipaVerse.EstadoPipa.Voando, slack = false, taut = 1f, owner = "Jogador", leve = false, canCutLines = true, canBeCut = true };
        c.requiresActivePull = false; k.requiresActivePull = false;
        string s = puxao ? "COM puxão: " : "SEM puxão: ";
        try {
            Linha(c, a, b); c.Cortar(0.2f);
            T.GetProperty("cortadaT", F).GetSetMethod(true).Invoke(c, new object[] { 10f });
            var comb = new PipaVerse.CombateLinha();
            var x = Vector3.right; const float dt = 1f / 60f;
            float[] qs = { 0.8f, 0.5f, 0.25f };
            foreach (var q in qs) {
                if (c.state != PipaVerse.EstadoPipa.Cortada) { s += $"| cortada saiu do estado ({c.state}) "; break; }
                var pts = (Vector3[])T.GetField("linePts", F).GetValue(c);
                float antes = Sobra(c); int fatAntes = comb.Fateadas, enrAntes = c.EmboladaEm != null ? 1 : 0;
                // ponto da linha solta a q do comprimento (0 = pipa)
                int iq = Mathf.RoundToInt(q * (pts.Length - 1)); var P = pts[iq];
                var d = (pts[Mathf.Min(pts.Length - 1, iq + 1)] - pts[Mathf.Max(0, iq - 1)]).normalized; var u = Vector3.Cross(d, x).normalized;
                var p0 = pts[0];
                T.GetField("puxaoT", F).SetValue(k, puxao ? 0f : 99f);
                int eventos = 0;
                for (int st = 0; st <= 120; st++) {   // de −3 m a +3 m, 3 m/s
                    var X = P + x * (-3f + 6f * st / 120f);
                    Linha(k, X - u * 25f, X + u * 5f);
                    if (puxao) T.GetField("puxaoT", F).SetValue(k, 0f);
                    int f0 = comb.Fateadas; comb.Update(dt, new[] { k, c }); if (comb.Fateadas != f0) eventos++;
                    if (c.EmboladaEm != null) { eventos++; break; }
                }
                float depois = Sobra(c);
                var pts2 = (Vector3[])T.GetField("linePts", F).GetValue(c);
                s += $"| em {q:P0}: eventos={eventos} sobra {antes:F2}→{depois:F2} m (esperado {(puxao ? antes * q : antes):F2}) salto_pipa={Vector3.Distance(p0, pts2[0]):F3} enroscou={(c.EmboladaEm != null)} ";
                if (c.EmboladaEm != null) break;
            }
            s += $"| Fateadas={comb.Fateadas} c.Fateadas={c.Fateadas} estado={c.state} largados={((System.Collections.IList)T.GetField("largados", F).GetValue(c)).Count}";
        } catch (System.Exception e) { s += "ERRO " + e.GetType().Name + ": " + e.Message + " " + e.StackTrace.Split('\n')[0]; }
        finally {
            foreach (var p in new[] { c, k }) {
                try { foreach (var t in (System.Collections.IList)T.GetField("largados", F).GetValue(p)) { var go = t.GetType().GetField("go", F).GetValue(t) as GameObject; if (go != null) Object.Destroy(go); } } catch { }
                try { p.Sumir(); p.Destruir(); } catch { }
                var r = T.GetField("raiz", F).GetValue(p) as GameObject; if (r != null) Object.Destroy(r);
            }
        }
        return s + $" | som pedidos={PipaVerse.Audio.SomLinhaCortando.Pedidos - pedidosSomAntes} toques={PipaVerse.Audio.SomLinhaCortando.Toques - toquesSomAntes}";
    }
}
