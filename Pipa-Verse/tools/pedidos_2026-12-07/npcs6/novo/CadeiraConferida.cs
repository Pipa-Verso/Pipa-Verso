using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 25/11/2026 (P04 SENTAR, fonte única da cadeira de plástico do Morador). Substitui a conferência por passos (patch 13b/FIX8/FIX16):
    /// ela somava subida, ida à frente, mão e coxa a cada 0,25 s e contava como "dentro" tudo o que ficava EMBAIXO do tampo — o assento
    /// desta cadeira é uma casca aberta (0,219 m² de faces para cima, 0 para baixo), e o teste de cascas acima dava falso positivo em pés e canelas.
    /// Agora:
    ///  • <see cref="Fixar"/>: a cadeira fica UMA vez no tamanho real, na orientação do morador, com a borda da frente do tampo
    ///    <see cref="FRENTE_EM_PE"/> atrás do ponto onde ele fica em pé. Só depende do ponto do morador e da malha da cadeira.
    ///  • <see cref="Resolver"/>: com o corpo na pose sentada, devolve de uma vez o deslocamento do quadril (mundo) que põe o osso do quadril
    ///    no meio do tampo (joelho <see cref="JOELHO_FOLGA"/> à frente da borda) e o vértice mais baixo da pelve/coxas a <see cref="FOLGA"/>
    ///    acima do tampo sob ele; e quanto cada mão/antebraço está abaixo do tampo (o braço sobe isso pelo PesNoChaoNpc.maoSobe).
    /// Tudo medido contra as faces de CIMA do tampo (vale em casca aberta e em sólido fechado).
    /// </summary>
    public static class CadeiraConferida
    {
        /// <summary>m que a pelve/coxa fica acima do tampo (LEI: contato 0…+8 mm).</summary>
        public static float FOLGA = 0.002f;
        /// <summary>m da borda da frente do tampo até o ponto onde o morador fica em pé (calcanhar fora da cadeira).</summary>
        public static float FRENTE_EM_PE = 0.25f;
        /// <summary>m que o joelho fica à frente da borda do tampo (a canela não encosta na borda).</summary>
        public static float JOELHO_FOLGA = 0.10f;
        /// <summary>O osso do quadril fica no máximo isto atrás / à frente do centro do tampo (m).</summary>
        public static float QUADRIL_TRAS_MAX = 0.10f, QUADRIL_FRENTE_MAX = 0.05f;
        /// <summary>Faixa (m) em torno da altura do assento em que uma face de cima é tampo (nunca braço/encosto).</summary>
        public static float FAIXA_TAMPO = 0.04f;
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

            /// <summary>O ponto (x, y, z) está até <paramref name="max"/> ABAIXO de uma face de cima do braço/encosto, na mesma vertical.</summary>
            public bool Apoio(float x, float y, float z, float max)
            {
                for (int t = 0; t < aa.Count; t++)
                {
                    Vector3 a = aa[t], b = ab[t], c = ac[t];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue;
                    float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, l3 = 1f - l1 - l2;
                    if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
                    float f = l1 * a.y + l2 * b.y + l3 * c.y - y; if (f > 0f && f <= max) return true;
                }
                return false;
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

        /// <summary>07/12/2026 (npcs5): quina da frente do tampo (meio da largura, na altura do tampo), no mundo — medida na malha da cadeira (Grade).</summary>
        public static bool BordaFrente(Transform pivot, out Vector3 mundo)
        {
            mundo = default; if (pivot == null) return false;
            var g = GradeDe(pivot); if (g == null || float.IsNaN(g.assento)) return false;
            mundo = pivot.TransformPoint(new Vector3(g.cx, g.assento, g.zFrente)); return true;
        }

        /// <summary>07/12/2026 (npcs5): raio da face de BAIXO da coxa esquerda (m): o quanto a pele da coxa (vértices do osso LeftUpLeg, entre 20 % e
        /// 100 % do comprimento) fica abaixo do eixo quadril→joelho, na direção perpendicular ao eixo que aponta para baixo. Malha assada na pose de agora.</summary>
        public static bool RaioCoxa(Animator an, out float raio)
        {
            raio = float.NaN; if (an == null || !an.isHuman) return false;
            Transform cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            if (cx == null || jx == null) return false;
            Vector3 C = cx.position, K = jx.position; float T = Vector3.Distance(C, K); if (T < 0.05f) return false; var u = (K - C) / T;
            var baixo = Vector3.down - u * Vector3.Dot(Vector3.down, u); if (baixo.sqrMagnitude < 1e-6f) return false; baixo.Normalize();
            if (bake == null) bake = new Mesh();
            float maior = float.NegativeInfinity;
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                BoneWeight[] bw = null; try { bw = smr.sharedMesh.boneWeights; } catch { }
                var bs = smr.bones; if (bw == null || bs == null) continue;
                var coxa = new bool[bs.Length]; bool algum = false;
                for (int i = 0; i < bs.Length; i++) if (bs[i] != null && Osso(bs[i]).Contains("LeftUpLeg")) { coxa[i] = true; algum = true; }
                if (!algum) continue;
                smr.BakeMesh(bake, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;
                for (int i = 0; i < vs.Length && i < bw.Length; i++)
                {
                    int b0 = bw[i].boneIndex0; if (b0 >= coxa.Length || !coxa[b0]) continue;
                    var d = M.MultiplyPoint3x4(vs[i]) - C; float s = Vector3.Dot(d, u); if (s < 0.2f * T || s > T) continue;
                    float r = Vector3.Dot(d, baixo); if (r > maior) maior = r;
                }
            }
            if (float.IsInfinity(maior) || maior <= 0f || maior > 0.25f) return false;
            raio = maior; return true;
        }

        /// <summary>07/12/2026 (npcs5): onde o corpo APOIA no assento: centro (no plano) dos vértices mais baixos da pelve e do começo das coxas
        /// (osso Hips/UpLeg, até 12 cm das juntas do quadril, até 15 mm acima do mais baixo deles) — é sobre ele que fica o peso sentado.
        /// <paramref name="atras"/> = quanto esse centro fica ATRÁS do meio das duas juntas do quadril, ao longo de <paramref name="frente"/> (m).</summary>
        // 07/12/2026 (npcs6, Editor.log do Play: "apoio da pelve -34…-155 mm atrás da quina" — o centro saía À FRENTE das juntas): com a coxa
        // na horizontal os vértices mais baixos do osso UpLeg são os de BAIXO DA COXA, à frente da junta, e puxavam o centro para lá; o avanço
        // até a beira era cortado em −e ≤ 0 e a junta ficava 3–9 cm atrás da quina (coxa podia cair 1–3°). O apoio do peso sentado é a pelve
        // (túberes isquiáticos, atrás/embaixo da junta): só os vértices do osso Hips contam. Sem eles, APOIO_PADRAO × coxa/0,31 m.
        /// <summary>m que o apoio da pelve fica atrás das juntas quando a malha não dá a medida (coxa de 0,31 m; escala pelo comprimento).</summary>
        public static float APOIO_PADRAO = 0.04f;
        public static bool ApoioPelve(Animator an, Vector3 frente, out float atras)
        {
            atras = float.NaN; if (an == null || !an.isHuman) return false;
            Transform ce = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), cd = an.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if (ce == null || cd == null) return false;
            var meio = (ce.position + cd.position) * 0.5f; frente.y = 0f; if (frente.sqrMagnitude < 1e-6f) return false; frente.Normalize();
            if (bake == null) bake = new Mesh();
            var pts = new List<Vector3>(); float menor = float.PositiveInfinity;
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                BoneWeight[] bw = null; try { bw = smr.sharedMesh.boneWeights; } catch { }
                var bs = smr.bones; if (bw == null || bs == null) continue;
                var pel = new bool[bs.Length]; bool algum = false;
                for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; var n = Osso(bs[i]); pel[i] = n == "Hips"; algum |= pel[i]; }   // npcs6: só a pelve
                if (!algum) continue;
                smr.BakeMesh(bake, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;
                for (int i = 0; i < vs.Length && i < bw.Length; i++)
                {
                    int b0 = bw[i].boneIndex0; if (b0 >= pel.Length || !pel[b0]) continue;
                    var w = M.MultiplyPoint3x4(vs[i]); if (new Vector2(w.x - meio.x, w.z - meio.z).magnitude > 0.12f) continue;
                    pts.Add(w); if (w.y < menor) menor = w.y;
                }
            }
            float T = Vector3.Distance(ce.position, an.GetBoneTransform(HumanBodyBones.LeftLowerLeg) is Transform jx ? jx.position : ce.position);
            float padrao = APOIO_PADRAO * Mathf.Clamp(T / 0.31f, 0.5f, 1.6f);
            if (pts.Count < 8) { atras = padrao; return true; }
            Vector3 c = Vector3.zero; int nc = 0;
            foreach (var w in pts) if (w.y <= menor + 0.015f) { c += w; nc++; }
            if (nc == 0) { atras = padrao; return true; }
            c /= nc;
            atras = Vector3.Dot(meio - c, frente);
            if (atras < 0f || atras > 0.12f) atras = padrao;   // fora da anatomia (malha da roupa, pose ainda misturando): a medida padrão
            return true;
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
        /// Põe a cadeira UMA vez: tamanho real, virada como o morador, base no chão dele, borda da frente do tampo
        /// <see cref="FRENTE_EM_PE"/> atrás de <paramref name="pe"/> (onde ele fica em pé). false = malha da cadeira sem leitura.
        /// </summary>
        public static bool Fixar(Objetos.ObjetoPreso cadeira, Vector3 pe, float yaw)
        {
            if (cadeira == null || cadeira.pivot == null) return false;
            var pv = cadeira.pivot; grades.Remove(pv.GetInstanceID());
            pv.localScale = Vector3.one; pv.rotation = Tri.Rot(yaw);
            var g = GradeDe(pv); if (g == null) return false;
            var bordaFrente = pe - Tri.Frente(yaw) * FRENTE_EM_PE;
            // a borda da frente do tampo, no centro da largura, vai para "bordaFrente"
            pv.position += new Vector3(bordaFrente.x, pe.y, bordaFrente.z) - pv.TransformPoint(new Vector3(g.cx, g.lim.min.y, g.zFrente));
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

        /// <summary>Se não for NaN, o Resolver põe a JUNTA do quadril (osso da coxa) a esta distância (m) atrás da borda da frente do tampo, em vez do meio do tampo.</summary>
        public static float BordaD = float.NaN;

        /// <summary>
        /// Medidas do corpo sentado, da malha assada agora (m): <paramref name="hp"/> junta do quadril acima do ponto mais baixo da pelve;
        /// <paramref name="rt"/> quanto a coxa esquerda desce abaixo do osso, no meio dela; <paramref name="hF"/> osso do pé esquerdo acima da sola.
        /// </summary>
        public static bool MedirPerna(Objetos.ObjetoPreso cadeira, out float hp, out float rt, out float hF)
        {
            hp = rt = hF = float.NaN;
            return cadeira != null && MedirPerna(cadeira.raizVisual, out hp, out rt, out hF);
        }

        /// <summary>O mesmo, para qualquer assento (banco): <paramref name="raizVisual"/> é a raiz do avatar visível.</summary>
        public static bool MedirPerna(Transform raizVisual, out float hp, out float rt, out float hF)
        {
            hp = rt = hF = float.NaN;
            if (raizVisual == null) return false;
            Animator an = null; foreach (var x in raizVisual.GetComponentsInParent<Animator>()) if (x.isHuman) { an = x; break; }
            if (an == null) foreach (var x in raizVisual.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }
            if (an == null) return false;
            Transform cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg), px = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (cx == null || jx == null || px == null) return false;
            Vector3 C = cx.position, K = jx.position; float T = Vector3.Distance(C, K); if (T < 0.05f) return false; var u = (K - C) / T;
            float minPel = float.PositiveInfinity, minPe = float.PositiveInfinity, desce = float.NegativeInfinity;
            if (bake == null) bake = new Mesh();
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                BoneWeight[] bw = null; try { bw = smr.sharedMesh.boneWeights; } catch { }
                var bs = smr.bones; if (bw == null || bs == null) continue;
                var reg = new byte[bs.Length];   // 1 pelve, 2 coxa esquerda, 3 pé esquerdo
                for (int i = 0; i < bs.Length; i++)
                {
                    if (bs[i] == null) continue; var n = Osso(bs[i]);
                    if (n.Contains("LeftUpLeg")) reg[i] = 2; else if (n == "Hips" || n.Contains("UpLeg")) reg[i] = 1;
                    else if (n.Contains("LeftFoot") || n.Contains("LeftToe")) reg[i] = 3;
                }
                smr.BakeMesh(bake, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;
                for (int i = 0; i < vs.Length && i < bw.Length; i++)
                {
                    int b0 = bw[i].boneIndex0; if (b0 >= reg.Length || reg[b0] == 0) continue; var w = M.MultiplyPoint3x4(vs[i]);
                    if (reg[b0] == 3) { if (w.y < minPe) minPe = w.y; continue; }
                    if (new Vector2(w.x - C.x, w.z - C.z).magnitude <= 0.12f && w.y < minPel) minPel = w.y;
                    if (reg[b0] != 2) continue;
                    float t = Vector3.Dot(w - C, u) / T; if (t < 0.35f || t > 0.85f) continue;
                    float d = C.y + (K.y - C.y) * t - w.y; if (d > desce) desce = d;
                }
            }
            if (float.IsInfinity(minPel) || float.IsInfinity(minPe) || float.IsInfinity(desce)) return false;
            hp = C.y - minPel; rt = desce; hF = px.position.y - minPe;
            return true;
        }

        /// <summary>Da última medida na malha: vértices de mão/antebraço atravessando o BRAÇO ou o ENCOSTO da cadeira (faces de cima acima do tampo).</summary>
        public static int NoBraco;
        /// <summary>m abaixo de uma face de cima do braço/encosto até onde a mão conta como atravessando a peça.</summary>
        public static float APOIO_MAX = 0.05f;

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
            float zAlvo = float.IsNaN(BordaD) ? Mathf.Clamp(g.zFrente + JOELHO_FOLGA - coxa, g.cz - QUADRIL_TRAS_MAX, g.cz + QUADRIL_FRENTE_MAX)
                        : g.zFrente - BordaD - (pv.InverseTransformPoint(cx.position).z - lh.z);   // pés ao chão: a JUNTA do quadril a BordaD da borda
            var dl = new Vector3(g.cx - lh.x, 0f, zAlvo - lh.z);
            if (!naMalha)
            {
                dl.y = g.assento + QUADRIL_SOBRE_ASSENTO * perna - lh.y;
                delta = pv.TransformVector(dl); return true;
            }
            if (bake == null) bake = new Mesh();
            float falta = float.NegativeInfinity; int pel = 0; var braco = new List<Vector3>(); var lado = new List<int>();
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
                }
                smr.BakeMesh(bake, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;
                for (int i = 0; i < vs.Length && i < bw.Length; i++)
                {
                    int b0 = bw[i].boneIndex0; if (b0 >= reg.Length || reg[b0] == 0) continue;
                    var l = pv.InverseTransformPoint(M.MultiplyPoint3x4(vs[i])) + dl;
                    if (reg[b0] != 1) { braco.Add(l); lado.Add(reg[b0] - 2); continue; }
                    if (!g.Tampo(l.x, l.z, out float topo)) continue;
                    pel++; if (topo - l.y > falta) falta = topo - l.y;
                }
            }
            if (pel == 0) return false;
            pelveMm = -falta * 1000f;
            dl.y = falta + FOLGA;
            if (mao != null)
                for (int i = 0; i < braco.Count; i++)
                {
                    var l = braco[i];
                    if (g.Apoio(l.x, l.y + dl.y, l.z, APOIO_MAX)) NoBraco++;   // atravessando o braço/encosto da cadeira (só conta)
                    if (!g.Tampo(l.x, l.z, out float topo)) continue;
                    float fundo = topo - (l.y + dl.y);
                    if (fundo > -FOLGA && fundo < 0.08f && fundo + FOLGA > mao[lado[i]]) mao[lado[i]] = fundo + FOLGA;   // atravessando o tampo (não a mão pendurada ao lado, bem abaixo)
                }
            delta = pv.TransformVector(dl);
            return true;
        }
    }
}
