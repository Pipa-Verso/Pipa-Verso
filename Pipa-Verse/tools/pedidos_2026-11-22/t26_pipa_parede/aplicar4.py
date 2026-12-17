# T26 (23/11, correção CQ): cauda dos modelos sólida — colisão por ponto (esfera da espessura) contra chão, parede, teto e beiral,
# trecho entre ossos sem atravessar quina, fita deitada na superfície em que encosta, sem vento quando a pipa está pousada.
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
p = S + "CaudaFisica.cs"
s = io.open(p, encoding="utf-8", newline="").read()
NL = "\r\n" if "\r\n" in s else "\n"
s = s.replace("\r\n", "\n")
def rep(a, b):
    global s
    n = s.count(a)
    if n != 1: print("FALHOU", n, repr(a[:90])); sys.exit(1)
    s = s.replace(a, b)

# 1) campos da cadeia
rep("""            public float chaoY = float.NegativeInfinity, chaoT;
            /// <summary>22/11/2026 (T26): até 2 paredes perto da cadeia (ParedeCauda).</summary>
            public readonly Vector3[] planoP = new Vector3[2], planoN = new Vector3[2]; public int planos;
""", """            /// <summary>23/11/2026 (T26): último lugar livre de cada ponto (fora do cenário), normal da superfície em que o ponto encosta
            /// (zero = solto), rotação final de cada osso; perto = a caixa da cadeia toca o cenário (senão nada é procurado).</summary>
            public Vector3[] ok, cn; public Quaternion[] rw; public bool perto;
            /// <summary>23/11/2026 (T26): meia-espessura (m) da fita (na direção perpendicular a ela) e eixo da largura no espaço da pipa.</summary>
            public float esp; public Vector3 largK = Vector3.right;
""")
rep("""        /// <summary>Vento do mundo (a pipa empinada passa o dela); nulo = parado.</summary>
        public Vento vento;
""", """        /// <summary>Vento do mundo (a pipa empinada passa o dela); nulo = parado.</summary>
        public Vento vento;
        /// <summary>23/11/2026 (T26): a pipa está caída/pousada no chão: a cauda não sobe com o vento (só cai e deita).</summary>
        public bool pousada;
""")
# 2) sem vento pousada
rep("""                var w = vento != null ? vento.Amostra(p) : Vector3.zero;""",
    """                var w = vento != null && !pousada ? vento.Amostra(p) : Vector3.zero;   // 23/11/2026 (T26): pousada = sem vento""")
# 3) larguras: meia, espessura e eixo
i0 = s.index("        static readonly Dictionary<int, float[]> meiasCache")
i1 = s.index("        void Reiniciar()")
s = s[:i0] + """        class Larguras { public float[] meia, esp; public Vector3[] eixo; }
        static readonly Dictionary<int, Larguras> largCache = new Dictionary<int, Larguras>();

        /// <summary>
        /// 23/11/2026 (T26): de cada cadeia, medida na malha em repouso (LOD0): meia-largura (maior afastamento de um vértice ao trecho
        /// de osso mais perto), o eixo dessa largura (no espaço da pipa) e a meia-espessura (afastamento na direção perpendicular à
        /// fita). Uma vez por malha (cache): as pipas iguais reaproveitam.
        /// </summary>
        void MedirLarguras()
        {
            if (peles.Count == 0 || peles[0].Length == 0 || peles[0][0] == null || peles[0][0].sharedMesh == null) return;
            int chave = peles[0][0].sharedMesh.GetInstanceID();
            int nc = cadeias.Count;
            if (!largCache.TryGetValue(chave, out var lg) || lg.meia.Length != nc)
            {
                lg = new Larguras { meia = new float[nc], esp = new float[nc], eixo = new Vector3[nc] };
                var offs = new List<Vector3>(); var segs = new List<Vector3>(); var quem = new List<int>();
                var tmp = new Mesh(); var vs = new List<Vector3>();
                foreach (var smr in peles[0])
                {
                    if (smr == null) continue;
                    smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = smr.transform.localToWorldMatrix;
                    for (int i = 0; i < vs.Count; i += 2)
                    {
                        var w = M.MultiplyPoint3x4(vs[i]); int melhor = -1; float md = float.MaxValue; Vector3 cp = w, sg = Vector3.down;
                        for (int c = 0; c < nc; c++)
                        {
                            var os = cadeias[c].conjuntos[0];
                            for (int k = 0; k < os.Length - 1; k++)
                            {
                                Vector3 a = os[k].position, ab = os[k + 1].position - a;
                                float t = ab.sqrMagnitude > 1e-10f ? Mathf.Clamp01(Vector3.Dot(w - a, ab) / ab.sqrMagnitude) : 0f;
                                var q = a + ab * t; float d2 = (q - w).sqrMagnitude;
                                if (d2 < md) { md = d2; melhor = c; cp = q; sg = ab; }
                            }
                        }
                        if (melhor < 0) continue;
                        offs.Add(w - cp); segs.Add(sg.sqrMagnitude > 1e-10f ? sg.normalized : Vector3.down); quem.Add(melhor);
                    }
                }
                Object.Destroy(tmp);
                for (int j = 0; j < offs.Count; j++)
                {
                    int c = quem[j]; float m = offs[j].magnitude;
                    if (m > lg.meia[c]) { lg.meia[c] = m; lg.eixo[c] = offs[j] / m; }
                }
                for (int j = 0; j < offs.Count; j++)
                {
                    int c = quem[j]; var nr = Vector3.Cross(segs[j], lg.eixo[c]);
                    if (nr.sqrMagnitude < 1e-6f) continue;
                    lg.esp[c] = Mathf.Max(lg.esp[c], Mathf.Abs(Vector3.Dot(offs[j], nr.normalized)));
                }
                for (int c = 0; c < nc; c++)
                {
                    lg.meia[c] = Mathf.Min(lg.meia[c], 0.25f); lg.esp[c] = Mathf.Min(lg.esp[c], lg.meia[c]);
                    var e = transform.InverseTransformDirection(lg.eixo[c]);
                    lg.eixo[c] = e.sqrMagnitude > 1e-8f ? e.normalized : Vector3.right;
                }
                largCache[chave] = lg;
            }
            for (int c = 0; c < nc; c++) { cadeias[c].meia = lg.meia[c]; cadeias[c].esp = lg.esp[c]; cadeias[c].largK = lg.eixo[c]; }
        }

""" + s[i1:]
# 4) Reiniciar: lugares livres
rep("""                for (int k = 0; k < ch.p.Length; k++) { ch.p[k] = transform.TransformPoint(ch.rest[k]); ch.prev[k] = ch.p[k]; }""",
    """            {
                int n = ch.p.Length;
                if (ch.ok == null) { ch.ok = new Vector3[n]; ch.cn = new Vector3[n]; ch.rw = new Quaternion[n]; }
                for (int k = 0; k < n; k++) { ch.p[k] = transform.TransformPoint(ch.rest[k]); ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; ch.cn[k] = Vector3.zero; }
            }""")
