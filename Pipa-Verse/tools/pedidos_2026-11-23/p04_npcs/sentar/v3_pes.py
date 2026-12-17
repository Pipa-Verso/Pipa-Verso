# 26/11/2026 (P04 SENTAR v3, ordem do coordenador): PES AO CHAO de quem senta — conta fechada, rodada UMA vez por corpo, antes de congelar a raiz.
# Usado pelo montar_v3.py:  c, m = v3_pes.aplicar(c, m, rep)   (c = CadeiraConferida.cs, m = Morador.cs, ja com a v3)
# Lido do avatar ao sentar: coxa T e canela S (ossos), Lb = tornozelo->dedos (osso); da malha assada: hp = junta do quadril acima do ponto mais
# baixo da pelve, rt = quanto a coxa desce abaixo do osso no meio dela, hF = osso do pe acima da sola.
#   junta do quadril a yH = tampo + hp;   falta = (yH - S) - (chao + hF)                 (canela a prumo, pe plano)
#   1) ponta do pe:  sen(phi) = min(sen(TORNOZELO_MAX), falta / Lb);   falta -= Lb sen(phi)
#   2) se ainda falta: senta na BORDA (junta a BORDA_QUADRIL da borda da frente) e a coxa cai theta:
#        thetaMax = atan((hp - rt) / BORDA_QUADRIL)  (a coxa passa rente a borda), ate COXA_CAI_MAX;
#        sen(theta) = min(sen(thetaMax), falta / T);   falta -= T sen(theta)
#   3) o que sobrar e o residuo (pe no ar), gravado no log por NPC.
# Depois: IK de dois ossos em cada perna para esse alvo (sem iteracao) e conferencia das juntas pelos limites da classe Biomecanica espelhados;
# a raiz so congela com 0 junta fora.

MEDIR_PERNA = """        /// <summary>Se não for NaN, o Resolver põe a JUNTA do quadril (osso da coxa) a esta distância (m) atrás da borda da frente do tampo, em vez do meio do tampo.</summary>
        public static float BordaD = float.NaN;

        /// <summary>
        /// Medidas do corpo sentado, da malha assada agora (m): <paramref name="hp"/> junta do quadril acima do ponto mais baixo da pelve;
        /// <paramref name="rt"/> quanto a coxa esquerda desce abaixo do osso, no meio dela; <paramref name="hF"/> osso do pé esquerdo acima da sola.
        /// </summary>
        public static bool MedirPerna(Objetos.ObjetoPreso cadeira, out float hp, out float rt, out float hF)
        {
            hp = rt = hF = float.NaN;
            if (cadeira == null || cadeira.raizVisual == null) return false;
            Animator an = null; foreach (var x in cadeira.raizVisual.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }
            if (an == null) return false;
            Transform cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg), px = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (cx == null || jx == null || px == null) return false;
            Vector3 C = cx.position, K = jx.position; float T = Vector3.Distance(C, K); if (T < 0.05f) return false; var u = (K - C) / T;
            float minPel = float.PositiveInfinity, minPe = float.PositiveInfinity, desce = float.NegativeInfinity;
            if (bake == null) bake = new Mesh();
            foreach (var smr in cadeira.raizVisual.GetComponentsInChildren<SkinnedMeshRenderer>())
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

"""

CAMPOS = """        /// <summary>Pés ao chão sentado (conta fechada, uma vez): junta do quadril a BORDA_QUADRIL m da borda quando é preciso sentar na borda; graus máximos
        /// que a coxa cai; tornozelo máximo (LEI 35°, 2° de margem); limites da Biomecanica espelhados (joelho, cotovelo, punho).</summary>
        public static float BORDA_QUADRIL = 0.06f, COXA_CAI_MAX = 25f, TORNOZELO_MAX = 33f, JOELHO_MAX = 140f, COTOVELO_MAX = 145f, PUNHO_LEI = 80f;
        bool pernaCalculada, sentaNaBorda; float pernaTheta, pernaPhi, pernaHF, pernaLb, pernaResiduo; string juntasLog = "";
        /// <summary>s na fase "sentado" antes da medida única (a mistura do clipe e a pose têm de ter assentado).</summary>
        public static float SENTAR_ESPERA_V3 = 3f;
        int quadrosParado; Vector3 quadrilAnt; float tCongelou, pernaSolaCorr, pernaHDedo; bool reconferido, solaCorrigida;
        /// <summary>Para a prova: m que o pé ainda fica do chão pela conta (0 = alcança).</summary>
        public float PeResiduo => pernaResiduo;
"""

