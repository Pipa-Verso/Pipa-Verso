# T26 (23/11, correção CQ 2, rodada cq6): cauda dos modelos ainda 15–280 mm (e ossos 28 cm abaixo do chão perto da raiz).
# Causas medidas: (1) o raio da esfera era a espessura MÁXIMA da cadeia (nós/laços, ~0,2 m): perto da raiz a esfera já começava
# encostada no chão e o SphereCast ignora o que toca no início -> osso atravessava; agora o raio é POR OSSO (espessura em volta de
# cada osso) e um Linecast (raio zero, não tem esse ponto cego) garante que o ponto nunca fica do outro lado de uma superfície.
# (2) o desvio da colisão encurtava/esticava o trecho e a pele (que vem do osso de cima com o comprimento de repouso) passava do osso
# para dentro do que o parou (vértice a 0,41 m do osso): agora o trecho volta ao comprimento de repouso, deslizando na superfície.
# (3) a raiz da fita fica no plano da pipa deitada: a pipa pousada sobe o que falta para a espessura da raiz caber (FolgaRaiz).
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
def ler(arq):
    s = io.open(S + arq, encoding="utf-8", newline="").read()
    return s.replace("\r\n", "\n"), ("\r\n" if "\r\n" in s else "\n")
def gravar(arq, s, NL):
    if NL == "\r\n": s = s.replace("\n", "\r\n")
    io.open(S + arq, "w", encoding="utf-8", newline="").write(s); print("ok", arq)
def rep(s, a, b):
    n = s.count(a)
    if n != 1: print("FALHOU", n, repr(a[:90])); sys.exit(1)
    return s.replace(a, b)