# 5) Chao -> colisão sólida
i0 = s.index("        void Chao(Cadeia ch, float dt)")
i1 = s.index("        void Aplicar(Cadeia ch)")
s = s[:i0] + """        /// <summary>
        /// 23/11/2026 (T26, Eduardo: "objetos são sólidos, nada entra em nada"): cada ponto da cadeia é uma esfera da espessura da fita
        /// que vai do último lugar livre até o novo e para na superfície (chão, parede, teto, beiral, laje — qualquer lado), escorregando
        /// nela; o trecho do osso de cima até ele não atravessa quina. Antes era um só chão (raio da ponta) e 2 planos de parede: a fita
        /// subia com o vento por baixo dos beirais e entrava no chão longe da ponta. Pipa no céu, longe de tudo: 1 CheckBox e mais nada.
        /// </summary>
        void Chao(Cadeia ch, float dt)
        {
            int n = ch.p.Length;
            if (ch.ok == null) { ch.ok = new Vector3[n]; ch.cn = new Vector3[n]; ch.rw = new Quaternion[n]; for (int k = 0; k < n; k++) ch.ok[k] = ch.p[k]; }
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float rc = Mathf.Max(0.015f, ch.esp + 0.012f);
            var b = new Bounds(ch.p[0], Vector3.zero);
            for (int k = 1; k < n; k++) { b.Encapsulate(ch.p[k]); b.Encapsulate(ch.ok[k]); }
            b.Expand(2f * (ch.meia + 0.06f));
            ch.perto = Physics.CheckBox(b.center, b.extents, Quaternion.identity, mask, QT);
            if (!ch.perto) { for (int k = 0; k < n; k++) { ch.ok[k] = ch.p[k]; ch.cn[k] = Vector3.zero; } return; }
            ch.ok[0] = ch.p[0];
            for (int k = 1; k < n; k++)
            {
                var de = ch.ok[k];
                if (Physics.CheckSphere(de, rc * 0.9f, mask, QT)) de = ch.p[k - 1];   // o lugar livre ficou dentro: parte do ponto de cima
                var alvo = ch.p[k]; var cnK = Vector3.zero;
                for (int it = 0; it < 3; it++)
                {
                    var mv = alvo - de; float len = mv.magnitude; if (len < 1e-5f) break;
                    mv /= len;
                    if (!Physics.SphereCast(de, rc, mv, out var h, len, mask, QT)) break;
                    var enc = de + mv * Mathf.Max(0f, h.distance - 0.002f);
                    cnK = h.normal;
                    alvo = it == 2 ? enc : enc + Vector3.ProjectOnPlane(alvo - enc, h.normal);   // escorrega na superfície
                    de = enc;
                }
                // o trecho do osso de cima até este não passa por dentro de uma quina (beiral, mureta, degrau)
                var sgm = alvo - ch.p[k - 1]; float sl = sgm.magnitude;
                if (sl > 1e-4f && Physics.SphereCast(ch.p[k - 1], rc * 0.5f, sgm / sl, out var hs, sl, mask, QT))
                {
                    var t = Vector3.ProjectOnPlane(sgm, hs.normal);
                    var novo = t.sqrMagnitude > 1e-8f ? ch.p[k - 1] + t.normalized * sl : ch.p[k - 1] + hs.normal * sl;
                    if (!Physics.CheckSphere(novo, rc * 0.9f, mask, QT) && !Physics.SphereCast(ch.p[k - 1], rc * 0.5f, (novo - ch.p[k - 1]).normalized, out _, sl, mask, QT))
                    { alvo = novo; cnK = hs.normal; }
                }
                // perto da superfície em que já encostava (até a meia-largura) ou do chão: continua deitada nela
                if (cnK == Vector3.zero && ch.cn[k] != Vector3.zero && Physics.Raycast(alvo, -ch.cn[k], out var hp, ch.meia + 0.05f, mask, QT)) cnK = hp.normal;
                if (cnK == Vector3.zero && Physics.Raycast(alvo, Vector3.down, out var hd, ch.meia + 0.02f, mask, QT)) cnK = hd.normal;
                if ((alvo - ch.p[k]).sqrMagnitude > 1e-12f) ch.prev[k] = Vector3.Lerp(ch.prev[k] + (alvo - ch.p[k]), alvo, 0.8f);   // atrito
                ch.p[k] = alvo; ch.ok[k] = alvo; ch.cn[k] = cnK;
            }
        }

""" + s[i1:]
# 6) Aplicar: fita deitada na superfície
rep("""            int n = ch.p.Length; var rot = transform.rotation;
            for (int s = 0; s < ch.conjuntos.Count; s++)
            {
                if (s < desenhado.Length && !desenhado[s]) continue;   // LOD fora da tela: ossos ficam (ele não aparece)
                var ossos = ch.conjuntos[s];
                for (int k = 0; k < n; k++)
                {
                    var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];
                    var restW = rot * ch.restDir[k];
                    var q = dir.sqrMagnitude > 1e-10f && restW.sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(restW, dir) : Quaternion.identity;
                    ossos[k].SetPositionAndRotation(ch.p[k], q * (rot * ch.restRot[k]));
                }
            }""",
"""            int n = ch.p.Length; var rot = transform.rotation;
            if (ch.rw == null || ch.rw.Length != n) ch.rw = new Quaternion[n];
            int mask = Tri.MascaraCenario;
            for (int k = 0; k < n; k++)
            {
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];
                var restW = rot * ch.restDir[k];
                var q = dir.sqrMagnitude > 1e-10f && restW.sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(restW, dir) : Quaternion.identity;
                var R = q * (rot * ch.restRot[k]);
                // 23/11/2026 (T26): encostada (ou com a borda da fita a menos da meia-largura de algo), a fita gira no próprio eixo e deita
                // na superfície — de lado, a borda entrava no chão/parede
                if (ch.perto && ch.cn != null && k > 0 && dir.sqrMagnitude > 1e-10f)
                {
                    var wW = q * (rot * ch.largK); var nS = ch.cn[k];
                    if (nS == Vector3.zero && ch.meia > ch.esp + 0.01f)
                    {
                        if (Physics.Raycast(ch.p[k], wW, out var hw, ch.meia + 0.01f, mask, QueryTriggerInteraction.Ignore)) nS = hw.normal;
                        else if (Physics.Raycast(ch.p[k], -wW, out hw, ch.meia + 0.01f, mask, QueryTriggerInteraction.Ignore)) nS = hw.normal;
                    }
                    if (nS != Vector3.zero)
                    {
                        var dN = dir.normalized; var alvoW = Vector3.Cross(nS, dN); var wP = Vector3.ProjectOnPlane(wW, dN);
                        if (alvoW.sqrMagnitude > 1e-4f && wP.sqrMagnitude > 1e-6f)
                        {
                            if (Vector3.Dot(wP, alvoW) < 0f) alvoW = -alvoW;
                            R = Quaternion.FromToRotation(wP.normalized, alvoW.normalized) * R;
                            ch.cn[k] = nS;
                        }
                    }
                }
                ch.rw[k] = R;
            }
            for (int s = 0; s < ch.conjuntos.Count; s++)
            {
                if (s < desenhado.Length && !desenhado[s]) continue;   // LOD fora da tela: ossos ficam (ele não aparece)
                var ossos = ch.conjuntos[s];
                for (int k = 0; k < n; k++) ossos[k].SetPositionAndRotation(ch.p[k], ch.rw[k]);
            }""")
if NL == "\r\n": s = s.replace("\n", "\r\n")
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("ok CaudaFisica.cs")
