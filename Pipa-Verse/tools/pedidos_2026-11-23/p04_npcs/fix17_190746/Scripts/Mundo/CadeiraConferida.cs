using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 25/11/2026 (P04 patch 13b, cadeira de plástico do Morador): depois da medida da cadeira (Objetos.MedirCadeira), confere o corpo
    /// assado DE VERDADE (com elevação, ajuste dos pés e tudo aplicado) contra a malha da cadeira já colocada: a pelve (vértices dos ossos
    /// Hips/UpLeg a ≤ 12 cm do osso do quadril) contra o TAMPO do assento (a superfície de cima na altura do assento, nunca braço/encosto)
    /// e os vértices do corpo inteiro dentro da cadeira. Devolve quanto o corpo tem de subir (pelve a 0…+8 mm do tampo) e se tem de ir
    /// para a frente (pelve fora do tampo, ou pelve certa e canela/braço dentro). Medido fora do Unity nos 11 despejos da V5e
    /// (bancos/repro_13b.py): 5/5 corpos com 0 vértices dentro e pelve +1 mm movendo o NPC 0–20 cm para a frente e subindo 2–14 cm.
    /// </summary>
    public static class CadeiraConferida
    {
        /// <summary>Passo (m) da ida à frente por conferência.</summary>
        public const float PASSO_FRENTE = 0.05f;
        /// <summary>Contato da LEI: a pelve fica a 0…CONTATO_MAX acima do tampo.</summary>
        public const float CONTATO_MAX = 0.008f;

        class Grade
        {
            readonly List<Vector3> ta = new List<Vector3>(), tb = new List<Vector3>(), tc = new List<Vector3>(); readonly List<float> sinal = new List<float>();
            List<int>[] cel; float x0, z0, passo = 0.02f; int nx, nz; public Bounds lim; public float assento = float.NaN;

            public static Grade Montar(Transform pivot)
            {
                var g = new Grade(); bool prim = true; double vol = 0; var paraPivo = pivot.worldToLocalMatrix;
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
                            var n = Vector3.Cross(b - a, c - a); vol += Vector3.Dot(a, Vector3.Cross(b, c));
                            if (prim) { g.lim = new Bounds(a, Vector3.zero); prim = false; }
                            g.lim.Encapsulate(a); g.lim.Encapsulate(b); g.lim.Encapsulate(c);
                            if (Mathf.Abs(n.y) < 1e-10f) continue;
                            g.ta.Add(a); g.tb.Add(b); g.tc.Add(c); g.sinal.Add(Mathf.Sign(n.y));
                        }
                    }
                }
                if (g.ta.Count == 0) return null;
                if (vol < 0) for (int i = 0; i < g.sinal.Count; i++) g.sinal[i] = -g.sinal[i];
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
                // assento: a faixa de faces para cima com MAIS ÁREA entre 35 % e 55 % da altura (nunca braço/encosto) — igual ao juiz/repro
                var hist = new Dictionary<int, float>(); float h = g.lim.size.y;
                for (int t = 0; t < g.ta.Count; t++)
                {
                    if (g.sinal[t] <= 0f) continue;
                    var n = Vector3.Cross(g.tb[t] - g.ta[t], g.tc[t] - g.ta[t]); if (Mathf.Abs(n.y) < 0.7f * n.magnitude) continue;
                    float cy = (g.ta[t].y + g.tb[t].y + g.tc[t].y) / 3f - g.lim.min.y; if (cy < 0.35f * h || cy > 0.55f * h) continue;
                    int faixa = Mathf.RoundToInt(cy / 0.01f); hist.TryGetValue(faixa, out float ar); hist[faixa] = ar + 0.5f * n.magnitude;
                }
                int melhor = int.MinValue; float am = -1f; foreach (var kv in hist) if (kv.Value > am) { am = kv.Value; melhor = kv.Key; }
                if (melhor != int.MinValue) g.assento = g.lim.min.y + melhor * 0.01f;
                return g;
            }

            public void Consultar(float x, float z, float y, out int voltas, out float abaixo)
            {
                voltas = 0; abaixo = float.NegativeInfinity;
                int i = (int)((x - x0) / passo), k = (int)((z - z0) / passo);
                if (x < x0 || z < z0 || i >= nx || k >= nz) return;
                var l = cel[k * nx + i]; if (l == null) return;
                float s = 0f;
                foreach (int t in l)
                {
                    Vector3 a = ta[t], b = tb[t], c = tc[t];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue;
                    float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, l3 = 1f - l1 - l2;
                    if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
                    float yc = l1 * a.y + l2 * b.y + l3 * c.y;
                    if (yc > y) s += sinal[t]; else if (sinal[t] > 0f && yc > abaixo) abaixo = yc;
                }
                voltas = Mathf.RoundToInt(s);
            }
        }

        static Mesh bake;

        /// <summary>
        /// Confere a cadeira <paramref name="cadeira"/> contra o corpo visível agora. <paramref name="subir"/>: m a subir (negativo = descer,
        /// pelve flutuando acima de CONTATO_MAX); <paramref name="frente"/>: m a ir para a frente; <paramref name="dentro"/>: vértices do corpo
        /// dentro da cadeira; <paramref name="pelveMm"/>: pelve → tampo (mm). false = sem cadeira/corpo/malha legível.
        /// </summary>
        /// <summary>P04 FIX16: da última conferência, vértices dentro da cadeira de mão/antebraço e de coxa/canela.</summary>
        public static int DentroMao, DentroPerna;
        public static bool Conferir(Objetos.ObjetoPreso cadeira, out float subir, out float frente, out int dentro, out float pelveMm)
        {
            subir = 0f; frente = 0f; dentro = 0; pelveMm = float.NaN; DentroMao = 0; DentroPerna = 0;
            if (cadeira == null || cadeira.pivot == null || cadeira.raizVisual == null) return false;
            var g = Grade.Montar(cadeira.pivot); if (g == null || float.IsNaN(g.assento)) return false;
            Animator an = null; foreach (var x in cadeira.raizVisual.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }
            var hips = an != null ? an.GetBoneTransform(HumanBodyBones.Hips) : null; if (hips == null) return false;
            float sy = Mathf.Abs(cadeira.pivot.lossyScale.y); if (sy < 1e-4f) sy = 1f;
            if (bake == null) bake = new Mesh();
            int pel = 0, comTampo = 0; float menor = float.PositiveInfinity, menorAss = float.PositiveInfinity;   // P04 FIX8
            foreach (var smr in cadeira.raizVisual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                smr.BakeMesh(bake, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;
                BoneWeight[] bw = null; try { bw = smr.sharedMesh.boneWeights; } catch { }
                var bs = smr.bones; var ehPelve = new bool[bs != null ? bs.Length : 0]; var regiao = new int[ehPelve.Length];
                for (int i = 0; i < ehPelve.Length; i++)
                {
                    if (bs[i] == null) continue; var n = bs[i].name.EndsWith("Bind") ? bs[i].name.Substring(0, bs[i].name.Length - 4) : bs[i].name;
                    ehPelve[i] = n == "Hips" || n.EndsWith("UpLeg") || n.Contains("UpLegTwist");
                    regiao[i] = n.Contains("Hand") || n.Contains("ForeArm") || n.Contains("Finger") || n.Contains("Thumb") || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Pinky") ? 1
                              : (n.EndsWith("UpLeg") || n.Contains("UpLegTwist") || n.EndsWith("Leg") || n.Contains("LegTwist")) ? 2 : 0;   // P04 FIX16
                }
                for (int i = 0; i < vs.Length; i++)
                {
                    var w = M.MultiplyPoint3x4(vs[i]); var l = cadeira.pivot.InverseTransformPoint(w);
                    g.Consultar(l.x, l.z, l.y, out int v, out _);
                    if (v > 0) { dentro++; int rg = bw != null && i < bw.Length && bw[i].boneIndex0 < regiao.Length ? regiao[bw[i].boneIndex0] : 0; if (rg == 1) DentroMao++; else if (rg == 2) DentroPerna++; }
                    if (bw == null || i >= bw.Length || bw[i].boneIndex0 >= ehPelve.Length || !ehPelve[bw[i].boneIndex0]) continue;
                    float hz = new Vector2(w.x - hips.position.x, w.z - hips.position.z).magnitude;
                    if (hz > 0.12f || w.y > hips.position.y + 0.05f) continue;
                    pel++;
                    if (l.x >= g.lim.min.x && l.x <= g.lim.max.x && l.z >= g.lim.min.z && l.z <= g.lim.max.z && l.y > g.assento) menorAss = Mathf.Min(menorAss, (l.y - g.assento) * sy);   // P04 FIX8: contra o TAMPO
                    g.Consultar(l.x, l.z, l.y + 0.40f / sy, out _, out float topo);
                    if (float.IsNegativeInfinity(topo) || Mathf.Abs(topo - g.assento) > 0.03f / sy) continue;
                    comTampo++; menor = Mathf.Min(menor, (l.y - topo) * sy);
                }
            }
            if (pel == 0) return false;
            // P04 FIX8: acima do tampo (o raio de +40 cm achava o ENCOSTO), mede contra a altura do tampo (Grade.assento)
            if (comTampo == 0 && !float.IsInfinity(menorAss)) { pelveMm = menorAss * 1000f; if (menorAss > CONTATO_MAX) subir = -menorAss + 0.001f; return true; }
            if (comTampo == 0) { frente = PASSO_FRENTE; return true; }
            if (comTampo < 0.8f * pel) frente = PASSO_FRENTE;   // P04 FIX8: parte fora do tampo: avança E mede          // pelve fora do tampo: o corpo vai para o assento
            pelveMm = menor * 1000f;
            if (menor < 0f || menor > CONTATO_MAX) subir = -menor + 0.001f;              // pelve a +1 mm do tampo
            else if (dentro > 0) frente = PASSO_FRENTE;                                  // pelve certa e canela/braço dentro: avança
            return true;
        }
    }
}
