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
    public class PesNoChaoNpc : MonoBehaviour
    {
        Animator anim;
        Transform quadril, peE, peD, dedoE, dedoD;
        Transform quadrilMotor;   // quadril do modelo Meshy invisível (onde o morador está de fato)
        float solaDedo = -1f, solaPe = -1f;   // altura do osso acima da sola, com o pé apoiado
        float ajuste;
        // 16/11/2026 (t17 rodada14): folgas recentes do pé mais baixo (correndo: o apoio do ciclo, não o quadro)
        readonly float[] janF = new float[96], janT = new float[96]; int janN, janI; Vector3 baseAnt; bool temBaseAnt;
        // 16/11/2026 (t17 rodada19): correndo, ponta do pé travada no plano enquanto apoiada (E, D)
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
            primeiro = true;
            usadoEm = Time.time;
            if (anim == null || !anim.isHuman) { anim = null; return; }
            quadril = anim.GetBoneTransform(HumanBodyBones.Hips);
            peE = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            peD = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            dedoE = anim.GetBoneTransform(HumanBodyBones.LeftToes);
            dedoD = anim.GetBoneTransform(HumanBodyBones.RightToes);
            MedirNeutroTornozelo();   // 23/11/2026 (T29 etapa 3): neutro do tornozelo deste avatar (pose de ligação, em pé)
            quadrilMotor = null;
            var p = GetComponent<Personagem>();
            if (p != null && p.Animator != null && p.Animator.transform != anim.transform)
                foreach (var t in p.Animator.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Hips") { quadrilMotor = t; break; }
        }

        /// <summary>Espessura da sola pela anatomia (07/10/2026): pela malha (caixa ou vértices) as do Genies têm pontos bem abaixo
        /// da sola visível e a "sola" saía com 22 cm sob o tornozelo -> morador flutuando 14–20 cm. Agora: tornozelo a 11 % e
        /// dedos a 3,5 % do comprimento da perna (quadril→tornozelo) medido no próprio avatar, em pé.</summary>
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
            return true;
        }

        // 31/10/2026 (60 fps: eram 196 raios por quadro, 0,7 ms): o chão do cenário é fixo, então a altura do chão embaixo de cada
        // pé fica guardada e o raio só é refeito quando o pé anda mais de 1 cm (para o lado ou para cima — elevador, rampa) ou a
        // cada 30 quadros. Erro máximo de poucos milímetros, dentro da LEI do contato (≤ 8 mm).
        const float Tolerancia = 0.01f; const int IdadeMax = 30;
        readonly Vector3[] raioDe = new Vector3[4]; readonly float[] chaoY = new float[4]; readonly int[] raioQuadro = { -999, -999, -999, -999 };

        /// <summary>19/11/2026 (T21): folga (m) da sola mais baixa ao chão AGORA, na pose que está nos ossos (&gt;0 no ar, &lt;0 enterrada);
        /// MaxValue se não der para medir. Usado pelos golpes do revide (pose calculada) para pisar no chão como parado.</summary>
        public float FolgaSola()
        {
            if (anim == null || peE == null || peD == null) return float.MaxValue;
            if (solaPe < 0f && !Calibrar()) return float.MaxValue;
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

        /// <summary>
        /// 12/11/2026 (t16, Eduardo: "os cara em pé em cima do banco"): o raio do pé pegava o assento do banco (e mesa, lixeira) como
        /// chão — medido no Play: 4 de 4 sentados com o corpo 0,41–0,81 m acima, em cima do banco. Móvel mais de
        /// <see cref="MOVEL_ACIMA"/> m acima da base do morador (o motor está no chão de verdade) não é chão: o raio segue por baixo dele.
        /// </summary>
        float ChaoSemMovel(Vector3 p)
        {
            var de = p + Vector3.up * 1.2f; float falta = 61.2f;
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
            var b = transform.position; float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float v = temBaseAnt ? new Vector2(b.x - baseAnt.x, b.z - baseAnt.z).magnitude / dt : 0f;
            bool degrau = temBaseAnt && Mathf.Abs(b.y - baseAnt.y) > 0.03f;
            baseAnt = b; temBaseAnt = true;
            correndoQ = v >= 2.5f && !degrau;
            if (!correndoQ) { janN = 0; return f; }
            janF[janI] = f; janT[janI] = Time.time; janI = (janI + 1) % janF.Length; if (janN < janF.Length) janN++;
            float m = f;
            for (int k = 0; k < janN; k++) if (Time.time - janT[k] <= 0.45f && janF[k] < m) m = janF[k];
            return m;
        }

        /// <summary>
        /// 16/11/2026 (t17 rodada19, prova da corrida com a pipa: pé apoiado andando 1,6–3,5 cm, quase todo de lado): correndo, a ponta do
        /// pé que encosta no chão (folga ≤ 1,5 cm) fica travada no plano onde encostou; a perna volta a ela pelo IK de dois ossos (o pé guarda
        /// o giro). Solta quando a ponta sobe ou a diferença passa de 10 cm. Andando/parado: nada.
        /// </summary>
        void TravarPes()
        {
            for (int k = 0; k < 2; k++)
            {
                var dedo = k == 0 ? dedoE : dedoD; var pe = k == 0 ? peE : peD;
                if (!correndoQ || dedo == null || pe == null) { trava[k] = false; temDedoAnt[k] = false; continue; }
                var pAgora = dedo.position;   // 16/11 (t17 rodada20): velocidade da ponta do clipe no mundo (antes do IK)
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

        /// <summary>
        /// 19/11/2026 (T21, Eduardo: "quando levanta do nada fica flutuando"): o chão dos pés é o cenário SEM a camada 13 (corpo físico do
        /// GTA4, CorpoAtivo). O esqueleto físico do jogador fica montado (cinemático) junto do corpo dele; numa briga colada o raio do pé do
        /// morador batia na perna/pé do jogador e o morador subia 7–12 cm (medido no Play, cambaleando a 0,2–0,7 m do jogador).
        /// </summary>
        static readonly int MascaraChao = Tri.MascaraCenario & ~(1 << 13);

        /// <summary>m acima da base do morador a partir dos quais um móvel (banco, mesa, lixeira) deixa de valer como chão.</summary>
        public static float MOVEL_ACIMA = 0.2f;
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
            var antes = quadril.localPosition;
            Ajustar();
            AjustarBanco();   // 23/11/2026 (T29 etapa 3): sentado no banco — quadril no assento, pés no chão pelo IK
            // só vale como marca se este quadro mexeu (sem mexer, um clipe parado escreve o mesmo valor e pareceria "não animou")
            if (quadril.localPosition != antes) { quadrilDeixado = quadril.localPosition; rotDeixada = quadril.localRotation; }
            else quadrilDeixado = null;
        }

        Vector3? quadrilDeixado; Quaternion rotDeixada;

        // ------------------------------------------------------------------ 23/11/2026 (T29 etapa 3): sentado no BANCO da cidade
        // Medido no Play (etapa 2): a pose "sentado" do jogador, com os pés no chão, deixa o quadril ~10 cm abaixo do assento de 0,46 m
        // e o lugar ficava no MEIO do banco: coxas/panturrilhas até 20 mm dentro do assento, costas no encosto. Subir o corpo inteiro
        // deixou os pés 9–14 cm no ar (REPROVADO). Agora, depois do ajuste dos pés: o QUADRIL vai para a altura medida do assento
        // (LugaresCidade.Lugar.alturaAssento + BANCO_QUADRIL × perna) e para a frente até os joelhos passarem da borda da frente
        // (BANCO_JOELHO_ALEM) e as costas saírem do encosto (BANCO_COSTAS); cada PÉ volta ao lugar dele no chão pelo IK de dois ossos
        // (o joelho dobra/abre o que precisar), joelho limitado a 0…BANCO_JOELHO_MAX° e tornozelo a ±BANCO_TORNOZELO_DELTA° da pose
        // aprovada do clipe (que já está dentro da LEI 20°/35°). Quem liga é a agenda/cenário, com peso 0→1 no sentar e 1→0 no levantar.

        /// <summary>T29 etapa 3: banco em que está sentado (null = nada a fazer) e peso da correção (0 em pé … 1 sentado).</summary>
        public void SentarNoBanco(LugaresCidade.Lugar l, float peso)
        {
            var novo = l != null && !float.IsNaN(l.alturaAssento) && !float.IsNaN(l.borda.x) ? l : null;
            if (novo != banco) { bancoExtra = 0f; bancoMedidas = 0; bancoProxMedir = 0f; BancoPeleAssento = float.NaN; }   // etapa 4
            banco = novo;
            bancoPeso = banco == null ? 0f : Mathf.Clamp01(peso);
        }
        [System.NonSerialized] public LugaresCidade.Lugar banco;
        [System.NonSerialized] public float bancoPeso;
        /// <summary>Osso do quadril acima do topo do assento, × perna (o mesmo da cadeira: Objetos.AjusteCadeira.QUADRIL_SOBRE_ASSENTO).</summary>
        public static float BANCO_QUADRIL = 0.083f;
        /// <summary>m que o centro do joelho fica à frente da borda do assento (a parte de baixo da coxa não pega a quina).</summary>
        public static float BANCO_JOELHO_ALEM = 0.04f;
        /// <summary>Pele das costas atrás dos ossos da coluna, × perna.</summary>
        public static float BANCO_COSTAS = 0.15f;
        /// <summary>m de folga das costas até a frente do encosto.</summary>
        public static float BANCO_FOLGA_ENCOSTO = 0.015f;
        /// <summary>LEI: joelho só dobra 0…140°.</summary>
        public static float BANCO_JOELHO_MAX = 140f;
        /// <summary>° que o tornozelo pode mudar em relação ao clipe "sentado" aprovado (LEI 20° cima / 35° baixo no total).</summary>
        public static float BANCO_TORNOZELO_DELTA = 15f;
        /// <summary>m/s da correção depois de entrar (gestos mexem o tronco: sem tranco).</summary>
        public static float BANCO_VEL = 0.6f;
        float bancoDy, bancoDf; bool bancoTinha;
        static readonly HumanBodyBones[] OssosCostas = { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck };
        /// <summary>Para a prova: subida (m) e ida à frente (m) aplicadas, maior dobra do joelho (°), maior mudança do tornozelo (°),
        /// maior folga |sola−chão| (m) depois do IK, e se algum pé não alcançou o chão.</summary>
        public float BancoSubida { get; private set; }
        public float BancoFrente { get; private set; }
        public float BancoJoelho { get; private set; }
        public float BancoTornozelo { get; private set; }
        public float BancoFolgaPe { get; private set; }
        public bool BancoPendurado { get; private set; }

        void AjustarBanco()
        {
            if (banco == null || bancoPeso <= 1e-3f) { bancoTinha = false; return; }
            var cE = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var cD = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            var jE = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var jD = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            if (cE == null || cD == null || jE == null || jD == null || peE == null || peD == null) return;
            float perna = Vector3.Distance(cE.position, jE.position) + Vector3.Distance(jE.position, peE.position);
            var F = banco.olhar; F.y = 0f; if (F.sqrMagnitude < 1e-6f) return; F.Normalize();
            float bordaF = Vector3.Dot(banco.borda, F);

            // 1) altura: osso do quadril na altura do assento medido + o que a MALHA mediu que falta (etapa 4)
            float dy = banco.alturaAssento + BANCO_QUADRIL * perna + bancoExtra - quadril.position.y;
            // 2) frente (etapa 4): 55 % da coxa apoiada — quadril em borda − BANCO_COXA_NO_ASSENTO x coxa (e3: a regra do joelho pedia
            //    13–30 cm e jogava o corpo na quina); o joelho ainda passa da borda (o que for maior, até BANCO_FRENTE_MAX)
            float coxa = 0.5f * (Vector3.Distance(cE.position, jE.position) + Vector3.Distance(cD.position, jD.position));
            float dF = bordaF - BANCO_COXA_NO_ASSENTO * coxa - Vector3.Dot(quadril.position, F);
            float joelhoF = Mathf.Min(Vector3.Dot(jE.position, F), Vector3.Dot(jD.position, F));
            dF = Mathf.Max(dF, Mathf.Min(BANCO_FRENTE_MAX, bordaF + BANCO_JOELHO_ALEM - joelhoF));
            // 3) costas fora do encosto (o osso mais de trás da coluna − espessura das costas)
            if (!float.IsNaN(banco.encosto))
            {
                float encF = bordaF - banco.encosto, costas = Vector3.Dot(quadril.position, F);
                foreach (var hb in OssosCostas)
                {
                    var t = anim.GetBoneTransform(hb); if (t != null) costas = Mathf.Min(costas, Vector3.Dot(t.position, F));
                }
                float falta = encF + BANCO_FOLGA_ENCOSTO - (costas + dF - BANCO_COSTAS * perna);
                if (falta > 0f) dF += falta;
            }
            dy = Mathf.Clamp(dy, -0.08f, 0.25f); dF = Mathf.Clamp(dF, -0.10f, BANCO_FRENTE_MAX);
            if (!bancoTinha) { bancoDy = dy; bancoDf = dF; bancoTinha = true; }
            else { float v = BANCO_VEL * Time.deltaTime; bancoDy = Mathf.MoveTowards(bancoDy, dy, v); bancoDf = Mathf.MoveTowards(bancoDf, dF, v); }

            // pés do clipe, já no chão pelo Ajustar: é aqui que eles ficam (andam para a frente junto com o corpo)
            float w = bancoPeso;
            Vector3 pE0 = peE.position, pD0 = peD.position; Quaternion rE0 = peE.rotation, rD0 = peD.rotation;
            float aE0 = AnguloTornozelo(jE, peE, dedoE), aD0 = AnguloTornozelo(jD, peD, dedoD);
            quadril.position += (F * bancoDf + Vector3.up * bancoDy) * w;
            BancoSubida = bancoDy * w; BancoFrente = bancoDf * w; BancoJoelho = 0f; BancoTornozelo = 0f; BancoFolgaPe = 0f; BancoPendurado = false;
            PernaNoChao(cE, jE, peE, dedoE, pE0 + F * (bancoDf * w), rE0, aE0, F, 0);
            PernaNoChao(cD, jD, peD, dedoD, pD0 + F * (bancoDf * w), rD0, aD0, F, 1);
            MedirPeleNoAssento(F, bordaF);   // etapa 4: mede a malha já corrigida e ajusta a subida extra
        }

        // ------------------------------------------------------------------ 23/11/2026 (T29 etapa 4): altura pela MALHA
        /// <summary>Fração da coxa apoiada no assento (o resto, com o joelho, passa da borda da frente).</summary>
        public static float BANCO_COXA_NO_ASSENTO = 0.55f;
        /// <summary>m máximos que o quadril vai para a frente do lugar.</summary>
        public static float BANCO_FRENTE_MAX = 0.15f;
        /// <summary>m de pele acima do topo do assento (LEI: nada entra; contato a no máximo 8 mm).</summary>
        public static float BANCO_FOLGA_PELE = 0.003f;
        /// <summary>m de profundidade do assento a partir da borda da frente, e meia largura (lado) medida.</summary>
        public static float BANCO_PROFUNDIDADE = 0.45f, BANCO_MEIA_LARGURA = 0.20f;
        float bancoExtra, bancoProxMedir; int bancoMedidas; Mesh bancoMalha; SkinnedMeshRenderer[] bancoSmr;
        /// <summary>Para a prova: menor (pele − topo do assento) na última medida, m (menor que 0 = dentro); NaN sem medida.</summary>
        public float BancoPeleAssento { get; private set; } = float.NaN;
        /// <summary>Para a prova: subida extra (m) que a malha pediu.</summary>
        public float BancoExtra => bancoExtra;

        void MedirPeleNoAssento(Vector3 F, float bordaF)
        {
            if (bancoPeso < 0.999f || Time.time < bancoProxMedir) return;
            bancoProxMedir = Time.time + (bancoMedidas < 6 ? 0.2f : 2f); bancoMedidas++;
            if (bancoSmr == null) bancoSmr = anim.GetComponentsInChildren<SkinnedMeshRenderer>(false);
            if (bancoMalha == null) bancoMalha = new Mesh();
            var Lt = Vector3.Cross(Vector3.up, F); float meio = Vector3.Dot(banco.pos, Lt);
            float menor = float.PositiveInfinity, topo = banco.alturaAssento;
            foreach (var r in bancoSmr)
            {
                if (r == null || !r.enabled || r.sharedMesh == null || !r.gameObject.activeInHierarchy) continue;
                r.BakeMesh(bancoMalha, true); var m = r.transform.localToWorldMatrix; var v = bancoMalha.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = m.MultiplyPoint3x4(v[i]);
                    if (p.y > topo + 0.08f) continue;
                    float f = Vector3.Dot(p, F); if (f > bordaF || f < bordaF - BANCO_PROFUNDIDADE) continue;
                    if (Mathf.Abs(Vector3.Dot(p, Lt) - meio) > BANCO_MEIA_LARGURA) continue;
                    if (p.y - topo < menor) menor = p.y - topo;
                }
            }
            if (float.IsInfinity(menor)) return;
            BancoPeleAssento = menor;
            bancoExtra = Mathf.Clamp(bancoExtra + (BANCO_FOLGA_PELE - menor), -0.10f, 0.20f);
        }

        /// <summary>LEI (CLAUDE.md): ponta do pé no máximo 20° para cima e 35° para baixo do neutro (em pé); margem de 2°.</summary>
        public static float TORNOZELO_CIMA_MAX = 18f, TORNOZELO_BAIXO_MAX = 33f;
        /// <summary>Ângulo canela × pé (°) do avatar EM PÉ (pose de ligação, pelos bindposes), E e D; NaN se não deu para medir.</summary>
        public readonly float[] TornozeloNeutro = { float.NaN, float.NaN };

        /// <summary>23/11/2026 (T29 etapa 3): mede o neutro do tornozelo de cada lado nos bindposes da malha (pose em pé do avatar).</summary>
        void MedirNeutroTornozelo()
        {
            TornozeloNeutro[0] = TornozeloNeutro[1] = float.NaN;
            if (anim == null) return;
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
                    TornozeloNeutro[k] = Vector3.Angle(P - J, D - P);
                    break;
                }
            }
        }

        /// <summary>
        /// 23/11/2026 (T29 etapa 3): prende o tornozelo no ABSOLUTO da LEI: (canela × pé) − neutro em [−TORNOZELO_BAIXO_MAX, +TORNOZELO_CIMA_MAX]
        /// (+ = ponta para cima). Gira o pé no eixo lateral só o que passar; confere o sentido pela própria medida.
        /// </summary>
        void PrenderTornozeloLei(Transform joelho, Transform pe, Transform dedo, Vector3 F, int k)
        {
            float n = TornozeloNeutro[k], a = AnguloTornozelo(joelho, pe, dedo);
            if (float.IsNaN(n) || float.IsNaN(a)) return;
            float rel = a - n, alvoRel = Mathf.Clamp(rel, -TORNOZELO_BAIXO_MAX, TORNOZELO_CIMA_MAX);
            if (Mathf.Abs(rel - alvoRel) < 0.1f) return;
            var eixo = Vector3.Cross(Vector3.up, F); var r0 = pe.rotation;
            for (int tent = 0; tent < 3; tent++)
            {
                float exc = (AnguloTornozelo(joelho, pe, dedo) - n) - alvoRel;
                if (Mathf.Abs(exc) < 0.1f) break;
                var antes = pe.rotation;
                pe.rotation = Quaternion.AngleAxis(exc, eixo) * antes;
                float e1 = Mathf.Abs((AnguloTornozelo(joelho, pe, dedo) - n) - alvoRel);
                if (e1 > Mathf.Abs(exc)) pe.rotation = Quaternion.AngleAxis(-exc, eixo) * antes;
            }
        }

        /// <summary>Ângulo (°) canela × pé (tornozelo→dedos); NaN sem osso de dedo.</summary>
        static float AnguloTornozelo(Transform joelho, Transform pe, Transform dedo)
            => dedo == null ? float.NaN : Vector3.Angle(pe.position - joelho.position, dedo.position - pe.position);

        /// <summary>
        /// T29 etapa 3: leva o tornozelo de volta ao alvo no chão com o quadril já no assento. Fora do alcance (perna esticada demais)
        /// o pé vem para baixo do joelho; dobra além de BANCO_JOELHO_MAX o pé vai à frente. O pé mantém o giro do clipe (sola no chão),
        /// e o tornozelo fica a ±BANCO_TORNOZELO_DELTA° do clipe. Depois mede a sola e corrige a altura (contato ≤ 8 mm).
        /// </summary>
        void PernaNoChao(Transform coxa, Transform joelho, Transform pe, Transform dedo, Vector3 alvo, Quaternion giro, float aClipe, Vector3 F, int k)
        {
            float la = Vector3.Distance(coxa.position, joelho.position), lb = Vector3.Distance(joelho.position, pe.position), L = la + lb;
            if (la < 1e-3f || lb < 1e-3f) return;
            // alcance: no máximo 97 % da perna (nunca esticada travada)
            float alc = 0.97f * L;
            var d = alvo - coxa.position; float v = -d.y; var hz = new Vector3(d.x, 0f, d.z);
            if (d.magnitude > alc)
            {
                if (v >= alc) { BancoPendurado = true; alvo = coxa.position + Vector3.down * alc; }
                else alvo = coxa.position + (hz.sqrMagnitude > 1e-8f ? hz.normalized : F) * Mathf.Sqrt(alc * alc - v * v) + Vector3.down * v;
            }
            // dobra máxima do joelho: distância mínima coxa→tornozelo (ângulo interno ≥ 180 − JOELHO_MAX)
            float dMin = Mathf.Sqrt(Mathf.Max(0f, la * la + lb * lb - 2f * la * lb * Mathf.Cos((180f - BANCO_JOELHO_MAX) * Mathf.Deg2Rad)));
            for (int i = 0; i < 40 && (alvo - coxa.position).magnitude < dMin + 0.005f; i++) alvo += F * 0.01f;
            var dica = joelho.position + F * 0.4f + Vector3.up * 0.1f;   // joelho sempre para a frente (nunca ao contrário)
            for (int passo = 0; passo < 3; passo++)
            {
                IK.DoisOssos(coxa, joelho, pe, alvo, dica, 1f);
                pe.rotation = giro;
                // tornozelo dentro da faixa em volta do clipe: gira o pé no eixo lateral só o que passar
                float a = AnguloTornozelo(joelho, pe, dedo);
                if (!float.IsNaN(a) && !float.IsNaN(aClipe) && Mathf.Abs(a - aClipe) > BANCO_TORNOZELO_DELTA)
                {
                    float exc = Mathf.Abs(a - aClipe) - BANCO_TORNOZELO_DELTA;
                    var eixo = Vector3.Cross(Vector3.up, F);
                    var r0 = pe.rotation;
                    pe.rotation = Quaternion.AngleAxis(exc, eixo) * r0;
                    if (Mathf.Abs(AnguloTornozelo(joelho, pe, dedo) - aClipe) > Mathf.Abs(a - aClipe)) pe.rotation = Quaternion.AngleAxis(-exc, eixo) * r0;
                }
                PrenderTornozeloLei(joelho, pe, dedo, F, k);   // LEI absoluta: +20° / −35° do neutro do avatar (vale sobre o relativo)
                // contato: a sola mais baixa deste pé no chão
                float f = Mathf.Min(Folga(pe, solaPe, k), Folga(dedo, solaDedo, 2 + k));
                if (f == float.MaxValue || f >= 0f && f <= 0.004f) { if (f != float.MaxValue) BancoFolgaPe = Mathf.Max(BancoFolgaPe, Mathf.Abs(f)); break; }   // etapa 4: nunca abaixo do chão
                alvo += Vector3.down * (f - 0.002f);
                if (passo == 2) BancoFolgaPe = Mathf.Max(BancoFolgaPe, Mathf.Abs(f));
            }
            BancoJoelho = Mathf.Max(BancoJoelho, Vector3.Angle(joelho.position - coxa.position, pe.position - joelho.position));
            float af = AnguloTornozelo(joelho, pe, dedo);
            if (!float.IsNaN(af) && !float.IsNaN(aClipe)) BancoTornozelo = Mathf.Max(BancoTornozelo, Mathf.Abs(af - aClipe));
        }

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
        float pesoDeitado, deitadoMedidoEm = -99f, giroDeitado, subidaDeitado;
        Vector3 locCima, locBaixo, locMin; float chaoDeitado; bool temDeitado;
        Mesh malhaDeitado;
        /// <summary>T23: menor folga (m) da malha do corpo deitado ao chão depois da correção (para a prova); NaN se não deitado.</summary>
        public float FolgaDeitado { get; private set; } = float.NaN;

        void CorrigirDeitado()
        {
            var pescoco = anim.GetBoneTransform(HumanBodyBones.Neck);
            bool deitado = pescoco != null && pescoco.position.y - quadril.position.y < 0.3f;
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
                if (!primeiro) quadril.position += Vector3.up * ajuste;
                congelado = ajuste; soltando = SOLTAR_S;
                Elevar();
                LimitarSentado();   // t08 12/11/2026: sentado nunca sobe acima da cadeira ("o cara voando")
                return;
            }
            if (solaPe < 0f && !Calibrar()) { Elevar(); return; }
            float f = Mathf.Min(Folga(peE, solaPe, 0), Folga(peD, solaPe, 1), Folga(dedoE, solaDedo, 2), Folga(dedoD, solaDedo, 3));
            if (f == float.MaxValue) { Elevar(); return; }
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
            quadril.position += Vector3.up * ajuste;
            CorrigirDeitado();   // 22/11/2026 (T23): deitado, o corpo inteiro encosta no chão (não só os pés)
            Residuo = f + ajuste;
            TravarPes();   // 16/11/2026 (t17 rodada19)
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

        /// <summary>t08: m acima da elevação da cadeira que a sola do sentado pode ficar (balanço do pé pendurado na pose).</summary>
        public static float SENTADO_FOLGA_MAX = 0.05f;
        /// <summary>t08: quadros em que algum sentado estava subindo sozinho e foi trazido de volta (para a prova).</summary>
        public static int SentadosCorrigidos;
        /// <summary>t08: última descida (m) aplicada neste morador pelo <see cref="LimitarSentado"/>.</summary>
        public float CorrecaoSentado { get; private set; }

        /// <summary>03/11/2026: sobe o corpo inteiro (raiz da pose = quadril) <see cref="elevacao"/> m, depois do ajuste dos pés.</summary>
        void Elevar()
        {
            if (Mathf.Abs(elevacao) < 1e-5f) return;
            quadril.position += Vector3.up * elevacao;
            ElevacaoAplicada = elevacao;
        }

        /// <summary>
        /// 03/11/2026 (morador sentado na cadeira de adulto): true = pés soltos do chão, o ajuste do quadril fica congelado no último
        /// valor (os pés ficam pendurados). Quem liga/desliga é o Morador; ao desligar, o ajuste volta ao do chão em SOLTAR_S s.
        /// </summary>
        [System.NonSerialized] public bool suspenso;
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
