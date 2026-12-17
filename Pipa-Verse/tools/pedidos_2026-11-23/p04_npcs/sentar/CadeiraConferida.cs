using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 25/11/2026 (P04 SENTAR, fonte única da cadeira de plástico do Morador). Substitui a conferência por passos (patch 13b/FIX8/FIX16):
    /// ela somava subida, ida à frente, mão e coxa a cada 0,25 s e contava como "dentro" tudo o que ficava EMBAIXO do tampo — o assento
    /// desta cadeira é uma casca aberta (0,219 m² de faces para cima, 0 para baixo), e o teste de cascas acima dava falso positivo em pés e canelas.
    /// Agora:
    ///  • <see cref="FixarNoCorpo"/>: a cadeira fica UMA vez no tamanho real, na orientação do morador, embaixo do corpo já sentado
    ///    (o quadril não viaja no plano ao sentar/levantar).
    ///  • <see cref="Resolver"/>: com o corpo na pose sentada, devolve de uma vez o deslocamento do quadril (mundo) que põe o osso do quadril
    ///    no meio do tampo (joelho <see cref="JOELHO_FOLGA"/> à frente da borda) e o vértice mais baixo da pelve/coxas a <see cref="FOLGA"/>
    ///    acima do tampo sob ele; e quanto cada mão/antebraço está abaixo do tampo (o braço sobe isso pelo PesNoChaoNpc.maoSobe).
    /// Tudo medido contra as faces de CIMA do tampo (vale em casca aberta e em sólido fechado).
    /// </summary>
    public static class CadeiraConferida
    {
        /// <summary>m que a pelve/coxa fica acima do tampo (LEI: contato 0…+8 mm).</summary>
        public static float FOLGA = 0.002f;
        /// <summary>m que o joelho fica à frente da borda do tampo (a canela não encosta na borda).</summary>
        public static float JOELHO_FOLGA = 0.10f;
        /// <summary>O osso do quadril fica no máximo isto atrás / à frente do centro do tampo (m).</summary>
        public static float QUADRIL_TRAS_MAX = 0.10f, QUADRIL_FRENTE_MAX = 0.05f;
        /// <summary>Faixa (m) em torno da altura do assento em que uma face de cima é tampo (nunca braço/encosto).</summary>
        public static float FAIXA_TAMPO = 0.04f;
        /// <summary>m abaixo de uma face de cima do braço/encosto até onde a mão conta como atravessando a peça (acima disso ela está só embaixo do braço).</summary>
        public static float APOIO_MAX = 0.05f;
        /// <summary>Da última medida na malha: vértices de mão/antebraço atravessando o braço ou o encosto da cadeira.</summary>
        public static int NoBraco;
        /// <summary>Antes da medida na malha: osso do quadril a esta fração da perna acima do tampo.</summary>
        public static float QUADRIL_SOBRE_ASSENTO = 0.083f;

        class Grade
        {
            readonly List<Vector3> ta = new List<Vector3>(), tb = new List<Vector3>(), tc = new List<Vector3>();
            List<int>[] cel; float x0, z0, passo = 0.02f; int nx, nz; public Bounds lim;
            /// <summary>Tampo (espaço do pivô): altura, centro (área), borda da frente (+Z) e de trás.</summary>
            public float assento = float.NaN, cx, cz, zFrente, zTras;

            public static Grade Montar(Transform pivot)
            {
                var g = new Grade(); bool prim = true; var paraPivo = pivot.worldToLocalMatrix; var area = new List<float>();
                foreach (var mf in pivot.GetComponentsInChildren<MeshFilter>())
                {
                    var m = mf.sharedMesh; if (m == null || !m.isReadable) continue;
                    var M = paraPivo * mf.transform.localToWorldMatrix; var vs = m.vertices;
                    for (int sm = 0; sm < m.subMeshCount; sm++)
                    {
                        if (m.GetTopology(sm) != MeshTopology.Triangles) continue;
                        var tr = m.GetTriangles(sm);
                        for (int i = 0; i + 2 < tr.Length; i += 3)
                        {
                            Vector3 a = M.MultiplyPoint3x4(vs[tr[i]]), b = M.MultiplyPoint3x4(vs[tr[i + 1]]), c = M.MultiplyPoint3x4(vs[tr[i + 2]]);
                            if (prim) { g.lim = new Bounds(a, Vector3.zero); prim = false; }
                            g.lim.Encapsulate(a); g.lim.Encapsulate(b); g.lim.Encapsulate(c);
                            // só as faces horizontais (para cima OU para baixo: casca de um lado só pode vir com a normal invertida)
                            var n = Vector3.Cross(b - a, c - a); float nm = n.magnitude; if (nm < 1e-10f || Mathf.Abs(n.y) < 0.7f * nm) continue;
                            g.ta.Add(a); g.tb.Add(b); g.tc.Add(c); area.Add(0.5f * nm);
                        }
                    }
                }
                if (g.ta.Count == 0) return null;
                // assento: a faixa de 1 cm com MAIS área horizontal entre 35 % e 55 % da altura
                var hist = new Dictionary<int, float>(); float h = g.lim.size.y;
                for (int t = 0; t < g.ta.Count; t++)
                {
                    float cy = (g.ta[t].y + g.tb[t].y + g.tc[t].y) / 3f - g.lim.min.y; if (cy < 0.35f * h || cy > 0.55f * h) continue;
                    int faixa = Mathf.RoundToInt(cy / 0.01f); hist.TryGetValue(faixa, out float ar); hist[faixa] = ar + area[t];
                }
                int melhor = int.MinValue; float am = -1f; foreach (var kv in hist) if (kv.Value > am || (kv.Value == am && kv.Key > melhor)) { am = kv.Value; melhor = kv.Key; }
                if (melhor == int.MinValue) return null;
                g.assento = g.lim.min.y + melhor * 0.01f;
                // fica só o tampo; centro pela área, bordas pelos vértices
                var a2 = new List<Vector3>(); var b2 = new List<Vector3>(); var c2 = new List<Vector3>();
                float sx = 0f, sz = 0f, sa = 0f; g.zFrente = float.NegativeInfinity; g.zTras = float.PositiveInfinity;
                for (int t = 0; t < g.ta.Count; t++)
                {
                    float cy = (g.ta[t].y + g.tb[t].y + g.tc[t].y) / 3f; if (Mathf.Abs(cy - g.assento) > FAIXA_TAMPO) continue;
                    a2.Add(g.ta[t]); b2.Add(g.tb[t]); c2.Add(g.tc[t]);
                    sx += area[t] * (g.ta[t].x + g.tb[t].x + g.tc[t].x) / 3f; sz += area[t] * (g.ta[t].z + g.tb[t].z + g.tc[t].z) / 3f; sa += area[t];
                    g.zFrente = Mathf.Max(g.zFrente, Mathf.Max(g.ta[t].z, Mathf.Max(g.tb[t].z, g.tc[t].z)));
                    g.zTras = Mathf.Min(g.zTras, Mathf.Min(g.ta[t].z, Mathf.Min(g.tb[t].z, g.tc[t].z)));
                }
                if (sa <= 0f) return null;
                // braço e encosto: as faces horizontais ACIMA da faixa do tampo (poucas dezenas; consulta direta, sem grade)
                for (int t = 0; t < g.ta.Count; t++)
                {
                    float cy = (g.ta[t].y + g.tb[t].y + g.tc[t].y) / 3f; if (cy - g.assento <= FAIXA_TAMPO) continue;
                    g.aa.Add(g.ta[t]); g.ab.Add(g.tb[t]); g.ac.Add(g.tc[t]);
                }
                g.ta.Clear(); g.ta.AddRange(a2); g.tb.Clear(); g.tb.AddRange(b2); g.tc.Clear(); g.tc.AddRange(c2);
                g.cx = sx / sa; g.cz = sz / sa;
                g.x0 = g.lim.min.x; g.z0 = g.lim.min.z; g.nx = Mathf.CeilToInt(g.lim.size.x / g.passo) + 1; g.nz = Mathf.CeilToInt(g.lim.size.z / g.passo) + 1;
                g.cel = new List<int>[g.nx * g.nz];
                for (int t = 0; t < g.ta.Count; t++)
                {
                    float mnx = Mathf.Min(g.ta[t].x, Mathf.Min(g.tb[t].x, g.tc[t].x)), mxx = Mathf.Max(g.ta[t].x, Mathf.Max(g.tb[t].x, g.tc[t].x));
                    float mnz = Mathf.Min(g.ta[t].z, Mathf.Min(g.tb[t].z, g.tc[t].z)), mxz = Mathf.Max(g.ta[t].z, Mathf.Max(g.tb[t].z, g.tc[t].z));
                    int i0 = Mathf.Clamp((int)((mnx - g.x0) / g.passo), 0, g.nx - 1), i1 = Mathf.Clamp((int)((mxx - g.x0) / g.passo), 0, g.nx - 1);
                    int k0 = Mathf.Clamp((int)((mnz - g.z0) / g.passo), 0, g.nz - 1), k1 = Mathf.Clamp((int)((mxz - g.z0) / g.passo), 0, g.nz - 1);
                    for (int i = i0; i <= i1; i++) for (int k = k0; k <= k1; k++) { int id = k * g.nx + i; if (g.cel[id] == null) g.cel[id] = new List<int>(); g.cel[id].Add(t); }
                }
                return g;
            }

            readonly List<Vector3> aa = new List<Vector3>(), ab = new List<Vector3>(), ac = new List<Vector3>();

            /// <summary>Quanto (m) o ponto (x, y, z) está ABAIXO de uma face de cima do braço/encosto na mesma vertical, até <paramref name="max"/>; false se não está.</summary>
            public bool Apoio(float x, float y, float z, float max, out float fundo)
            {
                fundo = 0f;
                for (int t = 0; t < aa.Count; t++)
                {
                    Vector3 a = aa[t], b = ab[t], c = ac[t];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue;
                    float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, l3 = 1f - l1 - l2;
                    if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
                    float f = l1 * a.y + l2 * b.y + l3 * c.y - y; if (f > fundo && f <= max) fundo = f;
                }
                return fundo > 0f;
            }

            /// <summary>Altura do tampo (a mais alta) na vertical de (x, z), no espaço do pivô; false fora do tampo.</summary>
            public bool Tampo(float x, float z, out float topo)
            {
                topo = float.NegativeInfinity;
                int i = (int)((x - x0) / passo), k = (int)((z - z0) / passo);
                if (x < x0 || z < z0 || i >= nx || k >= nz) return false;
                var l = cel[k * nx + i]; if (l == null) return false;
                foreach (int t in l)
                {
                    Vector3 a = ta[t], b = tb[t], c = tc[t];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue;
                    float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, l3 = 1f - l1 - l2;
                    if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
                    float yc = l1 * a.y + l2 * b.y + l3 * c.y; if (yc > topo) topo = yc;
                }
                return !float.IsNegativeInfinity(topo);
            }
        }

        // a cadeira não muda depois de fixada: uma grade por pivô
        static readonly Dictionary<int, Grade> grades = new Dictionary<int, Grade>();
        static Grade GradeDe(Transform pivot)
        {
            int id = pivot.GetInstanceID();
            if (!grades.TryGetValue(id, out var g)) { g = Grade.Montar(pivot); grades[id] = g; }
            return g;
        }

        /// <summary>
        /// Põe a cadeira UMA vez, no tamanho real e virada como o morador, EMBAIXO do corpo já sentado: o osso do quadril (sem o
        /// <paramref name="desconto"/> já aplicado pelo PesNoChaoNpc) fica no meio da largura do tampo, com o joelho <see cref="JOELHO_FOLGA"/>
        /// à frente da borda. Assim o quadril não viaja no plano ao sentar/levantar (25/11, Play 5: com a cadeira posta atrás de quem fica em
        /// pé, o quadril ia 43–53 cm para trás, o pé apoiado deslizava até 35 cm e a canela cruzava a borda do tampo na descida).
        /// false = malha sem leitura, corpo sem ossos ou ainda de pé (coxa a menos de 60° da vertical).
        /// </summary>
        public static bool FixarNoCorpo(Objetos.ObjetoPreso cadeira, float yaw, float chaoY, Vector3 desconto)
        {
            if (cadeira == null || cadeira.pivot == null || cadeira.raizVisual == null) return false;
            Animator an = null; foreach (var x in cadeira.raizVisual.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }
            if (an == null) return false;
            Transform hips = an.GetBoneTransform(HumanBodyBones.Hips), cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            if (hips == null || cx == null || jx == null || Vector3.Angle(jx.position - cx.position, Vector3.down) < 60f) return false;
            var pv = cadeira.pivot; grades.Remove(pv.GetInstanceID());
            pv.localScale = Vector3.one; pv.rotation = Tri.Rot(yaw);
            var g = GradeDe(pv); if (g == null) return false;
            float coxa = Vector3.Distance(cx.position, jx.position);
            float zAlvo = Mathf.Clamp(g.zFrente + JOELHO_FOLGA - coxa, g.cz - QUADRIL_TRAS_MAX, g.cz + QUADRIL_FRENTE_MAX);
            var h = hips.position - desconto;
            pv.position += new Vector3(h.x, chaoY, h.z) - pv.TransformPoint(new Vector3(g.cx, g.lim.min.y, zAlvo));
            cadeira.fixa = true; cadeira.medidaNoVisual = true; cadeira.amostra = null; cadeira.elevacao = 0f;
            cadeira.topoAssento = g.assento - g.lim.min.y;
            return true;
        }

        static readonly Dictionary<int, Animator> corpos = new Dictionary<int, Animator>();
        /// <summary>Ângulo (°) da coxa esquerda do corpo visível com a vertical: ~25 de pé, ~90 sentado. NaN sem corpo visível.</summary>
        public static float CoxaGraus(Objetos.ObjetoPreso cadeira)
        {
            if (cadeira == null || cadeira.raizVisual == null) return float.NaN;
            int id = cadeira.raizVisual.GetInstanceID();
            if (!corpos.TryGetValue(id, out var an) || an == null)
            {
                an = null; foreach (var x in cadeira.raizVisual.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }
                if (an == null) return float.NaN;
                corpos[id] = an;
            }
            Transform cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            return cx == null || jx == null ? float.NaN : Vector3.Angle(jx.position - cx.position, Vector3.down);
        }

        /// <summary>Da última medida na malha (<see cref="Resolver"/>): y (mundo) do vértice mais baixo dos pés já com o deslocamento, e o centro dos pés. NaN sem pés.</summary>
        public static float SolaY = float.NaN; public static Vector3 SolaCentro;

        static Mesh bake;
        static string Osso(Transform t) { var n = t.name; return n.EndsWith("Bind") ? n.Substring(0, n.Length - 4) : n; }

        /// <summary>
        /// Deslocamento (mundo) que falta ao quadril do corpo visível, como ele está AGORA nos ossos, para sentar no tampo.
        /// <paramref name="naMalha"/> false = só pelos ossos (provisório, sem assar a malha). <paramref name="mao"/>: m que cada braço
        /// (0 esq., 1 dir.) ainda tem de subir para a mão/antebraço sair do tampo (0 = fora). <paramref name="pelveMm"/>: pelve → tampo
        /// medida agora (mm, antes do deslocamento); <paramref name="coxaGraus"/>: ângulo da coxa com a vertical (90 = sentado, ~25 = em pé).
        /// </summary>
        public static bool Resolver(Objetos.ObjetoPreso cadeira, bool naMalha, out Vector3 delta, float[] mao, out float pelveMm, out float coxaGraus)
        {
            delta = Vector3.zero; pelveMm = float.NaN; coxaGraus = float.NaN; if (mao != null) mao[0] = mao[1] = 0f; NoBraco = 0;
            if (cadeira == null || cadeira.pivot == null || cadeira.raizVisual == null) return false;
            var pv = cadeira.pivot; var g = GradeDe(pv); if (g == null) return false;
            Animator an = null; foreach (var x in cadeira.raizVisual.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }
            if (an == null) return false;
            Transform hips = an.GetBoneTransform(HumanBodyBones.Hips), cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
                      jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg), px = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (hips == null || cx == null || jx == null || px == null) return false;
            float coxa = Vector3.Distance(cx.position, jx.position), perna = coxa + Vector3.Distance(jx.position, px.position);
            coxaGraus = Vector3.Angle(jx.position - cx.position, Vector3.down);
            // XZ: osso do quadril no meio da largura; joelho JOELHO_FOLGA à frente da borda, sem sair do meio do tampo
            var lh = pv.InverseTransformPoint(hips.position);
            float zAlvo = Mathf.Clamp(g.zFrente + JOELHO_FOLGA - coxa, g.cz - QUADRIL_TRAS_MAX, g.cz + QUADRIL_FRENTE_MAX);
            var dl = new Vector3(g.cx - lh.x, 0f, zAlvo - lh.z);
            if (!naMalha)
            {
                dl.y = g.assento + QUADRIL_SOBRE_ASSENTO * perna - lh.y;
                delta = pv.TransformVector(dl); return true;
            }
            if (bake == null) bake = new Mesh();
            float falta = float.NegativeInfinity; int pel = 0; var braco = new List<Vector3>(); var lado = new List<int>();
            float solaY = float.PositiveInfinity; Vector3 somaPe = Vector3.zero; int nPe = 0;
            foreach (var smr in cadeira.raizVisual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                BoneWeight[] bw = null; try { bw = smr.sharedMesh.boneWeights; } catch { }
                var bs = smr.bones; if (bw == null || bs == null) continue;
                var reg = new byte[bs.Length];   // 1 pelve/coxa, 2 braço esq., 3 braço dir.
                for (int i = 0; i < bs.Length; i++)
                {
                    if (bs[i] == null) continue; var n = Osso(bs[i]);
                    if (n == "Hips" || n.Contains("UpLeg")) reg[i] = 1;
                    else if (n.Contains("Hand") || n.Contains("ForeArm")) reg[i] = (byte)(n.StartsWith("Left") ? 2 : 3);
                    else if (n.Contains("Foot") || n.Contains("Toe")) reg[i] = 4;   // pés: para o apoio de pés
                }
                smr.BakeMesh(bake, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;
                for (int i = 0; i < vs.Length && i < bw.Length; i++)
                {
                    int b0 = bw[i].boneIndex0; if (b0 >= reg.Length || reg[b0] == 0) continue;
                    var l = pv.InverseTransformPoint(M.MultiplyPoint3x4(vs[i])) + dl;
                    if (reg[b0] == 4) { var wp = M.MultiplyPoint3x4(vs[i]); if (wp.y < solaY) solaY = wp.y; somaPe += wp; nPe++; continue; }
                    if (reg[b0] != 1) { braco.Add(l); lado.Add(reg[b0] - 2); continue; }
                    if (!g.Tampo(l.x, l.z, out float topo)) continue;
                    pel++; if (topo - l.y > falta) falta = topo - l.y;
                }
            }
            if (pel == 0) return false;
            pelveMm = -falta * 1000f;
            dl.y = falta + FOLGA;
            // sola dos pés (mundo) como fica DEPOIS do deslocamento, e o centro deles: para o apoio de pés do Morador
            var dw = pv.TransformVector(dl);
            SolaY = nPe > 0 ? solaY + dw.y : float.NaN; SolaCentro = nPe > 0 ? somaPe / nPe + dw : Vector3.zero;
            if (mao != null)
                for (int i = 0; i < braco.Count; i++)
                {
                    var l = braco[i];
                    // braço/encosto da cadeira: mão ou antebraço até APOIO_MAX abaixo de uma face de cima está atravessando a peça (só conta;
                    // quem afasta o braço é o Morador, fechando o cotovelo — as mãos ficam sobre as coxas)
                    if (g.Apoio(l.x, l.y + dl.y, l.z, APOIO_MAX, out _)) NoBraco++;
                    if (!g.Tampo(l.x, l.z, out float topo)) continue;
                    float fundo = topo - (l.y + dl.y);
                    if (fundo > -FOLGA && fundo < 0.08f && fundo + FOLGA > mao[lado[i]]) mao[lado[i]] = fundo + FOLGA;   // atravessando o tampo (não a mão pendurada ao lado, bem abaixo)
                }
            delta = pv.TransformVector(dl);
            return true;
        }
    }
}