MEDIDA = """            // 26/11/2026 (Play sentarh2: a medida era tirada antes de a pose assentar — pelve a −72…−127 mm na hora da medida e +26…+351 mm depois;
            // "junta a 221 mm do fundo da pelve" nas pernas): só mede com o sentado há SENTAR_ESPERA_V3 s, o clipe cadeira_sentado dominante
            // (peso ≥ 0,99 no mixer) e o quadril parado (< 2 mm por quadro) por 10 quadros seguidos. Pernas primeiro; a raiz, com a pose já com o IK.
            var hq = model.Animator != null && model.Animator.isHuman ? model.Animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            var hrel = hq != null ? hq.position - transform.position : Vector3.zero;
            quadrosParado = hq != null && (hrel - quadrilAnt).sqrMagnitude < 0.002f * 0.002f ? quadrosParado + 1 : 0; quadrilAnt = hrel;
            bool assentou = sentadoHa >= SENTAR_ESPERA_V3 && !longe && pes.Assentado && model.PesoDoClipe("cadeira_sentado") >= 0.99f && quadrosParado >= 10;
            if (!pernaCalculada && assentou) { CalcularPernas(cadeira); quadrosParado = 0; assentou = false; }   // uma vez; a raiz espera a pose assentar de novo com o IK
            bool naMalha = pernaCalculada && assentou;
            if (!naMalha && temRaizSentada) return;   // a estimativa já foi posta: espera a medida na malha
            if (naMalha && Time.time < sentarProx) return;
            if (naMalha)
            {
                // Biomecanica (limites da classe, espelhados): só congela com 0 junta fora
                int fora = JuntasFora(model.Animator, out string juntas);
                if (fora > 0) { sentarProx = Time.time + 1f; Debug.Log($"[Sentar] {name}: NÃO congela, {fora} junta(s) fora da Biomecanica: {juntas}"); return; }
                juntasLog = juntas;
                // 26/11 (Play sentarh3: a conta deu resíduo 0 e a sola ficou +20…+96 mm — o "osso do pé acima da sola" foi medido com o pé do clipe
                // inclinado, 160 mm nos adultos): com o IK já aplicado, a sola é medida na malha e o que sobrar do chão corrige o alvo do tornozelo UMA vez
                if (!solaCorrigida && CadeiraConferida.MedirPerna(cadeira.raizVisual, out _, out _, out float hF2))
                {
                    var pxx = model.Animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                    if (pxx != null)
                    {
                        pernaSolaCorr = Mathf.Clamp(pxx.position.y - hF2 - pernaChao - pernaResiduo, -0.05f, 0.15f); solaCorrigida = true; quadrosParado = 0;
                        Debug.Log($"[Sentar] {name}: sola medida com o IK: {(pxx.position.y - hF2 - pernaChao) * 1000f:F0} mm do chão -> alvo do tornozelo corrigido em {-pernaSolaCorr * 1000f:F0} mm (uma vez)");
                        return;   // espera a pose assentar de novo antes de medir a raiz
                    }
                }
            }
            CadeiraConferida.BordaD = pernaCalculada && sentaNaBorda ? BORDA_QUADRIL : float.NaN;
            bool ok = CadeiraConferida.Resolver(cadeira, naMalha, out var falta, maoFunda, out float pelve, out _);
            CadeiraConferida.BordaD = float.NaN;
            if (!ok) return;
"""

