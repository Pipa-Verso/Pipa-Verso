using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Pés dos moradores colados no chão (05/10/2026, Eduardo: "flutuando nunca").
    ///
    /// Depois de todas as poses do quadro (cópia do motor, caminhada do Blender, IK de
    /// objetos), mede a sola de cada pé do avatar visível — dedos e tornozelo menos a
    /// espessura medida no carregamento — e o chão embaixo de cada um (raio na
    /// MascaraCenario). O pé mais baixo é o de apoio: o quadril sobe ou desce para essa
    /// sola ficar exatamente no chão. A pose é reescrita a cada quadro, então o ajuste
    /// não acumula; ele só é suavizado para não dar trancos em degraus.
    /// </summary>
    [DefaultExecutionOrder(10050)] // depois de EspelhoHumanoide (10000), AndarGenies (10001) e IKs
    public class PesNoChaoNpc : MonoBehaviour, IAjusteDepoisDaPose   // 25/11/2026 (P04 FIX3): refaz a altura depois da pose calculada
    {
        Animator anim;
        Transform quadril, peE, peD, dedoE, dedoD;
        Transform quadrilMotor;   // quadril do modelo Meshy invisível (onde o morador está de fato)
        float solaDedo = -1f, solaPe = -1f;   // altura do osso acima da sola, com o pé apoiado
        float ajuste;
        // 16/11/2026 (t17 rodada14): folgas recentes do pé mais baixo (correndo: o apoio do ciclo, não o quadro)
        readonly float[] janF = new float[96], janT = new float[96]; int janN, janI; Vector3 baseAnt; bool temBaseAnt;
        // 16/11/2026 (t17 rodada19): correndo, ponta do pé travada no plano enquanto apoiada (E, D)
        int quadroCiclo = -1;   // 25/11/2026 (P04 FIX5)
        bool correndoQ; readonly bool[] trava = new bool[2]; readonly Vector3[] travaP = new Vector3[2];
        // 16/11/2026 (t17 rodada20): ponta do pé do clipe no quadro anterior (antes do IK), para só travar com ela quase parada
        readonly Vector3[] dedoAnt = new Vector3[2]; readonly bool[] temDedoAnt = new bool[2];
        bool primeiro = true;

        /// <summary>Liga ao Animator humanoide visível (avatar Genies ou modelo do morador).</summary>
        public void Usar(Animator a)
        {
            anim = a;
            quadrilDeixado = null;
            quadril = peE = peD = dedoE = dedoD = null;
            solaDedo = solaPe = -1f;
            pontosSola[0] = pontosSola[1] = null; smrPe = null; correcaoMalha = 0f;   // 25/11/2026 (P04 SOLA DO APOIO): avatar novo, sola nova
            // 26/11/2026 (P04 SOLA DO APOIO): depois do TocadorPES (20500) e do limitador de juntas (20600), a sola é conferida de novo — SolaDepoisDeTudo.cs
            { var sd = GetComponent<SolaDepoisDeTudo>(); if (sd == null) sd = gameObject.AddComponent<SolaDepoisDeTudo>(); sd.pes = this; }
            primeiro = true;
            usadoEm = Time.time;
            if (anim == null || !anim.isHuman) { anim = null; return; }
            // 25/11/2026 (JOGADOR-BIO): limite das pernas pela lei da biomecânica (quadril e pé fora do plano), depois da pose — LimitePernasNpc.cs
            { var lp = GetComponent<LimitePernasNpc>(); if (lp == null) lp = gameObject.AddComponent<LimitePernasNpc>(); lp.an = anim; lp.personagem = GetComponent<Personagem>(); }
            quadril = anim.GetBoneTransform(HumanBodyBones.Hips);
            peE = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            peD = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            dedoE = anim.GetBoneTransform(HumanBodyBones.LeftToes);
            dedoD = anim.GetBoneTransform(HumanBodyBones.RightToes);
            quadrilMotor = null;
            var p = GetComponent<Personagem>();
            if (p != null && p.Animator != null && p.Animator.transform != anim.transform)
                foreach (var t in p.Animator.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Hips") { quadrilMotor = t; break; }
        }

        /// <summary>Espessura da sola pela anatomia (07/10/2026): pela malha (caixa ou vértices) as do Genies têm pontos bem abaixo
        /// da sola visível e a "sola" saía com 22 cm sob o tornozelo -> morador flutuando 14–20 cm. Agora: tornozelo a 11 % e
        /// dedos a 3,5 % do comprimento da perna (quadril→tornozelo) medido no próprio avatar, em pé.</summary>
        /// <summary>25/11/2026 (P04 SOLA): sola medida na MALHA do calçado, na pose de ligação (em pé, pés no chão — vale em qualquer pose):
        /// osso LeftFoot na ligação menos o vértice mais baixo do pé (osso dominante LeftFoot/LeftToe*), × escala do renderer; fica a maior entre as
        /// peças (o calçado). Só sobe a sola (nunca abaixo da anatômica), entre 3 e 20 cm; o dedo sobe a mesma diferença. Medido nos despejos:
        /// pé descalço 63 mm = 0,11 × perna; calçado 79 mm (+16) e 101 mm (+34) — os −15…−33 mm dos censos.</summary>
        [System.NonSerialized] public float SolaCalcado = -1f;
        /// <summary>P04 FIX5: sola sob a ponta do calçado (osso LeftToes na ligação − vértice mais baixo da ponta), m.</summary>
        [System.NonSerialized] public float SolaCalcadoDedo = -1f;
        void SolaDoCalcado()
        {
            if (anim == null || solaPe < 0f) return;
            float maior = -1f, maiorDedo = -1f;   // P04 FIX5: a ponta do calçado medida à parte (calcanhar mais grosso que a ponta)
            var tDedo = anim.GetBoneTransform(HumanBodyBones.LeftToes); string nDedo = tDedo != null ? (tDedo.name.EndsWith("Bind") ? tDedo.name.Substring(0, tDedo.name.Length - 4) : tDedo.name) : null;
            foreach (var r in anim.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = r.sharedMesh; if (m == null || !m.isReadable) continue;
                var bs = r.bones; var bp = m.bindposes; if (bs == null || bp == null || bs.Length != bp.Length) continue;
                BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { } if (bw == null || bw.Length != m.vertexCount) continue;
                int iPe = -1, iDedo = -1; var ehPe = new bool[bs.Length]; var ehDedo = new bool[bs.Length];
                for (int i = 0; i < bs.Length; i++)
                {
                    if (bs[i] == null) continue; var n = bs[i].name.EndsWith("Bind") ? bs[i].name.Substring(0, bs[i].name.Length - 4) : bs[i].name;
                    if (n == "LeftFoot") iPe = i;
                    if (nDedo != null && n == nDedo) iDedo = i; ehDedo[i] = n.StartsWith("LeftToe");
                    ehPe[i] = n == "LeftFoot" || n.StartsWith("LeftToe");
                }
                if (iPe < 0) continue;
                float ossoY = bp[iPe].inverse.GetColumn(3).y, menor = float.PositiveInfinity; var vs = m.vertices;
                for (int i = 0; i < vs.Length; i++) if (bw[i].boneIndex0 < ehPe.Length && ehPe[bw[i].boneIndex0] && vs[i].y < menor) menor = vs[i].y;
                if (float.IsInfinity(menor)) continue;
                float prof = (ossoY - menor) * Mathf.Abs(r.transform.lossyScale.y);
                if (prof > maior) maior = prof;
                if (iDedo >= 0)
                {
                    float dedoY = bp[iDedo].inverse.GetColumn(3).y, menorD = float.PositiveInfinity;
                    for (int i = 0; i < vs.Length; i++) if (bw[i].boneIndex0 < ehDedo.Length && ehDedo[bw[i].boneIndex0] && vs[i].y < menorD) menorD = vs[i].y;
                    if (!float.IsInfinity(menorD)) { float pd = (dedoY - menorD) * Mathf.Abs(r.transform.lossyScale.y); if (pd > maiorDedo) maiorDedo = pd; }
                }
            }
            SolaCalcado = maior; SolaCalcadoDedo = maiorDedo;
            if (solaDedo >= 0f && maiorDedo > solaDedo && maiorDedo < 0.15f) solaDedo = maiorDedo;   // P04 FIX5: a ponta medida, não a diferença do calcanhar
            if (maior < 0.03f || maior > 0.20f || maior <= solaPe) return;
            solaPe = maior;
        }

        bool Calibrar()
        {
            if (peE == null || peD == null || quadril == null) return false;
            float perna;
            // 08/10/2026: quem anda o tempo todo nunca ficava "em pé com os pés nivelados" e não calibrava (moradores 5–12 cm no
            // ar). Agora a perna vem do comprimento dos ossos (coxa + canela + quadril→coxa), igual em qualquer pose.
            var coxa = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var joelho = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            if (coxa != null && joelho != null)
                perna = Vector3.Distance(coxa.position, joelho.position) + Vector3.Distance(joelho.position, peE.position) + Mathf.Abs(quadril.position.y - coxa.position.y);
            else
            {
                if (Mathf.Abs(peE.position.y - peD.position.y) > 0.04f) return false;          // em pé, não no meio do passo
                perna = quadril.position.y - Mathf.Min(peE.position.y, peD.position.y);
            }
            if (perna < 0.3f || perna > 1.3f) return false;
            solaPe = 0.11f * perna;
            if (dedoE != null && dedoD != null) solaDedo = 0.035f * perna;
            SolaDoCalcado();   // 25/11/2026 (P04 SOLA): o calçado é mais fundo que o pé descalço (0,11 × perna)
            MontarPontosDaSola();   // 25/11/2026 (P04 SOLA DO APOIO): a sola na pose de CADA quadro, pela malha do calçado
            return true;
        }

        // 31/10/2026 (60 fps: eram 196 raios por quadro, 0,7 ms): o chão do cenário é fixo, então a altura do chão embaixo de cada
        // pé fica guardada e o raio só é refeito quando o pé anda mais de 1 cm (para o lado ou para cima — elevador, rampa) ou a
        // cada 30 quadros. Erro máximo de poucos milímetros, dentro da LEI do contato (≤ 8 mm).
        const float Tolerancia = 0.01f; const int IdadeMax = 30;
        readonly Vector3[] raioDe = new Vector3[8]; readonly float[] chaoY = new float[8]; readonly int[] raioQuadro = { -999, -999, -999, -999, -999, -999, -999, -999 };   // 26/11 (P04): 4…7 = raios sob a SOLA (calcanhar E/D, ponta E/D)

        /// <summary>19/11/2026 (T21): folga (m) da sola mais baixa ao chão AGORA, na pose que está nos ossos (&gt;0 no ar, &lt;0 enterrada);
        /// MaxValue se não der para medir. Usado pelos golpes do revide (pose calculada) para pisar no chão como parado.</summary>
        public float FolgaSola()
        {
            if (anim == null || peE == null || peD == null) return float.MaxValue;
            if (solaPe < 0f && !Calibrar()) return float.MaxValue;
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
        readonly PontoSola[][] pontosSola = new PontoSola[2][];
        // 26/11/2026 (P04 SOLA DO APOIO, Digo): perto da câmera, o leque + a FAIXA de baixo inteira da sola (pé apoiado na ponta, dedos dobrados:
        // o vértice mais baixo fica na dobra e não é extremo de nenhuma direção do leque — pontos 3,2…6,8 mm acima da malha no Digo).
        readonly PontoSola[][] pontosPerto = new PontoSola[2][]; bool solaPerto; float proxPerto;
        /// <summary>m da câmera até onde vale a faixa inteira da sola; m de altura da faixa acima do vértice mais baixo; teto de pontos por pé e por malha.</summary>
        public static float SOLA_PERTO_M = 20f, SOLA_FAIXA = 0.02f; public static int SOLA_FAIXA_MAX = 400;
        readonly Transform[][] ossosSola = new Transform[2][]; readonly Vector4[][] linhaYSola = new Vector4[2][];
        /// <summary>m que a sola do apoio fica ACIMA do chão (dentro da régua −1…+8 mm, do lado de fora do chão).</summary>
        public static float FOLGA_ALVO = 0.0005f;
        /// <summary>m: diferença entre o chão do pé e o da ponta até a qual é rampa (interpola); acima é degrau/meio-fio (cada ponto no seu).</summary>
        public static float RAMPA_MAX = 0.05f;
        static readonly float[] SOLA_INCLINAR = { -80f, -70f, -60f, -50f, -40f, -30f, -20f, -10f, 0f, 10f, 20f, 30f, 40f }, SOLA_ROLAR = { -15f, 0f, 15f };   // 26/11 (Digo): leque mais fino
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
            pontosSola[0] = pontosSola[1] = null; pontosPerto[0] = pontosPerto[1] = null;
            if (anim == null || anim.avatar == null || !anim.avatar.isHuman) return;
            var sk = new System.Collections.Generic.Dictionary<string, SkeletonBone>();
            foreach (var b in anim.avatar.humanDescription.skeleton) sk[b.name] = b;
            var listas = new[] { new System.Collections.Generic.List<PontoSola>(), new System.Collections.Generic.List<PontoSola>() };
            var listasPerto = new[] { new System.Collections.Generic.List<PontoSola>(), new System.Collections.Generic.List<PontoSola>() };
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
                    var ix = new System.Collections.Generic.List<int>(); var mo = new System.Collections.Generic.List<Vector3>(); var gp = new System.Collections.Generic.List<bool>();   // gp: o vértice é da PONTA (osso Toe)
                    for (int i = 0; i < vs.Length; i++)
                    {
                        int b = bw[i].boneIndex0; if (b >= lado.Length || lado[b] != k) continue;
                        var w = paraModelo.MultiplyPoint3x4(vs[i]); ix.Add(i); mo.Add(w); gp.Add(ehPonta[b]);
                    }
                    if (ix.Count == 0) continue;
                    var escolhidos = new System.Collections.Generic.HashSet<int>();
                    // 26/11/2026 (P04 SOLA DO APOIO, Digo — medidas/sola_apoio_conf_vila_quadros.csv): a ponta dobra em relação ao pé; com um leque só
                    // para o pé inteiro o vértice mais baixo da ponta do tênis ficava de fora (pontos 0…9,9 mm acima da malha). g = 0 calcanhar, 1 ponta.
                    for (int g = 0; g < 2; g++)
                    {
                        float zMin = float.PositiveInfinity, zMax = float.NegativeInfinity; int nG = 0;
                        for (int j = 0; j < mo.Count; j++) { if (gp[j] != (g == 1)) continue; nG++; float z = Vector3.Dot(mo[j], frente); if (z < zMin) zMin = z; if (z > zMax) zMax = z; }
                        if (nG == 0) continue;
                        foreach (float th in SOLA_INCLINAR) foreach (float ph in SOLA_ROLAR)
                        {
                            var dir = Quaternion.AngleAxis(th, lateral) * Quaternion.AngleAxis(ph, frente) * Vector3.down; int melhor = -1; float mv = float.NegativeInfinity;
                            for (int j = 0; j < mo.Count; j++) { if (gp[j] != (g == 1)) continue; float v = Vector3.Dot(mo[j], dir); if (v > mv) { mv = v; melhor = j; } }
                            if (melhor >= 0) escolhidos.Add(melhor);
                        }
                        const int FAIXAS = 6; var baixo = new int[FAIXAS]; for (int j = 0; j < FAIXAS; j++) baixo[j] = -1;
                        for (int j = 0; j < mo.Count; j++)
                        {
                            if (gp[j] != (g == 1)) continue;
                            int fx = Mathf.Clamp((int)((Vector3.Dot(mo[j], frente) - zMin) / Mathf.Max(1e-5f, zMax - zMin) * FAIXAS), 0, FAIXAS - 1);
                            if (baixo[fx] < 0 || mo[j].y < mo[baixo[fx]].y) baixo[fx] = j;
                        }
                        foreach (int j in baixo) if (j >= 0) escolhidos.Add(j);
                    }
                    // a faixa de baixo inteira de cada grupo (só usada perto da câmera); acima do teto, um a cada "passoF"
                    var todos = new System.Collections.Generic.HashSet<int>(escolhidos);
                    for (int g = 0; g < 2; g++)
                    {
                        float yMinG = float.PositiveInfinity; int nF = 0;
                        for (int j = 0; j < mo.Count; j++) if (gp[j] == (g == 1) && mo[j].y < yMinG) yMinG = mo[j].y;
                        if (float.IsInfinity(yMinG)) continue;
                        for (int j = 0; j < mo.Count; j++) if (gp[j] == (g == 1) && mo[j].y <= yMinG + SOLA_FAIXA) nF++;
                        int passoF = Mathf.Max(1, Mathf.CeilToInt(nF / (float)Mathf.Max(1, SOLA_FAIXA_MAX / 2))), cF = 0;
                        for (int j = 0; j < mo.Count; j++) if (gp[j] == (g == 1) && mo[j].y <= yMinG + SOLA_FAIXA && (cF++ % passoF) == 0) todos.Add(j);
                    }
                    foreach (int j in todos)
                    {
                        var w = bw[ix[j]]; var v = vs[ix[j]]; var q = new PontoSola { ponta = ehPonta[w.boneIndex0] };
                        q.s = Mathf.Clamp(Vector3.Dot(mo[j] - pePos, frente) / Mathf.Max(0.01f, comp), -SOLA_RAMPA_FORA, 1f + SOLA_RAMPA_FORA);   // 26/11 (v6c): a posição real ao longo do pé
                        int Osso(int bi) { var t = bs[bi]; int o = ossos[k].IndexOf(t); if (o < 0) { o = ossos[k].Count; ossos[k].Add(t); } return o; }
                        float soma = 0f;
                        if (w.weight0 > 0f && w.boneIndex0 < bs.Length && bs[w.boneIndex0] != null) { q.i0 = Osso(w.boneIndex0); q.p0 = bp[w.boneIndex0].MultiplyPoint3x4(v); q.w0 = w.weight0; soma += q.w0; }
                        if (w.weight1 > 0f && w.boneIndex1 < bs.Length && bs[w.boneIndex1] != null) { q.i1 = Osso(w.boneIndex1); q.p1 = bp[w.boneIndex1].MultiplyPoint3x4(v); q.w1 = w.weight1; soma += q.w1; }
                        if (w.weight2 > 0f && w.boneIndex2 < bs.Length && bs[w.boneIndex2] != null) { q.i2 = Osso(w.boneIndex2); q.p2 = bp[w.boneIndex2].MultiplyPoint3x4(v); q.w2 = w.weight2; soma += q.w2; }
                        if (w.weight3 > 0f && w.boneIndex3 < bs.Length && bs[w.boneIndex3] != null) { q.i3 = Osso(w.boneIndex3); q.p3 = bp[w.boneIndex3].MultiplyPoint3x4(v); q.w3 = w.weight3; soma += q.w3; }
                        if (soma < 1e-4f) continue; q.w0 /= soma; q.w1 /= soma; q.w2 /= soma; q.w3 /= soma;
                        listasPerto[k].Add(q); if (escolhidos.Contains(j)) listas[k].Add(q);
                    }
                }
            }
            for (int k = 0; k < 2; k++)
            {
                if (listas[k].Count == 0) continue;
                pontosSola[k] = listas[k].ToArray(); pontosPerto[k] = listasPerto[k].ToArray(); ossosSola[k] = ossos[k].ToArray(); linhaYSola[k] = new Vector4[ossosSola[k].Length];
            }
            if (pontosSola[0] == null || pontosSola[1] == null) { pontosSola[0] = pontosSola[1] = null; pontosPerto[0] = pontosPerto[1] = null; }   // só vale com os DOIS pés medidos
        }

        // ---- 26/11/2026 (P04 SOLA DO APOIO, Criança na amarelinha 1 e Empinador_Alice): o chão é o de BAIXO DA SOLA, não o de baixo do osso.
        // Medido (sola_apoio_v5_loja_quadros.csv): chão 3,0249 sob o osso do pé e sob o da ponta × 3,0264 sob o vértice do calcanhar que
        // entrava 1,1 mm; e (sola_apoio_v5_pelada.csv) a Alice com a borda da sola sobre um objeto de 119 mm que o raio do osso não via.
        float[] ySola = new float[64]; readonly int[] iCalcAnt = { -1, -1 }, iPontaAnt = { -1, -1 };
        /// <summary>m: um ponto só toma o lugar do ponto mais baixo anterior se ficar mais que isto abaixo dele (o raio guardado continua valendo parado).</summary>
        public static float SOLA_TROCA_PONTO = 0.001f;
        /// <summary>m/s do corpo abaixo dos quais quem está sobre uma borda (guia, degrau) apoia o pé inteiro no chão mais alto.</summary>
        public static float DEGRAU_PARADO_V = 0.1f;
        /// <summary>m: o raio sob a sola só aceita CHÃO — superfície mais que isto acima do chão sob o osso (balcão, móvel, skate) não vale; fica o raio do osso.</summary>
        public static float SOLA_SO_CHAO = 0.08f;
        /// <summary>Fração do comprimento do pé até onde o chão de uma RAMPA é extrapolado além dos dois raios (bico do calçado, trás do calcanhar).</summary>
        public static float SOLA_RAMPA_FORA = 0.75f;

        /// <summary>Chão (y) embaixo do ponto p, pelo raio guardado nº i (4…7); NaN sem chão. Mesma guarda do <see cref="ChaoDoRaio"/>.</summary>
        float ChaoDoRaioEm(Vector3 p, int i)
        {
            int q = Time.frameCount;
            if (q - raioQuadro[i] > IdadeMax || Mathf.Abs(p.x - raioDe[i].x) > Tolerancia || Mathf.Abs(p.z - raioDe[i].z) > Tolerancia || Mathf.Abs(p.y - raioDe[i].y) > Tolerancia)
            {
                raioDe[i] = p; raioQuadro[i] = q;
                chaoY[i] = ChaoSobSola(p);
            }
            return chaoY[i];
        }

        /// <summary>m acima do ponto da sola de onde o raio do chão parte. 26/11/2026: com os 0,6 m do <see cref="ChaoSemMovel"/> o raio sob a
        /// borda do balcão achava o balcão (Vendedor da Reelo Bikes Vila 134–170 mm no ar em 2 quadros, sola_apoio_v6_pelada_quadros.csv).</summary>
        public static float SOLA_RAIO_ACIMA = 0.15f;

        /// <summary>Chão (y) embaixo de um ponto da SOLA: raio que parte SOLA_RAIO_ACIMA acima dele; móvel acima da base não é chão. NaN sem chão.</summary>
        float ChaoSobSola(Vector3 p)
        {
            var de = p + Vector3.up * SOLA_RAIO_ACIMA; float falta = SOLA_RAIO_ACIMA + 60f;
            for (int k = 0; k < 4; k++)
            {
                if (!Physics.Raycast(de, Vector3.down, out var h, falta, MascaraChao, QueryTriggerInteraction.Ignore)) return float.NaN;
                if (h.point.y - transform.position.y <= MOVEL_ACIMA || !Movel(h.collider)) return h.point.y;
                falta -= h.distance + 0.01f; de = h.point + Vector3.down * 0.01f;
            }
            return float.NaN;
        }

        /// <summary>Posição no mundo de um ponto da sola do pé k, pela conta da pele, na pose de agora.</summary>
        Vector3 PontoNoMundo(int k, PontoSola q)
        {
            var os = ossosSola[k]; Vector3 w = Vector3.zero;
            if (q.w0 > 0f) w += q.w0 * os[q.i0].localToWorldMatrix.MultiplyPoint3x4(q.p0);
            if (q.w1 > 0f) w += q.w1 * os[q.i1].localToWorldMatrix.MultiplyPoint3x4(q.p1);
            if (q.w2 > 0f) w += q.w2 * os[q.i2].localToWorldMatrix.MultiplyPoint3x4(q.p2);
            if (q.w3 > 0f) w += q.w3 * os[q.i3].localToWorldMatrix.MultiplyPoint3x4(q.p3);
            return w;
        }

        /// <summary>Folga (m) do vértice mais baixo do calçado (os dois pés) ao chão, na pose que está nos ossos AGORA; MaxValue = sem pontos
        /// (malha ilegível, avatar remontado, sem chão) -> quem chama usa a conta pelos ossos.</summary>
        float FolgaDaMalha()
        {
            if (pontosSola[0] == null || pontosSola[1] == null) return float.MaxValue;
            if (Time.time >= proxPerto)   // 26/11 (Digo): perto da câmera vale a faixa inteira da sola
            {
                proxPerto = Time.time + 0.5f; var camS = Camera.main;
                solaPerto = camS != null && (camS.transform.position - transform.position).sqrMagnitude < SOLA_PERTO_M * SOLA_PERTO_M;
            }
            float menor = float.MaxValue; folgaPeMalha[0] = folgaPeMalha[1] = float.MaxValue;
            for (int k = 0; k < 2; k++)
            {
                var os = ossosSola[k]; var ly = linhaYSola[k];
                for (int j = 0; j < os.Length; j++)
                {
                    if (os[j] == null) { pontosSola[0] = pontosSola[1] = null; return float.MaxValue; }   // avatar remontado: volta à conta antiga até o Usar
                    var mt = os[j].localToWorldMatrix; ly[j] = new Vector4(mt.m10, mt.m11, mt.m12, mt.m13);
                }
                var ps = solaPerto && pontosPerto[k] != null ? pontosPerto[k] : pontosSola[k];
                if (ySola.Length < ps.Length) ySola = new float[ps.Length];
                int iCalc = -1, iPonta = -1;
                for (int i = 0; i < ps.Length; i++)
                {
                    float y = 0f; Vector4 l;
                    if (ps[i].w0 > 0f) { l = ly[ps[i].i0]; y += ps[i].w0 * (l.x * ps[i].p0.x + l.y * ps[i].p0.y + l.z * ps[i].p0.z + l.w); }
                    if (ps[i].w1 > 0f) { l = ly[ps[i].i1]; y += ps[i].w1 * (l.x * ps[i].p1.x + l.y * ps[i].p1.y + l.z * ps[i].p1.z + l.w); }
                    if (ps[i].w2 > 0f) { l = ly[ps[i].i2]; y += ps[i].w2 * (l.x * ps[i].p2.x + l.y * ps[i].p2.y + l.z * ps[i].p2.z + l.w); }
                    if (ps[i].w3 > 0f) { l = ly[ps[i].i3]; y += ps[i].w3 * (l.x * ps[i].p3.x + l.y * ps[i].p3.y + l.z * ps[i].p3.z + l.w); }
                    ySola[i] = y;
                    if (ps[i].ponta) { if (iPonta < 0 || y < ySola[iPonta]) iPonta = i; } else { if (iCalc < 0 || y < ySola[iCalc]) iCalc = i; }
                }
                // o ponto do raio só troca quando outro fica SOLA_TROCA_PONTO abaixo do anterior (parado, o raio guardado continua valendo)
                int a0 = iCalcAnt[k], a1 = iPontaAnt[k];
                if (iCalc >= 0 && a0 >= 0 && a0 < ps.Length && !ps[a0].ponta && ySola[a0] <= ySola[iCalc] + SOLA_TROCA_PONTO) iCalc = a0;
                if (iPonta >= 0 && a1 >= 0 && a1 < ps.Length && ps[a1].ponta && ySola[a1] <= ySola[iPonta] + SOLA_TROCA_PONTO) iPonta = a1;
                iCalcAnt[k] = iCalc; iPontaAnt[k] = iPonta;
                // 26/11/2026 (P04): o chão de cada grupo é o do raio sob o ponto MAIS BAIXO da sola dele (antes: sob o osso do pé / da ponta)
                float chPe = iCalc >= 0 ? ChaoDoRaioEm(PontoNoMundo(k, ps[iCalc]), 4 + k) : float.NaN, chPonta = iPonta >= 0 ? ChaoDoRaioEm(PontoNoMundo(k, ps[iPonta]), 6 + k) : float.NaN;
                float chOssoPe = ChaoDoRaio(k == 0 ? peE : peD, k), chOssoPonta = ChaoDoRaio(k == 0 ? dedoE : dedoD, 2 + k);
                if (float.IsNaN(chPe) || (!float.IsNaN(chOssoPe) && chPe - chOssoPe > SOLA_SO_CHAO)) chPe = chOssoPe;
                if (float.IsNaN(chPonta) || (!float.IsNaN(chOssoPonta) && chPonta - chOssoPonta > SOLA_SO_CHAO)) chPonta = chOssoPonta;
                if (float.IsNaN(chPe)) chPe = chPonta; if (float.IsNaN(chPonta)) chPonta = chPe; if (float.IsNaN(chPe)) continue;
                float sA = iCalc >= 0 ? ps[iCalc].s : 0f, sB = iPonta >= 0 ? ps[iPonta].s : 1f;
                bool rampa = Mathf.Abs(chPonta - chPe) <= RAMPA_MAX && sB - sA > 0.2f;
                // 26/11/2026 (Morador 38 parado na borda da guia, calcanhar 5 mm dentro dela): PARADO sobre um degrau, o pé apoia no chão mais alto
                bool degrauParado = Mathf.Abs(chPonta - chPe) > RAMPA_MAX && vBaseQ < DEGRAU_PARADO_V; float chAlto = Mathf.Max(chPe, chPonta);
                for (int i = 0; i < ps.Length; i++)
                {
                    // 26/11/2026 (v6c, Biel na rampa: bico do tênis 3,9 mm dentro): em rampa o chão segue além dos dois raios (até SOLA_RAMPA_FORA do pé)
                    float ch = rampa ? chPe + (chPonta - chPe) * Mathf.Clamp((ps[i].s - sA) / (sB - sA), -SOLA_RAMPA_FORA, 1f + SOLA_RAMPA_FORA) : degrauParado ? chAlto : ps[i].ponta ? chPonta : chPe;
                    float f = ySola[i] - ch; if (f < menor) menor = f; if (f < folgaPeMalha[k]) folgaPeMalha[k] = f;
                }
            }
            return menor;
        }

        // ---- 07/12/2026 (npcs6, sentados: o Morador põe os pés ao chão medindo a MALHA da sola, não o osso)
        /// <summary>y do mundo do vértice mais baixo da sola do pé <paramref name="k"/> (0 esq., 1 dir.) na pose que está nos ossos AGORA — os mesmos
        /// pontos do calçado da <see cref="FolgaDaMalha"/>, pela conta da pele (sem assar malha). NaN sem os pontos (malha ilegível, avatar novo).</summary>
        /// <summary>07/12/2026: m do vértice mais baixo da malha da sola do pé k acima do chão (a conta da FolgaDaMalha); MaxValue sem medida.</summary>
        public float SolaAcimaDoChao(int k)
        {
            // a mesma conta do último passo (FolgaDaMalha): cada ponto da sola contra o chão sob o ponto mais baixo do seu grupo (calcanhar/ponta),
            // rampa e degrau tratados — medido 07/12: com o chão mais alto dos dois raios, correndo junto da guia a ponta 'via' a calçada (−99 mm falso)
            if (k < 0 || k > 1 || FolgaDaMalha() == float.MaxValue) return float.MaxValue;
            return folgaPeMalha[k];
        }

        public float SolaMaisBaixa(int k)
        {
            if (anim == null || k < 0 || k > 1) return float.NaN;
            if (pontosSola[0] == null && solaPe < 0f) Calibrar();
            if (pontosSola[0] == null || pontosSola[1] == null) return float.NaN;
            var os = ossosSola[k]; var ly = linhaYSola[k];
            for (int j = 0; j < os.Length; j++)
            {
                if (os[j] == null) return float.NaN;
                var mt = os[j].localToWorldMatrix; ly[j] = new Vector4(mt.m10, mt.m11, mt.m12, mt.m13);
            }
            var ps = pontosPerto[k] != null ? pontosPerto[k] : pontosSola[k];   // sentado e parado: a faixa inteira da sola (o mais baixo pode estar na dobra da ponta)
            float menor = float.PositiveInfinity;
            for (int i = 0; i < ps.Length; i++)
            {
                float y = 0f; Vector4 l;
                if (ps[i].w0 > 0f) { l = ly[ps[i].i0]; y += ps[i].w0 * (l.x * ps[i].p0.x + l.y * ps[i].p0.y + l.z * ps[i].p0.z + l.w); }
                if (ps[i].w1 > 0f) { l = ly[ps[i].i1]; y += ps[i].w1 * (l.x * ps[i].p1.x + l.y * ps[i].p1.y + l.z * ps[i].p1.z + l.w); }
                if (ps[i].w2 > 0f) { l = ly[ps[i].i2]; y += ps[i].w2 * (l.x * ps[i].p2.x + l.y * ps[i].p2.y + l.z * ps[i].p2.z + l.w); }
                if (ps[i].w3 > 0f) { l = ly[ps[i].i3]; y += ps[i].w3 * (l.x * ps[i].p3.x + l.y * ps[i].p3.y + l.z * ps[i].p3.z + l.w); }
                if (y < menor) menor = y;
            }
            return float.IsInfinity(menor) ? float.NaN : menor;
        }

        /// <summary>07/12/2026 (npcs6): ângulo canela × (tornozelo→dedos) do pé k no esqueleto de repouso do Avatar (o zero da LEI do tornozelo); NaN sem ele.</summary>
        public float NeutroTornozelo(int k)
        {
            if (anim == null || k < 0 || k > 1) return float.NaN;
            if (neutroTzDe != anim || neutroTz == null) { neutroTz = NeutroTornozelos(); neutroTzDe = anim; }
            return neutroTz[k];
        }

        // ---- 26/11/2026 (P04 SOLA DO APOIO): depois de TUDO (SolaDepoisDeTudo, ordem 20700), a sola não fica dentro do chão.
        /// <summary>m: subida máxima deste passo (acima disso é degrau/escada/pose que não é de apoio: não mexe).</summary>
        public static float SUBIR_MAX = 0.12f;
        /// <summary>Para a conferência: quantas vezes (todos os avatares) o último passo subiu um corpo.</summary>
        public static int SubidasFinais;
        /// <summary>Para a conferência: quantas vezes o último passo desceu uma criança da pipa até a sola encostar.</summary>
        public static int DescidasFinais;
        /// <summary>Na pose FINAL do quadro, se algum ponto da sola ficou abaixo do chão, sobe o quadril o que falta. Só sobe; nenhuma junta gira.</summary>
        public void SubirSeEntrou()
        {
            if (anim == null || quadril == null || solaPe < 0f || suspenso || pesoDeitado > 0f || !anim.gameObject.activeInHierarchy) return;
            float f = FolgaDaMalha(); if (f == float.MaxValue) return;
            float sobe = FOLGA_ALVO - f;
            // 07/12/2026 (medido: crianças andando com os DOIS pés 10–64 mm acima do chão em rajadas de 2–5 quadros, com o ajuste de altura já certo —
            // o que roda depois dele (limitador de pernas) levanta o pé de apoio): fora da corrida (que tem voo) a criança da pipa também DESCE até a
            // sola mais baixa encostar; o corpo inteiro desce junto, nenhuma junta gira
            if (souEmpinador && !correndoQ && sobe < -0.0002f && -sobe <= SUBIR_MAX)
            {
                var cl = personagemTrava != null ? personagemTrava.ClipeReal : null;
                if (cl == null || !cl.StartsWith("pul")) { quadril.position += Vector3.up * sobe; DescidasFinais++; if (quadrilDeixado.HasValue) { quadrilDeixado = quadril.localPosition; rotDeixada = quadril.localRotation; } }
                return;
            }
            if (sobe <= 0.0002f || sobe > SUBIR_MAX) return;
            quadril.position += Vector3.up * sobe; SubidasFinais++;
            if (quadrilDeixado.HasValue) { quadrilDeixado = quadril.localPosition; rotDeixada = quadril.localRotation; }   // a marca do "Animator não escreveu" acompanha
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

        /// <summary>
        /// 12/11/2026 (t16, Eduardo: "os cara em pé em cima do banco"): o raio do pé pegava o assento do banco (e mesa, lixeira) como
        /// chão — medido no Play: 4 de 4 sentados com o corpo 0,41–0,81 m acima, em cima do banco. Móvel mais de
        /// <see cref="MOVEL_ACIMA"/> m acima da base do morador (o motor está no chão de verdade) não é chão: o raio segue por baixo dele.
        /// </summary>
        // ---- 25/11/2026 (P04 FIX10): sola medida na MALHA do calçado contra o chão real (LEI ≤ 1 mm dentro)
        [System.NonSerialized] public float correcaoMalha;
        int quadroPose = -10; bool emPose;   // P04 FIX12
        float proxMalha; Mesh malhaSola; System.Collections.Generic.List<SkinnedMeshRenderer> smrPe; System.Collections.Generic.List<int[]> idxPe;
        void MedirSolaNaMalha()
        {
            proxMalha = Time.time + 0.4f + Random.value * 0.1f;
            var cam = Camera.main; if (cam == null || anim == null) return;
            float d2 = (anim.transform.position - cam.transform.position).sqrMagnitude; if (d2 > 150f * 150f) return;   // P04 FIX15: até 150 m (era 30)
            if (d2 > 30f * 30f) proxMalha = Time.time + 1.0f;   // P04 FIX15: longe, a cada 1 s
            if (smrPe == null)
            {
                smrPe = new System.Collections.Generic.List<SkinnedMeshRenderer>(); idxPe = new System.Collections.Generic.List<int[]>();
                foreach (var r in anim.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                {
                    var m = r.sharedMesh; if (m == null || !m.isReadable) continue; var bs = r.bones; BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { }
                    if (bs == null || bw == null || bw.Length != m.vertexCount) continue;
                    var eh = new bool[bs.Length]; bool algum = false;
                    for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; var n = bs[i].name; eh[i] = n.Contains("Foot") || n.Contains("Toe"); algum |= eh[i]; }
                    if (!algum) continue; var l = new System.Collections.Generic.List<int>();
                    for (int i = 0; i < bw.Length; i++) if (bw[i].boneIndex0 < eh.Length && eh[bw[i].boneIndex0]) l.Add(i);
                    if (l.Count > 0) { smrPe.Add(r); idxPe.Add(l.ToArray()); }
                }
            }
            if (smrPe.Count == 0) return; if (malhaSola == null) malhaSola = new Mesh();
            float menor = float.PositiveInfinity; Vector3 baixo = default; bool visivel = false;
            for (int k = 0; k < smrPe.Count; k++)
            {
                var r = smrPe[k]; if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue; visivel |= r.isVisible;
                r.BakeMesh(malhaSola, true); var M = r.transform.localToWorldMatrix; var vs = malhaSola.vertices;   // 26/11 (P04): BakeMesh(true) é no espaço do renderer (com TRS sem escala errava 7–18 mm em avatar com escala ≠ 1)
                foreach (var i in idxPe[k]) { if (i >= vs.Length) continue; var w = M.MultiplyPoint3x4(vs[i]); if (w.y < menor) { menor = w.y; baixo = w; } }
            }
            if (!visivel || float.IsInfinity(menor)) return;
            float ch = ChaoSemMovel(baixo); if (float.IsNaN(ch)) return;
            float res = menor - ch;   // > 0 no ar, < 0 dentro do chão
            if (res < -0.10f || res > 0.20f) return;   // escada/degrau/pulo: não é a sola (P04 FIX15: flutuando até 20 cm entra)
            correcaoMalha = Mathf.Clamp(correcaoMalha - (res - 0.0005f), -0.15f, 0.08f);   // P04 FIX15: Morador 04 +131 mm
        }

        float ChaoSemMovel(Vector3 p)
        {
            var de = p + Vector3.up * 0.6f; float falta = 60.6f;   // P04 FIX14: de 1,2 m achava o tampo do balcão (vendedor Reelo Bikes +810 mm)
            for (int k = 0; k < 4; k++)
            {
                if (!Physics.Raycast(de, Vector3.down, out var h, falta, MascaraChao, QueryTriggerInteraction.Ignore)) return float.NaN;
                if (h.point.y - transform.position.y <= MOVEL_ACIMA || !Movel(h.collider)) return h.point.y;
                falta -= h.distance + 0.01f; de = h.point + Vector3.down * 0.01f;
            }
            return float.NaN;
        }

        /// <summary>
        /// 16/11/2026 (t17 rodada14, prova da corrida com a pipa: ponta do pé arrastando 32–40 cm por apoio): correndo há fase de voo; pôr
        /// o pé mais baixo no chão em TODO quadro tirava o voo e arrastava a ponta na velocidade do corpo. Acima de 2,5 m/s vale a menor
        /// folga dos últimos 0,45 s (o apoio do ciclo); a janela zera quando a base sobe/desce mais de 3 cm (degrau). Abaixo: como antes.
        /// </summary>
        float FolgaDoCiclo(float f)
        {
            if (Time.frameCount == quadroCiclo)   // P04 FIX5: 2ª chamada no quadro (depois da pose): mesmo estado, sem v = 0
            {
                if (!correndoQ) return f; float m2 = f;
                for (int k = 0; k < janN; k++) if (Time.time - janT[k] <= 0.45f && janF[k] < m2) m2 = janF[k];
                return m2;
            }
            quadroCiclo = Time.frameCount;
            var b = transform.position; float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float v = temBaseAnt ? new Vector2(b.x - baseAnt.x, b.z - baseAnt.z).magnitude / dt : 0f;
            bool degrau = temBaseAnt && Mathf.Abs(b.y - baseAnt.y) > 0.03f;
            baseAnt = b; temBaseAnt = true;
            correndoQ = v >= 2.5f && !degrau; vBaseQ = v;
            if (!correndoQ) { janN = 0; return f; }
            janF[janI] = f; janT[janI] = Time.time; janI = (janI + 1) % janF.Length; if (janN < janF.Length) janN++;
            float m = f;
            for (int k = 0; k < janN; k++) if (Time.time - janT[k] <= 0.45f && janF[k] < m) m = janF[k];
            return m;
        }

        // ---- 26/11/2026 (P04, ordem do coordenador; LEI "ninguém desliza, por código"): TRAVA DO PÉ DE APOIO ANDANDO.
        // Medido pelo agente do andar: com o ritmo certo o pé de apoio do andar_jogador ainda anda 0,130 m/s nos NPCs (resíduo do clipe).
        /// <summary>Chave: true = andando (clipe andar_jogador, corpo acima de TRAVA_ANDAR_V), o pé que encosta fica preso no XZ do contato.</summary>
        public static bool TravarAndando = false;
        /// <summary>Chave da trava que já existia para a corrida (<see cref="TravarPes"/>): false = desligada (para medir ligada × desligada).</summary>
        public static bool TravarCorrendo = true;
        /// <summary>07/12/2026: trava do pé com o corpo parado (abaixo de PARADO_V m/s); solta num passo quando a pose leva o pé a mais de PARADO_LIMITE m.</summary>
        public static bool TravarParado = true;
        bool buscouEmpinador, souEmpinador;
        public static float PARADO_V = 0.05f, PARADO_LIMITE = 0.06f, PARADO_CONTATO = 0.025f, PARADO_SOLTA = 0.035f;
        /// <summary>m/s mínimos do corpo; m de folga da sola para prender e para soltar; m de correção máxima; s da volta ao clipe ao soltar.</summary>
        public static float TRAVA_ANDAR_V = 0.15f, TRAVA_ANDAR_CONTATO = 0.010f, TRAVA_ANDAR_SOLTA = 0.015f, TRAVA_ANDAR_LIMITE = 0.10f, TRAVA_ANDAR_MISTURA_S = 0.08f;
        /// <summary>Para o medidor, por NPC: quadros em que algum pé ficou travado andando (soma dos dois pés) e a maior correção aplicada (mm).</summary>
        public int TravaQuadros { get; private set; }
        public float TravaCorrecaoMaxMm { get; private set; }
        /// <summary>Para o medidor: o pé esquerdo / direito está travado agora.</summary>
        public bool TravadoE => travaA[0];
        public bool TravadoD => travaA[1];
        /// <summary>Para o medidor (todos os NPCs): quantas vezes a trava soltou porque o joelho ou o tornozelo sairiam da Biomecânica.</summary>
        public static int TravaSoltasPelaLei;
        readonly bool[] travaPonta = new bool[2];   // 07/12: o ponto preso é a ponta do pé (criança andando), senão o tornozelo
        readonly bool[] travaA = new bool[2]; readonly Vector3[] travaAP = new Vector3[2], travaAD = new Vector3[2], soltaAD = new Vector3[2]; readonly float[] soltaAT = new float[2];
        int quadroTravaA = -1; Personagem personagemTrava; bool buscouPersonagemTrava;

        // ---- 07/12/2026 (npcs6, medido no Play com o npcs_passos2_0712.cs: na PARTIDA o pé da pose de empinar/parado escorrega 17–27 cm — a raiz
        // sai a 0,73–0,91 m/s enquanto as pernas da pose ainda saem em 0,2 s; na PARADA a mistura para a pose parada arrasta o pé 5–11 cm com a raiz
        // já parada). Quem dá a partida/parada (PersonagemMovel) liga travaTransicao: o pé que encosta fica preso no XZ do contato (a mesma trava do
        // andar, sem a exigência do clipe andar_jogador nem da velocidade) até subir no passo. Parado, quando a trava acaba o pé volta à pose da
        // pose num PASSO curto (sobe PASSO_ALTURA no meio, um pé por vez) — nunca arrastado no chão. A 2ª passada do quadro (pose calculada)
        // recalcula a diferença na pose final (antes reaplicava a da 1ª, medida antes da pose).
        /// <summary>Liga a trava da transição parado ↔ andando (PersonagemMovel).</summary>
        [System.NonSerialized] public bool travaTransicao;
        /// <summary>m: diferença a partir da qual a volta à pose é um passo (abaixo, volta em TRAVA_ANDAR_MISTURA_S); m/s do passo; s mín./máx. do passo; m de altura máxima do pé no passo.</summary>
        public static float PASSO_MIN = 0.015f, PASSO_VEL = 0.6f, PASSO_MIN_S = 0.15f, PASSO_MAX_S = 0.35f, PASSO_ALTURA = 0.04f;
        /// <summary>08/12/2026: correção da trava do andar no quadro anterior (1ª passada) e deslocamento da raiz no quadro — medem o ritmo do andar.</summary>
        readonly Vector3[] andarDAnt = new Vector3[2]; readonly int[] andarQAnt = { -1, -1 }; Vector3 andarRaizAnt, andarDesloc; int andarRaizQ = -1;
        readonly bool[] travaDeTransicao = new bool[2]; readonly int[] travaAQuadro = { -1, -1 }; readonly float[] soltaDur = new float[2], soltaAlt = new float[2], travaAlt = new float[2];
        /// <summary>Para o medidor: um pé está voltando à pose num passo agora.</summary>
        public bool PassoDeVolta => (soltaAT[0] > 0f && soltaAlt[0] > 0f) || (soltaAT[1] > 0f && soltaAlt[1] > 0f);

        /// <summary>07/12/2026: joelho > 140° ou tornozelo fora de −35…+20° (relativo ao neutro do clipe) — a mesma conta da trava.</summary>
        bool PernaForaDaLei(int k, Transform coxa, Transform joelho, Transform pe, Transform dedo)
        {
            if (Vector3.Angle(joelho.position - coxa.position, pe.position - joelho.position) > 140f) return true;
            if (dedo == null) return LimitadorMoveria(k);
            if (neutroTzDe != anim || neutroTz == null) { neutroTz = NeutroTornozelos(); neutroTzDe = anim; }
            if (float.IsNaN(neutroTz[k])) return LimitadorMoveria(k);
            float rel = Vector3.Angle(pe.position - joelho.position, dedo.position - pe.position) - neutroTz[k];
            if (rel > TZ_CIMA + 1f || rel < TZ_BAIXO - 1f) return true;
            return LimitadorMoveria(k);
        }

        /// <summary>07/12/2026: crianças da pipa — o LimitePernasNpc (que roda depois) mexeria este pé? (a mesma conta dele, simulada e desfeita)</summary>
        bool LimitadorMoveria(int k)
        {
            if (!souEmpinador) return false;
            if (!buscouLimP) { buscouLimP = true; limP = GetComponent<LimitePernasNpc>(); }
            return limP != null && limP.isActiveAndEnabled && limP.MoveriaPe(k == 0);
        }
        bool buscouLimP; LimitePernasNpc limP;
        /// <summary>° antes do limite do joelho/tornozelo em que o passo da criança começa (sai do chão antes de a lei obrigar).</summary>
        public static float PASSO_EMP_MARGEM = 7f;
        bool PernaPertoDoLimite(int k, Transform coxa, Transform joelho, Transform pe, Transform dedo)
        {
            if (Vector3.Angle(joelho.position - coxa.position, pe.position - joelho.position) > 140f - PASSO_EMP_MARGEM) return true;
            if (dedo == null) return false;
            if (neutroTzDe != anim || neutroTz == null) { neutroTz = NeutroTornozelos(); neutroTzDe = anim; }
            if (float.IsNaN(neutroTz[k])) return false;
            float rel = Vector3.Angle(pe.position - joelho.position, dedo.position - pe.position) - neutroTz[k];
            return rel > TZ_CIMA - PASSO_EMP_MARGEM || rel < TZ_BAIXO + PASSO_EMP_MARGEM;
        }

        // ---- 07/12/2026 (sessão 0f182f76): PÉS DAS CRIANÇAS DA PIPA COM O CORPO PARADO OU SAINDO (< PASSO_EMP_V m/s) — regra exata.
        // A troca de pose mistura duas poses: pé = (1−w)·A + w·B; com A ≠ B o pé escorrega |A−B| no chão (medido 12–17 cm em pipa_parado ↔
        // puxar_linha ↔ andar). Regra: pé no chão fica PARADO no lugar; se a pose o leva a mais de PASSO_EMP_DIST, ele dá um PASSO (sobe
        // PASSO_EMP_H_MIN…MAX em arco, horizontal em smoothstep, um pé de cada vez); pé no ar segue a animação e prende ao encostar.
        // Abaixo de 2 cm de altura o passo percorre no máximo smoothstep(1/6) = 7,4% da distância (17 cm → 1,3 cm).
        /// <summary>m/s abaixo dos quais vale a regra; m de afastamento que dispara o passo; m de altura do passo (mín./máx.); m de folga para prender/soltar.</summary>
        public static float PASSO_EMP_V = 0.3f, PASSO_EMP_DIST = 0.03f, PASSO_EMP_H_MIN = 0.04f, PASSO_EMP_H_MAX = 0.08f, PASSO_EMP_PRENDE = 0.025f, PASSO_EMP_SOLTA = 0.035f;
        bool empAtivo; readonly bool[] empPlant = new bool[2], empPasso = new bool[2];
        readonly Vector3[] empP = new Vector3[2], empIni = new Vector3[2], empXZ = new Vector3[2];
        readonly float[] empT = new float[2], empDur = new float[2], empH = new float[2], empLift = new float[2];
        /// <summary>Para o medidor: quantos passos as crianças deram (todas) e quantas vezes a lei encurtou um apoio.</summary>
        public static int PassosEmpinador, PassosEmpinadorLei;

        void EmpComecarPasso(int k, Vector3 de, Vector3 para, bool clipeLevanta)
        {
            float dist = new Vector2(para.x - de.x, para.z - de.z).magnitude;
            empPasso[k] = true; empPlant[k] = false; empIni[k] = de; empT[k] = 0f;
            // 07/12 (medido: passo com a animação levantando o pé saía com altura 0 e ia rente ao chão 8–18 cm — arrasto): todo passo de mais de
            // PASSO_EMP_DIST sobe no meio do caminho (0,5·distância, entre H_MIN e H_MAX), por cima da altura que a animação já dá
            empH[k] = dist > PASSO_EMP_DIST ? Mathf.Clamp(0.5f * dist, PASSO_EMP_H_MIN, PASSO_EMP_H_MAX) : 0f;
            empDur[k] = clipeLevanta ? Mathf.Clamp(dist / 1.0f, 0.1f, 0.25f) : Mathf.Clamp(dist / PASSO_VEL, 0.2f, 0.35f);
            PassosEmpinador++;
        }

        /// <summary>07/12: quadro em que o Ajustar sai antes da trava — as crianças com a regra ligada seguram o pé preso (sem medir altura).</summary>
        void EmpSegurar()
        {
            if (!empAtivo || !souEmpinador || vBaseQ >= PASSO_EMP_V) return;
            bool mesmo = Time.frameCount == quadroTravaA; quadroTravaA = Time.frameCount;
            PassoEmpinador(mesmo, true);
        }

        void PassoEmpinador(bool mesmo, bool semMedida = false)
        {
            if (!empAtivo)
            {
                empAtivo = true;
                // 07/12 (medido: ao parar de andar os dois pés pulavam 15–20 cm num quadro, raiz parada — a regra prendia na pose, não onde o pé estava):
                // o pé começa onde estava NA TELA — o preso continua preso; o que estava soltando vai dali até a pose num passo
                for (int k = 0; k < 2; k++)
                {
                    var peK = k == 0 ? peE : peD;
                    bool preso = travaA[k]; var dK = k == 0 ? dedoE : dedoD; Vector3 mostrado = peK == null ? Vector3.zero : preso ? (travaPonta[k] && dK != null ? travaAP[k] - (dK.position - peK.position) : travaAP[k]) : peK.position + travaAD[k]; travaPonta[k] = false;
                    bool deslocado = peK != null && !preso && travaAD[k].sqrMagnitude > 1e-6f;
                    empPlant[k] = false; empPasso[k] = false; travaA[k] = false; soltaAT[k] = 0f; soltaAlt[k] = 0f; travaAD[k] = Vector3.zero; travaAlt[k] = 0f;
                    if (peK == null || mesmo) continue;
                    if (preso) { empPlant[k] = true; empP[k] = mostrado; empXZ[k] = mostrado; empLift[k] = 0f; }
                    else if (deslocado) { EmpComecarPasso(k, mostrado, peK.position, true); empXZ[k] = mostrado; empLift[k] = 0f; }
                }
            }
            for (int k = 0; k < 2; k++)
            {
                var pe = k == 0 ? peE : peD; if (pe == null) continue;
                var C = pe.position;
                if (!mesmo)
                {
                    // altura da sola AGORA (pose deste quadro, quadril já ajustado): osso do pé e ponta contra o chão real embaixo de cada um
                    // (medido: folga+ajuste deu −530 e −2281 mm com o pé a 5 cm do chão — não vale aqui)
                    // 07/12 (medido: pé de trás na ponta, na pose da pipa, tido como 'no ar' pelos ossos e arrastado devagar 9–16 cm): a altura é a do
                    // vértice mais baixo da MALHA da sola contra o chão real (a ponta que encosta); sem a malha, os ossos como antes
                    float fp = Folga(pe, solaPe, k), fd = Folga(k == 0 ? dedoE : dedoD, solaDedo, 2 + k), fs = SolaAcimaDoChao(k), fm = fs != float.MaxValue ? fs : Mathf.Min(fp, fd);
                    float sobra = semMedida || fm == float.MaxValue ? float.NaN : fm;
                    Vector3 xz; float lift = 0f;
                    if (empPlant[k])
                    {
                        float dist = new Vector2(C.x - empP[k].x, C.z - empP[k].z).magnitude;
                        if (!float.IsNaN(sobra) && sobra > PASSO_EMP_SOLTA) EmpComecarPasso(k, empP[k], C, true);          // a animação levanta o pé
                        else if (dist > PASSO_EMP_DIST && !empPasso[1 - k]) EmpComecarPasso(k, empP[k], C, false);       // a pose o leva longe: passo
                    }
                    if (empPasso[k])
                    {
                        empT[k] += Time.deltaTime / Mathf.Max(0.05f, empDur[k]); float t = Mathf.Min(1f, empT[k]);
                        float u = t * t * (3f - 2f * t);
                        xz = Vector3.Lerp(empIni[k], C, u); lift = empH[k] * Mathf.Sin(Mathf.PI * t);
                        if (empT[k] >= 1f) { empPasso[k] = false; empPlant[k] = !float.IsNaN(sobra) && sobra <= PASSO_EMP_PRENDE; empP[k] = C; xz = C; lift = 0f; }
                    }
                    else if (empPlant[k]) xz = empP[k];
                    else
                    {
                        xz = C;
                        if (!float.IsNaN(sobra) && sobra <= PASSO_EMP_PRENDE) { empPlant[k] = true; empP[k] = C; }
                    }
                    empXZ[k] = xz; empLift[k] = lift;
                }
                var alvo = new Vector3(empXZ[k].x, C.y + empLift[k], empXZ[k].z);
                var dd = alvo - C; if (dd.sqrMagnitude < 1e-8f) continue;
                var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var dedo = k == 0 ? dedoE : dedoD; if (coxa == null || joelho == null) continue;
                Quaternion rc = coxa.rotation, rj = joelho.rotation, rp = pe.rotation;
                var fora = joelho.position - (coxa.position + C) * 0.5f;
                var dica = joelho.position + (fora.sqrMagnitude > 1e-6f ? fora.normalized : transform.forward) * 0.3f;
                IK.DoisOssos(coxa, joelho, pe, alvo, dica, 1f); pe.rotation = rp;
                if (!PernaForaDaLei(k, coxa, joelho, pe, dedo))
                {
                    // 07/12 (medido: a lei empurrava o pé preso 4–9 cm num quadro, rente ao chão): perto do limite (PASSO_EMP_MARGEM°) o passo
                    // começa JÁ, de onde o pé está (ainda dentro da lei) — ele sai do chão em arco antes de a lei obrigar
                    if (!mesmo && empPlant[k] && !empPasso[k] && !empPasso[1 - k] && new Vector2(C.x - empP[k].x, C.z - empP[k].z).magnitude > 0.01f && PernaPertoDoLimite(k, coxa, joelho, pe, dedo)) EmpComecarPasso(k, empP[k], C, false);
                    continue;
                }
                // LEI: a maior fração do deslocamento que fica dentro da lei (busca binária, 6 passos = 1,6%); dali o pé vai à pose num PASSO
                float lo = 0f, hi = 1f;
                for (int it = 0; it < 6; it++)
                {
                    float m = 0.5f * (lo + hi); coxa.rotation = rc; joelho.rotation = rj; pe.rotation = rp;
                    IK.DoisOssos(coxa, joelho, pe, C + dd * m, dica, 1f); pe.rotation = rp;
                    if (PernaForaDaLei(k, coxa, joelho, pe, dedo)) hi = m; else lo = m;
                }
                coxa.rotation = rc; joelho.rotation = rj; pe.rotation = rp;
                if (lo > 0.001f) { IK.DoisOssos(coxa, joelho, pe, C + dd * lo, dica, 1f); pe.rotation = rp; }
                if (!mesmo)
                {
                    var ok = C + dd * lo; PassosEmpinadorLei++;
                    EmpComecarPasso(k, ok, C, false); empXZ[k] = ok; empLift[k] = empLift[k] * lo;
                }
            }
        }

        void TravarPesAndando(bool pelaMalha)
        {
            bool mesmoQuadro = Time.frameCount == quadroTravaA; quadroTravaA = Time.frameCount;   // com pose calculada o Ajustar roda 2× no quadro
            if (!mesmoQuadro) { var rpA = transform.position; andarDesloc = andarRaizQ == Time.frameCount - 1 ? rpA - andarRaizAnt : Vector3.zero; andarDesloc.y = 0f; andarRaizAnt = rpA; andarRaizQ = Time.frameCount; }
            if (!buscouPersonagemTrava) { buscouPersonagemTrava = true; personagemTrava = GetComponent<Personagem>(); }
            bool baseOk = pelaMalha && !correndoQ && !suspenso && pesoDeitado <= 0f;
            if (!buscouEmpinador) { buscouEmpinador = true; souEmpinador = GetComponent<EmpinarComoJogador>() != null; }
            // 07/12/2026 (medido: crianças andando com a ponta do pé de apoio avançando 0,18–0,36 m/s no mundo — nenhuma trava valia entre 0,3 m/s e a
            // corrida, TravarAndando é dos moradores e fica desligado): nas crianças da pipa a trava do andar vale sempre, presa na PONTA do pé
            bool valeAndar = (TravarAndando || souEmpinador) && baseOk && vBaseQ > TRAVA_ANDAR_V && personagemTrava != null && personagemTrava.ClipeReal == Personagem.ANDAR_NOVO_NPC;
            bool valeTrans = travaTransicao && baseOk;
            if (!buscouEmpinador) { buscouEmpinador = true; souEmpinador = GetComponent<EmpinarComoJogador>() != null; }
            if (souEmpinador && baseOk && vBaseQ < PASSO_EMP_V) { PassoEmpinador(mesmoQuadro); return; }
            if (empAtivo)
            {
                // 07/12: voltando a andar, a trava de andar herda o pé de onde ele está na tela (preso continua preso; o resto volta à pose suave)
                empAtivo = false;
                for (int k = 0; k < 2; k++)
                {
                    var peK = k == 0 ? peE : peD;
                    if (peK != null && !mesmoQuadro)
                    {
                        if (empPlant[k] && !empPasso[k]) { travaA[k] = true; travaPonta[k] = false; travaAP[k] = empP[k]; travaAQuadro[k] = -1; travaDeTransicao[k] = false; soltaAT[k] = 0f; }
                        else
                        {
                            var off = empXZ[k] - peK.position; off.y = 0f;
                            if (off.sqrMagnitude > 1e-6f) { soltaAD[k] = off; soltaDur[k] = Mathf.Clamp(off.magnitude / PASSO_VEL, PASSO_MIN_S, PASSO_MAX_S); soltaAT[k] = soltaDur[k]; soltaAlt[k] = 0f; }
                        }
                    }
                    empPlant[k] = false; empPasso[k] = false;
                }
            }
            // 07/12/2026 (sessão 0f182f76, medido no Play: criança PARADA trocando pose da pipa — pipa_parado/puxar_linha — com o pé escorregando
            // 6–20 cm, raiz a 0 m/s): parado, o pé que encosta fica preso; se a pose nova o leva a mais de PARADO_LIMITE, ele volta num passo curto.
            bool valeParado = TravarParado && souEmpinador && baseOk && vBaseQ < PARADO_V;
            // 07/12 (medido: pé de apoio das crianças paradas 11–29 mm acima do mais baixo — calcanhar da pose — nunca prendia e escorregava):
            // contato/solta das crianças da pipa = PARADO_CONTATO/PARADO_SOLTA (o pé plantado do medidor é até 2 cm da sua altura mínima)
            float contato = souEmpinador && !valeAndar ? PARADO_CONTATO : TRAVA_ANDAR_CONTATO, soltaH = souEmpinador && !valeAndar ? PARADO_SOLTA : TRAVA_ANDAR_SOLTA;
            Vector3 Ponto(int kk) { var pk = kk == 0 ? peE : peD; var dk = kk == 0 ? dedoE : dedoD; return travaPonta[kk] && dk != null ? dk.position : pk.position; }
            for (int k = 0; k < 2; k++)
            {
                var pe = k == 0 ? peE : peD; if (pe == null) continue;
                if (!mesmoQuadro)
                {
                    float sobra = folgaPeMalha[k] == float.MaxValue ? float.MaxValue : folgaPeMalha[k] + ajuste - FOLGA_ALVO;   // folga da sola depois do ajuste de altura
                    Vector3 d = Vector3.zero; float alt = 0f;
                    if (travaA[k])
                    {
                        d = travaAP[k] - Ponto(k); d.y = 0f;
                        // trava da transição já presa: andando, segura até o pé subir no passo do clipe (não solta no meio do apoio)
                        // 07/12 (medido quadro a quadro: Lívia/Caio a 0,02–0,08 m/s com a trava solta — buraco entre PARADO_V e TRAVA_ANDAR_V): presa de
                        // parado/transição, segura em QUALQUER velocidade até o clipe levantar o pé (sobra > TRAVA_ANDAR_SOLTA) ou passar do limite.
                        bool vale = valeAndar || valeTrans || valeParado || (travaDeTransicao[k] && baseOk && (souEmpinador || vBaseQ > TRAVA_ANDAR_V));
                        bool solta = !vale || sobra > soltaH || d.magnitude > (valeParado && !valeTrans ? PARADO_LIMITE : TRAVA_ANDAR_LIMITE);
                        int o = 1 - k;   // parado: um pé por vez — enquanto o outro volta no passo, este segura
                        if (solta && !vale && sobra <= soltaH && d.magnitude <= TRAVA_ANDAR_LIMITE && soltaAT[o] > 0f && soltaAlt[o] > 0f) solta = false;
                        if (solta)
                        {
                            // 07/12 (só crianças da pipa): soltar SEM cortar no limite — o pé estava aqui no quadro (d inteiro); o corte jogava o excesso
                            // (medido: 11–25 cm) num quadro só. Volta inteira num passo de duração pela distância.
                            travaA[k] = false; soltaAD[k] = souEmpinador ? d : Vector3.ClampMagnitude(d, TRAVA_ANDAR_LIMITE);
                            // 07/12: soltou com o pé ainda no chão = sempre um PASSO (o pé sobe e desce na pose), nunca arrastado de volta (medido: 5–18 cm)
                            bool passo = (souEmpinador || (travaDeTransicao[k] && vBaseQ <= TRAVA_ANDAR_V)) && sobra <= soltaH && soltaAD[k].magnitude > PASSO_MIN;
                            soltaDur[k] = passo || (souEmpinador && soltaAD[k].magnitude > PASSO_MIN) ? Mathf.Clamp(soltaAD[k].magnitude / PASSO_VEL, PASSO_MIN_S, PASSO_MAX_S) : TRAVA_ANDAR_MISTURA_S;
                            soltaAlt[k] = passo ? Mathf.Min(PASSO_ALTURA, 0.5f * soltaAD[k].magnitude) : 0f;
                            soltaAT[k] = soltaDur[k];
                        }
                    }
                    else if ((valeAndar || valeTrans || valeParado) && sobra <= contato && soltaAT[k] <= 0f)
                    { travaA[k] = true; travaPonta[k] = souEmpinador && valeAndar && (k == 0 ? dedoE : dedoD) != null; travaAP[k] = Ponto(k); travaDeTransicao[k] = (valeTrans || valeParado) && !valeAndar; travaAQuadro[k] = Time.frameCount; }
                    if (travaA[k]) { d = travaAP[k] - Ponto(k); d.y = 0f; TravaQuadros++; TravaCorrecaoMaxMm = Mathf.Max(TravaCorrecaoMaxMm, d.magnitude * 1000f); }
                    // 08/12/2026 (medido no Play: crianças andando com o pé da animação avançando 21–27 % da velocidade do corpo no apoio; a correção
                    // chegava a 7–9,5 cm e o pé voltava 7–16 cm arrastando): no apoio do andar, quanto a ponta da animação (antes do IK) andou para a
                    // frente no mundo ÷ quanto o corpo andou corrige o ritmo do andar desta criança (Personagem.CorrigirNaturalAndar).
                    if (travaA[k] && souEmpinador && valeAndar && personagemTrava != null && travaAQuadro[k] != Time.frameCount && andarQAnt[k] == Time.frameCount - 1 && andarDesloc.sqrMagnitude > 1e-6f)
                    {
                        var fw = andarDesloc.normalized; float w = -Vector3.Dot(d - andarDAnt[k], fw);
                        personagemTrava.CorrigirNaturalAndar(w / andarDesloc.magnitude, Time.deltaTime);
                    }
                    if (travaA[k]) { andarDAnt[k] = d; andarQAnt[k] = Time.frameCount; }
                    else if (soltaAT[k] > 0f)
                    {
                        soltaAT[k] = Mathf.Max(0f, soltaAT[k] - Time.deltaTime); float u = soltaAT[k] / Mathf.Max(0.001f, soltaDur[k]);
                        d = soltaAD[k] * u; alt = soltaAlt[k] * Mathf.Sin(Mathf.PI * (1f - u));   // passo: o pé sobe no meio do caminho e desce na pose
                        if (soltaAT[k] <= 0f) soltaAlt[k] = 0f;
                    }
                    travaAD[k] = d; travaAlt[k] = alt;
                }
                else if (travaA[k])
                {
                    // 2ª passada (pose calculada por cima): presa neste quadro = a pose final deste quadro é o ponto de contato; senão a diferença na pose final
                    if (travaAQuadro[k] == Time.frameCount) travaAP[k] = Ponto(k);
                    var d2 = travaAP[k] - Ponto(k); d2.y = 0f; travaAD[k] = d2;
                }
                var dd = travaAD[k] + Vector3.up * travaAlt[k]; if (dd.sqrMagnitude < 1e-8f) continue;
                var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var dedo = k == 0 ? dedoE : dedoD; if (coxa == null || joelho == null) continue;
                Quaternion rc = coxa.rotation, rj = joelho.rotation, rp = pe.rotation;
                var fora = joelho.position - (coxa.position + pe.position) * 0.5f;   // o joelho continua do lado em que está (mesmo plano da perna)
                var dica = joelho.position + (fora.sqrMagnitude > 1e-6f ? fora.normalized : transform.forward) * 0.3f;
                var pe0 = pe.position;
                IK.DoisOssos(coxa, joelho, pe, pe0 + dd, dica, 1f);   // presa: alvo na MESMA altura (a sola não sobe nem desce); passo de volta: sobe travaAlt
                pe.rotation = rp;
                // Biomecânica: joelho 0…140°, tornozelo −35…+20° — fora disso a perna volta e a trava solta
                bool foraDaLei = PernaForaDaLei(k, coxa, joelho, pe, dedo);
                if (foraDaLei && souEmpinador)
                {
                    // 07/12/2026 (medido no Play: Enzo/Caio/Lívia/Igor parados com UM pé pulando 12–28 cm num quadro, raiz e quadril parados; 5 soltas
                    // pela lei por segundo): a perna voltava inteira à pose num quadro. Agora: busca binária da maior fração da correção que fica na lei
                    // (6 passos = 1,6%), o pé fica ali e o resto volta num PASSO (sobe e desce) — nunca um salto.
                    float lo = 0f, hi = 1f;
                    for (int it = 0; it < 6; it++)
                    {
                        float m = 0.5f * (lo + hi); coxa.rotation = rc; joelho.rotation = rj; pe.rotation = rp;
                        IK.DoisOssos(coxa, joelho, pe, pe0 + dd * m, dica, 1f); pe.rotation = rp;
                        if (PernaForaDaLei(k, coxa, joelho, pe, dedo)) hi = m; else lo = m;
                    }
                    coxa.rotation = rc; joelho.rotation = rj; pe.rotation = rp;
                    if (lo > 0.001f) { IK.DoisOssos(coxa, joelho, pe, pe0 + dd * lo, dica, 1f); pe.rotation = rp; }
                    if (travaA[k] || soltaAT[k] > 0f) TravaSoltasPelaLei++;
                    var feito = travaAD[k] * lo; feito.y = 0f;
                    travaA[k] = false; soltaAD[k] = feito; soltaDur[k] = Mathf.Clamp(feito.magnitude / PASSO_VEL, PASSO_MIN_S, PASSO_MAX_S);
                    soltaAlt[k] = feito.magnitude > PASSO_MIN ? Mathf.Min(PASSO_ALTURA, 0.5f * feito.magnitude) : 0f; soltaAT[k] = feito.sqrMagnitude > 1e-8f ? soltaDur[k] : 0f;
                    travaAD[k] = feito; travaAlt[k] *= lo;
                }
                else if (foraDaLei)
                {
                    coxa.rotation = rc; joelho.rotation = rj; pe.rotation = rp;
                    if (travaA[k] || soltaAT[k] > 0f) TravaSoltasPelaLei++;
                    travaA[k] = false; soltaAT[k] = 0f; soltaAlt[k] = 0f; travaAD[k] = Vector3.zero; travaAlt[k] = 0f;
                }
            }
        }

        /// <summary>
        /// 16/11/2026 (t17 rodada19): correndo, a ponta do pé que encosta no chão (folga ≤ 1,5 cm) fica travada no plano onde encostou; a perna volta a
        /// ela pelo IK de dois ossos (o pé guarda o giro). Solta quando a ponta sobe ou a diferença passa de 10 cm.
        /// 07/12/2026 (npcs6, perseguição a 5,2 m/s arrastando 23–43 cm — Sofia, Nina, npcs_passos2_0712.cs): (1) a trava só prendia com a ponta do
        /// clipe a menos de 1,2 m/s no mundo; com a passada do clipe fora da velocidade do corpo a ponta passava disso e NUNCA prendia — agora prende
        /// em todo contato; (2) valia só acima de 2,5 m/s: vale também com o clipe correr tocando acima de CORRER_TRAVA_V; (3) na 2ª passada do quadro
        /// a velocidade da ponta era medida de novo (dt do quadro inteiro): agora uma vez por quadro; (4) LEI: joelho ≤ 140°, tornozelo −35…+20°, senão
        /// solta; (5) a passada do clipe acompanha a velocidade real: no apoio, a velocidade da ponta no mundo (antes do IK) corrige a velocidade
        /// natural do correr deste personagem (Personagem.CorrigirNaturalCorrer: passada × ritmo = velocidade).
        /// </summary>
        public static float CORRER_TRAVA_V = 1.5f;
        int quadroTravaC = -1; readonly int[] travaQ = { -1, -1 };
        /// <summary>07/12/2026: a trava do correr como era antes de 07/12 (df3767c4e^) — para quem NÃO é criança da pipa.</summary>
        void TravarPesAntigo()
        {
            for (int k = 0; k < 2; k++)
            {
                var dedo = k == 0 ? dedoE : dedoD; var pe = k == 0 ? peE : peD;
                if (!correndoQ || !TravarCorrendo || dedo == null || pe == null) { trava[k] = false; temDedoAnt[k] = false; continue; }
                var pAgora = dedo.position;
                float vDedo = temDedoAnt[k] ? new Vector2(pAgora.x - dedoAnt[k].x, pAgora.z - dedoAnt[k].z).magnitude / Mathf.Max(Time.deltaTime, 1e-4f) : 99f;
                dedoAnt[k] = pAgora; temDedoAnt[k] = true;
                float fo = Folga(dedo, solaDedo, 2 + k);
                if (fo == float.MaxValue || fo > 0.015f) { trava[k] = false; continue; }
                if (!trava[k]) { if (vDedo < 1.2f) { trava[k] = true; travaP[k] = pAgora; } continue; }
                var d = travaP[k] - dedo.position; d.y = 0f;
                if (d.magnitude > 0.10f) { trava[k] = false; continue; }
                if (d.sqrMagnitude < 1e-6f) continue;
                var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                if (coxa == null || joelho == null) continue;
                var giro = pe.rotation;
                IK.DoisOssos(coxa, joelho, pe, pe.position + d, joelho.position + transform.forward * 0.5f, 1f);
                pe.rotation = giro;
            }
        }

        /// <summary>07/12/2026 (crianças da pipa correndo): m de diferença até onde a trava segura (a lei e o alcance da perna limitam antes);
        /// s em que o pé solto volta à pose do clipe a partir de onde estava (antes: num quadro — salto de até 10 cm).</summary>
        public static float CORRER_LIMITE = 0.30f, CORRER_SOLTA_S = 0.10f;
        bool buscouAgTrava; UnityEngine.AI.NavMeshAgent agTrava;
        float razaoPernas;
        /// <summary>m: coxa + canela do jogador (Genies), onde a velocidade natural do correr (6,2 m/s) foi medida.</summary>
        public static float PERNA_JOGADOR = 0.668f;
        /// <summary>Pernas desta criança ÷ pernas do jogador (comprimento dos ossos, não muda com a pose); 0 sem esqueleto.</summary>
        float RazaoPernas()
        {
            if (anim == null || !anim.isHuman) return 0f;
            float soma = 0f;
            for (int k = 0; k < 2; k++)
            {
                var c = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg); var j = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var f = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); if (c == null || j == null || f == null) return 0f;
                soma += (j.position - c.position).magnitude + (f.position - j.position).magnitude;
            }
            float r = 0.5f * soma / PERNA_JOGADOR;
            return r > 0.3f && r < 1.6f ? r : 0f;
        }
        /// <summary>m/s do corpo no chão: o maior entre a base medida no quadro e a velocidade do agente de navegação (quando ele leva o corpo).</summary>
        float VelCorpo()
        {
            if (!buscouAgTrava) { buscouAgTrava = true; agTrava = GetComponent<UnityEngine.AI.NavMeshAgent>(); }
            float va = 0f;
            if (agTrava != null && agTrava.enabled && agTrava.updatePosition && agTrava.isOnNavMesh) { var v = agTrava.velocity; va = new Vector2(v.x, v.z).magnitude; }
            return Mathf.Max(vBaseQ, va);
        }
        /// <summary>Conferência: o que a trava do correr viu no último quadro (sola de cada pé, m; se estava correndo).</summary>
        [System.NonSerialized] public float[] DbgFo = new float[2]; [System.NonSerialized] public bool DbgCorre;
        readonly Vector3[] cAplic = new Vector3[2], cSolta = new Vector3[2]; readonly float[] cSoltaT = new float[2];
        void Soltar(int k) { if (trava[k] && !mesmoTravaC) { cSolta[k] = cAplic[k]; cSoltaT[k] = cAplic[k].sqrMagnitude > 1e-8f ? CORRER_SOLTA_S : 0f; } trava[k] = false; cAplic[k] = Vector3.zero; }
        bool mesmoTravaC; readonly bool[] cEspera = new bool[2], cLev = new bool[2];
        /// <summary>m: altura do arco do pé que solta da trava da corrida com a ponta ainda no chão.</summary>
        public static float CORRER_SOLTA_H = 0.04f;
        void DevolverSolto(int k)
        {
            if (cSoltaT[k] <= 0f) return;
            if (!mesmoTravaC) cSoltaT[k] = Mathf.Max(0f, cSoltaT[k] - Time.deltaTime);
            float uS = cSoltaT[k] / CORRER_SOLTA_S; var dd = cSolta[k] * uS; if (cLev[k]) dd += Vector3.up * (CORRER_SOLTA_H * Mathf.Sin(Mathf.PI * (1f - uS)));
            if (cSoltaT[k] <= 0f) cLev[k] = false; if (dd.sqrMagnitude < 1e-8f) return;
            var pe = k == 0 ? peE : peD; var dedo = k == 0 ? dedoE : dedoD;
            var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            if (pe == null || coxa == null || joelho == null) return;
            Quaternion rc = coxa.rotation, rj = joelho.rotation, giro = pe.rotation;
            IK.DoisOssos(coxa, joelho, pe, pe.position + dd, joelho.position + transform.forward * 0.5f, 1f); pe.rotation = giro;
            if (PernaForaDaLei(k, coxa, joelho, pe, dedo)) { coxa.rotation = rc; joelho.rotation = rj; pe.rotation = giro; cSoltaT[k] = 0f; }
        }

        void TravarPes()
        {
            bool mesmo = Time.frameCount == quadroTravaC; quadroTravaC = Time.frameCount; mesmoTravaC = mesmo;
            if (!buscouPersonagemTrava) { buscouPersonagemTrava = true; personagemTrava = GetComponent<Personagem>(); }
            string cr = personagemTrava != null ? personagemTrava.ClipeReal : null;
            // 07/12 (medido: correndo a 4,9 m/s, vBaseQ < 1,5 em 7 de cada 8 quadros — o corpo anda entre as chamadas de forma irregular com o
            // LOD da pose — e a trava nunca prendia): a velocidade é a do agente de navegação (contínua), ou a da base se for maior
            float vCorpo = VelCorpo();
            bool correClipe = cr != null && cr.StartsWith("correr") && vCorpo > CORRER_TRAVA_V;
            bool corre = (correndoQ || correClipe) && TravarCorrendo && !suspenso && pesoDeitado <= 0f;
            DbgCorre = corre;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            if (personagemTrava != null) { if (razaoPernas <= 0f) razaoPernas = RazaoPernas(); if (razaoPernas > 0f) personagemTrava.fatorCorrer = razaoPernas; }
            for (int k = 0; k < 2; k++)
            {
                var dedo = k == 0 ? dedoE : dedoD; var pe = k == 0 ? peE : peD;
                if (!corre || dedo == null || pe == null) { trava[k] = false; temDedoAnt[k] = false; cSoltaT[k] = 0f; cAplic[k] = Vector3.zero; continue; }
                var pAgora = dedo.position;   // ponta do clipe no mundo (antes do IK)
                float fo = Folga(dedo, solaDedo, 2 + k);
                float fsC = SolaAcimaDoChao(k); if (fsC != float.MaxValue) fo = fsC;   // 07/12: contato pela malha da sola (a ponta que encosta)
                bool contato = fo != float.MaxValue && fo <= 0.015f; DbgFo[k] = fo;
                if (!mesmo)
                {
                    // 07/12/2026 (medido: o fator aprendido no apoio caía para 0,57–0,79 — a ponta lida nos quadros em que o LOD não avalia a pose
                    // anda com o corpo — e o correr tocava 1,6× rápido: o pé de apoio escorregava para trás): o fator é a conta exata, fixa no
                    // começo do TravarPes (pernas da criança ÷ pernas do jogador, em quem os 6,2 m/s foram medidos)
                    dedoAnt[k] = pAgora; temDedoAnt[k] = true;
                }
                if (!contato) { cEspera[k] = false; Soltar(k); DevolverSolto(k); continue; }
                // 07/12 (medido: correndo, solta pela lei/limite e no quadro seguinte prendia de novo na pose — o pé pulava de volta até 30 cm no chão):
                // depois de soltar, só prende de novo quando a ponta sair do chão; até lá volta à pose em arco (DevolverSolto com CORRER_SOLTA_H)
                if (cEspera[k]) { DevolverSolto(k); continue; }
                if (!trava[k]) { trava[k] = true; travaP[k] = pAgora; travaQ[k] = Time.frameCount; continue; }
                if (mesmo && travaQ[k] == Time.frameCount) { travaP[k] = pAgora; continue; }   // presa neste quadro: vale a pose final
                var d = travaP[k] - pAgora; d.y = 0f;
                if (d.magnitude > CORRER_LIMITE) { Soltar(k); cEspera[k] = true; cLev[k] = true; DevolverSolto(k); continue; }
                if (d.sqrMagnitude < 1e-6f) { cAplic[k] = Vector3.zero; continue; }
                var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                if (coxa == null || joelho == null) continue;
                Quaternion rc = coxa.rotation, rj = joelho.rotation, giro = pe.rotation;
                IK.DoisOssos(coxa, joelho, pe, pe.position + d, joelho.position + transform.forward * 0.5f, 1f);
                pe.rotation = giro; cAplic[k] = d;
                // 07/12/2026: a lei inteira (joelho, tornozelo e o que o LimitePernasNpc corrigiria depois); fora dela, a maior fração do
                // deslocamento que fica na lei (busca binária) e o ponto preso passa a ser esse — o pé só anda o que a lei obriga
                if (PernaForaDaLei(k, coxa, joelho, pe, dedo))
                {
                    var pe0 = pe.position - Vector3.zero; coxa.rotation = rc; joelho.rotation = rj; pe.rotation = giro; var base0 = pe.position;
                    float lo = 0f, hi = 1f; var dica = joelho.position + transform.forward * 0.5f;
                    for (int it = 0; it < 6; it++)
                    {
                        float m = 0.5f * (lo + hi); coxa.rotation = rc; joelho.rotation = rj; pe.rotation = giro;
                        IK.DoisOssos(coxa, joelho, pe, base0 + d * m, dica, 1f); pe.rotation = giro;
                        if (PernaForaDaLei(k, coxa, joelho, pe, dedo)) hi = m; else lo = m;
                    }
                    coxa.rotation = rc; joelho.rotation = rj; pe.rotation = giro;
                    if (lo > 0.001f) { IK.DoisOssos(coxa, joelho, pe, base0 + d * lo, dica, 1f); pe.rotation = giro; }
                    TravaSoltasPelaLei++; cAplic[k] = d * lo; Soltar(k); cEspera[k] = true; cLev[k] = true;   // 07/12: solta (em arco) em vez de arrastar o ponto preso
                }
            }
        }

        /// <summary>
        /// 19/11/2026 (T21, Eduardo: "quando levanta do nada fica flutuando"): o chão dos pés é o cenário SEM a camada 13 (corpo físico do
        /// GTA4, CorpoAtivo). O esqueleto físico do jogador fica montado (cinemático) junto do corpo dele; numa briga colada o raio do pé do
        /// morador batia na perna/pé do jogador e o morador subia 7–12 cm (medido no Play, cambaleando a 0,2–0,7 m do jogador).
        /// </summary>
        static readonly int MascaraChao = ChaoMundo.Mascara;   // 23/11/2026 (P09): física única (era Tri.MascaraCenario & ~(1 << 13), igual)

        /// <summary>m acima da base do morador a partir dos quais um móvel (banco, mesa, lixeira) deixa de valer como chão.</summary>
        public static float MOVEL_ACIMA = 0.2f;

        /// <summary>
        /// 07/12/2026 (npcs3, medido no Play: Morador da cidade 91 na "espera" com o pé esquerdo EM CIMA do Banco_passeio_011 — osso do pé a y 0,68,
        /// raio acertando o banco a 0,60, raiz a 0,45; o chão do banco é 0,12 em Resources/bancos_cidade.json): a regra do MOVEL_ACIMA media o móvel
        /// contra a RAIZ (transform), contando que "o motor está no chão de verdade". O pedestre anda pelo NavMesh (baseOffset 0), que perto do banco
        /// ficou 0,33 m acima do chão: 0,60 − 0,45 = 0,15 ≤ 0,20 e o assento (0,48 acima do chão real) virou chão — o corpo subia para o pé apoiar
        /// nele. Agora a base é o chão FIXO (não-móvel) logo abaixo do próprio móvel; se a raiz estiver mais baixa que ele, vale a raiz (nunca aceita
        /// um móvel que a regra antiga recusava). Sem chão fixo embaixo (até <paramref name="falta"/> m), a raiz, como antes.
        /// </summary>
        float BaseMovel(RaycastHit h, float falta)
        {
            float raiz = transform.position.y;
            var de = h.point + Vector3.down * 0.01f; float resta = falta - h.distance - 0.01f;
            for (int k = 0; k < 4 && resta > 0f; k++)
            {
                if (!Physics.Raycast(de, Vector3.down, out var g, resta, MascaraChao, QueryTriggerInteraction.Ignore)) break;
                if (!Movel(g.collider)) return Mathf.Min(raiz, g.point.y);
                resta -= g.distance + 0.01f; de = g.point + Vector3.down * 0.01f;
            }
            return raiz;
        }

        /// <summary>07/12/2026 (npcs3): o colisor é de banco/mesa/lixeira (para a NavegacaoNpc não parar em cima de um).</summary>
        public static bool EhMovel(Collider c) => c != null && Movel(c);
        static readonly System.Collections.Generic.Dictionary<int, bool> moveis = new System.Collections.Generic.Dictionary<int, bool>();

        /// <summary>O colisor é de banco/mesa/lixeira (nome dele ou de até 2 pais), guardado por colisor.</summary>
        static bool Movel(Collider c)
        {
            int id = c.GetInstanceID();
            if (moveis.TryGetValue(id, out var m)) return m;
            var t = c.transform;
            for (int i = 0; i < 3 && t != null && !m; i++, t = t.parent)
            {
                var n = t.name.ToLowerInvariant();
                m = n.StartsWith("banco") || n.Contains("_banco") || n.Contains("bench") || n.Contains("mesa") || n.Contains("lixeira");
            }
            moveis[id] = m;
            return m;
        }

        float proximaBusca;

        void LateUpdate()
        {
            if (anim == null || quadril == null)
            {
                // o avatar Genies pode ser remontado (LOD, roupa): pega o visível de novo
                if (Time.time < proximaBusca) return;
                proximaBusca = Time.time + 1f;
                var av = GetComponent<AvatarJogador>();
                if (av != null && av.AnimatorVisivel != null) Usar(av.AnimatorVisivel);
                return;
            }
            if (!anim.gameObject.activeInHierarchy) return;
            // 12/11/2026 (build b7, Praça do Vento: pai e mãe do piquenique 2 a 15–62 m de altura): tudo aqui SOMA no quadril (ajuste
            // dos pés + elevação da cadeira) e conta que o Animator refez a pose no quadro. Fora da tela (culling do Animator; no
            // editor a janela Scene sempre "vê" e escondia o defeito) a pose não é refeita e a soma acumulava a cada quadro. Se o
            // quadril está exatamente como foi deixado no quadro anterior, o Animator não escreveu: não mexe.
            if (quadrilDeixado.HasValue && quadril.localPosition == quadrilDeixado.Value && quadril.localRotation == rotDeixada) return;
            LimitarTornozelos();   // 25/11/2026 (P04 TORNOZELO): LEI −35…+20° antes do ajuste de altura
            LimitarCotovelos();   // 25/11/2026 (P04 COTOVELO): LEI 0…145°
            if (limitarPunhos) LimitarPunhos();   // 26/11/2026 (P04 SENTAR): punho na LEI também no sentar/levantar pelos clipes de cadeira
            var antes = quadril.localPosition;
            Ajustar();
            // só vale como marca se este quadro mexeu (sem mexer, um clipe parado escreve o mesmo valor e pareceria "não animou")
            if (quadril.localPosition != antes) { quadrilDeixado = quadril.localPosition; rotDeixada = quadril.localRotation; }
            else quadrilDeixado = null;
        }

        Vector3? quadrilDeixado; Quaternion rotDeixada;
        /// <summary>25/11/2026 (P04 FIX3): o PoseCalculadaGenies (20000) reescreve o quadril DEPOIS deste componente (10050) — na pose de empinar a
        /// sola do calçado e o limite do tornozelo se perdiam (empinadores −14…−20 mm). Depois da pose: tornozelo na LEI e altura de novo.</summary>
        public void AjustarDepoisDaPose(Transform quadrilPose)
        {
            if (anim == null || quadril == null || !anim.gameObject.activeInHierarchy) return;
            quadroPose = Time.frameCount; emPose = true;   // P04 FIX12
            LimitarTornozelos(); Ajustar(); AfastarBracosDoTronco();   // P04 FIX6
            emPose = false;
        }
        /// <summary>25/11/2026 (P04 FIX6): na pose calculada (empinar) o braço encostava 19–23 mm DENTRO do tronco (Bento, Heitor, Mel: 6 vértices).
        /// O braço gira para fora (afasta do eixo do tronco) BRACO_AFASTAR graus no ombro; a mão continua com a mesma rotação no mundo.</summary>
        public static float BRACO_AFASTAR = 16f;   // final9: 12° deixou o Bento a 1 mm | P04 FIX12: 8° deixou 1 vértice a 1–3 mm |   // final4: 4° deixou 1 vértice a 10–16 mm
        void AfastarBracosDoTronco()
        {
            var peito = anim.GetBoneTransform(HumanBodyBones.UpperChest); if (peito == null) peito = anim.GetBoneTransform(HumanBodyBones.Chest);
            if (peito == null || quadril == null) return;
            var eixo = (peito.position - quadril.position).normalized;
            for (int k = 0; k < 2; k++)
            {
                var o = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var c = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var m = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); if (o == null || c == null || m == null) continue;
                var lado = o.position - peito.position; lado -= Vector3.Dot(lado, eixo) * eixo; if (lado.sqrMagnitude < 1e-8f) continue;
                var v = c.position - o.position; var ax = Vector3.Cross(v, lado); if (ax.sqrMagnitude < 1e-10f) continue;
                var rm = m.rotation; o.rotation = Quaternion.AngleAxis(BRACO_AFASTAR, ax.normalized) * o.rotation; m.rotation = rm;
            }
        }

        // 25/11/2026 (P04 TORNOZELO): LEI do Eduardo (14/10) — ponta do pé ≤ 20° para cima e ≤ 35° para baixo em todo quadro. A mesma medida do
        // censo (canela × pé − neutro do esqueleto de repouso do Avatar; + = ponta para cima). Fora do limite, só o PÉ gira no plano canela–pé.
        public static float TZ_CIMA = 19f, TZ_BAIXO = -34f;   // 1° de margem dentro da LEI
        float[] neutroTz; Animator neutroTzDe;
        float[] NeutroTornozelos()
        {
            var r = new[] { float.NaN, float.NaN };
            if (anim == null || anim.avatar == null || !anim.avatar.isHuman) return r;
            var hd = anim.avatar.humanDescription; var sk = new System.Collections.Generic.Dictionary<string, SkeletonBone>();
            foreach (var b in hd.skeleton) sk[b.name] = b;
            Vector3 Repouso(Transform t)
            {
                var cadeia = new System.Collections.Generic.List<Transform>(); for (var x = t; x != null && x != anim.transform; x = x.parent) cadeia.Add(x);
                var m = Matrix4x4.identity;
                for (int i = cadeia.Count - 1; i >= 0; i--) { var x = cadeia[i]; m = sk.TryGetValue(x.name, out var b) ? m * Matrix4x4.TRS(b.position, b.rotation, b.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }
                return m.GetColumn(3);
            }
            for (int k = 0; k < 2; k++)
            {
                var j = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var p = k == 0 ? peE : peD; var d = k == 0 ? dedoE : dedoD;
                if (j == null || p == null || d == null) continue;
                Vector3 J = Repouso(j), P = Repouso(p), D = Repouso(d); r[k] = Vector3.Angle(P - J, D - P);
            }
            return r;
        }
        void LimitarTornozelos()
        {
            if (anim == null) return;
            if (neutroTzDe != anim || neutroTz == null) { neutroTz = NeutroTornozelos(); neutroTzDe = anim; }
            for (int k = 0; k < 2; k++)
            {
                if (float.IsNaN(neutroTz[k])) continue;
                var j = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var p = k == 0 ? peE : peD; var d = k == 0 ? dedoE : dedoD; if (j == null || p == null || d == null) continue;
                Vector3 canela = p.position - j.position, pe = d.position - p.position;
                float rel = Vector3.Angle(canela, pe) - neutroTz[k];
                float alvo = rel > TZ_CIMA ? TZ_CIMA : rel < TZ_BAIXO ? TZ_BAIXO : rel; if (Mathf.Abs(alvo - rel) < 0.05f) continue;
                var eixo = Vector3.Cross(canela, pe); if (eixo.sqrMagnitude < 1e-10f) continue;
                var novo = Quaternion.AngleAxis(alvo - rel, eixo.normalized) * pe;   // + abre o ângulo (ponta para cima)
                p.rotation = Quaternion.FromToRotation(pe, novo) * p.rotation;
                CorrigidosTz++;
            }
        }
        /// <summary>25/11/2026 (P04 COTOVELO): flexão do cotovelo ≤ 144° (LEI 145°): só o antebraço gira no plano braço–antebraço; a mão mantém a rotação.</summary>
        void LimitarCotovelos()
        {
            if (anim == null) return;
            for (int k = 0; k < 2; k++)
            {
                var a = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var b = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var c = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                if (a == null || b == null || c == null) continue;
                Vector3 u = a.position - b.position, f = c.position - b.position; float flex = 180f - Vector3.Angle(u, f);
                if (flex <= 144f) continue; var eixo = Vector3.Cross(u, f); if (eixo.sqrMagnitude < 1e-10f) continue;
                var mao = c.rotation; b.rotation = Quaternion.AngleAxis(flex - 144f, eixo.normalized) * b.rotation; c.rotation = mao;
            }
        }
        /// <summary>P04 TORNOZELO: quantas vezes um pé foi trazido de volta à LEI (para o censo).</summary>
        public static int CorrigidosTz;

        // ------------------------------------------------------------------ 22/11/2026 (T23): corpo DEITADO no chão
        // LEI "nada entra em nada": na pose de caído (reacao_cair do T21) só os pés iam ao chão e o corpo ficava inclinado — o vértice
        // mais baixo, perto do pescoço, ficava 49 mm DENTRO do chão (medido no Play, r4–r13). Deitado (pescoço a menos de 30 cm acima do
        // quadril), o corpo inteiro é que encosta: pela MALHA visível (assada a cada DEITADO_MEDIR_S s), o ponto mais baixo da parte de
        // cima (cabeça/ombros) e o da parte de baixo (pernas/pés) vão ao chão girando o corpo um pouco em volta dos pés (≤ 10°), e
        // depois o ponto mais baixo de todos fica no chão. Entra e sai em DEITADO_MISTURA_S s, sem tranco. Sem animação nova.
        /// <summary>s entre as medições da malha do corpo deitado (a pose de caído fica parada).</summary>
        public static float DEITADO_MEDIR_S = 0.25f;
        /// <summary>s para a correção do deitado entrar/sair (queda e levantar continuam sem tranco).</summary>
        public static float DEITADO_MISTURA_S = 0.15f;
        /// <summary>Crianças da pipa: inclinação do tronco (°, da vertical) a partir da qual o corpo conta como deitado.</summary>
        public static float DEITADO_GRAUS = 60f;
        float pesoDeitado, deitadoMedidoEm = -99f, giroDeitado, subidaDeitado;
        Vector3 locCima, locBaixo, locMin; float chaoDeitado; bool temDeitado;
        Mesh malhaDeitado;
        /// <summary>T23: menor folga (m) da malha do corpo deitado ao chão depois da correção (para a prova); NaN se não deitado.</summary>
        public float FolgaDeitado { get; private set; } = float.NaN;

        void CorrigirDeitado()
        {
            var pescoco = anim.GetBoneTransform(HumanBodyBones.Neck);
            bool deitado = pescoco != null && pescoco.position.y - quadril.position.y < 0.3f;
            // 07/12/2026 (medido: criança da pipa correndo — tronco de ~33 cm inclinado 25–30° — com pescoço 29 cm acima do quadril contava como
            // deitada: a correção de deitado descia o corpo (pé 4–10 cm dentro do chão) e desligava a trava do correr): para as crianças, deitado
            // é o TRONCO a mais de DEITADO_GRAUS da vertical, pelo comprimento do próprio tronco (moradores: como antes)
            if (!buscouEmpinador) { buscouEmpinador = true; souEmpinador = GetComponent<EmpinarComoJogador>() != null; }
            if (souEmpinador && pescoco != null)
            {
                var tronco = pescoco.position - quadril.position; float L = tronco.magnitude;
                deitado = L > 1e-3f && tronco.y < L * Mathf.Cos(DEITADO_GRAUS * Mathf.Deg2Rad);
            }
            pesoDeitado = Mathf.MoveTowards(pesoDeitado, deitado ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, DEITADO_MISTURA_S));
            if (pesoDeitado <= 0f) { temDeitado = false; FolgaDeitado = float.NaN; return; }
            if (deitado && (!temDeitado || Time.time - deitadoMedidoEm > DEITADO_MEDIR_S)) MedirDeitado(pescoco);
            if (!temDeitado) return;
            if (deitado)
            {
                var wc = quadril.TransformPoint(locCima); var wb = quadril.TransformPoint(locBaixo);
                var eixo = wc - wb; eixo.y = 0f; float dist = eixo.magnitude;
                giroDeitado = 0f;
                if (dist > 0.3f)
                {
                    // quanto a parte de cima tem de subir em relação à de baixo para as duas encostarem
                    float sobe = (chaoDeitado - wc.y) - (chaoDeitado - wb.y);
                    giroDeitado = Mathf.Clamp(Mathf.Atan2(sobe, dist) * Mathf.Rad2Deg, -10f, 10f);
                }
                // subida: depois do giro, o ponto mais baixo (das 3 medidas) fica exatamente no chão
                var g = Giro(wb, eixo);
                float menor = float.MaxValue;
                foreach (var l in new[] { locCima, locBaixo, locMin })
                {
                    var w = quadril.TransformPoint(l); w = wb + g * (w - wb);
                    menor = Mathf.Min(menor, w.y - chaoDeitado);
                }
                subidaDeitado = Mathf.Clamp(-menor, -0.15f, 0.15f);
                FolgaDeitado = menor + subidaDeitado;
            }
            // aplica (misturado): gira o corpo em volta do ponto de baixo e sobe/desce
            {
                var wb = quadril.TransformPoint(locBaixo); var wc = quadril.TransformPoint(locCima);
                var eixo = wc - wb; eixo.y = 0f;
                var g = Quaternion.Slerp(Quaternion.identity, Giro(wb, eixo), pesoDeitado);
                quadril.position = wb + g * (quadril.position - wb) + Vector3.up * (subidaDeitado * pesoDeitado);
                quadril.rotation = g * quadril.rotation;
            }
        }

        /// <summary>Giro de <see cref="giroDeitado"/>° que levanta a ponta 'eixo' (horizontal, de baixo para cima) em volta do eixo lateral.</summary>
        Quaternion Giro(Vector3 pivo, Vector3 eixo)
        {
            if (eixo.sqrMagnitude < 1e-6f) return Quaternion.identity;
            var lat = Vector3.Cross(eixo.normalized, Vector3.up);
            var q = Quaternion.AngleAxis(giroDeitado, lat);
            // sinal: o giro tem de SUBIR a ponta de cima quando giroDeitado > 0
            if ((q * eixo).y * Mathf.Sign(giroDeitado) < 0f) q = Quaternion.AngleAxis(-giroDeitado, lat);
            return q;
        }

        /// <summary>Assa a malha visível e guarda (no espaço do quadril) o ponto mais baixo da parte de cima, da de baixo e de todos.</summary>
        void MedirDeitado(Transform pescoco)
        {
            deitadoMedidoEm = Time.time;
            var eixo = pescoco.position - quadril.position; eixo.y = 0f;
            if (eixo.sqrMagnitude < 1e-4f) return;
            eixo.Normalize();
            if (malhaDeitado == null) malhaDeitado = new Mesh();
            float yc = float.MaxValue, yb = float.MaxValue, ym = float.MaxValue; Vector3 pc = default, pb = default, pm = default;
            foreach (var smr in anim.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (!smr.enabled || smr.sharedMesh == null) continue;
                smr.BakeMesh(malhaDeitado, true); var m = smr.transform.localToWorldMatrix; var v = malhaDeitado.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    var w = m.MultiplyPoint3x4(v[i]);
                    float t = Vector3.Dot(w - quadril.position, eixo);
                    if (w.y < ym) { ym = w.y; pm = w; }
                    if (t > 0.15f && w.y < yc) { yc = w.y; pc = w; }        // cabeça, ombros, braços
                    if (t < -0.25f && w.y < yb) { yb = w.y; pb = w; }       // pernas e pés
                }
            }
            if (yc == float.MaxValue || yb == float.MaxValue) { temDeitado = false; return; }
            float ch = ChaoSemMovel(quadril.position);
            if (float.IsNaN(ch)) { temDeitado = false; return; }
            chaoDeitado = ch;
            locCima = quadril.InverseTransformPoint(pc); locBaixo = quadril.InverseTransformPoint(pb); locMin = quadril.InverseTransformPoint(pm);
            temDeitado = true;
        }

        void Ajustar()
        {
            // o avatar visível tem de estar onde o morador está: no plano, o quadril dele
            // segue o do motor (05/10: avatares iam parar fora do mapa, a quilômetros)
            if (quadrilMotor != null)
            {
                // em 3D: o quadril do motor está no chão de verdade (CharacterController);
                // a altura fina vem logo abaixo, pela sola (pernas Genies ≠ pernas do motor)
                var d = quadrilMotor.position - quadril.position;
                if (suspenso) d.y = 0f;   // 25/11/2026 (P04 FIX8): sentado, a altura vem do clipe sentado (o motor tinha o quadril EM PÉ, ~1,09 m)
                if (d.sqrMagnitude > 1e-6f) quadril.position += d;
            }
            ElevacaoAplicada = 0f;
            // 11/11/2026 (item 4, menino sentado dentro da cadeira, voltou): avatar montado JÁ sentado (1ª montagem ou remontagem da
            // desmontagem por distância de 06/11) nunca teve o ajuste dos pés (primeiro = true) e o quadril ficava na altura do quadril
            // do motor antigo — corpo sem base, e a elevação medida/guardada da cadeira não batia. Agora, no 1º quadro com pés
            // calibrados, os pés vão ao chão (pose sentada no chão) durante ASSENTAR_S s — a pose do avatar recém-montado ainda está
            // misturando (medido: ajuste +4,1 cm no 1º quadro x −5,1 cm na pose sentada) — e esse ajuste é que fica congelado; a
            // elevação vem por cima.
            if (suspenso && !primeiro && Time.time - usadoEm > ASSENTAR_S)
            {
                // 03/11/2026: sentado na cadeira os pés ficam pendurados: o ajuste fica congelado (o pé não puxa o quadril para o chão)
                if (!primeiro && !alturaPelaMalha) quadril.position += Vector3.up * Mathf.Max(0f, ajuste);   // P04 FIX6   // 25/11/2026 (P04 patch 13b): o ajuste dos pés nunca DESCE quem está sentado
                congelado = ajuste; soltando = SOLTAR_S;
                Elevar();
                LevantarCoxas();   // 25/11/2026 (P04 patch 12)
                AfastarMaos();   // P04 patch 12 v2
                LimitarPunhos();   // 26/11/2026 (P04 SENTAR): LEI ±80° (sentado nos clipes de cadeira o punho chegava a 108°)
                // 07/12/2026 (npcs3): sentado no BANCO com os pés ao chão do Morador, eles vão ao chão AQUI, depois de tudo que mexe no quadril
                // (motor, ajuste congelado, elevação e frente do AssentoNpc, coxas) — ver pesSentadoDepois. O LimitarSentado não roda nesse caso: ele
                // mediria os pés ainda na pose do clipe (pendurados) e desceria a pelve para DENTRO do assento medido na malha pelo AssentoNpc.
                if (pesSentadoDepois != null) { pesSentadoDepois(anim); LimitarTornozelos(); LimitarPunhos(); }   // npcs6: LEI do tornozelo/punho também depois dos pés ao chão
                else if (!alturaPelaMalha) LimitarSentado();   // P04 FIX6 | t08 12/11/2026: sentado nunca sobe acima da cadeira ("o cara voando")
                // PlantarNaCadeira();   // 25/11/2026 (P04 patch 7, fica na V5): SAI — girava o pé para plantar (−45°/−37°, LEI −35°)  (23/11/2026 (P04): pés no chão pela canela/ponta do pé, coxa e quadril como a medida deixou
                return;
            }
            if (solaPe < 0f && !Calibrar()) { EmpSegurar(); Elevar(); return; }
            float f = Mathf.Min(Folga(peE, solaPe, 0), Folga(peD, solaPe, 1), Folga(dedoE, solaDedo, 2), Folga(dedoD, solaDedo, 3));
            if (f == float.MaxValue) { EmpSegurar(); Elevar(); return; }
            float fMalha = FolgaDaMalha(); bool pelaMalha = fMalha != float.MaxValue;   // 25/11/2026 (P04 SOLA DO APOIO)
            if (pelaMalha) { f = fMalha - FOLGA_ALVO; correcaoMalha = 0f; }
            f = FolgaDoCiclo(f);
            float alvo = -f;
            // exato a cada quadro: a pose é refeita todo quadro, e qualquer suavização deixava
            // o pé fora do chão enquanto o morador anda (05/10: até 2 m de diferença entre quadros)
            ajuste = alvo;
            // 03/11/2026: ao soltar (levantar da cadeira) o ajuste congelado vai ao do chão em SOLTAR_S s, sem tranco
            if (soltando > 0f && !primeiro)
            {
                soltando = Mathf.Max(0f, soltando - Time.deltaTime);
                ajuste = Mathf.Lerp(alvo, congelado, SOLTAR_S > 0f ? soltando / SOLTAR_S : 0f);
            }
            else soltando = 0f;
            primeiro = false;
            quadril.position += Vector3.up * (ajuste + correcaoMalha);   // P04 FIX10: + resíduo medido na malha do calçado
            if (pelaMalha) PlantarOutroPe();   // 25/11/2026 (P04 SOLA DO APOIO): parado, o outro pé também encosta
            if (!pelaMalha && Time.time >= proxMalha && (emPose || Time.frameCount - quadroPose > 2)) MedirSolaNaMalha();   // P04 FIX12: com pose calculada, só depois dela | SOLA DO APOIO: só sem os pontos da sola
            CorrigirDeitado();   // 22/11/2026 (T23): deitado, o corpo inteiro encosta no chão (não só os pés)
            Residuo = f + ajuste;
            if (!buscouEmpinador) { buscouEmpinador = true; souEmpinador = GetComponent<EmpinarComoJogador>() != null; }
            if (souEmpinador) TravarPes(); else TravarPesAntigo();   // 07/12/2026: moradores com a trava do correr de antes de 07/12 (estavam certos)
            TravarPesAndando(pelaMalha);   // 26/11/2026 (P04): pé de apoio preso no lugar também ANDANDO (chave TravarAndando)
            if (suspenso) { congelado = ajuste; soltando = SOLTAR_S; }   // 11/11/2026: sentado já na montagem — congela daqui
            Elevar();
        }

        /// <summary>
        /// t08 12/11/2026 (Eduardo, vídeo "Npcs voando": "O cara voando. Normal a pipa, né?" — pai do piquenique 2 da Praça do Vento
        /// sentado no céu, entre as pipas): sentado na cadeira, o ajuste congelado e a elevação são SOMADOS ao quadril sem olhar o chão.
        /// Quadro em que o Animator não reescreve o quadril e escapa da marca de cima (build b8, mesmo com ela: 2,9 → 4,2 → 5,6 m) soma
        /// de novo e o corpo sobe sem parar. Aqui a sola mede o chão de verdade: o pé mais baixo do sentado nunca fica mais que
        /// <see cref="elevacao"/> + <see cref="SENTADO_FOLGA_MAX"/> acima do chão; se ficar, o corpo desce até esse limite.
        /// No quadro certo a sola está exatamente na elevação (o congelado pôs o pé da pose sentada no chão) e nada muda.
        /// </summary>
        void LimitarSentado()
        {
            float f = Mathf.Min(Folga(peE, solaPe, 0), Folga(peD, solaPe, 1), Folga(dedoE, solaDedo, 2), Folga(dedoD, solaDedo, 3));
            if (f == float.MaxValue) return;
            float max = Mathf.Max(0f, elevacao) + SENTADO_FOLGA_MAX;
            if (f <= max) return;
            quadril.position += Vector3.up * (max - f);
            CorrecaoSentado = f - max; SentadosCorrigidos++;
        }


        // ------------------------------------------------------------------ 23/11/2026 (P04): sentado na CADEIRA ou no BANCO, pés no chão
        // Foto do Eduardo (piquenique, cadeira de plástico): "porque não corrigiu de todos os NPCs que sentam em bancos e cadeiras?".
        // A cadeira do Morador (Objetos.MedirCadeira) já põe o bumbum no assento medindo a MALHA (0 vértices dentro), subindo o corpo
        // a elevação medida (~12 cm no adulto), e os pés ficavam pendurados no ar (suspenso). Aqui, com a cadeira JÁ MEDIDA, cada
        // pé desce até o chão SEM mexer na coxa nem no quadril (o que a medida deixou fora do assento continua fora):
        //   1) a canela gira no joelho até CADEIRA_CANELA_MAX° com o pé na mesma inclinação no mundo (sola paralela ao chão);
        //   2) se ainda faltar, a ponta do pé desce (flexão plantar) até a LEI: no máximo TORNOZELO_PONTA_MAX° abaixo do neutro do
        //      avatar em pé (CLAUDE.md: 35°, com 2° de margem), como gente em cadeira alta, na ponta dos pés.
        // Joelho sempre dentro de CADEIRA_JOELHO_MIN…CADEIRA_JOELHO_MAX°. Sem alcance (criança em cadeira de adulto), o resto fica
        // pendurado, como gente.
        /// <summary>P04: ida à frente (m, mundo) do corpo sentado no BANCO (AssentoNpc), somada junto com a <see cref="elevacao"/>.</summary>
        [System.NonSerialized] public Vector3 frente;
        /// <summary>P04: ida à frente de fato aplicada no último LateUpdate (a medida do assento desconta).</summary>
        public Vector3 FrenteAplicada { get; private set; }
        /// <summary>P04: pés ao chão sentado (cadeira: Morador; banco: AssentoNpc), só depois da medida do assento na malha.</summary>
        [System.NonSerialized] public bool plantarSentado;
        /// <summary>P04: graus máximos que a canela gira no joelho para o pé chegar ao chão (o tornozelo muda o mesmo tanto).</summary>
        public static float CADEIRA_CANELA_MAX = 12f;
        /// <summary>P04 (LEI): joelho só dobra 0…140°.</summary>
        public static float CADEIRA_JOELHO_MAX = 140f, CADEIRA_JOELHO_MIN = 2f;
        /// <summary>P04 (LEI 35° para baixo, 20° para cima, 2° de margem): limites do tornozelo em relação ao neutro em pé.</summary>
        public static float TORNOZELO_PONTA_MAX = 33f, TORNOZELO_CIMA_MAX_CAD = 18f;
        /// <summary>P04: tolerância (m) da sola ao chão (LEI do contato: ≤ 8 mm).</summary>
        public static float CADEIRA_CONTATO = 0.004f;
        /// <summary>P04, para a prova: maior folga sola→chão (m) depois do ajuste; maior dobra do joelho (°); tornozelo em relação ao
        /// neutro (°, + = ponta para cima) mais longe do neutro; e se algum pé ficou pendurado (não alcançou).</summary>
        public float CadeiraFolgaPe { get; private set; } = float.NaN;
        public float CadeiraJoelho { get; private set; }
        public float CadeiraTornozelo { get; private set; }
        public bool CadeiraPendurado { get; private set; }
        readonly float[] neutroTornozelo = { float.NaN, float.NaN };
        Animator neutroDe;

        void PlantarNaCadeira()
        {
            if (!plantarSentado || anim == null || solaPe < 0f) { CadeiraFolgaPe = float.NaN; return; }
            if (neutroDe != anim) MedirNeutroCadeira();
            CadeiraFolgaPe = 0f; CadeiraJoelho = 0f; CadeiraTornozelo = 0f; CadeiraPendurado = false;
            for (int k = 0; k < 2; k++)
            {
                var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var pe = k == 0 ? peE : peD; var dedo = k == 0 ? dedoE : dedoD;
                if (coxa == null || joelho == null || pe == null) continue;
                float fp = Folga(pe, solaPe, k), fd = Folga(dedo, solaDedo, 2 + k);
                if (fp == float.MaxValue) continue;
                // chão embaixo do calcanhar e da ponta (guardado: os ossos vão girar e a conta é refeita sem novos raios)
                float chP = pe.position.y - solaPe - fp;
                Quaternion joelho0 = joelho.rotation, pe0 = pe.rotation;
                bool temDedo = dedo != null && fd != float.MaxValue;
                float chD = temDedo ? dedo.position.y - solaDedo - fd : 0f;
                float Sobra() => Mathf.Min(pe.position.y - solaPe - chP, temDedo ? dedo.position.y - solaDedo - chD : float.MaxValue);
                if (Mathf.Abs(Sobra()) > CADEIRA_CONTATO)
                {
                    // 1) canela no joelho, pé com a mesma inclinação no mundo
                    var eixo = Vector3.Cross(joelho.position - coxa.position, pe.position - joelho.position);
                    if (eixo.sqrMagnitude > 1e-8f)
                    {
                        eixo.Normalize();
                        var r0 = joelho.rotation; var rp = pe.rotation; float melhor = 0f, s0 = Sobra(), sMelhor = Mathf.Abs(s0);
                        for (int lado = 0; lado < 2; lado++)
                        {
                            float sinal = lado == 0 ? 1f : -1f, lo = 0f, hi = CADEIRA_CANELA_MAX;
                            for (int it = 0; it < 12; it++)
                            {
                                float mid = 0.5f * (lo + hi), th = mid * sinal;
                                joelho.rotation = Quaternion.AngleAxis(th, eixo) * r0; pe.rotation = rp;
                                float s = Sobra(), dobra = Vector3.Angle(joelho.position - coxa.position, pe.position - joelho.position);
                                bool lei = dobra >= CADEIRA_JOELHO_MIN && dobra <= CADEIRA_JOELHO_MAX && TornozeloNaLei(joelho, pe, dedo, k);
                                if (lei && Mathf.Abs(s) < sMelhor) { sMelhor = Mathf.Abs(s); melhor = th; }
                                if (lei && Mathf.Sign(s) == Mathf.Sign(s0) && Mathf.Abs(s) > CADEIRA_CONTATO) lo = mid; else hi = mid;
                            }
                        }
                        joelho.rotation = Quaternion.AngleAxis(melhor, eixo) * r0; pe.rotation = rp;
                    }
                    // 2) ponta do pé para baixo (flexão plantar), até a LEI
                    if (Sobra() > CADEIRA_CONTATO && temDedo)   // só a ponta para BAIXO (pé no ar); pé abaixo do chão fica com a canela
                    {
                        var fr = dedo.position - pe.position; fr.y = 0f;
                        if (fr.sqrMagnitude > 1e-6f)
                        {
                            var eixoLado = Vector3.Cross(Vector3.up, fr.normalized);
                            var rp = pe.rotation; float melhor = 0f, s0 = Sobra(), sMelhor = s0;
                            for (int lado = 0; lado < 2; lado++)
                            {
                                float sinal = lado == 0 ? 1f : -1f, lo = 0f, hi = TORNOZELO_PONTA_MAX + TORNOZELO_CIMA_MAX_CAD;
                                for (int it = 0; it < 12; it++)
                                {
                                    float mid = 0.5f * (lo + hi), fi = mid * sinal;
                                    pe.rotation = Quaternion.AngleAxis(fi, eixoLado) * rp;
                                    float s = Sobra(); bool lei = TornozeloNaLei(joelho, pe, dedo, k);
                                    if (lei && s > -CADEIRA_CONTATO && s < sMelhor) { sMelhor = s; melhor = fi; }
                                    if (lei && s > CADEIRA_CONTATO) lo = mid; else hi = mid;
                                }
                            }
                            pe.rotation = Quaternion.AngleAxis(melhor, eixoLado) * rp;
                        }
                    }
                }
                float sobra = Sobra();
                // não alcançou (criança/pessoa baixa no banco ou na cadeira de adulto, revisão do T29 23/11): pé pendurado NATURAL, como
                // o clipe deixou (joelho ~90°, tornozelo neutro) — nada de ponta esticada no ar
                if (sobra > 0.008f) { joelho.rotation = joelho0; pe.rotation = pe0; sobra = Sobra(); CadeiraPendurado = true; }
                CadeiraFolgaPe = Mathf.Max(CadeiraFolgaPe, sobra);
                CadeiraJoelho = Mathf.Max(CadeiraJoelho, Vector3.Angle(joelho.position - coxa.position, pe.position - joelho.position));
                float tz = TornozeloRel(joelho, pe, dedo, k);
                if (!float.IsNaN(tz) && Mathf.Abs(tz) > Mathf.Abs(CadeiraTornozelo)) CadeiraTornozelo = tz;
            }
        }

        /// <summary>P04: (canela × pé) − neutro em pé, em graus; + = ponta para cima. NaN sem dedo ou sem neutro.</summary>
        float TornozeloRel(Transform joelho, Transform pe, Transform dedo, int k)
        {
            if (dedo == null || float.IsNaN(neutroTornozelo[k])) return float.NaN;
            return Vector3.Angle(pe.position - joelho.position, dedo.position - pe.position) - neutroTornozelo[k];
        }

        bool TornozeloNaLei(Transform joelho, Transform pe, Transform dedo, int k)
        {
            float r = TornozeloRel(joelho, pe, dedo, k);
            return float.IsNaN(r) || (r >= -TORNOZELO_PONTA_MAX && r <= TORNOZELO_CIMA_MAX_CAD);
        }

        /// <summary>P04: neutro do tornozelo (canela × pé) do avatar EM PÉ, pelos bindposes da malha (pose de ligação).</summary>
        void MedirNeutroCadeira()
        {
            neutroDe = anim; neutroTornozelo[0] = neutroTornozelo[1] = float.NaN;
            var smrs = anim.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int k = 0; k < 2; k++)
            {
                var j = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var p = k == 0 ? peE : peD; var d = k == 0 ? dedoE : dedoD;
                if (j == null || p == null || d == null) continue;
                foreach (var r in smrs)
                {
                    if (r.sharedMesh == null) continue;
                    var bs = r.bones; var bp = r.sharedMesh.bindposes;
                    int ij = System.Array.IndexOf(bs, j), ip = System.Array.IndexOf(bs, p), id = System.Array.IndexOf(bs, d);
                    if (ij < 0 || ip < 0 || id < 0 || ij >= bp.Length || ip >= bp.Length || id >= bp.Length) continue;
                    Vector3 J = bp[ij].inverse.GetColumn(3), P = bp[ip].inverse.GetColumn(3), D = bp[id].inverse.GetColumn(3);
                    neutroTornozelo[k] = Vector3.Angle(P - J, D - P);
                    break;
                }
            }
        }

        /// <summary>t08: m acima da elevação da cadeira que a sola do sentado pode ficar (balanço do pé pendurado na pose).</summary>
        public static float SENTADO_FOLGA_MAX = 0.05f;
        /// <summary>t08: quadros em que algum sentado estava subindo sozinho e foi trazido de volta (para a prova).</summary>
        public static int SentadosCorrigidos;
        /// <summary>t08: última descida (m) aplicada neste morador pelo <see cref="LimitarSentado"/>.</summary>
        public float CorrecaoSentado { get; private set; }

        /// <summary>03/11/2026: sobe o corpo inteiro (raiz da pose = quadril) <see cref="elevacao"/> m, depois do ajuste dos pés.</summary>
        /// <summary>25/11/2026 (P04 patch 12): sobe as duas coxas coxaAlto graus em volta do eixo lateral do quadril (o joelho SOBE) e devolve a canela à
        /// mesma orientação no mundo (o joelho dobra os mesmos graus a mais; o pé, filho da canela, não muda). Biomecanica: quadril −20…125°, joelho 0…140°.</summary>
        void LevantarCoxas()
        {
            if (coxaAlto <= 0.01f || anim == null || quadril == null) return;
            var lado = quadril.right;
            for (int k = 0; k < 2; k++)
            {
                var cx = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var jx = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                if (cx == null || jx == null) continue;
                var canela = jx.rotation; float yAntes = jx.position.y;
                cx.rotation = Quaternion.AngleAxis(-coxaAlto, lado) * cx.rotation;
                if (jx.position.y < yAntes) cx.rotation = Quaternion.AngleAxis(2f * coxaAlto, lado) * cx.rotation;   // o joelho tem de SUBIR
                jx.rotation = canela;
            }
        }

        /// <summary>P04 patch 12 v2: a mão sai do tampo pela pose do BRAÇO — IK de dois ossos (ombro/cotovelo) leva o pulso maoSobe para cima, cotovelo
        /// para fora do corpo, rotação da mão mantida. Medido fora do Unity no Banco_027 (pele real): +6 cm zera, cotovelo 7° -> 67° (lei 0–145).</summary>
        void AfastarMaos()
        {
            if (anim == null || maoSobe == null) return;
            for (int k = 0; k < 2; k++)
            {
                if (maoSobe[k] <= 0.0005f) continue;
                var a = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var b = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var c = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                if (a == null || b == null || c == null) continue;
                var rotMao = c.rotation; var meio = (a.position + c.position) * 0.5f; var fora = b.position - meio; if (fora.sqrMagnitude < 1e-6f) fora = (k == 0 ? -1f : 1f) * transform.right;
                IK.DoisOssos(a, b, c, c.position + Vector3.up * maoSobe[k], b.position + fora.normalized * 0.3f, 1f);
                c.rotation = rotMao;
            }
        }

        /// <summary>26/11/2026 (P04 SENTAR): graus máximos entre o antebraço e a mão (LEI do punho ±80°, 2° de margem), só sentado.</summary>
        public static float PUNHO_MAX = 78f;
        /// <summary>O Morador liga enquanto toca os clipes de cadeira (sentar, sentado, levantar): o punho é limitado em todo quadro.</summary>
        [System.NonSerialized] public bool limitarPunhos;
        void LimitarPunhos()
        {
            if (anim == null) return;
            for (int k = 0; k < 2; k++)
            {
                var b = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var c = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                var d = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                if (b == null || c == null || d == null) continue;
                Vector3 ante = c.position - b.position, mao = d.position - c.position; float ang = Vector3.Angle(ante, mao);
                if (ang <= PUNHO_MAX) continue; var eixo = Vector3.Cross(mao, ante); if (eixo.sqrMagnitude < 1e-10f) continue;
                c.rotation = Quaternion.AngleAxis(ang - PUNHO_MAX, eixo.normalized) * c.rotation;   // só a mão gira, de volta para o eixo do antebraço
            }
        }

        void Elevar()
        {
            FrenteAplicada = Vector3.zero;
            if (frente.sqrMagnitude > 1e-10f) { quadril.position += frente; FrenteAplicada = frente; }   // 23/11/2026 (P04): banco (AssentoNpc)
            if (Mathf.Abs(elevacao) < 1e-5f) return;
            quadril.position += Vector3.up * elevacao;
            ElevacaoAplicada = elevacao;
        }

        /// <summary>
        /// 03/11/2026 (morador sentado na cadeira de adulto): true = pés soltos do chão, o ajuste do quadril fica congelado no último
        /// valor (os pés ficam pendurados). Quem liga/desliga é o Morador; ao desligar, o ajuste volta ao do chão em SOLTAR_S s.
        /// </summary>
        [System.NonSerialized] public bool suspenso;
        /// <summary>25/11/2026 (P04 FIX6): a altura do sentado vem SÓ da medida na malha (Morador/CadeiraConferida): sem congelado dos pés nem LimitarSentado.</summary>
        [System.NonSerialized] public bool alturaPelaMalha;
        /// <summary>
        /// 07/12/2026 (npcs3, medido no Play: sentados no banco com o osso do pé 226–377 mm acima do chão). O Morador (ordem 100) punha os pés no
        /// chão no LateUpdate dele (PesAoChao) e DEPOIS este componente (ordem 10050) somava ao quadril o ajuste congelado, a elevação e a frente do
        /// AssentoNpc — o quadril é pai da perna, então o pé subia junto: Editor.log de 07/12, "Morador da cidade 33 … subida 12,6 cm",
        /// "… 92 … subida 11,0 cm", "… 96 … subida 6,3 cm" (frente 14–24 cm). Quem pede os pés ao chão do banco põe aqui a conta (a mesma IK); ela roda
        /// no fim do ramo sentado do Ajustar, com o quadril já no lugar final. Nulo = como antes.
        /// </summary>
        [System.NonSerialized] public System.Action<Animator> pesSentadoDepois;
        /// <summary>25/11/2026 (P04 patch 12): graus que a coxa sobe sentado (o AssentoNpc mede e sobe 10–25° quando a pele atrás do joelho entraria no tampo).</summary>
        [System.NonSerialized] public float coxaAlto;
        /// <summary>P04 patch 12 v2: metros que cada mão (0 esq., 1 dir.) sobe sentado para sair do tampo — pelo braço (IK), a mão mantém a rotação.</summary>
        [System.NonSerialized] public float[] maoSobe = new float[2];
        /// <summary>03/11/2026: elevação (m) do corpo somada depois dos pés (bumbum no assento). O Morador já manda misturada.</summary>
        [System.NonSerialized] public float elevacao;
        /// <summary>s para o ajuste congelado voltar ao ajuste com os pés no chão.</summary>
        public static float SOLTAR_S = 0.3f;
        float congelado, soltando;
        /// <summary>11/11/2026: s depois do <see cref="Usar"/> em que o sentado ainda segue o chão antes de congelar o ajuste.</summary>
        public static float ASSENTAR_S = 1.0f;
        float usadoEm;
        /// <summary>11/11/2026: a altura do corpo já está assentada (pés calibrados e passado ASSENTAR_S do Usar): a cadeira pode ser medida.</summary>
        public bool Assentado => anim != null && !primeiro && Time.time - usadoEm > ASSENTAR_S;

        /// <summary>Elevação (m) de fato aplicada no último LateUpdate (a medida da cadeira desconta).</summary>
        public float ElevacaoAplicada { get; private set; }
        /// <summary>Sola mais baixa menos o chão depois do ajuste (m): para conferência.</summary>
        public float Residuo { get; private set; } = float.NaN;
        public float Ajuste => ajuste;
    }
}
