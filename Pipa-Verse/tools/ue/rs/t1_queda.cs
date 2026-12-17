using UnityEngine;
// T1 (12/12/2026) etapa 2: queda da linha que fica com a pipa cortada ("cobra louca"). Modo de edição, pipa sintética (como o
// t1_diag_logica2). Corta a 30% (sobra = 70% da linha) e simula 12 s a 60 Hz. Mede, a cada passo, na linha solta:
//  - vel_rel_max: maior velocidade (m/s) de um ponto da linha em relação à pipa (chicote);
//  - giro_med: ângulo médio (graus) entre segmentos vizinhos (zigue-zague);
//  - inversoes: quantas vezes por segundo a curvatura troca de lado ao longo da linha (serpente);
//  - estica_max: comprimento desenhado / comprimento da sobra (deve ficar ≤ 1,01).
// Só lê; destrói a pipa criada. ARG = vento (m/s).
public static class Script {
    const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    public static string Run() {
        var vento0 = new PipaVerse.Vento { rajadas = 0f, velocidade = float.Parse("@ARG@", System.Globalization.CultureInfo.InvariantCulture) }; var vento = vento0;
        var a = new Vector3(0f, 400f, 0f); var b = a + new Vector3(0f, 35f, 50f);   // bem alto: sem chão nem prédio no caminho
        var p = new PipaVerse.Pipa(vento, Color.white) { state = PipaVerse.EstadoPipa.Voando, position = b, slack = false, taut = 1f, owner = "Q", leve = false, canCutLines = true, canBeCut = true };
        p.requiresActivePull = false;
        var pts = (Vector3[])typeof(PipaVerse.Pipa).GetField("linePts", F).GetValue(p);
        for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(a, b, i / (float)(pts.Length - 1));
        typeof(PipaVerse.Pipa).GetField("anchor", F).SetValue(p, a); p.lineLength = Vector3.Distance(a, b);
        string s = "";
        try {
            p.Cortar(0.3f);
            float sobra = (float)typeof(PipaVerse.Pipa).GetField("sobraComp", F).GetValue(p);
            s += $"L={p.lineLength:F1} sobra={sobra:F1} | ";
            const float dt = 1f / 60f; var ctl = new PipaVerse.ControlesPipa();
            int n = pts.Length; var antes = new Vector3[n]; System.Array.Copy(pts, antes, n);
            var dirAnt = new Vector3[n]; var sinalAnt = new int[n]; bool primeiro = true;
            float giroMax = 0f, latMax = 0f, esticaMax = 0f; int inversoes = 0, quadros = 0;
            float vv = vento0.velocidade;
            for (int k = 0; k < 720 && p.state == PipaVerse.EstadoPipa.Cortada; k++) {
                p.Update(dt, a, ctl); quadros++;
                float comp = 0f;
                for (int i = 1; i < n; i++) {
                    comp += Vector3.Distance(pts[i], pts[i - 1]);
                    var d = (pts[i] - pts[i - 1]).normalized;
                    if (!primeiro && k > 6) giroMax = Mathf.Max(giroMax, Vector3.Angle(dirAnt[i], d));   // mudança de direção do segmento entre quadros
                    dirAnt[i] = d;
                    var v = (pts[i] - antes[i]) / dt; v.y = 0f; if (k > 6) latMax = Mathf.Max(latMax, v.magnitude);
                    if (i + 1 < n) {
                        var cr = Vector3.Cross(pts[i] - pts[i - 1], pts[i + 1] - pts[i]); int sn = cr.magnitude < 1e-3f ? 0 : (Vector3.Dot(cr, Vector3.Cross(Vector3.up, b - a).normalized) > 0f ? 1 : -1);
                        if (!primeiro && k > 6 && sn != 0 && sinalAnt[i] != 0 && sn != sinalAnt[i]) inversoes++;   // dobra trocou de lado de um quadro para o outro
                        if (sn != 0) sinalAnt[i] = sn;
                    }
                }
                primeiro = false;
                esticaMax = Mathf.Max(esticaMax, comp / Mathf.Max(0.01f, sobra));
                System.Array.Copy(pts, antes, n);
            }
            s += $"quadros={quadros} vento={vv:F1}m/s | giro_seg_max_entre_quadros={giroMax:F1}° (≤15) | inversoes_de_lado={inversoes} (0) | vel_horiz_max={latMax:F1}m/s (≤{vv + 2f:F1}) | estica_max={esticaMax:F3} (≤1,01)";
        } catch (System.Exception e) { s += "ERRO " + e.GetType().Name + ": " + e.Message; }
        finally { try { p.Destruir(); } catch { } var r = typeof(PipaVerse.Pipa).GetField("raiz", F).GetValue(p) as GameObject; if (r != null) Object.DestroyImmediate(r); }
        return s;
    }
}