METODOS = """        /// <summary>Conta fechada dos pés ao chão (uma vez por corpo): ver sentar/v3_pes.py. Lê os ossos reais e três medidas da malha assada.</summary>
        void CalcularPernas(Objetos.ObjetoPreso cadeira)
        {
            var an = model.Animator; if (an == null || !an.isHuman || cadeira.pivot == null) return;
            Transform cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
                      px = an.GetBoneTransform(HumanBodyBones.LeftFoot), dx = an.GetBoneTransform(HumanBodyBones.LeftToes);
            if (cx == null || jx == null || px == null) return;
            if (!CadeiraConferida.MedirPerna(cadeira, out float hp, out float rt, out float hF)) return;
            float T = Vector3.Distance(cx.position, jx.position), S = Vector3.Distance(jx.position, px.position), Lb = dx != null ? Vector3.Distance(px.position, dx.position) : 0f;
            float tampo = cadeira.pivot.position.y + cadeira.topoAssento, chao = basePos.y;
            // 26/11 (Play sentarh4: sola ainda +29…+68 mm): o "osso do pé acima da sola" medido na malha do clipe sentado vinha com o pé em ponta
            // (160 mm nos adultos). Vale a altura do pé PLANO: a sola do calçado medida na pose de ligação pelo PesNoChaoNpc (ou 11 % da perna).
            hF = pes != null && pes.SolaCalcado > 0.02f ? pes.SolaCalcado : 0.11f * (T + S);
            pernaHDedo = pes != null && pes.SolaCalcadoDedo > 0.005f ? pes.SolaCalcadoDedo : 0.035f * (T + S);
            float falta = (tampo + hp - S) - (chao + hF);   // canela a prumo, pé plano
            pernaPhi = 0f; pernaTheta = 0f; sentaNaBorda = false;
            if (falta > 0f && Lb > 0.01f) { float sphi = Mathf.Min(Mathf.Sin(TORNOZELO_MAX * Mathf.Deg2Rad), falta / Lb); pernaPhi = Mathf.Asin(sphi) * Mathf.Rad2Deg; falta -= Lb * sphi; }
            if (falta > 0.0005f)
            {
                sentaNaBorda = true;
                float thMax = Mathf.Clamp(Mathf.Atan2(hp - rt, BORDA_QUADRIL) * Mathf.Rad2Deg, 0f, COXA_CAI_MAX);
                float sth = Mathf.Min(Mathf.Sin(thMax * Mathf.Deg2Rad), falta / Mathf.Max(0.05f, T)); pernaTheta = Mathf.Asin(sth) * Mathf.Rad2Deg; falta -= T * sth;
            }
            pernaResiduo = Mathf.Max(0f, falta); pernaHF = hF; pernaLb = Lb; pernaCalculada = true; pernaSolaCorr = 0f; solaCorrigida = false;
            Debug.Log($"[Sentar] {name}: pernas: coxa {T * 1000f:F0} mm, canela {S * 1000f:F0} mm, pé {Lb * 1000f:F0} mm, osso do pé a {hF * 1000f:F0} mm da sola, junta a {hp * 1000f:F0} mm do fundo da pelve, coxa desce {rt * 1000f:F0} mm; tampo a {(tampo - chao) * 1000f:F0} mm -> ponta do pé {pernaPhi:F0}°, {(sentaNaBorda ? "NA BORDA, " : "")}coxa cai {pernaTheta:F0}°, resíduo {pernaResiduo * 1000f:F0} mm");
        }

        /// <summary>Sentado: cada pé vai ao chão pela conta única — a coxa cai pernaTheta, a canela fica a prumo (ou o joelho dobra mais se sobra perna)
        /// e a ponta do pé desce pernaPhi. IK de dois ossos, sem iteração. Com resíduo, o pé fica o resíduo acima do chão.</summary>
        void PesAoChao(Animator an)
        {
            var fr = Tri.Frente(yaw); var lat = Vector3.Cross(Vector3.up, fr); float chao = basePos.y;
            for (int k = 0; k < 2; k++)
            {
                var cx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var jx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var px = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                var dx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                if (cx == null || jx == null || px == null) continue;
                float T = Vector3.Distance(cx.position, jx.position), S = Vector3.Distance(jx.position, px.position);
                var h = jx.position - cx.position; h.y = 0f; h = h.sqrMagnitude > 1e-6f ? h.normalized : fr;
                var v = Quaternion.AngleAxis(pernaTheta, lat) * h; if (v.y > 0f) v = Quaternion.AngleAxis(-pernaTheta, lat) * h;   // a coxa CAI
                var K = cx.position + v * T;
                // tornozelo: pé plano = altura do pé; em ponta (phi) = altura da ponta × cos + (tornozelo→dedos) × sen
                float fi = pernaPhi * Mathf.Deg2Rad;
                float yA = chao + (pernaPhi < 1f ? pernaHF : pernaHDedo * Mathf.Cos(fi) + pernaLb * Mathf.Sin(fi)) + pernaResiduo - pernaSolaCorr;
                var A = new Vector3(K.x, Mathf.Max(yA, K.y - S), K.z);
                IK.DoisOssos(cx, jx, px, A, K + fr * 0.3f + Vector3.up * 0.2f, 1f);
                if (dx == null) continue;
                var t = dx.position - px.position; var th = new Vector3(t.x, 0f, t.z); th = th.sqrMagnitude > 1e-6f ? th.normalized : fr;
                var alvo = Quaternion.AngleAxis(pernaPhi, lat) * th; if (alvo.y > 0f) alvo = Quaternion.AngleAxis(-pernaPhi, lat) * th;   // a ponta DESCE
                if (t.sqrMagnitude > 1e-8f) px.rotation = Quaternion.FromToRotation(t, alvo) * px.rotation;
            }
        }

        /// <summary>Limites da classe Biomecanica (tools/animacao/biomecanica.py) espelhados, na pose que está nos ossos: joelho 0…140, cotovelo 0…145,
        /// punho ≤ 80, tornozelo (ponta para baixo) ≤ 35; o ombro (braço × tronco) vai só no texto. Devolve quantas estão fora e o texto com os ângulos.</summary>
        int JuntasFora(Animator an, out string txt)
        {
            txt = ""; if (an == null || !an.isHuman) return 0; int fora = 0; var sb = new System.Text.StringBuilder("juntas");
            var peito = an.GetBoneTransform(HumanBodyBones.Chest); var quadril = an.GetBoneTransform(HumanBodyBones.Hips);
            for (int k = 0; k < 2; k++)
            {
                string l = k == 0 ? "E" : "D";
                Transform cx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg), jx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg),
                          px = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                Transform oa = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm), ob = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm),
                          oc = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand), od = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                if (cx != null && jx != null && px != null) { float j = 180f - Vector3.Angle(cx.position - jx.position, px.position - jx.position); sb.Append($" joelho{l} {j:F0}"); if (j > JOELHO_MAX + 0.5f) fora++; }
                if (oa != null && ob != null && oc != null) { float c = 180f - Vector3.Angle(oa.position - ob.position, oc.position - ob.position); sb.Append($" cotovelo{l} {c:F0}"); if (c > COTOVELO_MAX + 0.5f) fora++; }
                if (ob != null && oc != null && od != null) { float p = Vector3.Angle(oc.position - ob.position, od.position - oc.position); sb.Append($" punho{l} {p:F0}"); if (p > PUNHO_LEI + 0.5f) fora++; }
                if (oa != null && ob != null && peito != null && quadril != null) { float o = Vector3.Angle(quadril.position - peito.position, ob.position - oa.position); sb.Append($" ombro{l} {o:F0}"); }
            }
            sb.Append($" tornozelo {pernaPhi:F0}"); if (pernaPhi > 35.5f) fora++;
            txt = sb.ToString(); return fora;
        }

"""


