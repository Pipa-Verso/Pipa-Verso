# 25/11/2026 (P04 SOLA DO APOIO): aplica/desfaz SÓ os trechos de quem está EM PÉ/ANDANDO no PesNoChaoNpc.cs (nada de sentado).
# Uso: python -I aplicar_sola_apoio.py [--desfazer] [--arquivo <caminho>]   (editor FECHADO ou play=False conferido por quem chama)
# Cada troca é de texto exato e única; se um trecho não bate (outro agente mexeu), NADA é gravado.
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
ALVO = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
if "--arquivo" in sys.argv:
    ALVO = sys.argv[sys.argv.index("--arquivo") + 1]

TROCAS = [
    # 1) Usar(): avatar novo -> pontos da sola e lista da medida antiga refeitos
    ("""            solaDedo = solaPe = -1f;
            primeiro = true;
            usadoEm = Time.time;""",
     """            solaDedo = solaPe = -1f;
            pontosSola[0] = pontosSola[1] = null; smrPe = null; correcaoMalha = 0f; conferenciasRuins = 0;   // 25/11/2026 (P04 SOLA DO APOIO): avatar novo, sola nova
            primeiro = true;
            usadoEm = Time.time;"""),
    # 2) Calibrar(): monta os pontos da sola
    ("""            SolaDoCalcado();   // 25/11/2026 (P04 SOLA): o calçado é mais fundo que o pé descalço (0,11 × perna)
            return true;""",
     """            SolaDoCalcado();   // 25/11/2026 (P04 SOLA): o calçado é mais fundo que o pé descalço (0,11 × perna)
            MontarPontosDaSola();   // 25/11/2026 (P04 SOLA DO APOIO): a sola na pose de CADA quadro, pela malha do calçado
            return true;"""),
    # 3) FolgaSola(): pela malha quando houver
    ("""            if (solaPe < 0f && !Calibrar()) return float.MaxValue;
            return Mathf.Min(Folga(peE, solaPe, 0), Folga(peD, solaPe, 1), Folga(dedoE, solaDedo, 2), Folga(dedoD, solaDedo, 3));
        }

        float Folga(Transform osso, float sola, int i)
        {
            if (osso == null || sola < 0f) return float.MaxValue;
            var p = osso.position;
            int q = Time.frameCount;
            if (q - raioQuadro[i] > IdadeMax || Mathf.Abs(p.x - raioDe[i].x) > Tolerancia || Mathf.Abs(p.z - raioDe[i].z) > Tolerancia || Mathf.Abs(p.y - raioDe[i].y) > Tolerancia)
            {
                raioDe[i] = p; raioQuadro[i] = q;
                chaoY[i] = ChaoSemMovel(p);
            }
            if (float.IsNaN(chaoY[i])) return float.MaxValue;
            return (p.y - sola) - chaoY[i];   // >0 sola acima do chão, <0 enterrada
        }
""",
     """            if (solaPe < 0f && !Calibrar()) return float.MaxValue;
            float fm = FolgaDaMalha(); if (fm != float.MaxValue) return fm;   // 25/11/2026 (P04 SOLA DO APOIO)
            return Mathf.Min(Folga(peE, solaPe, 0), Folga(peD, solaPe, 1), Folga(dedoE, solaDedo, 2), Folga(dedoD, solaDedo, 3));
        }

        float Folga(Transform osso, float sola, int i)
        {
            if (osso == null || sola < 0f) return float.MaxValue;
            float ch = ChaoDoRaio(osso, i);
            if (float.IsNaN(ch)) return float.MaxValue;
            return (osso.position.y - sola) - ch;   // >0 sola acima do chão, <0 enterrada
        }

        /// <summary>Chão (y) embaixo do osso, pelo raio guardado nº i (0/1 pés, 2/3 pontas); NaN sem chão.</summary>
        float ChaoDoRaio(Transform osso, int i)
        {
            if (osso == null) return float.NaN;
            var p = osso.position;
            int q = Time.frameCount;
            if (q - raioQuadro[i] > IdadeMax || Mathf.Abs(p.x - raioDe[i].x) > Tolerancia || Mathf.Abs(p.z - raioDe[i].z) > Tolerancia || Mathf.Abs(p.y - raioDe[i].y) > Tolerancia)
            {
                raioDe[i] = p; raioQuadro[i] = q;
                chaoY[i] = ChaoSemMovel(p);
            }
            return chaoY[i];
        }

        // ---- 25/11/2026 (P04 SOLA DO APOIO): a sola na pose de CADA quadro, pela MALHA do calçado (LEI: −1…+8 mm no pé de apoio)
        // Medido no Play (medidas/sola_apoio_antes_loja.csv): a conta pelos ossos (osso do pé − espessura fixa, osso da ponta − espessura fixa)
        // só vale com o pé PLANO. No passo o pé gira: no toque do calcanhar a borda de trás fica abaixo de "osso − espessura", na saída a ponta
        // do calçado fica abaixo do osso da ponta — o apoio entrava no chão. A correção única medida na malha a cada 0,4–1 s (correcaoMalha)
        // pegava fases diferentes do passo e somava o erro de uma fase na outra (e, correndo, o voo: +11 cm medidos -> corpo 11 cm para baixo).
        // Agora: na calibração guardam-se, de cada pé, os vértices do calçado que podem ser o ponto mais baixo (extremos para um leque de
        // inclinações + o mais baixo de cada faixa do comprimento), com os ossos e pesos da pele; a cada quadro eles são postos na pose pelos
        // mesmos ossos (a conta da pele, sem assar malha) e a folga é a do vértice mais baixo contra o chão do raio do pé/da ponta.
        // Sem malha legível: a conta antiga (ossos + correcaoMalha). Nada gira: só a altura do quadril, como antes.
        struct PontoSola { public int i0, i1, i2, i3; public Vector3 p0, p1, p2, p3; public float w0, w1, w2, w3, s; public bool ponta; }
        readonly PontoSola[][] pontosSola = new PontoSola[2][]; int malhasNaMontagem;
        readonly Transform[][] ossosSola = new Transform[2][]; readonly Vector4[][] linhaYSola = new Vector4[2][];
        /// <summary>m que a sola do apoio fica ACIMA do chão (dentro da régua −1…+8 mm, do lado de fora do chão).</summary>
        public static float FOLGA_ALVO = 0.0005f;
        /// <summary>m: diferença entre o chão do pé e o da ponta até a qual é rampa (interpola); acima é degrau/meio-fio (cada ponto no seu).</summary>
        public static float RAMPA_MAX = 0.05f;
        static readonly float[] SOLA_INCLINAR = { -75f, -60f, -45f, -30f, -15f, 0f, 15f, 30f }, SOLA_ROLAR = { -12f, 0f, 12f };
        /// <summary>Para a conferência: quantos pontos da sola (pé E + pé D) estão em uso; 0 = conta antiga pelos ossos.</summary>
        public int PontosDaSola => (pontosSola[0] != null ? pontosSola[0].Length : 0) + (pontosSola[1] != null ? pontosSola[1].Length : 0);

        Matrix4x4 MatrizRepouso(Transform t, System.Collections.Generic.Dictionary<string, SkeletonBone> sk)
        {
            var cadeia = new System.Collections.Generic.List<Transform>(); for (var x = t; x != null && x != anim.transform; x = x.parent) cadeia.Add(x);
            var m = Matrix4x4.identity;
            for (int i = cadeia.Count - 1; i >= 0; i--) { var x = cadeia[i]; m = sk.TryGetValue(x.name, out var b) ? m * Matrix4x4.TRS(b.position, b.rotation, b.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }
            return m;
        }

        void MontarPontosDaSola()
        {
            pontosSola[0] = pontosSola[1] = null; malhasNaMontagem = 0;
            if (anim == null || anim.avatar == null || !anim.avatar.isHuman) return;
            malhasNaMontagem = anim.GetComponentsInChildren<SkinnedMeshRenderer>(false).Length;
            var sk = new System.Collections.Generic.Dictionary<string, SkeletonBone>();
            foreach (var b in anim.avatar.humanDescription.skeleton) sk[b.name] = b;
            var listas = new[] { new System.Collections.Generic.List<PontoSola>(), new System.Collections.Generic.List<PontoSola>() };
            var ossos = new[] { new System.Collections.Generic.List<Transform>(), new System.Collections.Generic.List<Transform>() };
            foreach (var r in anim.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                var m = r.sharedMesh; if (!r.enabled || m == null || !m.isReadable) continue;
                var bs = r.bones; var bp = m.bindposes; if (bs == null || bp == null || bs.Length != bp.Length) continue;
                BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { } if (bw == null || bw.Length != m.vertexCount) continue;
                var lado = new int[bs.Length]; var ehPonta = new bool[bs.Length]; int[] iPe = { -1, -1 }, iPonta = { -1, -1 };
                for (int i = 0; i < bs.Length; i++)
                {
                    lado[i] = -1; if (bs[i] == null) continue; var n = bs[i].name; bool pe = n.Contains("Foot"), dd = n.Contains("Toe"); if (!pe && !dd) continue;
                    int k = n.Contains("Left") ? 0 : n.Contains("Right") ? 1 : -1; if (k < 0) continue;
                    lado[i] = k; ehPonta[i] = dd; if (pe && iPe[k] < 0) iPe[k] = i; if (dd && iPonta[k] < 0) iPonta[k] = i;
                }
                Vector3[] vs = null;
                for (int k = 0; k < 2; k++)
                {
                    int iRef = iPe[k] >= 0 ? iPe[k] : iPonta[k]; if (iRef < 0) continue;
                    if (vs == null) vs = m.vertices;
                    // malha -> modelo em repouso (em pé, Y para cima, pé plano): só para ESCOLHER os vértices
                    // (pelo osso humanoide do pé: os ossos da pele "<Osso>Bind" seguem o pé, estejam ou não no esqueleto de repouso)
                    var osPe = k == 0 ? peE : peD; var osDedo = k == 0 ? dedoE : dedoD;
                    var paraModelo = MatrizRepouso(osPe, sk) * osPe.worldToLocalMatrix * bs[iRef].localToWorldMatrix * bp[iRef];
                    Vector3 pePos = MatrizRepouso(osPe, sk).GetColumn(3), frente = Vector3.forward; float comp = 0.12f;
                    if (osDedo != null) { Vector3 d = (Vector3)MatrizRepouso(osDedo, sk).GetColumn(3) - pePos; d.y = 0f; if (d.sqrMagnitude > 1e-6f) { comp = d.magnitude; frente = d / comp; } }
                    var lateral = Vector3.Cross(Vector3.up, frente);
                    var ix = new System.Collections.Generic.List<int>(); var mo = new System.Collections.Generic.List<Vector3>(); float zMin = float.PositiveInfinity, zMax = float.NegativeInfinity;
                    for (int i = 0; i < vs.Length; i++)
                    {
                        int b = bw[i].boneIndex0; if (b >= lado.Length || lado[b] != k) continue;
                        var w = paraModelo.MultiplyPoint3x4(vs[i]); ix.Add(i); mo.Add(w); float z = Vector3.Dot(w, frente); if (z < zMin) zMin = z; if (z > zMax) zMax = z;
                    }
                    if (ix.Count == 0) continue;
                    var escolhidos = new System.Collections.Generic.HashSet<int>();
                    foreach (float th in SOLA_INCLINAR) foreach (float ph in SOLA_ROLAR)
                    {
                        var dir = Quaternion.AngleAxis(th, lateral) * Quaternion.AngleAxis(ph, frente) * Vector3.down; int melhor = -1; float mv = float.NegativeInfinity;
                        for (int j = 0; j < mo.Count; j++) { float v = Vector3.Dot(mo[j], dir); if (v > mv) { mv = v; melhor = j; } }
                        if (melhor >= 0) escolhidos.Add(melhor);
                    }
                    const int FAIXAS = 6; var baixo = new int[FAIXAS]; for (int j = 0; j < FAIXAS; j++) baixo[j] = -1;
                    for (int j = 0; j < mo.Count; j++)
                    {
                        int fx = Mathf.Clamp((int)((Vector3.Dot(mo[j], frente) - zMin) / Mathf.Max(1e-5f, zMax - zMin) * FAIXAS), 0, FAIXAS - 1);
                        if (baixo[fx] < 0 || mo[j].y < mo[baixo[fx]].y) baixo[fx] = j;
                    }
                    foreach (int j in baixo) if (j >= 0) escolhidos.Add(j);
                    foreach (int j in escolhidos)
                    {
                        var w = bw[ix[j]]; var v = vs[ix[j]]; var q = new PontoSola { ponta = ehPonta[w.boneIndex0] };
                        q.s = Mathf.Clamp01(Vector3.Dot(mo[j] - pePos, frente) / Mathf.Max(0.01f, comp));
                        int Osso(int bi) { var t = bs[bi]; int o = ossos[k].IndexOf(t); if (o < 0) { o = ossos[k].Count; ossos[k].Add(t); } return o; }
                        float soma = 0f;
                        if (w.weight0 > 0f && w.boneIndex0 < bs.Length && bs[w.boneIndex0] != null) { q.i0 = Osso(w.boneIndex0); q.p0 = bp[w.boneIndex0].MultiplyPoint3x4(v); q.w0 = w.weight0; soma += q.w0; }
                        if (w.weight1 > 0f && w.boneIndex1 < bs.Length && bs[w.boneIndex1] != null) { q.i1 = Osso(w.boneIndex1); q.p1 = bp[w.boneIndex1].MultiplyPoint3x4(v); q.w1 = w.weight1; soma += q.w1; }
                        if (w.weight2 > 0f && w.boneIndex2 < bs.Length && bs[w.boneIndex2] != null) { q.i2 = Osso(w.boneIndex2); q.p2 = bp[w.boneIndex2].MultiplyPoint3x4(v); q.w2 = w.weight2; soma += q.w2; }
                        if (w.weight3 > 0f && w.boneIndex3 < bs.Length && bs[w.boneIndex3] != null) { q.i3 = Osso(w.boneIndex3); q.p3 = bp[w.boneIndex3].MultiplyPoint3x4(v); q.w3 = w.weight3; soma += q.w3; }
                        if (soma < 1e-4f) continue; q.w0 /= soma; q.w1 /= soma; q.w2 /= soma; q.w3 /= soma;
                        listas[k].Add(q);
                    }
                }
            }
            for (int k = 0; k < 2; k++)
            {
                if (listas[k].Count == 0) continue;
                pontosSola[k] = listas[k].ToArray(); ossosSola[k] = ossos[k].ToArray(); linhaYSola[k] = new Vector4[ossosSola[k].Length];
            }
            if (pontosSola[0] == null || pontosSola[1] == null) pontosSola[0] = pontosSola[1] = null;   // só vale com os DOIS pés medidos
        }

        /// <summary>Folga (m) do vértice mais baixo do calçado (os dois pés) ao chão, na pose que está nos ossos AGORA; MaxValue = sem pontos
        /// (malha ilegível, avatar remontado, sem chão) -> quem chama usa a conta pelos ossos.</summary>
        float FolgaDaMalha()
        {
            if (pontosSola[0] == null || pontosSola[1] == null) return float.MaxValue;
            float menor = float.MaxValue; folgaPeMalha[0] = folgaPeMalha[1] = float.MaxValue; yMinPontos = float.MaxValue;
            for (int k = 0; k < 2; k++)
            {
                var os = ossosSola[k]; var ly = linhaYSola[k];
                for (int j = 0; j < os.Length; j++)
                {
                    if (os[j] == null) { pontosSola[0] = pontosSola[1] = null; return float.MaxValue; }   // avatar remontado: volta à conta antiga até o Usar
                    var mt = os[j].localToWorldMatrix; ly[j] = new Vector4(mt.m10, mt.m11, mt.m12, mt.m13);
                }
                float chPe = ChaoDoRaio(k == 0 ? peE : peD, k), chPonta = ChaoDoRaio(k == 0 ? dedoE : dedoD, 2 + k);
                if (float.IsNaN(chPe)) chPe = chPonta; if (float.IsNaN(chPonta)) chPonta = chPe; if (float.IsNaN(chPe)) continue;
                bool rampa = Mathf.Abs(chPonta - chPe) <= RAMPA_MAX;
                var ps = pontosSola[k];
                for (int i = 0; i < ps.Length; i++)
                {
                    float y = 0f; Vector4 l;
                    if (ps[i].w0 > 0f) { l = ly[ps[i].i0]; y += ps[i].w0 * (l.x * ps[i].p0.x + l.y * ps[i].p0.y + l.z * ps[i].p0.z + l.w); }
                    if (ps[i].w1 > 0f) { l = ly[ps[i].i1]; y += ps[i].w1 * (l.x * ps[i].p1.x + l.y * ps[i].p1.y + l.z * ps[i].p1.z + l.w); }
                    if (ps[i].w2 > 0f) { l = ly[ps[i].i2]; y += ps[i].w2 * (l.x * ps[i].p2.x + l.y * ps[i].p2.y + l.z * ps[i].p2.z + l.w); }
                    if (ps[i].w3 > 0f) { l = ly[ps[i].i3]; y += ps[i].w3 * (l.x * ps[i].p3.x + l.y * ps[i].p3.y + l.z * ps[i].p3.z + l.w); }
                    float ch = rampa ? chPe + (chPonta - chPe) * ps[i].s : ps[i].ponta ? chPonta : chPe;
                    float f = y - ch; if (f < menor) menor = f; if (f < folgaPeMalha[k]) folgaPeMalha[k] = f; if (y < yMinPontos) yMinPontos = y;
                }
            }
            return menor;
        }

        // ---- 25/11/2026 (P04 SOLA DO APOIO, 2ª medida): CONFERÊNCIA dos pontos contra a malha assada.
        // Medido (medidas/sola_apoio_depois_loja_quadros.csv): no Dono da oficina os pontos ficaram 17,6 mm ACIMA do vértice mais baixo da malha
        // (sola a −17,6 mm, parada), e em quem anda na grama 13–18 mm: os pontos são montados na calibração e a malha que se vê depois pode ser
        // outra (calçado/roupa que entra depois, troca por distância). A cada ~1 s a malha dos pés é assada na MESMA pose em que os pontos
        // foram postos; se o vértice mais baixo dela estiver mais de PONTOS_TOLERANCIA abaixo do ponto mais baixo, os pontos são refeitos com
        // as malhas de agora; na 3ª vez seguida desiste e este avatar volta à conta antiga (ossos + correcaoMalha), nunca pior que antes.
        public static float PONTOS_TOLERANCIA = 0.0015f;
        float yMinPontos = float.MaxValue, proxConferir; int conferenciasRuins;
        /// <summary>Para a conferência: quantas vezes os pontos da sola foram refeitos / abandonados (todos os avatares).</summary>
        public static int PontosRefeitos, PontosAbandonados;
        void ConferirPontosDaSola()
        {
            proxConferir = Time.time + 1f + Random.value * 0.5f;
            if (anim == null || yMinPontos == float.MaxValue) return;
            if (smrPe == null)
            {
                smrPe = new System.Collections.Generic.List<SkinnedMeshRenderer>(); idxPe = new System.Collections.Generic.List<int[]>();
                foreach (var r in anim.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                {
                    var m = r.sharedMesh; if (!r.enabled || m == null || !m.isReadable) continue; var bs = r.bones; BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { }
                    if (bs == null || bw == null || bw.Length != m.vertexCount) continue;
                    var eh = new bool[bs.Length]; bool algum = false;
                    for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; var n = bs[i].name; eh[i] = n.Contains("Foot") || n.Contains("Toe"); algum |= eh[i]; }
                    if (!algum) continue; var l = new System.Collections.Generic.List<int>();
                    for (int i = 0; i < bw.Length; i++) if (bw[i].boneIndex0 < eh.Length && eh[bw[i].boneIndex0]) l.Add(i);
                    if (l.Count > 0) { smrPe.Add(r); idxPe.Add(l.ToArray()); }
                }
            }
            if (malhaSola == null) malhaSola = new Mesh();
            float menor = float.PositiveInfinity; int vivos = 0;
            for (int k = 0; k < smrPe.Count; k++)
            {
                var r = smrPe[k]; if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue; vivos++;
                r.BakeMesh(malhaSola, true); var M = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = malhaSola.vertices;
                foreach (var i in idxPe[k]) { if (i >= vs.Length) continue; float y = M.MultiplyPoint3x4(vs[i]).y; if (y < menor) menor = y; }
            }
            bool mudou = vivos != smrPe.Count || anim.GetComponentsInChildren<SkinnedMeshRenderer>(false).Length != malhasNaMontagem;
            if (!mudou && (float.IsInfinity(menor) || yMinPontos - menor <= PONTOS_TOLERANCIA)) { conferenciasRuins = 0; return; }
            smrPe = null;
            if (++conferenciasRuins >= 3) { pontosSola[0] = pontosSola[1] = null; PontosAbandonados++; return; }   // conta antiga
            MontarPontosDaSola(); PontosRefeitos++; proxConferir = Time.time + 0.2f;
        }

        // ---- 25/11/2026 (P04 SOLA DO APOIO): PARADO, os DOIS pés no chão.
        // Medido (medidas/sola_apoio_antes_*_quadros.csv): parado, o osso do pé esquerdo fica 12–16 mm acima do direito em clipes diferentes
        // (espera, idle_peso, espera_forte, pipa_parado) e em quase todos os moradores; o ajuste só leva o pé MAIS BAIXO ao chão (sobe/desce o
        // quadril), então o outro ficava 13–26 mm no ar (LEI: ≤ 8). Aqui, com o corpo parado, a perna do pé que sobrou desce pelo IK de dois
        // ossos no MESMO plano da perna (o joelho estica um pouco) e o pé guarda a rotação que tinha no mundo. Só até PLANTAR_MAX (acima
        // disso é pose de pé levantado, e a descida some até PLANTAR_SOME); andando some entre PLANTAR_V0 e PLANTAR_V1 m/s (o pé do passo
        // tem de subir). Se o tornozelo sair da LEI (−35…+20°) com a descida, a perna volta como estava.
        readonly float[] folgaPeMalha = { float.MaxValue, float.MaxValue }; float vBaseQ;
        public static float PLANTAR_MAX = 0.03f, PLANTAR_SOME = 0.06f, PLANTAR_V0 = 0.05f, PLANTAR_V1 = 0.30f;
        void PlantarOutroPe()
        {
            if (correndoQ || pesoDeitado > 0f || soltando > 0f || suspenso) return;
            float pv = 1f - Mathf.Clamp01((vBaseQ - PLANTAR_V0) / Mathf.Max(0.01f, PLANTAR_V1 - PLANTAR_V0)); if (pv <= 0f) return;
            for (int k = 0; k < 2; k++)
            {
                if (folgaPeMalha[k] == float.MaxValue) continue;
                float sobra = folgaPeMalha[k] + ajuste - FOLGA_ALVO; if (sobra <= 0.0005f || sobra >= PLANTAR_SOME) continue;
                float desce = sobra * pv * (sobra <= PLANTAR_MAX ? 1f : (PLANTAR_SOME - sobra) / Mathf.Max(0.001f, PLANTAR_SOME - PLANTAR_MAX));
                var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var pe = k == 0 ? peE : peD; var dedo = k == 0 ? dedoE : dedoD; if (coxa == null || joelho == null || pe == null) continue;
                Quaternion rc = coxa.rotation, rj = joelho.rotation, rp = pe.rotation;
                var fora = joelho.position - (coxa.position + pe.position) * 0.5f;   // o joelho continua do lado em que está (mesmo plano da perna)
                var dica = joelho.position + (fora.sqrMagnitude > 1e-6f ? fora.normalized : transform.forward) * 0.3f;
                IK.DoisOssos(coxa, joelho, pe, pe.position + Vector3.down * desce, dica, 1f);
                pe.rotation = rp;
                if (dedo != null && neutroTz != null && !float.IsNaN(neutroTz[k]))
                {
                    float rel = Vector3.Angle(pe.position - joelho.position, dedo.position - pe.position) - neutroTz[k];
                    if (rel > TZ_CIMA + 1f || rel < TZ_BAIXO - 1f) { coxa.rotation = rc; joelho.rotation = rj; pe.rotation = rp; }
                }
            }
        }
"""),
    # 4) Ajustar(): em pé/andando, a folga vem da malha na pose do quadro; a correcaoMalha amostrada sai de cena
    ("""            if (f == float.MaxValue) { Elevar(); return; }
            f = FolgaDoCiclo(f);
            float alvo = -f;""",
     """            if (f == float.MaxValue) { Elevar(); return; }
            float fMalha = FolgaDaMalha(); bool pelaMalha = fMalha != float.MaxValue;   // 25/11/2026 (P04 SOLA DO APOIO)
            if (pelaMalha && Time.time >= proxConferir && (emPose || Time.frameCount - quadroPose > 2))
            { ConferirPontosDaSola(); fMalha = FolgaDaMalha(); pelaMalha = fMalha != float.MaxValue; }   // 2ª medida: pontos conferidos contra a malha
            if (pelaMalha) { f = fMalha - FOLGA_ALVO; correcaoMalha = 0f; }
            f = FolgaDoCiclo(f);
            float alvo = -f;"""),
    ("""            quadril.position += Vector3.up * (ajuste + correcaoMalha);   // P04 FIX10: + resíduo medido na malha do calçado""",
     """            quadril.position += Vector3.up * (ajuste + correcaoMalha);   // P04 FIX10: + resíduo medido na malha do calçado
            if (pelaMalha) PlantarOutroPe();   // 25/11/2026 (P04 SOLA DO APOIO): parado, o outro pé também encosta"""),
    ("""            correndoQ = v >= 2.5f && !degrau;""",
     """            correndoQ = v >= 2.5f && !degrau; vBaseQ = v;"""),
    ("""            if (Time.time >= proxMalha && (emPose || Time.frameCount - quadroPose > 2)) MedirSolaNaMalha();   // P04 FIX12: com pose calculada, só depois dela""",
     """            if (!pelaMalha && Time.time >= proxMalha && (emPose || Time.frameCount - quadroPose > 2)) MedirSolaNaMalha();   // P04 FIX12: com pose calculada, só depois dela | SOLA DO APOIO: só sem os pontos da sola"""),
]


def main():
    desfazer = "--desfazer" in sys.argv
    with open(ALVO, encoding="utf-8", newline="") as f:
        s = f.read()
    crlf = "\r\n" in s
    t = s.replace("\r\n", "\n")
    for antes, depois in TROCAS:
        a, d = (depois, antes) if desfazer else (antes, depois)
        if t.count(a) != 1:
            print(f"ABORTA: trecho aparece {t.count(a)}x (esperado 1): {a.strip()[:90]!r}")
            return 1
        t = t.replace(a, d)
    copia = os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer' if desfazer else ''}.cs")
    os.makedirs(os.path.dirname(copia), exist_ok=True)
    shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'}: {len(TROCAS)} trechos em {ALVO}; cópia datada {os.path.normpath(copia)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
