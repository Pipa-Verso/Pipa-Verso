using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Contato de verdade na luta (09/10/2026, Eduardo: "os golpes nem sequer estão acertando os NPCs e os golpes deles nem sequer
    /// acertam o corpo do jogador… quero idêntico ao GTA"). Antes o acerto era só "tem alguém a 1,1 m na frente": o punho parava no
    /// ar ou atravessava. Agora, como no GTA:
    ///  • MIRA: socos no rosto, chutes/teep/joelhada no tronco, no corpo de verdade de quem apanha (ossos do avatar Genies);
    ///  • PASSO ATÉ O ALVO: quem bate vira para o alvo e o corpo avança (ou recua) durante a preparação do golpe até a ponta medida
    ///    no esqueleto (<see cref="PoseCalculadaGenies.PontaDoGolpe"/>) chegar à superfície do alvo no quadro do impacto; nunca
    ///    entra no corpo do outro (centros a pelo menos <see cref="DIST_MIN"/>);
    ///  • ACERTO SÓ COM CONTATO: a ponta (nós dos dedos, pé, joelho) precisa encostar na cabeça ou no tronco perto do impacto.
    /// </summary>
    public static class CorpoLuta
    {
        /// <summary>Distância mínima entre os centros dos dois corpos (m): ombro com ombro, nunca um dentro do outro.</summary>
        public const float DIST_MIN = 0.46f;
        /// <summary>Quanto o passo pode avançar/recuar para encaixar o golpe (m).</summary>
        public const float PASSO_MAX = 1.05f, RECUO_MAX = 0.30f;   // investida: de até ~1,7 m o golpe ainda chega (o GTA também avança)
        /// <summary>Quadros antes/depois do impacto em que o contato vale.</summary>
        public const float JANELA_ANTES = 2f, JANELA_DEPOIS = 4f;
        const float RAIO_PUNHO = 0.05f;

        public static Animator Anim(Jogador j) => j != null && j.personagem != null ? j.personagem.Animator : null;

        public static Animator Anim(Morador m)
        {
            if (m == null) return null;
            var av = m.GetComponent<Avatares.AvatarJogador>();
            return av != null && av.Pronto ? av.AnimatorVisivel : null;
        }

        /// <summary>19/11/2026 (T21): o corpo está deitado (pescoço a menos de 30 cm acima do quadril).</summary>
        public static bool Deitado(Animator a)
        {
            if (a == null) return false;
            var q = a.GetBoneTransform(HumanBodyBones.Hips); var n = a.GetBoneTransform(HumanBodyBones.Neck);
            return q != null && n != null && n.position.y - q.position.y < 0.3f;
        }

        /// <summary>
        /// 19/11/2026 (T21): costela de quem está deitado (40 % do quadril ao pescoço) e o LADO do tronco virado para quem chuta
        /// (perpendicular ao corpo, no plano) — quem chuta fica ao lado do tronco, não em cima das pernas.
        /// </summary>
        public static Vector3 CentroDeitado(Animator a, Vector3 deOnde, out Vector3 lado)
        {
            var q = a.GetBoneTransform(HumanBodyBones.Hips).position; var n = a.GetBoneTransform(HumanBodyBones.Neck).position;
            var c = Vector3.Lerp(q, n, 0.4f);
            var eixo = n - q; eixo.y = 0f; eixo = eixo.sqrMagnitude > 1e-4f ? eixo.normalized : Vector3.forward;
            var perp = new Vector3(-eixo.z, 0f, eixo.x);
            var d = deOnde - c; d.y = 0f;
            lado = Vector3.Dot(perp, d) >= 0f ? perp : -perp;
            return c;
        }

        public static bool EhChute(string clipe) => clipe == "pose_kb_circular" || clipe == "pose_kb_teep" || clipe == "pose_kb_joelhada" || clipe == "pose_kb_chute_chao" || clipe == "pose_kb_pisao_chao";

        /// <summary>Tamanho do corpo (1 = adulto de quadril a 0,9 m).</summary>
        static float Tamanho(Animator a, Vector3 chao)
        {
            var q = a.GetBoneTransform(HumanBodyBones.Hips);
            return q != null ? Mathf.Clamp((q.position.y - chao.y) / 0.9f, 0.55f, 1.3f) : 1f;
        }

        /// <summary>
        /// Ponto do corpo de quem apanha onde o golpe deve chegar, na altura em que a ponta do golpe passa ('alturaPonta', mundo):
        /// socos no rosto quando a mão chega lá; se quem bate é mais baixo, no queixo/peito (como numa briga de verdade); chutes,
        /// teep e joelhada na barriga/costela na altura do pé/joelho.
        /// </summary>
        public static Vector3 Mira(Animator vitima, Vector3 chaoVitima, string clipe, Vector3 deOnde, float alturaPonta)
        {
            float s = Tamanho(vitima, chaoVitima);
            var cab = vitima.GetBoneTransform(HumanBodyBones.Head);
            var pes = vitima.GetBoneTransform(HumanBodyBones.Neck);
            var qua = vitima.GetBoneTransform(HumanBodyBones.Hips);
            var dir = deOnde - (qua != null ? qua.position : chaoVitima); dir.y = 0f; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            if (!EhChute(clipe) && cab != null)
            {
                var rosto = cab.position + Vector3.up * (0.05f * s);
                if (alturaPonta > rosto.y - 0.16f * s) return rosto + dir * (0.09f * s);        // alcança o rosto
            }
            if (qua == null || pes == null) return chaoVitima + Vector3.up * 1.1f * s + dir * 0.15f * s;
            // 19/11/2026 (T21): DEITADO (pescoço quase na altura do quadril): a costela mais perto, na lateral do tronco virada para quem chuta
            if (pes.position.y - qua.position.y < 0.3f)
            {
                var c = CentroDeitado(vitima, deOnde, out var lado);
                // 22/11/2026 (T23): o PISÃO desce de cima: a ponta do pé (RightToeBase, o osso mais à frente) passa 4 cm do meio do tronco,
                // e a sola (que vai do calcanhar à ponta) fica em cima do peito, não na beirada; o chute de bico vai na lateral (costela)
                if (clipe == "pose_kb_pisao_chao") return c - lado * 0.04f;
                return c + lado * 0.11f;
            }
            float y = Mathf.Clamp(alturaPonta, qua.position.y + 0.08f * s, pes.position.y - 0.04f * s);
            var eixo = Vector3.Lerp(qua.position, pes.position, Mathf.InverseLerp(qua.position.y, pes.position.y, y)); eixo.y = y;
            return eixo + dir * (0.15f * s);                                                    // superfície do tronco na altura da ponta
        }

        /// <summary>
        /// Deslocamento horizontal (m) que o corpo de quem bate precisa fazer para a ponta do golpe (local, referencial da animação
        /// virado por 'rot' a partir de 'p0') chegar em 'mira'. Limitado ao passo possível e à distância mínima entre os corpos.
        /// </summary>
        public static Vector3 Passo(Vector3 p0, Quaternion rot, Vector3 pontaLocal, Vector3 mira, Vector3 centroAlvo)
        {
            var ponta = p0 + rot * pontaLocal;
            var d = mira - ponta; d.y = 0f;
            var frente = rot * Vector3.forward; frente.y = 0f; frente.Normalize();
            float av = Vector3.Dot(d, frente);
            var lado = d - frente * av;
            av = Mathf.Clamp(av, -RECUO_MAX, PASSO_MAX);
            if (lado.magnitude > 0.25f) lado = lado.normalized * 0.25f;
            var passo = frente * av + lado;
            // nunca dentro do outro corpo
            var depois = p0 + passo - centroAlvo; depois.y = 0f;
            if (depois.magnitude < DIST_MIN)
            {
                var ate = p0 - centroAlvo; ate.y = 0f;
                var sentido = ate.sqrMagnitude > 1e-4f ? ate.normalized : -frente;
                passo = centroAlvo + sentido * DIST_MIN - p0; passo.y = 0f;
            }
            return passo;
        }

        /// <summary>
        /// 22/11/2026 (T23, LEI "objetos são sólidos": pé na MALHA do outro a ≤ 8 mm, nada entra): golpe no chão (chute de bico/pisão)
        /// em quem está deitado. Grade no mundo (células de 1 cm, 2,6 m em volta do quadril) com a FAIXA de altura ocupada pela
        /// superfície da malha visível do corpo deitado em cada coluna (de baixo e de cima: o pé pode passar por baixo da lateral
        /// arredondada do tronco sem que isso conte como "dentro"). O pé do golpe (malha do sapato nos quadros do contato,
        /// <paramref name="pePorQuadro"/>, referencial da animação) avança pela frente do jogador (passos de 2 cm e depois 2,5 mm) até o
        /// último passo em que nenhum vértice fica a menos de <paramref name="margem"/> da faixa do corpo. Devolve false se o pé não
        /// alcança o corpo. A grade fica guardada por morador enquanto ele continua parado na mesma pose deitada.
        /// </summary>
        public static bool PassoNoChao(Animator vitima, Vector3 p0, Quaternion rot, System.Collections.Generic.List<Vector3>[] pePorQuadro, float margem, out Vector3 passo, out float folga)
        {
            passo = Vector3.zero; folga = float.PositiveInfinity;
            passoSw.Restart(); int prep0 = prepFase; string como = "-";   // 23/11/2026 (T23 novo4): custo real do golpe
            // 23/11/2026 (T23 novo4, ORDEM): a reação deste morador JÁ rodou neste quadro (o PrepararDeitado conferiu a pose e, logo depois,
            // o graph.Evaluate pode ter deixado o esqueleto na pose crua do clipe): daqui em diante não se lê o esqueleto dele — vale a
            // conferência feita lá. Com o [DefaultExecutionOrder(10)] do ReacaoNpc isto não acontece (o golpe roda antes); fica como trava.
            bool depois = vitima != null && Conferido(vitima);
            try {
            if (vitima == null || pePorQuadro == null) return false;
            var q = vitima.GetBoneTransform(HumanBodyBones.Hips); if (q == null) return false;
            Vector3 qp = depois ? confPos : q.position; Quaternion qr = depois ? confRot : q.rotation;
            // 23/11/2026 (T23 novo4, CQ): o golpe NUNCA monta o mapa inteiro. 1 = mapa desta pose (pronto, ou termina o que falta até
            // TETO_GOLPE_MS); 2 = mapa anterior dele (a pose mudou: levantando/mexendo); 0 = sem mapa: caminho barato pelos ossos.
            int modo = SemMapaForcado ? 0 : MapaDeitado(vitima, qp, qr);
            var frente = rot * Vector3.forward; frente.y = 0f; frente.Normalize();
            // o mapa fica no referencial em que foi montado (quadril em prepQuadril/prepRot). Se o quadril saiu de lá (correção do deitado
            // entrando, corpo levantando), o PÉ é levado para o referencial do mapa — movimento rígido, distâncias iguais; o mapa não é refeito
            Vector3 pm = p0, fm = frente; Quaternion rm = rot; bool ajustado = false;
            if (modo != 0 && (qp != prepQuadril || !MesmoQ(qr, prepRot)))
            { var aj = prepRot * Quaternion.Inverse(qr); pm = prepQuadril + aj * (p0 - qp); fm = aj * frente; rm = aj * rot; ajustado = true; }
            // pé já girado uma vez só (antes: rot * l a cada passo, em cada vértice — 100 ms por golpe no editor, r14)
            int n = 0; foreach (var l in pePorQuadro) if (l != null) n += l.Count;
            if (pe == null || pe.Length < n) pe = new Vector3[n];
            n = 0; foreach (var l in pePorQuadro) if (l != null) foreach (var v in l) pe[n++] = rm * v;
            var centro = depois ? qp + qr * prepCentroRel : CentroDeitado(vitima, p0, out _);   // ORDEM: sem ler o esqueleto
            bool Livre(float s) { var dc = p0 + frente * s - centro; dc.y = 0f; return dc.magnitude >= DIST_MIN; }   // raiz a ≥ 0,46 m do tronco
            como = modo == 0 ? "SEM MAPA: caminho barato pelos ossos" : (modo == 2 ? "mapa anterior dele (a pose mudou)" : prep0 != 4 ? "terminou o preparo no golpe" : "mapa já pronto") + (ajustado ? ", pé levado ao referencial do mapa" : "");
            if (modo == 0)
            {
                // sem mapa pronto deste morador (golpe antes do preparo, ou o mapa é de outro): o corpo vira cápsulas largas em volta dos
                // ossos (sem assar malha, sem grade) e o pé para no último passo de 1 cm fora delas. Para ANTES do passo pela malha (as
                // cápsulas são mais gordas que o corpo): o pé não entra, só encosta com folga maior. O mapa completo vem nos quadros seguintes.
                Capsulas(vitima);
                int salto = Mathf.Max(1, n / 256); float s0 = -RECUO_MAX; bool b0 = false;
                for (float s = -RECUO_MAX; s <= PASSO_MAX + 1e-4f; s += 0.01f)
                {
                    if (TocaCapsulas(p0 + frente * s, n, salto, margem)) { b0 = true; break; }
                    if (!Livre(s)) break;
                    s0 = s;
                }
                passo = frente * s0; PassoParou = "sem_mapa"; return b0;
            }
            float sOk = -RECUO_MAX; bool bateu = false;
            for (float s = -RECUO_MAX; s <= PASSO_MAX + 1e-4f; s += 0.02f)
            {
                if (Penetra(pm + fm * s, n, margem, out _)) { bateu = true; break; }
                if (!Livre(s)) break;
                sOk = s;
            }
            if (bateu) for (float s = sOk + 0.0025f; s < sOk + 0.02f; s += 0.0025f) { if (Penetra(pm + fm * s, n, margem, out _) || !Livre(s)) break; sOk = s; }
            // 23/11/2026 (T23 novo3, r15: chute parava 16–18 mm e pisão 9 mm antes): a faixa por coluna é segura mas grossa (célula vazia
            // herda a vizinha = corpo 1 cm mais gordo na silhueta; parede lateral enche a coluna inteira). Ajuste EXATO como a prova mede:
            // distância 3D vértice do sapato × triângulos do corpo e "dentro" pelo raio vertical; 1 mm por vez.
            PassoParou = bateu ? "malha" : "nao_alcanca";
            if (bateu)
            {
                int volta = 0;
                while (volta < 30 && PertoExato(pm + fm * sOk, n, MARGEM_EXATA, true, out _)) { sOk -= 0.001f; volta++; }
                if (volta > 0) PassoParou = "recuou_" + volta + "mm";
                else
                {
                    float sFim = Mathf.Min(PASSO_MAX, sOk + AVANCO_EXATO); PassoParou = "limite_avanco";
                    float s = sOk + 0.001f;
                    while (s <= sFim + 1e-5f)
                    {
                        if (!Livre(s)) { PassoParou = "distancia_min"; break; }
                        if (PertoExato(pm + fm * s, n, MARGEM_EXATA, true, out var dmin, CORTE_EXATO)) { PassoParou = "malha_exata"; break; }
                        sOk = s; s += 0.001f;
                        // 23/11/2026 (T23 novo4): a distância do sapato à malha muda no máximo 1 mm por mm de passo — os próximos k mm ficam
                        // a ≥ MARGEM_EXATA com certeza; neles só confere o "dentro" (raio) e a distância ao tronco (mesmo resultado do 1 em 1 mm)
                        // (o pé aqui é uma nuvem RÍGIDA — os 4 quadros do contato já juntos — que só translada por 'frente'; a distância de
                        // um ponto a um conjunto fixo é 1-Lipschitz). Sobra de 0,25 mm: arredondamento do float a 1–2 km da origem (~0,1 mm).
                        int k = Mathf.FloorToInt((Mathf.Min(dmin, CORTE_EXATO) - MARGEM_EXATA) / 0.001f - 0.25f);
                        bool parou = false;
                        for (int j = 0; j < k && s <= sFim + 1e-5f; j++)
                        {
                            if (!Livre(s)) { PassoParou = "distancia_min"; parou = true; break; }
                            if (DentroExato(pm + fm * s, n, MARGEM_EXATA)) { PassoParou = "malha_exata"; parou = true; break; }
                            sOk = s; s += 0.001f;
                        }
                        if (parou) break;
                    }
                }
            }
            passo = frente * sOk;
            Penetra(pm + fm * sOk, n, margem, out folga);
            PertoExato(pm + fm * sOk, n, 0.03f, false, out var fx);   // folga prevista = a mesma medida da prova (3D; < 0 = dentro)
            if (!float.IsInfinity(fx)) folga = fx;
            return bateu;
            }
            finally
            {
                UltimoPassoMs = passoSw.Elapsed.TotalMilliseconds;
                UltimoPassoMontou = como + (depois ? " [golpe DEPOIS da reação no mesmo quadro]" : "");
            }
        }

        /// <summary>23/11/2026 (T23 novo4, prova): ms do último PassoNoChao (o do Golpes = custo REAL do golpe) e com que mapa ele saiu.</summary>
        public static double UltimoPassoMs; public static string UltimoPassoMontou = "-";
        static readonly System.Diagnostics.Stopwatch passoSw = new System.Diagnostics.Stopwatch();
        /// <summary>m até onde a busca fina mede a distância exata para saltar passos (≤ 1 cm: vizinhança 3×3 de colunas).</summary>
        const float CORTE_EXATO = 0.008f;
        /// <summary>ms que o GOLPE pode gastar terminando o que falta do preparo; não deu: sai pelo caminho barato e o preparo segue depois.</summary>
        public static float TETO_GOLPE_MS = 6f;
        /// <summary>Só para a prova: o próximo PassoNoChao sai pelo caminho barato (sem mapa), sem mexer no mapa guardado.</summary>
        public static bool SemMapaForcado;

        // ------------------------------------------------------------------ 23/11/2026 (T23 novo4, CQ): caminho barato, sem mapa
        // Cápsulas em volta dos ossos, com raio horizontal (rh) e vertical (rv) proporcionais ao comprimento quadril→pescoço (L) e
        // de propósito MAIORES que o corpo (tronco deitado: ±0,50 L de largura, ±0,40 L de altura; r16: malha do adolescente com 119 mm acima do osso do quadril). ~16 leituras de osso; sem malha.
        const int NCAP = 16;
        /// <summary>m somados aos raios das cápsulas (o caminho barato olha 1 vértice do sapato a cada 'salto').</summary>
        const float FOLGA_BARATO = 0.01f;
        static readonly Vector3[] capA = new Vector3[NCAP], capB = new Vector3[NCAP]; static readonly float[] capH = new float[NCAP], capV = new float[NCAP]; static int nCap;

        static void Cap(Transform a, Transform b, float rh, float rv, float estica)
        {
            if (a == null || nCap >= NCAP) return;
            Vector3 pa = a.position, pb = b != null ? b.position : pa;
            if (estica > 0f) { var d = pb - pa; if (d.sqrMagnitude > 1e-8f) pb += d.normalized * estica; }
            capA[nCap] = pa; capB[nCap] = pb; capH[nCap] = rh; capV[nCap] = rv; nCap++;
        }

        static void Capsulas(Animator v)
        {
            nCap = 0;
            var qd = v.GetBoneTransform(HumanBodyBones.Hips); var pc = v.GetBoneTransform(HumanBodyBones.Neck);
            if (qd == null || pc == null) return;
            float L = Mathf.Max(0.2f, Vector3.Distance(qd.position, pc.position));
            Cap(qd, pc, 0.50f * L, 0.40f * L, 0.05f * L);                                                    // tronco (ombros e quadris)
            Cap(pc, v.GetBoneTransform(HumanBodyBones.Head), 0.40f * L, 0.40f * L, 0.45f * L);             // pescoço e cabeça
            for (int lado = 0; lado < 2; lado++)
            {
                bool e = lado == 0;
                var ba = v.GetBoneTransform(e ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var ab = v.GetBoneTransform(e ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var ma = v.GetBoneTransform(e ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                var cx = v.GetBoneTransform(e ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var cn = v.GetBoneTransform(e ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var pf = v.GetBoneTransform(e ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                var dd = v.GetBoneTransform(e ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                Cap(ba, ab, 0.16f * L, 0.16f * L, 0f); Cap(ab, ma, 0.14f * L, 0.14f * L, 0.42f * L);        // braço; antebraço + mão e dedos
                Cap(cx, cn, 0.25f * L, 0.25f * L, 0f); Cap(cn, pf, 0.18f * L, 0.18f * L, 0f);               // coxa; canela
                Cap(pf, dd, 0.20f * L, 0.20f * L, 0.20f * L);                                                // pé (com o calcanhar e os dedos)
            }
        }

        /// <summary>Algum vértice do pé (1 a cada 'salto') está dentro de uma cápsula engordada de 'margem' + FOLGA_BARATO?</summary>
        static bool TocaCapsulas(Vector3 raiz, int n, int salto, float margem)
        {
            for (int i = 0; i < n; i += salto)
            {
                var w = raiz + pe[i];
                for (int c = 0; c < nCap; c++)
                {
                    Vector3 a = capA[c], ab = capB[c] - a; float l2 = ab.sqrMagnitude;
                    float u = l2 > 1e-10f ? Mathf.Clamp01(Vector3.Dot(w - a, ab) / l2) : 0f;
                    var d = w - (a + ab * u);
                    float rh = capH[c] + margem + FOLGA_BARATO, rv = capV[c] + margem + FOLGA_BARATO;
                    if ((d.x * d.x + d.z * d.z) / (rh * rh) + d.y * d.y / (rv * rv) < 1f) return true;
                }
            }
            return false;
        }

        const float CELULA = 0.01f;        // 1 cm
        const int NG = 260;                // 2,6 m de lado
        static readonly float[] gBaixo = new float[NG * NG], gCima = new float[NG * NG];
        static Vector3 gOrigem; static Vector3[] pe;
        /// <summary>22/11/2026 (T23): quantas vezes a grade foi medida de novo (para a prova do custo).</summary>
        public static int MapasMedidos;

        static int Indice(float x, float z)
        {
            int ix = Mathf.FloorToInt((x - gOrigem.x) / CELULA), iz = Mathf.FloorToInt((z - gOrigem.z) / CELULA);
            return ix < 0 || ix >= NG || iz < 0 || iz >= NG ? -1 : ix * NG + iz;
        }

        /// <summary>23/11/2026 (T23 novo4, CQ): com que mapa o GOLPE em 'vitima' sai — 1 = o mapa desta pose (pronto; ou só falta um resto,
        /// terminado aqui em até TETO_GOLPE_MS); 2 = o mapa anterior dele (a pose mudou depois de montado: levantando, mexendo);
        /// 0 = não há mapa dele (ou o resto não coube no teto): caminho barato. NUNCA recomeça o mapa: quem recomeça é só o
        /// PrepararDeitado, nos quadros em que o morador está deitado. 'qp'/'qr' = quadril (lido agora, ou o da conferência do quadro).</summary>
        static int MapaDeitado(Animator vitima, Vector3 qp, Quaternion qr)
        {
            if (prepDe != vitima || prepFase == 0) return 0;
            bool conf = Conferido(vitima);
            bool igual = conf ? confIgual : PoseRel(vitima, qp, qr, prepPose);
            if (!igual) return prepFase == 4 ? 2 : 0;
            if (prepFase < 4)
            {
                if (prepFase == 1 && conf) return 0;   // falta assar malha e a reação já reescreveu o esqueleto neste quadro: não assa pose crua
                Continuar(qp, qr, TETO_GOLPE_MS);
                if (prepFase < 4) return 0;
            }
            return 1;
        }

        /// <summary>Para a prova: o mapa de 'v' está pronto.</summary>
        public static bool MapaPronto(Animator v) => v != null && prepDe == v && prepFase == 4;

        // ------------------------------------------------------------------ 23/11/2026 (T23 novo4, ORDEM): golpe × reação no mesmo quadro
        // O esqueleto do morador deitado só está na pose que se VÊ (com a correção do PesNoChaoNpc.LateUpdate) do fim de um quadro até o
        // ReacaoNpc.Update do quadro seguinte reescrevê-lo com a pose crua do clipe (graph.Evaluate). O PrepararDeitado é chamado pelo
        // ReacaoNpc logo ANTES desse Evaluate: é o ponto fixo em que a pose é conferida. Se um golpe chegar depois dele no mesmo quadro,
        // usa essa conferência (pose igual? onde estava o quadril) e NÃO lê o esqueleto.
        static Animator confDe; static int confQuadro = -1; static bool confIgual; static Vector3 confPos; static Quaternion confRot = Quaternion.identity;
        /// <summary>Costela do deitado (CentroDeitado) em relação ao quadril, na pose do mapa.</summary>
        static Vector3 prepCentroRel;
        /// <summary>O PrepararDeitado de 'v' já rodou NESTE quadro (a reação pode ter reescrito o esqueleto depois dele).</summary>
        static bool Conferido(Animator v) => confDe == v && confQuadro == Time.frameCount;
        static bool MesmoQ(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;

        // A pose do mapa é guardada EM RELAÇÃO AO QUADRIL (cabeça, mãos e pés): a correção do deitado (PesNoChaoNpc) e o começo do levantar
        // só giram/sobem o quadril com o corpo inteiro junto — a pose relativa não muda, o mapa continua valendo e o pé é levado ao
        // referencial do mapa. Só mudança de verdade na pose (braço, perna, tronco) invalida.
        static readonly HumanBodyBones[] POSE_OSSOS = { HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
        /// <summary>(1 mm)²: quanto cada osso da assinatura pode ter saído do lugar em relação ao quadril (a 2 km da origem o float anda de
        /// 0,24 em 0,24 mm; menos que isso acusaria mudança que não houve).</summary>
        const float POSE_TOL2 = 1e-6f;
        static readonly Vector3[] prepPose = new Vector3[5], vistaPose = new Vector3[5]; static Animator vistaDe;   // pose do mapa / do último quadro visto
        static Vector3 donoP; static Quaternion donoR = Quaternion.identity;                                         // quadril do dono do mapa no quadro anterior
        static bool PoseRel(Animator v, Vector3 qp, Quaternion qr, Vector3[] p)
        {
            var inv = Quaternion.Inverse(qr);
            for (int i = 0; i < POSE_OSSOS.Length; i++)
            {
                var t = v.GetBoneTransform(POSE_OSSOS[i]);
                if (((t != null ? inv * (t.position - qp) : Vector3.zero) - p[i]).sqrMagnitude >= POSE_TOL2) return false;
            }
            return true;
        }
        static void GuardarPoseRel(Animator v, Vector3 qp, Quaternion qr, Vector3[] p)
        {
            var inv = Quaternion.Inverse(qr);
            for (int i = 0; i < POSE_OSSOS.Length; i++) { var t = v.GetBoneTransform(POSE_OSSOS[i]); p[i] = t != null ? inv * (t.position - qp) : Vector3.zero; }
        }

        // ------------------------------------------------------------------ 23/11/2026 (T23 novo4): mapa montado por partes, sem alocar
        /// <summary>ms por quadro que o preparo do mapa do deitado pode gastar.</summary>
        public static float PREPARO_MS = 2f;
        /// <summary>m do jogador ao quadril do deitado para preparar o mapa (o golpe no chão procura deitado até 2,4 m).</summary>
        public static float PREPARO_RAIO = 3.5f;
        /// <summary>° de giro do quadril (em relação ao referencial do mapa) a partir dos quais, com o corpo parado, a grade é refeita no
        /// referencial novo (as malhas já assadas são só giradas; nada é assado de novo).</summary>
        public static float REBASE_GRAUS = 0.25f;
        /// <summary>Para a prova: em quantos quadros o último mapa foi montado, o maior custo (ms) de um quadro e quantas vezes a grade foi
        /// passada para um referencial novo.</summary>
        public static int PreparoQuadros; public static double PreparoMsMax; public static int Rebases;
        static Animator prepDe; static Vector3 prepQuadril; static Quaternion prepRot = Quaternion.identity; static int prepFase, prepI;   // fase 4 = pronto
        static readonly System.Collections.Generic.List<SkinnedMeshRenderer> prepSmrs = new System.Collections.Generic.List<SkinnedMeshRenderer>();
        static readonly System.Collections.Generic.List<Vector3> lv = new System.Collections.Generic.List<Vector3>();
        static readonly System.Collections.Generic.List<int> lt = new System.Collections.Generic.List<int>();
        static Mesh prepMesh;
        static readonly System.Diagnostics.Stopwatch prepSw = new System.Diagnostics.Stopwatch();
        static Vector3[] tbMin = new Vector3[0], tbMax = new Vector3[0];   // caixa de cada triângulo (busca fina)

        /// <summary>23/11/2026 (T23 novo4): chamado a cada quadro enquanto o morador está deitado no fim da queda (ReacaoNpc, ANTES do
        /// graph.Evaluate) — monta o mapa dele por partes (≤ PREPARO_MS por quadro) para o chute/pisão não pagar a montagem. Começa no
        /// 2º quadro deitado (1 quadro para conferir que a pose parou em relação ao quadril), mesmo com a correção do deitado ainda
        /// entrando. Só o deitado mais perto do jogador.</summary>
        public static void PrepararDeitado(Animator vitima, Vector3 jogador)
        {
            if (vitima == null) return;
            var q = vitima.GetBoneTransform(HumanBodyBones.Hips); if (q == null) return;
            Vector3 qp = q.position; Quaternion qr = q.rotation;
            bool dono = prepDe == vitima && prepFase != 0;
            bool igual = dono && PoseRel(vitima, qp, qr, prepPose);
            // ORDEM: conferência do quadro, com o esqueleto ainda na pose do fim do quadro anterior (quem chama é o ReacaoNpc, antes do Evaluate)
            if (dono) { confDe = vitima; confQuadro = Time.frameCount; confIgual = igual; confPos = qp; confRot = qr; }
            float dist = DistXZ(qp, jogador);
            if (dist > PREPARO_RAIO) return;
            if (!igual)
            {
                // outro deitado mais perto já tem (ou está montando) o mapa: fica com ele
                if (!dono && prepDe != null && prepDe.isActiveAndEnabled && Deitado(prepDe))
                {
                    var qo = prepDe.GetBoneTransform(HumanBodyBones.Hips);
                    if (qo != null && DistXZ(qo.position, jogador) < dist) return;
                }
                // só (re)começa com a pose PARADA em relação ao quadril (igual à do quadro anterior): malhas assadas em quadros diferentes
                // têm de ser da mesma pose. Enquanto isso o mapa anterior dele, se houver, continua guardado para o golpe.
                bool parado = vistaDe == vitima && PoseRel(vitima, qp, qr, vistaPose);
                vistaDe = vitima; GuardarPoseRel(vitima, qp, qr, vistaPose);
                if (!parado) return;
                Recomecar(vitima, qp, qr);
                Continuar(qp, qr, PREPARO_MS);
                donoP = qp; donoR = qr;
                return;
            }
            bool quieto = qp == donoP && MesmoQ(qr, donoR); donoP = qp; donoR = qr;
            if (prepFase < 4) { Continuar(qp, qr, PREPARO_MS); return; }
            // pronto, mas montado com o quadril em outro giro (a correção do deitado entrou depois): com o corpo já parado, passa para o
            // referencial de agora — o teste grosso por coluna volta a ser na vertical de verdade (resultado igual ao do mapa feito parado)
            if (quieto && Quaternion.Angle(qr, prepRot) > REBASE_GRAUS) Rebasear(qp, qr);
        }

        static float DistXZ(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        static void LimparGrade()
        {
            gOrigem = prepQuadril - new Vector3(NG * CELULA * 0.5f, 0f, NG * CELULA * 0.5f);
            for (int i = 0; i < gCima.Length; i++) { gCima[i] = float.NegativeInfinity; gBaixo[i] = float.PositiveInfinity; }
            for (int i = 0; i < cCab.Length; i++) { cCab[i] = -1; cMin[i] = float.PositiveInfinity; cMax[i] = float.NegativeInfinity; }
            nE = 0;
        }

        /// <summary>Mapa novo de 'vitima' (só o PrepararDeitado chama): referencial = quadril de agora.</summary>
        static void Recomecar(Animator vitima, Vector3 qp, Quaternion qr)
        {
            prepDe = vitima; prepQuadril = qp; prepRot = qr; GuardarPoseRel(vitima, qp, qr, prepPose); prepFase = 1; prepI = 0; MapasMedidos++;
            var pn = vitima.GetBoneTransform(HumanBodyBones.Neck);
            prepCentroRel = Quaternion.Inverse(qr) * ((pn != null ? Vector3.Lerp(qp, pn.position, 0.4f) : qp) - qp);
            confDe = vitima; confQuadro = Time.frameCount; confIgual = true; confPos = qp; confRot = qr;   // o preparo novo É a pose conferida neste quadro
            PreparoQuadros = 0; PreparoMsMax = 0;
            LimparGrade();
            nTv = 0; nTt = 0;
            vitima.GetComponentsInChildren(false, prepSmrs);
            if (prepMesh == null) prepMesh = new Mesh();
        }

        /// <summary>Corpo parado com o quadril girado em relação ao referencial do mapa: gira os vértices já guardados para o referencial
        /// de agora e refaz só a grade e as colunas (por partes). Nada é assado de novo.</summary>
        static void Rebasear(Vector3 qp, Quaternion qr)
        {
            prepSw.Restart();
            var aj = qr * Quaternion.Inverse(prepRot);
            for (int i = 0; i < nTv; i++) tv[i] = qp + aj * (tv[i] - prepQuadril);
            prepQuadril = qp; prepRot = qr; LimparGrade(); prepFase = 2; prepI = 0; Rebases++;
            double gasto = prepSw.Elapsed.TotalMilliseconds; if (gasto > PreparoMsMax) PreparoMsMax = gasto;
        }

        /// <summary>Continua o mapa do dono por até 'ms' (nunca recomeça). 'qp'/'qr' = quadril de agora: a malha assada agora é levada
        /// para o referencial do mapa (o corpo pode ter girado/subido inteiro desde que o preparo começou).</summary>
        static void Continuar(Vector3 qp, Quaternion qr, double ms)
        {
            prepSw.Restart();
            if (prepFase < 4) PreparoQuadros++;
            bool levar = qp != prepQuadril || !MesmoQ(qr, prepRot); var aj = prepRot * Quaternion.Inverse(qr);
            while (prepFase < 4 && prepSw.Elapsed.TotalMilliseconds < ms)
            {
                if (prepFase == 1)
                {
                    if (prepI >= prepSmrs.Count) { prepFase = 2; prepI = 0; continue; }
                    var smr = prepSmrs[prepI++];
                    if (smr == null || !smr.enabled || smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;
                    smr.BakeMesh(prepMesh, true); GuardarMalha(prepMesh, smr.transform.localToWorldMatrix, levar, aj, qp);
                }
                else if (prepFase == 2)
                {
                    int fim = Mathf.Min(nTt, prepI + 3 * 512); AmostrarFaixa(prepI, fim); prepI = fim;
                    if (prepI >= nTt)
                    {
                        prepFase = 3; prepI = 0;
                        if (tbMin.Length < nTt / 3) { tbMin = new Vector3[nTt / 3 + 1024]; tbMax = new Vector3[tbMin.Length]; }
                    }
                }
                else
                {
                    int fim = Mathf.Min(nTt, prepI + 3 * 1024); MontarColunas(prepI, fim); prepI = fim;
                    if (prepI >= nTt) prepFase = 4;
                }
            }
            double gasto = prepSw.Elapsed.TotalMilliseconds; if (gasto > PreparoMsMax) PreparoMsMax = gasto;
        }

        /// <summary>Vértices (mundo, no referencial do mapa) e triângulos da malha assada entram em tv/tt sem alocar (mesma ordem de mesh.triangles).</summary>
        static void GuardarMalha(Mesh mesh, Matrix4x4 m, bool levar, Quaternion aj, Vector3 qp)
        {
            mesh.GetVertices(lv); int nv = lv.Count;
            if (tv.Length < nTv + nv) System.Array.Resize(ref tv, Mathf.Max(nTv + nv, tv.Length * 2));
            for (int i = 0; i < nv; i++) { var w = m.MultiplyPoint3x4(lv[i]); tv[nTv + i] = levar ? prepQuadril + aj * (w - qp) : w; }
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                if (mesh.GetTopology(sm) != MeshTopology.Triangles) continue;
                mesh.GetTriangles(lt, sm); int nt = lt.Count;
                if (tt.Length < nTt + nt) System.Array.Resize(ref tt, Mathf.Max(nTt + nt, tt.Length * 2));
                for (int i = 0; i < nt; i++) tt[nTt + i] = lt[i] + nTv;
                nTt += nt;
            }
            nTv += nv;
        }

        /// <summary>A SUPERFÍCIE (triângulos amostrados a cada ≤ 1 cm) na faixa de altura de cada coluna (prova r9: o pisão entrava
        /// 15 mm só com vértices). Triângulos tt[t0..t1).</summary>
        static void AmostrarFaixa(int t0, int t1)
        {
            {
                for (int i = t0; i < t1; i += 3)
                {
                    Vector3 a = tv[tt[i]], b = tv[tt[i + 1]], c = tv[tt[i + 2]];
                    float lado = Mathf.Max((b - a).sqrMagnitude, Mathf.Max((c - b).sqrMagnitude, (a - c).sqrMagnitude));
                    int n = lado <= CELULA * CELULA ? 1 : Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(lado) / CELULA), 1, 40);
                    for (int iu = 0; iu <= n; iu++) for (int iv = 0; iv <= n - iu; iv++)
                    {
                        float fu = (float)iu / n, fv = (float)iv / n;
                        float x = a.x + (b.x - a.x) * fu + (c.x - a.x) * fv, z = a.z + (b.z - a.z) * fu + (c.z - a.z) * fv;
                        int k = Indice(x, z); if (k < 0) continue;
                        float y = a.y + (b.y - a.y) * fu + (c.y - a.y) * fv;
                        if (y > gCima[k]) gCima[k] = y;
                        if (y < gBaixo[k]) gBaixo[k] = y;
                    }
                }
            }
        }

        /// <summary>Algum vértice do pé, com a raiz em 'raiz', fica dentro (ou a menos de 'margem') da faixa ocupada pelo corpo na coluna
        /// dele? Célula vazia (buraco entre amostras) usa as 4 vizinhas. 'folga' = menor distância vertical do pé à faixa do corpo.</summary>
        static bool Penetra(Vector3 raiz, int n, float margem, out float folga)
        {
            folga = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                var w = raiz + pe[i];
                int k = Indice(w.x, w.z); if (k < 0) continue;
                float cima = gCima[k], baixo = gBaixo[k];
                if (cima == float.NegativeInfinity)
                {
                    for (int d = 0; d < 4; d++)
                    {
                        int kk = d == 0 ? k + NG : d == 1 ? k - NG : d == 2 ? k + 1 : k - 1;
                        if (kk < 0 || kk >= gCima.Length || gCima[kk] == float.NegativeInfinity) continue;
                        if (gCima[kk] > cima) cima = gCima[kk];
                        if (gBaixo[kk] < baixo) baixo = gBaixo[kk];
                    }
                    if (cima == float.NegativeInfinity) continue;
                }
                float d0 = w.y > cima ? w.y - cima : w.y < baixo ? baixo - w.y : -1f;   // < 0 = dentro da faixa
                if (d0 < margem) return true;
                if (d0 < folga) folga = d0;
            }
            return false;
        }

        // ------------------------------------------------------------------ 23/11/2026 (T23 novo3): ajuste EXATO do pé × malha do deitado
        /// <summary>m mínimos de qualquer vértice do sapato à superfície do corpo deitado no ajuste exato (a prova mede o mesmo).</summary>
        public static float MARGEM_EXATA = 0.003f;
        /// <summary>m que o ajuste exato pode avançar além da busca grossa.</summary>
        public static float AVANCO_EXATO = 0.04f;
        /// <summary>Para a prova: por que o último passo no chão parou (malha_exata, distancia_min, limite_avanco, recuou_Nmm, nao_alcanca).</summary>
        public static string PassoParou = "-";
        static Vector3[] tv = new Vector3[0]; static int nTv;
        static int[] tt = new int[0]; static int nTt;
        static readonly int[] cCab = new int[NG * NG];
        static readonly float[] cMin = new float[NG * NG], cMax = new float[NG * NG];
        static int[] eProx = new int[0], eTri = new int[0]; static int nE;

        /// <summary>Cada triângulo entra nas colunas de 1 cm que a caixa XZ dele toca; cada coluna guarda o y mín/máx dessas caixas.
        /// 23/11/2026 (T23 novo4): por partes (triângulos tt[t0..t1), mesma ordem) e guarda a caixa 3D do triângulo.</summary>
        static void MontarColunas(int t0, int t1)
        {
            for (int t = t0; t < t1; t += 3)
            {
                Vector3 a = tv[tt[t]], b = tv[tt[t + 1]], c = tv[tt[t + 2]];
                float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                float y0 = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), y1 = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                tbMin[t / 3] = new Vector3(x0, y0, z0); tbMax[t / 3] = new Vector3(x1, y1, z1);
                int ix0 = Mathf.Max(0, Mathf.FloorToInt((x0 - gOrigem.x) / CELULA)), ix1 = Mathf.Min(NG - 1, Mathf.FloorToInt((x1 - gOrigem.x) / CELULA));
                int iz0 = Mathf.Max(0, Mathf.FloorToInt((z0 - gOrigem.z) / CELULA)), iz1 = Mathf.Min(NG - 1, Mathf.FloorToInt((z1 - gOrigem.z) / CELULA));
                if (ix1 < ix0 || iz1 < iz0 || (ix1 - ix0 + 1) * (iz1 - iz0 + 1) > 400) continue;
                for (int ix = ix0; ix <= ix1; ix++) for (int iz = iz0; iz <= iz1; iz++)
                {
                    int k = ix * NG + iz;
                    if (nE >= eTri.Length) { System.Array.Resize(ref eTri, Mathf.Max(1024, eTri.Length * 2)); System.Array.Resize(ref eProx, eTri.Length); }
                    eTri[nE] = t; eProx[nE] = cCab[k]; cCab[k] = nE++;
                    if (y0 < cMin[k]) cMin[k] = y0;
                    if (y1 > cMax[k]) cMax[k] = y1;
                }
            }
        }

        /// <summary>Algum vértice do sapato (raiz em 'raiz') fica DENTRO do corpo ou a menos de 'limite' da superfície (triângulos)?
        /// 'menor' = menor distância medida (< 0 = dentro). Só olha vértices cuja vizinhança 3×3 de colunas tem triângulo a menos de
        /// 'limite' na vertical (o resto está a ≥ 'limite' com certeza, para limite ≤ 1 cm). 'parar' = sai no primeiro que falhar.</summary>
        /// 23/11/2026 (T23 novo4): 'corte' (≤ 1 cm) alarga a vizinhança olhada para que min('menor', corte) seja um piso garantido da
        /// distância de TODOS os vértices (a busca fina salta os passos seguros); triângulo cuja caixa já está além do que importa não é
        /// medido (mesmo resultado).
        static bool PertoExato(Vector3 raiz, int n, float limite, bool parar, out float menor, float corte = 0f)
        {
            menor = float.PositiveInfinity; bool falhou = false;
            float faixa = Mathf.Max(limite, corte);
            for (int i = 0; i < n; i++)
            {
                var w = raiz + pe[i];
                int ix = Mathf.FloorToInt((w.x - gOrigem.x) / CELULA), iz = Mathf.FloorToInt((w.z - gOrigem.z) / CELULA);
                if (ix < 1 || ix >= NG - 1 || iz < 1 || iz >= NG - 1) continue;
                bool perto = false;
                for (int dx = -1; dx <= 1 && !perto; dx++) for (int dz = -1; dz <= 1; dz++)
                {
                    int k = (ix + dx) * NG + iz + dz;
                    if (cCab[k] >= 0 && w.y >= cMin[k] - faixa && w.y <= cMax[k] + faixa) { perto = true; break; }
                }
                if (!perto) continue;
                // dentro: raio para cima cruza a superfície um nº ímpar de vezes (só triângulos da própria coluna)
                bool pertoLimite = faixa <= limite || PertoColunas(w, ix, iz, limite);
                if (pertoLimite)
                {
                    int cruz = 0;
                    for (int e = cCab[ix * NG + iz]; e >= 0; e = eProx[e]) if (RaioCima(w, eTri[e])) cruz++;
                    if ((cruz & 1) == 1) { menor = -0.001f; return true; }
                }
                for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                    for (int e = cCab[(ix + dx) * NG + iz + dz]; e >= 0; e = eProx[e])
                    {
                        int t = eTri[e];
                        float cut = parar ? Mathf.Min(menor, faixa) : menor;
                        Vector3 mn = tbMin[t / 3], mx = tbMax[t / 3];
                        float ex = Mathf.Max(0f, Mathf.Max(mn.x - w.x, w.x - mx.x)), ey = Mathf.Max(0f, Mathf.Max(mn.y - w.y, w.y - mx.y)), ez = Mathf.Max(0f, Mathf.Max(mn.z - w.z, w.z - mx.z));
                        if (ex * ex + ey * ey + ez * ez >= cut * cut) continue;
                        float d = DistTri(w, tv[tt[t]], tv[tt[t + 1]], tv[tt[t + 2]]);
                        if (d < menor) menor = d;
                    }
                if (menor < limite) { falhou = true; if (parar) return true; }
            }
            return falhou;
        }

        /// <summary>23/11/2026 (T23 novo4): a vizinhança 3×3 de colunas tem triângulo a menos de 'limite' na vertical de 'w'?</summary>
        static bool PertoColunas(Vector3 w, int ix, int iz, float limite)
        {
            for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
            {
                int k = (ix + dx) * NG + iz + dz;
                if (cCab[k] >= 0 && w.y >= cMin[k] - limite && w.y <= cMax[k] + limite) return true;
            }
            return false;
        }

        /// <summary>23/11/2026 (T23 novo4): só o "dentro" do PertoExato (mesmo filtro por 'limite' e mesmo raio), para os passos em
        /// que a distância já é garantida ≥ limite.</summary>
        static bool DentroExato(Vector3 raiz, int n, float limite)
        {
            for (int i = 0; i < n; i++)
            {
                var w = raiz + pe[i];
                int ix = Mathf.FloorToInt((w.x - gOrigem.x) / CELULA), iz = Mathf.FloorToInt((w.z - gOrigem.z) / CELULA);
                if (ix < 1 || ix >= NG - 1 || iz < 1 || iz >= NG - 1) continue;
                if (!PertoColunas(w, ix, iz, limite)) continue;
                int cruz = 0;
                for (int e = cCab[ix * NG + iz]; e >= 0; e = eProx[e]) if (RaioCima(w, eTri[e])) cruz++;
                if ((cruz & 1) == 1) return true;
            }
            return false;
        }

        /// <summary>O raio de 'p' para +Y cruza o triângulo t (p dentro dele no plano XZ e o triângulo acima de p)?</summary>
        static bool RaioCima(Vector3 p, int t)
        {
            Vector3 a = tv[tt[t]], b = tv[tt[t + 1]], c = tv[tt[t + 2]];
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Mathf.Abs(d) < 1e-12f) return false;
            float u = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d;
            float v = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d;
            if (u < 0f || v < 0f || u + v > 1f) return false;
            return u * a.y + v * b.y + (1f - u - v) * c.y > p.y;
        }

        /// <summary>Distância do ponto ao triângulo (ponto mais perto, Ericson 5.1.5).</summary>
        static float DistTri(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return ap.magnitude;
            Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return bp.magnitude;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return (p - (a + ab * (d1 / (d1 - d3)))).magnitude;
            Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return cp.magnitude;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return (p - (a + ac * (d2 / (d2 - d6)))).magnitude;
            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return (p - (b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6))))).magnitude;
            float den = 1f / (va + vb + vc);
            return (p - (a + ab * (vb * den) + ac * (vc * den))).magnitude;
        }

        /// <summary>A ponta do golpe encosta no corpo de quem apanha (cabeça ou tronco)? Devolve o ponto de contato e a região.</summary>
        public static bool Contato(Vector3 ponta, Animator vitima, Vector3 chaoVitima, out Vector3 ponto, out string regiao)
        {
            ponto = ponta; regiao = null;
            if (vitima == null) return false;
            float s = Tamanho(vitima, chaoVitima);
            // 22/11/2026 (T23): DEITADO o quadril fica a ~0,1 m do chão e o Tamanho caía para 0,55 (raio do tronco de 9 cm) — o tamanho
            // do corpo deitado vem do comprimento quadril→pescoço (adulto ~0,5 m)
            if (Deitado(vitima)) s = Mathf.Clamp(Vector3.Distance(vitima.GetBoneTransform(HumanBodyBones.Hips).position, vitima.GetBoneTransform(HumanBodyBones.Neck).position) / 0.5f, 0.55f, 1.3f);
            var cab = vitima.GetBoneTransform(HumanBodyBones.Head);
            var pes = vitima.GetBoneTransform(HumanBodyBones.Neck);
            var qua = vitima.GetBoneTransform(HumanBodyBones.Hips);
            if (cab != null)
            {
                var c = cab.position + Vector3.up * (0.07f * s);
                if ((ponta - c).magnitude < 0.12f * s + RAIO_PUNHO) { ponto = c + (ponta - c).normalized * 0.11f * s; regiao = "cabeca"; return true; }
            }
            if (qua != null && pes != null)
            {
                var a = qua.position + Vector3.up * (0.08f * s); var b = pes.position - Vector3.up * (0.04f * s);
                var ab = b - a; float u = Mathf.Clamp01(Vector3.Dot(ponta - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                var c = a + ab * u;
                if ((ponta - c).magnitude < 0.17f * s + RAIO_PUNHO) { ponto = c + (ponta - c).normalized * 0.15f * s; regiao = u > 0.55f ? "peito" : "barriga"; return true; }
            }
            return false;
        }
    }
}