def aplicar(c, m, rep):
    marca = "        /// <summary>Da última medida na malha: vértices de mão/antebraço atravessando o BRAÇO ou o ENCOSTO da cadeira (faces de cima acima do tampo).</summary>\n"
    c = rep(c, marca, MEDIR_PERNA + marca)
    c = rep(c, "            float zAlvo = Mathf.Clamp(g.zFrente + JOELHO_FOLGA - coxa, g.cz - QUADRIL_TRAS_MAX, g.cz + QUADRIL_FRENTE_MAX);\n",
            "            float zAlvo = float.IsNaN(BordaD) ? Mathf.Clamp(g.zFrente + JOELHO_FOLGA - coxa, g.cz - QUADRIL_TRAS_MAX, g.cz + QUADRIL_FRENTE_MAX)\n"
            "                        : g.zFrente - BordaD - (pv.InverseTransformPoint(cx.position).z - lh.z);   // pés ao chão: a JUNTA do quadril a BordaD da borda\n")
    m = rep(m, "        public bool SentarCongelado => sentarCongelado;\n", CAMPOS + "        public bool SentarCongelado => sentarCongelado;\n")
    m = rep(m, "            bool naMalha = sentadoHa >= SENTAR_ESPERA && !longe && pes.Assentado;\n"
               "            if (!naMalha && temRaizSentada) return;   // a estimativa já foi posta: espera a medida na malha\n"
               "            if (!CadeiraConferida.Resolver(cadeira, naMalha, out var falta, maoFunda, out float pelve, out _)) return;\n", MEDIDA)
    m = rep(m, "cotovelo {cotoveloFora * 100f:F0} cm)\");\n",
            "cotovelo {cotoveloFora * 100f:F0} cm) | pés: coxa cai {pernaTheta:F0}°, ponta do pé {pernaPhi:F0}°, resíduo {pernaResiduo * 1000f:F0} mm | {juntasLog}\");\n")
    # conferência 1 s depois de congelar (recongela UMA vez se a pelve saiu de 0…+8 mm) e punho na LEI também no sentar/levantar
    m = rep(m, "            if (sentarCongelado || !sentado || !real || !cadeiraFixada || cadeira.raizVisual == null) return;   // congelado: não mede nem mexe mais\n",
            "            pes.limitarPunhos = seatPhase != \"de_pe\";   // punho ≤ 80° também nos clipes cadeira_sentar/cadeira_levantar (Play sentarh2: +82…+108°)\n"
            "            if (sentarCongelado && !reconferido && sentado && real && Time.time >= tCongelou + 1f)\n"
            "            {\n"
            "                reconferido = true;\n"
            "                CadeiraConferida.BordaD = sentaNaBordaCadeira ? BORDA_QUADRIL : float.NaN;\n"
            "                bool ok2 = CadeiraConferida.Resolver(cadeira, true, out var falta2, maoFunda, out float pelve2, out _);\n"
            "                CadeiraConferida.BordaD = float.NaN;\n"
            "                if (ok2 && (pelve2 < 0f || pelve2 > 8f)) { raizSentada = transform.position + falta2; SincronizarVisual(); }\n"
            "                if (ok2) Debug.Log($\"[Sentar] {name}: conferência 1 s depois: pelve {pelve2:F1} mm do tampo{(pelve2 < 0f || pelve2 > 8f ? \" -> RECONGELADA (uma vez)\" : \" (fica)\")}\");\n"
            "            }\n"
            "            if (sentarCongelado || !sentado || !real || !cadeiraFixada || cadeira.raizVisual == null) return;   // congelado: não mede nem mexe mais\n")
    m = rep(m, "                sentarCongelado = true; sentarResolvido = true; SentarPelveMm = pelve;\n",
            "                sentarCongelado = true; sentarResolvido = true; SentarPelveMm = pelve; tCongelou = Time.time; reconferido = false;\n")
    marca2 = "        /// <summary>Sentado: cada mão vai, pelo ombro e pelo cotovelo (IK de dois ossos, alvo calculado dos ossos, sem iteração), para cima da coxa do mesmo lado; a mão guarda o giro do clipe.</summary>\n"
    m = rep(m, marca2, METODOS + marca2)
    m = rep(m, "            if (usaClipesCadeira && pes != null && pes.suspenso && model != null && model.Animator != null && model.Animator.isHuman) MaosNasCoxas(model.Animator);\n",
            "            if (usaClipesCadeira && pes != null && pes.suspenso && model != null && model.Animator != null && model.Animator.isHuman)\n"
            "            {\n"
            "                if (pernaCalculada) PesAoChao(model.Animator);   // pés primeiro (a coxa cai), mãos depois (pousam na coxa já no lugar)\n"
            "                MaosNasCoxas(model.Animator);\n"
            "            }\n")
    m = rep(m, "            sentarCongelado = false; cotoveloFora = COTOVELO_FORA;   // corpo novo: a raiz fica onde está (vale como estimativa) e é medida de novo na malha\n",
            "            sentarCongelado = false; cotoveloFora = COTOVELO_FORA; pernaCalculada = false;   // corpo novo: a raiz fica onde está (vale como estimativa); pernas e raiz são medidas de novo\n")
    return c, m
