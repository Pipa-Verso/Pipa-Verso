# t02 rodada16 (16/11) — MONTAR na BMX, em cima da rodada15 (prova15 02:23). Pose aprovada intacta. Trechos únicos; aborta se mudou.
# Uso: python patch16.py <Pedalar.cs> <AjustesBike.cs>
# O que a prova15 mostrou (relatorio.md desta pasta):
#  1. ENTRADA (clipe parado no q0, peso 0,14→0,97 em 7 quadros): sola −8,3 mm, mãos 8–10 mm DENTRO das manoplas (a mão fechada vem
#     de baixo, em linha reta, e atravessa), cotovelo 28°/quadro. → entrada 0,25 s em smoothstep (aj.tempoEntradaMontar); SolaNoChao mede
#     a cada quadro na entrada; a mão chega por CIMA da manopla (5 cm × (1 − peso)).
#  2. MÃO E fora da manopla 9–18 mm em q12–q23 com o cotovelo E já a 3° (esticado): o avatar do jogo NÃO é o esqueleto do Blender
#     (clavícula 154,8 × 123,3 mm, braço 204,4 × 206,5 — ossos medidos no Play) e a mão não alcança. → se o alvo está além do braço,
#     a clavícula gira o mínimo que precisa (≤ aj.ombroMaxMontar = 12°) para o braço alcançar.
#  3. MÃO × Bars 1,3–4,1 mm (2–6 vértices, a malha aberta e a paridade concordam) e × Grip 1,0–1,2 mm em TODO o montar e no parado:
#     a borda de dentro da mão passa da ponta interna da manopla (manopla de 0,166 a 0,266 m do centro; mão ~0,16–0,25). → pegada
#     6 mm para fora no eixo da manopla e 1,5 mm para fora do eixo (aj.pegadaFora/aj.pegadaRaio), no montar e na pose parada (peso do
#     parado), para não pular na troca.
import sys
pp, pa = sys.argv[1], sys.argv[2]
def ler(p):
    b = open(p, "rb").read(); bom = b.startswith(b"\xef\xbb\xbf"); s = b.decode("utf-8-sig"); nl = "\r\n" if "\r\n" in s else "\n"
    return s, bom, nl
def gravar(p, s, bom): open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
sp, bp, np_ = ler(pp); sa, ba, na = ler(pa)
if "rodada16" in sp and "rodada16" in sa: print("JA_APLICADO"); sys.exit(0)
if "rodada16" in sp or "rodada16" in sa: print("NAO: rodada16 aplicada só em parte"); sys.exit(1)
if sp.count("rodada15") < 9 or "velJuntaMontar" not in sa: print("NAO: falta a rodada15"); sys.exit(1)
erros = []
def troca(s, a, b, nome, nl):
    a = a.replace("\n", nl); b = b.replace("\n", nl)
    if s.count(a) != 1: erros.append(f"TRECHO MUDOU ({nome}, {s.count(a)} x): {a[:90]!r}"); return s
    return s.replace(a, b)

# 1 — entrada suave
sp = troca(sp, "        float PesoEntrada => Mathf.Clamp01(t / Mathf.Clamp(aj.tempoMontar * 0.4f, 0.05f, 0.25f));\n",
           "        float PesoEntrada => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.05f, aj.tempoEntradaMontar)));   // t02 16/11 rodada16: 0,25 s suave (0,12 s linear: cotovelo 28°/quadro)\n",
           "PesoEntrada", np_)
# 1 — SolaNoChao a cada quadro na entrada (a mistura idle → q0 afundava 8 mm); com a pose inteira segue a rodada15
sp = troca(sp, "            if (Time.frameCount >= proxSola && (!NoClipeMontar || pesoPar >= 0.999f))   // t02 16/11 rodada15: no clipe do montar só mede com a pose inteira\n",
           "            if (Time.frameCount >= proxSola || (NoClipeMontar && pesoPar < 0.999f))   // t02 16/11 rodada16: na entrada do montar mede a cada quadro (rodada15: só com peso 1)\n",
           "SolaNoChao mede", np_)
