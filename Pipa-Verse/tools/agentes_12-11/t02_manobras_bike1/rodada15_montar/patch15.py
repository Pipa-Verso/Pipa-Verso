# t02 rodada15 (16/11) — MONTAR na BMX: patch por TRECHO ÚNICO, sem mudar a pose aprovada (pose_montar_bmx = montar_bmx_TENIS1311).
# Uso: python patch15.py <Pedalar.cs> <AjustesBike.cs> <PoseCalculadaGenies.cs>     (relê do disco; aborta se algum trecho mudou)
# Causas (prova rodada14, 16/11 01:38; ver relatorio.md desta pasta):
#  1. ENTRADA: o peso da pose sobe em 0,12 s (aj.tempoMontar × 0,4) enquanto o clipe JÁ anda a 150 q/s → q0…q18 nunca aparecem inteiros:
#     idle × montar misturados = sola até 11,2 mm dentro do chão (q7,5–q17,5) e perna D no quadro. → o clipe espera no q0 até o peso 1.
#  2. RITMO: 45 quadros em aj.tempoMontar = 0,30 s = 150 q/s = 5× os 30 q/s do Blender; a perna D passa por cima do tubo com 43–65° por
#     quadro do clipe → 69°/quadro de jogo. → cada intervalo do clipe anda no máximo a aj.velJuntaMontar (1080°/s = 18°/quadro a 60 q/s),
#     o resto continua a 150 q/s (montar 0,30 → ~0,74 s + 0,12 s de entrada). O descer (mesmo clipe ao contrário, 0,25 s) idem.
#  3. SOLA: o avatar do jogo fica 1,4–2,2 mm mais baixo que o do Blender (rodada10); no montar não havia o SolaNoChao → −2,0…−2,7 mm nos
#     quadros de apoio com peso 1. → SolaNoChao também no clipe (mede só com peso 1 e nunca desce durante o clipe: passinho).
#  4. MÃOS: no Blender as mãos ficam na pegada do parado, presas à bike, nos 46 quadros (montar_bmx_APROVADA_fonte.py); no jogo a pose crua
#     deixou a mão E até 17,6 mm fora e a D até 9,1 mm DENTRO da manopla (Grip.003 é malha fechada: medida certa). → IK de dois ossos até
#     a mão do próprio clipe no q45 (= parado q0) neste avatar, no referencial da bike (PoseCalculadaGenies.OssosNoQuadro, método novo).
import sys
pp, pa, pg = sys.argv[1], sys.argv[2], sys.argv[3]
def ler(p):
    b = open(p, "rb").read(); bom = b.startswith(b"\xef\xbb\xbf"); s = b.decode("utf-8-sig"); nl = "\r\n" if "\r\n" in s else "\n"
    return s, bom, nl
def gravar(p, s, bom):
    open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
sp, bp, np_ = ler(pp); sa, ba, na = ler(pa); sg, bg, ng = ler(pg)
if "rodada15" in sp and "rodada15" in sa and "rodada15" in sg: print("JA_APLICADO"); sys.exit(0)
if any("rodada15" in s for s in (sp, sa, sg)): print("NAO: rodada15 aplicada só em parte"); sys.exit(1)
if "rodada13" not in sp: print("NAO: o Pedalar.cs não tem a rodada13"); sys.exit(1)
erros = []
def troca(s, a, b, nome, nl):
    a = a.replace("\n", nl); b = b.replace("\n", nl)
    if s.count(a) != 1: erros.append(f"TRECHO MUDOU ({nome}, {s.count(a)} x): {a[:90]!r}"); return s
    return s.replace(a, b)

# ---------------------------------------------------------------- Pedalar.cs
# P1 — Montar(): zera a sola e a pegada das mãos de cada montar
sp = troca(sp, "            fase = Fase.Montando; qMontar = 0f;\n",
           "            fase = Fase.Montando; qMontar = 0f;\n"
           "            sobeSola = 0f; proxSola = 0; maoTentada = false; maoPronta = false;   // t02 16/11 rodada15: sola e pegada medidas de novo em cada montar\n",
           "Pedalar Montar", np_)
