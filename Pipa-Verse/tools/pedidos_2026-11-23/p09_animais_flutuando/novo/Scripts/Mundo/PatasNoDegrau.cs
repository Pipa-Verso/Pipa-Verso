using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 25/11/2026 (P09, E) — cada pata APOIADA encosta no chão embaixo DELA (degrau, borda de terra), por IK de dois ossos, sem mexer no corpo.
    /// Só em quem recebe este componente: o Cachorro_Mandado (Demo.Cachorro) e as galinhas (GalinhasMundo); nenhum outro bicho muda.
    /// Medido no Play de 25/11 19:07: Cachorro_Mandado parado na Escada_1461 com a pata traseira 121 mm no ar sobre o degrau de baixo e
    /// outra 158 mm dentro do degrau (medidas/p5_mandado_escada.txt); galinhas com a ponta do pé 31–33 mm dentro da borda da terra, que fica
    /// 3–4 cm acima do caminho de pedra (medidas/p5_gato_foge.txt). O ApoioNoChao põe o CORPO no chão do centro; aqui só as patas acertam.
    ///  • Pata no ar (até <see cref="DESCE_MAX"/>) DESCE até o chão dela; pata dentro do chão (até <see cref="SOBE_MAX"/>) SOBE até a malha.
    ///  • Só pata apoiada pelo clipe (a até 3 cm da mais baixa); a pata em balanço fica como o clipe manda.
    ///  • Galinha: nada no clipe "Bicar" (foi onde a B piorou: o bico contava como pé).
    ///  • LEI do Eduardo (biomecânica): a junta do meio fica na faixa da espécie (cão 42–162°, ave 30–165°; goniometria em ApoioNoChao),
    ///    no sentido de dobra do clipe, sem hiperextensão, ≤ 35° de mudança e o osso de cima ≤ 25°; senão tenta ½ e ¼, ou não mexe.
    /// Sola de cada pata medida UMA vez na MALHA (BakeMesh): o vértice mais baixo mais perto daquele osso, guardado no espaço do osso.
    /// </summary>
    [DefaultExecutionOrder(10045)]   // depois do ApoioNoChao (10040): o corpo já está no lugar
    public class PatasNoDegrau : MonoBehaviour
    {
        public static float DESCE_MAX = 0.15f, SOBE_MAX = 0.18f, TOL = 0.001f, IK_DELTA_MAX = 35f, IK_DELTA_A_MAX = 25f;
        Transform visual; Animator anim; bool ave; float faixaMin = 42f, faixaMax = 162f;
        Transform[] patas = new Transform[0], pa = new Transform[0], pb = new Transform[0], pc = new Transform[0];
        Vector3[] sola = new Vector3[0]; float[] angRep = new float[0]; bool[] mexeu = new bool[0];
        bool calibrado; static Mesh assada;
        /// <summary>Quadros com junta fora da faixa (deve ficar 0), juntas conferidas e patas ajustadas no último quadro — lidos pelo censo.</summary>
        public int JuntasForaQuadros { get; private set; }
        public int JuntasConferidas { get; private set; }
        public int PatasAjustadas { get; private set; }

        /// <summary>Liga às patas do modelo <paramref name="modelo"/>; <paramref name="eAve"/> = galinha (faixa de ave e nada no "Bicar").</summary>
        public PatasNoDegrau Usar(Transform modelo, bool eAve)
        {
            visual = modelo; ave = eAve; anim = modelo.GetComponentInChildren<Animator>();
            if (ave) { faixaMin = 30f; faixaMax = 165f; }
            AcharPatas(); calibrado = false; return this;
        }

        void AcharPatas()
        {
            var smr = visual.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null || smr.bones == null) return;
            var melhor = new Transform[4]; var alt = new float[4] { float.MaxValue, float.MaxValue, float.MaxValue, float.MaxValue };
            foreach (var b in smr.bones)
            {
                if (b == null) continue; var n = b.name.ToLowerInvariant();
                if (n.Contains("rabo") || n.Contains("tail") || n.Contains("cauda") || n.Contains("orelha") || n.Contains("ear") || n.Contains("bico") || n.Contains("beak") || n.Contains("head") || n.Contains("cabe")) continue;
                var l = visual.InverseTransformPoint(b.position); int q = (l.x >= 0f ? 1 : 0) + (l.z >= 0f ? 2 : 0);
                float h = b.position.y - visual.position.y; if (h < alt[q]) { alt[q] = h; melhor[q] = b; }
            }
            float menor = Mathf.Min(Mathf.Min(alt[0], alt[1]), Mathf.Min(alt[2], alt[3]));
            var lp = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < 4; i++) if (melhor[i] != null && alt[i] - menor < 0.08f && !lp.Contains(melhor[i])) lp.Add(melhor[i]);
            for (int i = lp.Count - 1; i >= 0; i--) for (int j = 0; j < lp.Count; j++) if (j != i && lp[j].IsChildOf(lp[i])) { lp.RemoveAt(i); break; }
            int n2 = lp.Count; patas = lp.ToArray(); pa = new Transform[n2]; pb = new Transform[n2]; pc = new Transform[n2];
            sola = new Vector3[n2]; angRep = new float[n2]; mexeu = new bool[n2];
            for (int i = 0; i < n2; i++)
            {   // cadeia da perna: c = 1º ancestral a ≥ 2,5 cm da pata; b e a = os 2 seguintes com segmento ≥ 5 cm (como na B)
                var p = patas[i];
                var c = p.parent; while (c != null && c != visual && Vector3.Distance(c.position, p.position) < 0.025f) c = c.parent;
                var b = c != null ? c.parent : null; while (b != null && b != visual && Vector3.Distance(b.position, c.position) < 0.05f) b = b.parent;
                var a = b != null ? b.parent : null; while (a != null && a != visual && Vector3.Distance(a.position, b.position) < 0.05f) a = a.parent;
                if (a != null && b != null && c != null && a != visual && b != visual && c != visual) { pa[i] = a; pb[i] = b; pc[i] = c; }
            }
        }

        void Calibrar()
        {
            calibrado = true; if (assada == null) assada = new Mesh();
            var minY = new float[patas.Length]; var ponto = new Vector3[patas.Length]; for (int i = 0; i < minY.Length; i++) minY[i] = float.MaxValue;
            foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;
                smr.BakeMesh(assada, true); var v = assada.vertices; var M = smr.transform.localToWorldMatrix;
                foreach (var vl in v)
                {
                    var w = M.MultiplyPoint3x4(vl); int perto = -1; float d = float.MaxValue;
                    for (int i = 0; i < patas.Length; i++) { if (patas[i] == null) continue; float e = (w - patas[i].position).sqrMagnitude; if (e < d) { d = e; perto = i; } }
                    if (perto >= 0 && d < 0.12f * 0.12f && w.y < minY[perto]) { minY[perto] = w.y; ponto[perto] = w; }
                }
            }
            for (int i = 0; i < patas.Length; i++)
            {
                sola[i] = patas[i] != null && minY[i] < float.MaxValue ? patas[i].InverseTransformPoint(ponto[i]) : Vector3.zero;
                if (pa[i] != null) angRep[i] = Angulo(i, out _);
            }
        }

        float Angulo(int i, out float sinal)
        {
            var a = pa[i].position; var b = pb[i].position; var c = pc[i].position;
            sinal = Mathf.Sign(Vector3.Dot(Vector3.Cross(b - a, c - b), visual.right));
            return Vector3.Angle(a - b, c - b);
        }

        bool Dentro(int i, float ang0, float sin0, Vector3 dirA0)
        {
            float ang = Angulo(i, out float sin);
            if (ang < faixaMin || ang > faixaMax) return false;
            if (ang0 < 170f && sin != sin0) return false;
            if (ang > Mathf.Max(ang0, angRep[i] > 0f ? angRep[i] : ang0) + 2f) return false;
            if (Mathf.Abs(ang - ang0) > IK_DELTA_MAX) return false;
            if (Vector3.Angle(dirA0, pb[i].position - pa[i].position) > IK_DELTA_A_MAX) return false;
            return true;
        }

        /// <summary>Confere AGORA as pernas mexidas neste quadro (censo): fora = juntas fora da faixa.</summary>
        public bool ConferirJuntas(out int fora, out int total)
        {
            fora = 0; total = 0;
            for (int i = 0; i < patas.Length; i++) { if (!mexeu[i] || pa[i] == null) continue; total++; float g = Angulo(i, out _); if (g < faixaMin || g > faixaMax) fora++; }
            return fora == 0;
        }

        void LateUpdate()
        {
            PatasAjustadas = 0; if (visual == null || patas.Length == 0) return;
            if (ave && anim != null && anim.GetCurrentAnimatorClipInfoCount(0) > 0 && anim.GetCurrentAnimatorClipInfo(0)[0].clip.name.Contains("Bicar")) return;
            if (!calibrado) Calibrar();
            var fo = new float[patas.Length]; var hs = new float[patas.Length]; float menorH = float.MaxValue; bool algum = false;
            for (int i = 0; i < patas.Length; i++)
            {
                mexeu[i] = false; fo[i] = float.MaxValue; hs[i] = float.MaxValue; if (patas[i] == null || pa[i] == null) continue;
                var s = patas[i].TransformPoint(sola[i]);   // ponta de verdade da pata (vértice mais baixo dela)
                // altura da ponta NO CORPO (pose do clipe): apoiada = até 3 cm da mais baixa; não depende do chão (no degrau o chão muda por pata)
                hs[i] = visual.InverseTransformPoint(s).y; menorH = Mathf.Min(menorH, hs[i]);
                if (!ChaoMundo.Medir(s + Vector3.up * 0.2f, transform, out var y, out _, out _, 0.3f)) continue;
                fo[i] = s.y - y; algum = true;
            }
            if (!algum) return;
            for (int i = 0; i < patas.Length; i++)
            {
                if (fo[i] == float.MaxValue) continue;
                float mover;
                if (fo[i] < -TOL && fo[i] >= -SOBE_MAX) mover = -fo[i];                                        // dentro do chão → sobe
                else if (fo[i] > TOL && fo[i] <= DESCE_MAX && hs[i] - menorH <= 0.03f) mover = -fo[i];   // apoiada pelo clipe e no ar → desce
                else continue;
                var a = pa[i]; var b = pb[i]; var c = pc[i]; var rA = a.rotation; var rB = b.rotation;
                float ang0 = Angulo(i, out float sin0); var dirA0 = b.position - a.position; bool ok = false;
                for (int k = 0; k < 3 && !ok; k++, mover *= 0.5f)
                {
                    var meio = (a.position + c.position) * 0.5f; var dica = b.position + (b.position - meio).normalized * 0.2f;
                    IK.DoisOssos(a, b, c, c.position + Vector3.up * mover, dica, 1f);
                    ok = Dentro(i, ang0, sin0, dirA0);
                    if (!ok) { a.rotation = rA; b.rotation = rB; }
                }
                if (ok) { mexeu[i] = true; PatasAjustadas++; }
            }
            ConferirJuntas(out int f, out int t); JuntasConferidas += t; if (f > 0) JuntasForaQuadros++;
        }
    }
}