sp = troca(sp, "                sobeSola = NoClipeMontar ? Mathf.Max(sobeSola, sobeNovo) : sobeNovo;   // t02 16/11 rodada15: no clipe nunca desce (passinho com os dois pés no ar)\n",
           "                sobeSola = NoClipeMontar && pesoPar >= 0.999f ? Mathf.Max(sobeSola, sobeNovo) : sobeNovo;   // t02 16/11 rodada15/16: com a pose inteira nunca desce (passinho); na entrada segue o chão\n",
           "SolaNoChao sobe", np_)
# chamadas
sp = troca(sp, "            if (NoClipeMontar) { SolaNoChao(quadril); MaosNaPegada(quadril); return; }   // t02 16/11 rodada15: montar/descer\n",
           "            if (NoClipeMontar) { SolaNoChao(quadril); MaosNaPegada(quadril, j.PesoCena); return; }   // t02 16/11 rodada15: montar/descer\n",
           "chamada clipe", np_)
sp = troca(sp, "            SolaNoChao(quadril);   // t02 13/11 rodada9: antes das mãos (o IK das mãos volta a pôr as mãos nas manoplas)\n",
           "            SolaNoChao(quadril);   // t02 13/11 rodada9: antes das mãos (o IK das mãos volta a pôr as mãos nas manoplas)\n"
           "            if (pesoPar > 0.001f) MaosNaPegada(quadril, pesoPar);   // t02 16/11 rodada16: pose parada com a mesma pegada do fim do montar (mão fora da ponta do guidão)\n",
           "chamada parado", np_)
# props
sp = troca(sp, "        public float CorrecaoMaoGraus { get; private set; }\n",
           "        public float CorrecaoMaoGraus { get; private set; }\n"
           "        /// <summary>Testes: maior giro (°) que a clavícula recebeu neste quadro para o braço alcançar a manopla (t02 rodada16).</summary>\n"
           "        public float CorrecaoOmbroGraus { get; private set; }\n",
           "props", np_)