# P2 — Update (Montando): espera a entrada e limita a velocidade de junta
sp = troca(sp, "                qMontar += QpsMontar * dt;\n",
           "                // t02 16/11 rodada15: o clipe só anda com a entrada inteira (peso 1; antes q0–q18 iam misturados com o idle: sola 11 mm\n"
           "                // no chão, perna no quadro) e nenhuma junta passa de aj.velJuntaMontar °/s (antes 150 q/s = 5× o Blender: joelho 69°/quadro)\n"
           "                if (PesoEntrada >= 0.999f) qMontar = AvancarClipe(qMontar, dt, QpsMontar, 1f);\n",
           "Pedalar Update montar", np_)
# P3 — Update (Descendo): o mesmo limite no clipe ao contrário
sp = troca(sp, "qMontar -= QpsDescer * dt; saiParado",
           "qMontar = AvancarClipe(qMontar, dt, QpsDescer, -1f) /* t02 16/11 rodada15: mesmo limite de junta do montar */; saiParado",
           "Pedalar Update descer", np_)
# P4 — AjustarDepoisDaPose: no clipe do montar/descer, sola no chão + mãos na pegada
sp = troca(sp,
           "            if (!Ativo || fase != Fase.Andando || (man != null && !SemPecasNoClipe) || quadril == null) return;\n",
           "            if (!Ativo || quadril == null) return;\n"
           "            if (NoClipeMontar) { SolaNoChao(quadril); MaosNaPegada(quadril); return; }   // t02 16/11 rodada15: montar/descer\n"
           "            if (fase == Fase.Montando || (man != null && !SemPecasNoClipe)) return;\n",
           "Pedalar AjustarDepoisDaPose", np_)
# P5 — SolaNoChao: no clipe só mede com peso 1 e nunca desce
sp = troca(sp, "            if (Time.frameCount >= proxSola)\n",
           "            if (Time.frameCount >= proxSola && (!NoClipeMontar || pesoPar >= 0.999f))   // t02 16/11 rodada15: no clipe do montar só mede com a pose inteira\n",
           "Pedalar SolaNoChao mede", np_)
sp = troca(sp, "                sobeSola = Mathf.Clamp(falta / Mathf.Max(0.05f, pesoPar), 0f, SOLA_SOBE_MAX);   // medido já com o peso desta mistura\n",
           "                float sobeNovo = Mathf.Clamp(falta / Mathf.Max(0.05f, pesoPar), 0f, SOLA_SOBE_MAX);   // medido já com o peso desta mistura\n"
           "                sobeSola = NoClipeMontar ? Mathf.Max(sobeSola, sobeNovo) : sobeNovo;   // t02 16/11 rodada15: no clipe nunca desce (passinho com os dois pés no ar)\n",
           "Pedalar SolaNoChao sobe", np_)
# P6 — Colocar: peso da entrada numa propriedade só; no clipe o SolaNoChao recebe o chão e o peso
sp = troca(sp, "            j.PesoCena = Mathf.Clamp01(t / Mathf.Clamp(aj.tempoMontar * 0.4f, 0.05f, 0.25f));   // 03/11/2026: entra junto com o montar rápido\n",
           "            j.PesoCena = PesoEntrada;   // 03/11/2026: entra junto com o montar rápido (t02 16/11 rodada15: PesoEntrada, o clipe espera no q0 até 1)\n",
           "Pedalar Colocar peso", np_)
sp = troca(sp, "                var chaoM = bike.NoChao(posBike, rotCorpo, out var caiM);\n",
           "                var chaoM = bike.NoChao(posBike, rotCorpo, out var caiM);\n"
           "                chaoParY = chaoM.y; pesoPar = j.PesoCena; quadroPar = Time.frameCount;   // t02 16/11 rodada15: SolaNoChao também no clipe do montar\n",
           "Pedalar Colocar chão", np_)
