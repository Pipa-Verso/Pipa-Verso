# T26 (23/11): cauda dos modelos — folga = meia-largura da fita, medida no próprio modelo (uma vez por malha)
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
p = S + "CaudaFisica.cs"
s = io.open(p, encoding="utf-8").read()
def rep(a, b):
    global s
    n = s.count(a)
    if n != 1: print("FALHOU", n, repr(a[:80])); sys.exit(1)
    s = s.replace(a, b)
rep("""            public readonly Vector3[] planoP = new Vector3[2], planoN = new Vector3[2]; public int planos;""",
"""            public readonly Vector3[] planoP = new Vector3[2], planoN = new Vector3[2]; public int planos;
            /// <summary>23/11/2026 (T26): meia-largura (m) da fita/rabo desta cadeia, medida na malha: a borda da fita, e não só o osso,
            /// fica fora do chão e da parede (a fita deitada de lado entrava 12 cm no chão).</summary>
            public float meia;""")
rep("""            // pai: índice na lista (as cadeias-mãe vêm antes: número menor)""",
"""            MedirLarguras();   // 23/11/2026 (T26)
            // pai: índice na lista (as cadeias-mãe vêm antes: número menor)""")
rep("""                if (ch.p[k].y >= ch.chaoY + 0.02f) continue;
                ch.p[k].y = ch.chaoY + 0.02f;""",
"""                if (ch.p[k].y >= ch.chaoY + 0.02f + ch.meia) continue;
                ch.p[k].y = ch.chaoY + 0.02f + ch.meia;""")
rep("""            ParedeCauda.Empurrar(ch.p, ch.prev, 1, n, ch.planoP, ch.planoN, ch.planos, 0.04f);   // 22/11/2026 (T26)""",
"""            ParedeCauda.Empurrar(ch.p, ch.prev, 1, n, ch.planoP, ch.planoN, ch.planos, 0.02f + ch.meia);   // 22/11/2026 (T26)""")
rep("""        void Reiniciar()
        {""",
"""        static readonly Dictionary<int, float[]> meiasCache = new Dictionary<int, float[]>();

        /// <summary>
        /// 23/11/2026 (T26): meia-largura de cada cadeia = maior distância de um vértice da malha (em repouso, LOD0) ao trecho de osso
        /// mais perto. Calculada uma vez por malha (cache): as pipas iguais reaproveitam.
        /// </summary>
        void MedirLarguras()
        {
            if (peles.Count == 0 || peles[0].Length == 0 || peles[0][0] == null || peles[0][0].sharedMesh == null) return;
            int chave = peles[0][0].sharedMesh.GetInstanceID();
            if (!meiasCache.TryGetValue(chave, out var meias) || meias.Length != cadeias.Count)
            {
                meias = new float[cadeias.Count];
                var tmp = new Mesh(); var vs = new List<Vector3>();
                foreach (var smr in peles[0])
                {
                    if (smr == null) continue;
                    smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = smr.transform.localToWorldMatrix;
                    for (int i = 0; i < vs.Count; i += 2)
                    {
                        var w = M.MultiplyPoint3x4(vs[i]); int melhor = -1; float md = float.MaxValue;
                        for (int c = 0; c < cadeias.Count; c++)
                        {
                            var os = cadeias[c].conjuntos[0];
                            for (int k = 0; k < os.Length - 1; k++)
                            {
                                Vector3 a = os[k].position, ab = os[k + 1].position - a;
                                float t = ab.sqrMagnitude > 1e-10f ? Mathf.Clamp01(Vector3.Dot(w - a, ab) / ab.sqrMagnitude) : 0f;
                                float d2 = (a + ab * t - w).sqrMagnitude;
                                if (d2 < md) { md = d2; melhor = c; }
                            }
                        }
                        if (melhor >= 0) meias[melhor] = Mathf.Max(meias[melhor], Mathf.Sqrt(md));
                    }
                }
                Object.Destroy(tmp);
                for (int c = 0; c < meias.Length; c++) meias[c] = Mathf.Min(meias[c], 0.25f);
                meiasCache[chave] = meias;
            }
            for (int c = 0; c < cadeias.Count; c++) cadeias[c].meia = meias[c];
        }

        void Reiniciar()
        {""")
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("ok CaudaFisica.cs")