# 2/3 — MaosNaPegada nova (substitui a da rodada15 inteira)
ini = "        void MaosNaPegada(Transform quadril)\n".replace("\n", np_)
fim = "        /// <summary>12/11/2026 (t31): manobra em andamento cujo clipe não mexe no guidão".replace("\n", np_)
if sp.count(ini) != 1 or sp.count(fim) != 1 or sp.index(ini) > sp.index(fim): erros.append("TRECHO MUDOU (MaosNaPegada)")
else:
    a, b = sp.index(ini), sp.index(fim)
    novo = """        void MaosNaPegada(Transform quadril, float w)
        {
            CorrecaoMaoMm = 0f; CorrecaoMaoGraus = 0f; CorrecaoOmbroGraus = 0f;
            var an = quadril.GetComponentInParent<Animator>(); if (an == null || bike == null || w <= 0.001f) return;
            var bt = bike.transform;
            if (!maoTentada)
            {
                maoTentada = true;
                var pc = quadril.GetComponentInParent<PoseCalculadaGenies>(); var ps = new Vector3[2]; var rs = new Quaternion[2];
                if (pc != null && pc.OssosNoQuadro(MONTAR, Mathf.RoundToInt(Q_MONTAR), MAOS_CLIPE, ps, rs))
                {
                    var inv = Quaternion.Inverse(Quaternion.AngleAxis(InclinacaoMontar(Q_MONTAR), Vector3.forward));   // bike no q45: 2°, raiz na origem
                    for (int i = 0; i < 2; i++)
                    {
                        maoLocal[i] = inv * ps[i]; maoRotLocal[i] = inv * rs[i];
                        // t02 16/11 rodada16: pegada um pouco para fora da ponta interna da manopla e da superfície (mão × Bars 1,3–4,1 mm)
                        var g = bike.PecaPorNome(i == 0 ? "Grip" : "Grip.001"); var rg = g != null ? g.GetComponent<Renderer>() : null;
                        if (rg == null) continue;
                        var c = bt.InverseTransformPoint(rg.bounds.center);
                        var raio = new Vector3(0f, maoLocal[i].y - c.y, maoLocal[i].z - c.z);
                        maoLocal[i] += Vector3.right * (Mathf.Sign(c.x) * aj.pegadaFora) + (raio.sqrMagnitude > 1e-8f ? raio.normalized * aj.pegadaRaio : Vector3.zero);
                    }
                    maoPronta = true;
                }
            }
            if (!maoPronta) return;
            var sobe = Vector3.up * (sobeSola * pesoPar);
            var chega = bt.rotation * Vector3.up * (0.05f * (NoClipeMontar ? 1f - PesoEntrada : 0f));   // entrada: a mão fechada chega por cima
            for (int i = 0; i < 2; i++)
            {
                bool e = i == 0;
                var clav = an.GetBoneTransform(e ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder);
                var ombro = an.GetBoneTransform(e ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var cot = an.GetBoneTransform(e ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var mao = an.GetBoneTransform(e ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                if (ombro == null || cot == null || mao == null) continue;
                var p0 = mao.position; var r0 = mao.rotation;
                var alvo = Vector3.Lerp(p0, bt.position + bt.rotation * maoLocal[i] + sobe + chega, w); var rot = bt.rotation * maoRotLocal[i];
                // t02 16/11 rodada16: braço esticado sem alcançar (avatar ≠ esqueleto do Blender): a clavícula gira o mínimo, até aj.ombroMaxMontar
                float L = (cot.position - ombro.position).magnitude + (p0 - cot.position).magnitude - 0.001f;
                if (clav != null && aj.ombroMaxMontar > 0f && (alvo - ombro.position).magnitude > L)
                {
                    var S = clav.position; var A = ombro.position; var giro = Quaternion.FromToRotation(A - S, alvo - S);
                    float tot = Quaternion.Angle(Quaternion.identity, giro), lo = 0f, hi = tot > 0.01f ? Mathf.Min(1f, aj.ombroMaxMontar / tot) : 0f;
                    for (int it = 0; it < 14; it++)
                    {
                        float m = 0.5f * (lo + hi);
                        if ((alvo - (S + Quaternion.Slerp(Quaternion.identity, giro, m) * (A - S))).magnitude > L) lo = m; else hi = m;
                    }
                    var gc = Quaternion.Slerp(Quaternion.identity, giro, hi); clav.rotation = gc * clav.rotation;
                    CorrecaoOmbroGraus = Mathf.Max(CorrecaoOmbroGraus, Quaternion.Angle(Quaternion.identity, gc));
                }
                IK.DoisOssos(ombro, cot, mao, alvo, cot.position, 1f);
                mao.rotation = Quaternion.Slerp(r0, rot, w);
                CorrecaoMaoMm = Mathf.Max(CorrecaoMaoMm, (mao.position - p0).magnitude * 1000f);
                CorrecaoMaoGraus = Mathf.Max(CorrecaoMaoGraus, Quaternion.Angle(r0, mao.rotation));
            }
        }

""".replace("\n", np_)
    sp = sp[:a] + novo + sp[b:]
# AjustesBike — botões novos
sa = troca(sa, "        public float velJuntaMontar = 1080f;\n",
           "        public float velJuntaMontar = 1080f;\n"
           "        /// <summary>t02 16/11 rodada16: entrada do montar (idle → pose, s, smoothstep); 0,12 s linear dava cotovelo 28°/quadro.</summary>\n"
           "        public float tempoEntradaMontar = 0.25f;\n"
           "        /// <summary>t02 16/11 rodada16: pegada da manopla (m) para fora da ponta interna (a mão passava 1,3–4,1 mm no guidão) e da superfície.</summary>\n"
           "        public float pegadaFora = 0.006f, pegadaRaio = 0.0015f;\n"
           "        /// <summary>t02 16/11 rodada16: giro máximo da clavícula (°) quando o braço esticado não alcança a manopla no montar.</summary>\n"
           "        public float ombroMaxMontar = 12f;\n",
           "AjustesBike", na)
if erros: print("\n".join(erros)); sys.exit(1)
gravar(pp, sp, bp); gravar(pa, sa, ba)
print("ok rodada16: Pedalar %d | AjustesBike %d" % (sp.count("rodada16"), sa.count("rodada16")))