# P7 — membros novos (depois das constantes do SolaNoChao)
ancora = "        const float SOLA_SOBE_MAX = 0.02f, SOLA_FOLGA = 0.0004f; float chaoParY, pesoPar, sobeSola; int quadroPar = -1, proxSola; Mesh assadaSola;\n"
novo = ancora + """
        // ---------------------------------------------------------------- t02 16/11 rodada15: montar/descer (prova rodada14)
        /// <summary>No clipe do montar/descer (o corpo vai pela pose_montar_bmx).</summary>
        bool NoClipeMontar => Ativo && (fase == Fase.Montando || (fase == Fase.Descendo && qMontar < Q_MONTAR));
        /// <summary>Peso da entrada do montar (idle → pose) em aj.tempoMontar × 0,4 (0,12 s); o clipe espera no q0 até chegar a 1.</summary>
        float PesoEntrada => Mathf.Clamp01(t / Mathf.Clamp(aj.tempoMontar * 0.4f, 0.05f, 0.25f));
        /// <summary>Testes: maior deslocamento (mm) e giro (°) que o IK pôs numa mão neste quadro (montar/descer).</summary>
        public float CorrecaoMaoMm { get; private set; }
        public float CorrecaoMaoGraus { get; private set; }

        [System.Serializable] class DadosClipe { public int quadros; public string[] ossos; public float[] rot; }
        static readonly string[,] PAIS_CLIPE = {
            { "Spine", "Hips" }, { "Spine1", "Spine" }, { "Spine2", "Spine1" }, { "Neck", "Spine2" }, { "Head", "Neck" },
            { "LeftShoulder", "Spine2" }, { "LeftArm", "LeftShoulder" }, { "LeftForeArm", "LeftArm" }, { "LeftHand", "LeftForeArm" },
            { "RightShoulder", "Spine2" }, { "RightArm", "RightShoulder" }, { "RightForeArm", "RightArm" }, { "RightHand", "RightForeArm" },
            { "LeftUpLeg", "Hips" }, { "LeftLeg", "LeftUpLeg" }, { "LeftFoot", "LeftLeg" }, { "LeftToeBase", "LeftFoot" },
            { "RightUpLeg", "Hips" }, { "RightLeg", "RightUpLeg" }, { "RightFoot", "RightLeg" }, { "RightToeBase", "RightFoot" } };
        static float[] deltaMontar; static bool deltaLido;

        /// <summary>Maior giro de junta (°) em cada intervalo q→q+1 da pose_montar_bmx: rotação de cada osso relativa ao pai (não depende do
        /// repouso do avatar). Ex.: q18→19 65° (coxa D), q16→17 43° (joelho D). null se o JSON não existe.</summary>
        static float[] DeltasMontar()
        {
            if (deltaLido) return deltaMontar;
            deltaLido = true;
            var ta = Resources.Load<TextAsset>(MONTAR); if (ta == null) return null;
            DadosClipe d; try { d = JsonUtility.FromJson<DadosClipe>(ta.text); } catch { return null; }
            if (d == null || d.ossos == null || d.rot == null || d.quadros < 2) return null;
            int n = d.ossos.Length; if (d.rot.Length < d.quadros * n * 4) return null;
            var ix = new System.Collections.Generic.Dictionary<string, int>();
            for (int i = 0; i < n; i++) ix[d.ossos[i]] = i;
            Quaternion R(int f, int o) { int k = (f * n + o) * 4; return new Quaternion(d.rot[k], d.rot[k + 1], d.rot[k + 2], d.rot[k + 3]); }
            var res = new float[d.quadros - 1];
            for (int f = 0; f < d.quadros - 1; f++)
                for (int p = 0; p < PAIS_CLIPE.GetLength(0); p++)
                {
                    if (!ix.TryGetValue(PAIS_CLIPE[p, 0], out int o) || !ix.TryGetValue(PAIS_CLIPE[p, 1], out int pai)) continue;
                    var a = Quaternion.Inverse(R(f, pai)) * R(f, o); var b = Quaternion.Inverse(R(f + 1, pai)) * R(f + 1, o);
                    res[f] = Mathf.Max(res[f], Quaternion.Angle(a, b));
                }
            return deltaMontar = res;
        }

        /// <summary>Anda o clipe do montar (<paramref name="sentido"/> +1) ou do descer (−1) por <paramref name="dt"/> segundos: até
        /// <paramref name="qps"/> quadros/s, mas em cada intervalo do clipe nunca mais rápido que aj.velJuntaMontar / Δjunta do intervalo.</summary>
        float AvancarClipe(float q, float dt, float qps, float sentido)
        {
            var d = DeltasMontar();
            if (d == null || aj.velJuntaMontar <= 0f) return q + sentido * qps * dt;
            for (int guarda = 0; guarda < 64 && dt > 1e-6f; guarda++)
            {
                int i = sentido > 0f ? Mathf.FloorToInt(q + 1e-4f) : Mathf.CeilToInt(q - 1e-4f) - 1;   // intervalo i→i+1 em que q anda
                if (i < 0 || i >= d.Length) { q += sentido * qps * dt; break; }
                float taxa = Mathf.Min(qps, aj.velJuntaMontar / Mathf.Max(d[i], 0.01f));
                float borda = sentido > 0f ? i + 1 : i, falta = Mathf.Abs(borda - q), passo = taxa * dt;
                if (passo < falta) { q += sentido * passo; break; }
                q = borda; dt -= falta / taxa;
            }
            return q;
        }

        static readonly string[] MAOS_CLIPE = { "LeftHand", "RightHand" };
        readonly Vector3[] maoLocal = new Vector3[2]; readonly Quaternion[] maoRotLocal = new Quaternion[2]; bool maoTentada, maoPronta;

        /// <summary>No Blender as mãos ficam na pegada do parado, presas à bike, nos 46 quadros do montar ("mãos fechadas nas manoplas (a
        /// pegada do parado, girando com a bike)", montar_bmx_APROVADA_fonte.py). No jogo a pose crua deixava a mão E até 17,6 mm fora e a D
        /// 9,1 mm dentro da manopla (q20–q30, prova rodada14). Alvo = a mão do próprio clipe no q45 (= parado q0) NESTE avatar, no referencial
        /// da bike, subida junto com o SolaNoChao; IK de dois ossos com o cotovelo no plano da pose (nenhuma pose nova). Peso = o da entrada.</summary>
        void MaosNaPegada(Transform quadril)
        {
            CorrecaoMaoMm = 0f; CorrecaoMaoGraus = 0f;
            var an = quadril.GetComponentInParent<Animator>(); if (an == null || bike == null) return;
            if (!maoTentada)
            {
                maoTentada = true;
                var pc = quadril.GetComponentInParent<PoseCalculadaGenies>(); var ps = new Vector3[2]; var rs = new Quaternion[2];
                if (pc != null && pc.OssosNoQuadro(MONTAR, Mathf.RoundToInt(Q_MONTAR), MAOS_CLIPE, ps, rs))
                {
                    var inv = Quaternion.Inverse(Quaternion.AngleAxis(InclinacaoMontar(Q_MONTAR), Vector3.forward));   // bike no q45: 2°, raiz na origem
                    for (int i = 0; i < 2; i++) { maoLocal[i] = inv * ps[i]; maoRotLocal[i] = inv * rs[i]; }
                    maoPronta = true;
                }
            }
            if (!maoPronta) return;
            var bt = bike.transform; var sobe = Vector3.up * (sobeSola * pesoPar); float w = j.PesoCena;
            for (int i = 0; i < 2; i++)
            {
                bool e = i == 0;
                var ombro = an.GetBoneTransform(e ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var cot = an.GetBoneTransform(e ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var mao = an.GetBoneTransform(e ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                if (ombro == null || cot == null || mao == null) continue;
                var alvo = bt.position + bt.rotation * maoLocal[i] + sobe; var rot = bt.rotation * maoRotLocal[i];
                var p0 = mao.position; var r0 = mao.rotation;
                IK.DoisOssos(ombro, cot, mao, Vector3.Lerp(p0, alvo, w), cot.position, 1f);
                mao.rotation = Quaternion.Slerp(r0, rot, w);
                CorrecaoMaoMm = Mathf.Max(CorrecaoMaoMm, (mao.position - p0).magnitude * 1000f);
                CorrecaoMaoGraus = Mathf.Max(CorrecaoMaoGraus, Quaternion.Angle(r0, mao.rotation));
            }
        }
"""
sp = troca(sp, ancora, novo, "Pedalar membros", np_)

