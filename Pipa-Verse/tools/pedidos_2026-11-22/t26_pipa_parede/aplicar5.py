# T26 (23/11, correção CQ): PipaParede.cs — cauda sem vento na pipa pousada; pouso medido no corpo inteiro (17 raios, plano da
# pipa); linha da pipa caída por cima do chão e sem cortar quinas.
import sys, io
p = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/PipaParede.cs"
s = io.open(p, encoding="utf-8", newline="").read()
NL = "\r\n" if "\r\n" in s else "\n"
s = s.replace("\r\n", "\n")
def rep(a, b):
    global s
    n = s.count(a)
    if n != 1: print("FALHOU", n, repr(a[:90])); sys.exit(1)
    s = s.replace(a, b)

# 1) cauda do modelo sem vento com a pipa pousada
rep("""        bool ApoioVisual(out Vector3 dApoio)
        {
            dApoio = Vector3.zero;
""", """        bool ApoioVisual(out Vector3 dApoio)
        {
            dApoio = Vector3.zero;
            // 23/11/2026 (T26): pousada no chão = a cauda do modelo não sobe com o vento (subia 7 m e entrava por baixo dos beirais)
            if (kiteMesh != null)
            {
                if (fisDe != kiteMesh || fisFilhos != kiteMesh.childCount) { fisDe = kiteMesh; fisFilhos = kiteMesh.childCount; fisCache = PipasModelos.Fisica(kiteMesh.gameObject); }
                if (fisCache != null) fisCache.pousada = state == EstadoPipa.Perdida || (state == EstadoPipa.Caida && apoiada);
            }
""")
rep("""        /// <summary>Pousada num chão/laje/telhado (Caída parada, ou Perdida).</summary>
        bool apoiada;
""", """        /// <summary>Pousada num chão/laje/telhado (Caída parada, ou Perdida).</summary>
        bool apoiada;
        CaudaFisica fisCache; Transform fisDe; int fisFilhos = -1;
""")
# 2) pouso: o corpo inteiro acima do que está embaixo dele
rep("""            // meio-fio, degrau, pedra embaixo do corpo: deita no ponto mais alto que ele cobre (4 raios a 60% do raio)
            float maisAlto = hc.point.y;
            for (int k = 0; k < 4; k++)
            {
                var q = new Vector3(c.x, 0f, c.z) + Quaternion.Euler(0f, k * 90f + 45f, 0f) * Vector3.forward * (corpoRaio * 0.6f);
                q.y = c.y + 0.5f;
                if (Physics.Raycast(q, Vector3.down, out var hq, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && hq.normal.y >= CHAO_MIN && hq.point.y <= c.y + 0.3f)
                    maisAlto = Mathf.Max(maisAlto, hq.point.y);
            }
            c.y += maisAlto - hc.point.y;
            return true;""",
"""            // 23/11/2026 (T26): meio-fio, degrau, pedra, beira de calçada embaixo do corpo: 17 raios no disco do corpo (centro, 8 a 50% e
            // 8 a 100% do raio) medem o que está embaixo de cada parte; a pipa (plana, inclinada como o chão do centro) sobe o que falta
            // para nenhuma parte entrar (eram 4 raios a 60%, e só em chão: a ponta entrava 8 cm no meio-fio)
            float sobe = 0f, ny = Mathf.Max(0.3f, n.y);
            for (int k = 0; k < 17; k++)
            {
                var off = k == 0 ? Vector3.zero : Quaternion.Euler(0f, (k - 1) * 45f + (k > 8 ? 22.5f : 0f), 0f) * Vector3.forward * (corpoRaio * (k > 8 ? 1f : 0.5f));
                float planoY = hc.point.y - (n.x * off.x + n.z * off.z) / ny;
                var q = new Vector3(c.x + off.x, planoY + 0.6f, c.z + off.z);
                if (Physics.Raycast(q, Vector3.down, out var hq, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && hq.distance > 0f)
                    sobe = Mathf.Max(sobe, hq.point.y - planoY);
            }
            c.y += sobe;
            return true;""")
# 3) linha da caída
rep("""                    var p = linePts[i];
                    float topo = Mathf.Lerp(anchor.y, position.y, i / (float)(n - 1)) + 0.3f;""",
"""                    var p = linePts[i];
                    // 23/11/2026 (T26): de 1 m acima do ponto, no mínimo (meio-fio/mureta mais altos que a reta mão → pipa ficavam por cima)
                    float topo = Mathf.Max(Mathf.Lerp(anchor.y, position.y, i / (float)(n - 1)) + 0.3f, p.y + 1f);""")
rep("""            for (int i = 1; i < n - 1; i++) if (linePts[i].y < linhaChao[i] + 0.01f) linePts[i].y = linhaChao[i] + 0.01f;
        }""",
"""            for (int i = 1; i < n - 1; i++) if (linePts[i].y < linhaChao[i] + 0.01f) linePts[i].y = linhaChao[i] + 0.01f;
            // 23/11/2026 (T26): o trecho entre dois pontos não corta quina (mureta, degrau, beira de laje): o ponto sobe por cima dela
            for (int i = 1; i < n - 1; i++)
            {
                if (!Physics.Linecast(linePts[i - 1], linePts[i], out var h, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                var q = h.point + h.normal * 0.02f;
                if (Physics.Raycast(linePts[i] + Vector3.up * 1.5f, Vector3.down, out var hc, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && hc.distance > 0f)
                    q = new Vector3(linePts[i].x, Mathf.Max(hc.point.y + 0.01f, linePts[i].y), linePts[i].z);
                if (!Physics.Linecast(linePts[i - 1], q, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) linePts[i] = q;
                else linePts[i] = new Vector3(linePts[i].x, Mathf.Max(linePts[i].y, h.point.y + 0.02f), linePts[i].z);
            }
        }""")
if NL == "\r\n": s = s.replace("\n", "\r\n")
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("ok PipaParede.cs")