# ------------------------------------------------------------ PipaParede.cs: Solida nova + folga da raiz no pouso
s, NL = ler("PipaParede.cs")
i0 = s.index("        public static bool Solida(")
i1 = s.index("            return true;\n        }\n", i0) + len("            return true;\n        }\n")
s = s[:i0] + """        public static bool Solida(Vector3[] p, Vector3[] prev, Vector3[] ok, Vector3[] cn, int n, float rc, float perto, float[] rcK = null, float[] comp = null)
        {
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float rMax = rc; if (rcK != null) for (int k = 1; k < n; k++) rMax = Mathf.Max(rMax, rcK[k]);
            var b = new Bounds(p[0], Vector3.zero);
            for (int k = 1; k < n; k++) { b.Encapsulate(p[k]); if ((ok[k] - p[k]).sqrMagnitude < 4f) b.Encapsulate(ok[k]); }
            b.Expand(2f * (perto + rMax + 0.06f));
            if (!Physics.CheckBox(b.center, b.extents, Quaternion.identity, mask, QT))
            {
                for (int k = 0; k < n; k++) { ok[k] = p[k]; cn[k] = Vector3.zero; }
                return false;
            }
            ok[0] = p[0];
            for (int k = 1; k < n; k++)
            {
                float r = rcK != null ? rcK[k] : rc;
                var pa = p[k - 1];
                var de = ok[k];
                if ((de - p[k]).sqrMagnitude > 4f || Physics.CheckSphere(de, r, mask, QT) || Physics.Linecast(pa, de, mask, QT)) de = pa;   // ponto novo/teleporte/tocando
                var alvo = p[k]; var cnK = Vector3.zero;
                for (int it = 0; it < 3; it++)
                {
                    var mv = alvo - de; float len = mv.magnitude; if (len < 1e-5f) break;
                    mv /= len;
                    if (!Physics.SphereCast(de, r, mv, out var h, len, mask, QT)) break;
                    var enc = de + mv * Mathf.Max(0f, h.distance - 0.002f) + h.normal * 0.002f;
                    cnK = h.normal;
                    alvo = it == 2 ? enc : enc + Vector3.ProjectOnPlane(alvo - enc, h.normal);   // escorrega na superfície
                    de = enc;
                }
                // o trecho do ponto de cima até este nunca cruza uma superfície (raio zero: sem o ponto cego da esfera que já começa encostada)
                for (int it = 0; it < 3; it++)
                {
                    if (!Physics.Linecast(pa, alvo, out var hl, mask, QT)) break;
                    cnK = hl.normal;
                    var resto = alvo - hl.point;
                    alvo = hl.point + hl.normal * Mathf.Min(r, 0.02f) + Vector3.ProjectOnPlane(resto, hl.normal);   // desliza na superfície
                }
                if (Physics.Linecast(pa, alvo, out var hl2, mask, QT)) { alvo = hl2.point + hl2.normal * 0.005f; cnK = hl2.normal; }
                // superfície a menos de "perto" (chão, parede, teto, de qualquer lado): a mais perto dá a normal em que o laço/fita deita;
                // se o centro ficou a menos de r dela, sai para fora
                if (Physics.CheckSphere(alvo, perto + r, mask, QT))
                {
                    float melhor = float.MaxValue; var nPerto = Vector3.zero;
                    for (int d = 0; d < 7; d++)
                    {
                        var dir = d < 6 ? DIRS[d] : (cn[k] != Vector3.zero ? -cn[k] : Vector3.down);
                        if (Physics.Raycast(alvo, dir, out var hq, perto + r, mask, QT) && hq.distance < melhor) { melhor = hq.distance; nPerto = hq.normal; }
                    }
                    if (cnK == Vector3.zero) cnK = nPerto;
                    if (melhor < r && nPerto != Vector3.zero)
                    {
                        var fora = alvo + nPerto * (r - melhor + 0.002f);
                        if (!Physics.Linecast(pa, fora, mask, QT)) alvo = fora;
                    }
                }
                // o trecho volta ao comprimento de repouso (a pele vem do osso de cima com esse comprimento: trecho curto = a fita passa do
                // osso para dentro do que o parou); desliza na superfície em que encostou, ou se afasta dela
                if (comp != null)
                {
                    var d0 = alvo - pa; float len = d0.magnitude; float L = comp[k];
                    if (len > 1e-5f && Mathf.Abs(len - L) > 0.005f)
                    {
                        var nn = cnK != Vector3.zero ? cnK : Vector3.up;
                        var tg = Vector3.ProjectOnPlane(d0, nn); tg = tg.sqrMagnitude > 1e-8f ? tg.normalized : Vector3.zero;
                        var c1 = pa + d0 / len * L;
                        var c2 = pa + (tg + nn * 0.15f).normalized * L;
                        var c3 = pa + (tg * 0.5f + nn).normalized * L;
                        var c4 = pa + nn * L;
                        foreach (var cand in new[] { c1, c2, c3, c4 })
                            if (!Physics.CheckSphere(cand, r * 0.9f, mask, QT) && !Physics.Linecast(pa, cand, mask, QT)) { alvo = cand; break; }
                    }
                }
                if ((alvo - p[k]).sqrMagnitude > 1e-12f) prev[k] = Vector3.Lerp(prev[k] + (alvo - p[k]), alvo, 0.8f);   // atrito
                p[k] = alvo; ok[k] = alvo; cn[k] = cnK;
            }
            return true;
        }
""" + s[i1:]
# pouso: folga da raiz da cauda do modelo
s = rep(s, """                if (emp.sqrMagnitude < 1e-6f) break;
                var novoC = c + emp;""", """                if (emp.sqrMagnitude < 1e-6f) break;
                var novoC = c + emp;""")
s = rep(s, """                n = hn2.normal;
                c = hn2.point + n * (corpoTras + FOLGA_TOQUE);
            }
            return true;
        }
""", """                n = hn2.normal;
                c = hn2.point + n * (corpoTras + FOLGA_TOQUE);
            }
            // a raiz da cauda do modelo (nó/fita presa na ponta da pipa) fica no plano da pipa: sobe o que falta para a espessura dela caber
            var fisR = kiteMesh != null ? PipasModelos.Fisica(kiteMesh.gameObject) : null;
            if (fisR != null) { float faltaRaiz = fisR.FolgaRaiz - (corpoTras + FOLGA_TOQUE); if (faltaRaiz > 0f) c += n * faltaRaiz; }
            return true;
        }
""")
gravar("PipaParede.cs", s, NL)

# ------------------------------------------------------------ CaudaFisica.cs: espessura por osso, comprimentos, FolgaRaiz
s, NL = ler("CaudaFisica.cs")
s = rep(s, """            public float esp; public Vector3 largK = Vector3.right;""",
"""            public float esp; public Vector3 largK = Vector3.right;
            /// <summary>23/11/2026 (T26): raio de colisão de cada ponto (espessura da fita em volta daquele osso + 12 mm) e comprimento de
            /// repouso de cada trecho no mundo.</summary>
            public float[] rcK, comp;""")