# ---------------------------------------------------------------- AjustesBike.cs
sa = troca(sa, "        public float tempoDescer = 0.25f;\n",
           "        public float tempoDescer = 0.25f;\n"
           "        /// <summary>t02 16/11 rodada15: velocidade máxima de junta no montar/descer (°/s; 1080 = 18° por quadro a 60 q/s, 10 % abaixo do limite de estalo da prova (20°), perto do máximo\n"
           "        /// humano). Onde o clipe aprovado mexe rápido (perna D por cima do tubo: 43–65° por quadro do Blender) ele anda mais devagar que\n"
           "        /// tempoMontar/tempoDescer; o resto continua no tempo deles. 0 = sem limite (antes da rodada15).</summary>\n"
           "        public float velJuntaMontar = 1080f;\n",
           "AjustesBike", na)

# ---------------------------------------------------------------- PoseCalculadaGenies.cs (método novo, nada existente muda)
sg = troca(sg, "        /// <summary>Osso do avatar pelo nome (para seguir a ponta do golpe no mundo).</summary>\n",
           "        /// <summary>t02 16/11 rodada15: posição e rotação (mundo) dos ossos <paramref name=\"nomes\"/> no quadro <paramref name=\"q\"/> do\n"
           "        /// clipe, NESTE avatar, no referencial da animação (origem 0, sem giro) — como o <see cref=\"PontaDoGolpe\"/>: aplica a pose, lê e\n"
           "        /// devolve os ossos como estavam. Ex.: a pegada das mãos na manopla no fim do montar da BMX (Pedalar).</summary>\n"
           "        public bool OssosNoQuadro(string clipe, int q, string[] nomes, Vector3[] pos, Quaternion[] rot)\n"
           "        {\n"
           "            if (raiz == null || nomes == null || pos == null || rot == null) return false;\n"
           "            var c = Carregar(clipe);\n"
           "            if (c == null || c.alvo[0] == null) return false;\n"
           "            int f = Mathf.Clamp(q, 0, c.quadros - 1);\n"
           "            var p0 = new Vector3[c.nOssos]; var r0 = new Quaternion[c.nOssos];\n"
           "            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) { p0[i] = c.alvo[i].localPosition; r0[i] = c.alvo[i].localRotation; }\n"
           "            c.alvo[0].position = c.quadril[f];\n"
           "            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) c.alvo[i].rotation = c.rot[f * c.nOssos + i] * c.repouso[i];\n"
           "            bool ok = true;\n"
           "            for (int k = 0; k < nomes.Length && k < pos.Length && k < rot.Length; k++)\n"
           "            {\n"
           "                var t = Achar(nomes[k]); if (t == null) { ok = false; continue; }\n"
           "                pos[k] = t.position; rot[k] = t.rotation;\n"
           "            }\n"
           "            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) { c.alvo[i].localPosition = p0[i]; c.alvo[i].localRotation = r0[i]; }\n"
           "            return ok;\n"
           "        }\n"
           "\n"
           "        /// <summary>Osso do avatar pelo nome (para seguir a ponta do golpe no mundo).</summary>\n",
           "PoseCalculadaGenies", ng)

if erros: print("\n".join(erros)); sys.exit(1)
gravar(pp, sp, bp); gravar(pa, sa, ba); gravar(pg, sg, bg)
print("ok rodada15: Pedalar %d | AjustesBike %d | PoseCalculadaGenies %d" % (sp.count("rodada15"), sa.count("rodada15"), sg.count("rodada15")))