s = rep(s, """        class Larguras { public float[] meia, esp; public Vector3[] eixo; }""",
"""        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; }""")
s = rep(s, """                lg = new Larguras { meia = new float[nc], esp = new float[nc], eixo = new Vector3[nc] };
                var offs = new List<Vector3>(); var segs = new List<Vector3>(); var quem = new List<int>();""",
"""                lg = new Larguras { meia = new float[nc], esp = new float[nc], eixo = new Vector3[nc], espK = new float[nc][] };
                for (int c = 0; c < nc; c++) lg.espK[c] = new float[cadeias[c].conjuntos[0].Length];
                var offs = new List<Vector3>(); var segs = new List<Vector3>(); var quem = new List<int>(); var qual = new List<int>();""")
s = rep(s, """                        var w = M.MultiplyPoint3x4(vs[i]); int melhor = -1; float md = float.MaxValue; Vector3 cp = w, sg = Vector3.down;""",
"""                        var w = M.MultiplyPoint3x4(vs[i]); int melhor = -1, mk = 0; float md = float.MaxValue; Vector3 cp = w, sg = Vector3.down;""")
s = rep(s, """                                if (d2 < md) { md = d2; melhor = c; cp = q; sg = ab; }""",
"""                                if (d2 < md) { md = d2; melhor = c; cp = q; sg = ab; mk = t < 0.5f ? k : k + 1; }""")
s = rep(s, """                        offs.Add(w - cp); segs.Add(sg.sqrMagnitude > 1e-10f ? sg.normalized : Vector3.down); quem.Add(melhor);""",
"""                        offs.Add(w - cp); segs.Add(sg.sqrMagnitude > 1e-10f ? sg.normalized : Vector3.down); quem.Add(melhor); qual.Add(mk);""")
s = rep(s, """                    lg.esp[c] = Mathf.Max(lg.esp[c], Mathf.Abs(Vector3.Dot(offs[j], nr.normalized)));""",
"""                    float e1 = Mathf.Abs(Vector3.Dot(offs[j], nr.normalized));
                    lg.esp[c] = Mathf.Max(lg.esp[c], e1);
                    lg.espK[c][qual[j]] = Mathf.Max(lg.espK[c][qual[j]], e1);""")
s = rep(s, """            for (int c = 0; c < nc; c++) { cadeias[c].meia = lg.meia[c]; cadeias[c].esp = lg.esp[c]; cadeias[c].largK = lg.eixo[c]; }""",
"""            for (int c = 0; c < nc; c++)
            {
                var ch = cadeias[c]; int n = ch.p.Length;
                ch.meia = lg.meia[c]; ch.esp = lg.esp[c]; ch.largK = lg.eixo[c];
                ch.rcK = new float[n]; ch.comp = new float[n];
                for (int k = 0; k < n; k++) ch.rcK[k] = Mathf.Max(0.015f, Mathf.Min(lg.espK[c][k], 0.25f) + 0.012f);
            }""")
s = rep(s, """            float rc = Mathf.Max(0.015f, ch.esp + 0.012f);
            ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, ch.meia + 0.02f);   // 23/11/2026 (T26)""",
"""            float rc = Mathf.Max(0.015f, ch.esp + 0.012f);
            float esc = transform.lossyScale.x;
            if (ch.comp == null || ch.comp.Length != n) ch.comp = new float[n];
            for (int k = 1; k < n; k++) ch.comp[k] = ch.L[k] * esc;
            ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, ch.meia + 0.02f, ch.rcK, ch.comp);   // 23/11/2026 (T26)""")
s = rep(s, """        /// <summary>23/11/2026 (T26): a pipa está caída/pousada no chão: a cauda não sobe com o vento (só cai e deita).</summary>
        public bool pousada;""", """        /// <summary>23/11/2026 (T26): a pipa está caída/pousada no chão: a cauda não sobe com o vento (só cai e deita).</summary>
        public bool pousada;
        /// <summary>23/11/2026 (T26): raio de colisão da raiz das cadeias presas na pipa (o nó/fita na ponta): a pipa pousada fica pelo
        /// menos isso acima do chão.</summary>
        public float FolgaRaiz
        {
            get
            {
                Preparar(); float f = 0f;
                foreach (var ch in cadeias) if (ch.pai < 0 && ch.rcK != null && ch.rcK.Length > 1) f = Mathf.Max(f, Mathf.Max(ch.rcK[0], ch.rcK[1]) - 0.012f + 0.005f);
                return f;
            }
        }""")
gravar("CaudaFisica.cs", s, NL)
