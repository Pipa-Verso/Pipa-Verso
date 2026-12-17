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
            solaMedida = false; solaTentativas = 0;   // 23/11/2026 (P04): sola medida de novo no corpo novo
            primeiro = true;
            usadoEm = Time.time;
            if (anim == null || !anim.isHuman) { anim = null; return; }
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

        // ------------------------------------------------------------------ 23/11/2026 (P04, revisão do Controle de Qualidade)
        // Censo no Play: a sola de TODOS os moradores em pé ficava 11–35 mm DENTRO do chão (LEI: nada entra em nada). A espessura da
        // sola era estimada por anatomia (tornozelo a 11 %, dedos a 3,5 % da perna); o calçado do Genies é mais alto que isso. Agora,
        // como o PesNoChao do jogador (SolasAte), a sola é MEDIDA na malha do próprio avatar, em pé e parado: o vértice mais baixo de
        // cada pé (mais perto dele que do outro, a até 16 cm na horizontal) abaixo do tornozelo e da ponta. Uma vez por corpo montado.
        // O chão continua o mesmo (ChaoSemMovel, máscara da física única ChaoMundo/MascaraChao).
        bool solaMedida; int solaTentativas;
        /// <summary>P04: sola medida na malha (m do tornozelo / dos dedos até a sola), NaN se ainda não medida.</summary>
        public float SolaMedidaPe { get; private set; } = float.NaN;
        public float SolaMedidaDedo { get; private set; } = float.NaN;
        static Mesh solaMalha;

        void MedirSolaNaMalha()
        {
            if (solaMedida || anim == null || peE == null || peD == null || solaTentativas > 40) return;
            var pers = GetComponent<Personagem>();
            var a = pers != null ? pers.Animacao : null;
            bool parado = a != null && (a.StartsWith("idle") || a.StartsWith("espera")) && !suspenso && Mathf.Abs(peE.position.y - peD.position.y) < 0.02f;
            if (!parado) return;
            solaTentativas++;
            if (solaMalha == null) solaMalha = new Mesh();
            float minE = float.MaxValue, minD = float.MaxValue, minDE = float.MaxValue, minDD = float.MaxValue;
            Vector3 pE = peE.position, pD = peD.position;
            Vector3 dE = dedoE != null ? dedoE.position : pE, dD = dedoD != null ? dedoD.position : pD;
            foreach (var smr in anim.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;
                smr.BakeMesh(solaMalha, true);
                var mt = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                var vs = solaMalha.vertices;
                for (int i = 0; i < vs.Length; i++)
                {
                    var v = mt.MultiplyPoint3x4(vs[i]);
                    float ex = v.x - pE.x, ez = v.z - pE.z, dx = v.x - pD.x, dz = v.z - pD.z;
                    float e2 = ex * ex + ez * ez, d2 = dx * dx + dz * dz;
                    if (e2 < 0.16f * 0.16f && e2 < d2 && v.y < pE.y && v.y < minE) minE = v.y;
                    if (d2 < 0.16f * 0.16f && d2 < e2 && v.y < pD.y && v.y < minD) minD = v.y;
                    float te = (v.x - dE.x) * (v.x - dE.x) + (v.z - dE.z) * (v.z - dE.z), td = (v.x - dD.x) * (v.x - dD.x) + (v.z - dD.z) * (v.z - dD.z);
                    if (te < 0.06f * 0.06f && te < td && v.y < dE.y && v.y < minDE) minDE = v.y;
                    if (td < 0.06f * 0.06f && td < te && v.y < dD.y && v.y < minDD) minDD = v.y;
                }
            }
            if (minE == float.MaxValue || minD == float.MaxValue) return;
            float sp = Mathf.Clamp(0.5f * ((pE.y - minE) + (pD.y - minD)), 0.02f, 0.25f);
            solaPe = sp; SolaMedidaPe = sp;
            if (dedoE != null && dedoD != null && minDE != float.MaxValue && minDD != float.MaxValue)
            {
                float sd = Mathf.Clamp(0.5f * ((dE.y - minDE) + (dD.y - minDD)), 0.005f, 0.15f);
                solaDedo = sd; SolaMedidaDedo = sd;
            }
            solaMedida = true;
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
        static readonly int MascaraChao = ChaoMundo.Mascara;   // 23/11/2026 (P09): física única (era Tri.MascaraCenario & ~(1 << 13), igual)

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
            // só vale como marca se este quadro mexeu (sem mexer, um clipe parado escreve o mesmo valor e pareceria "não animou")
            if (quadril.localPosition != antes) { quadrilDeixado = quadril.localPosition; rotDeixada = quadril.localRotation; }
            else quadrilDeixado = null;
        }

        Vector3? quadrilDeixado; Quaternion rotDeixada;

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
                DescerCoxas();        // 24/11/2026 (P04, patch 4): coxa por cima da borda (adulto alcança o chão)
                PlantarNaCadeira();   // 23/11/2026 (P04): pés no chão pela canela/ponta do pé, coxa e quadril como a medida deixou
                return;
            }
            if (solaPe < 0f && !Calibrar()) { Elevar(); return; }
            MedirSolaNaMalha();   // 23/11/2026 (P04): sola medida na malha, em pé (era estimada e enterrava 11–35 mm)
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


        // ------------------------------------------------------------------ 24/11/2026 (P04, patch 4): COXA por cima da borda
        /// <summary>P04: graus que as coxas descem (em volta do quadril, eixo lateral do corpo) sentado; quem calcula é o AssentoNpc.</summary>
        [System.NonSerialized] public float coxaSentado;
        void DescerCoxas()
        {
            if (coxaSentado <= 0.01f || anim == null) return;
            var eixo = transform.right;
            foreach (var hb in new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg })
            {
                var c = anim.GetBoneTransform(hb); if (c == null) continue;
                c.rotation = Quaternion.AngleAxis(coxaSentado, eixo) * c.rotation;
            }
        }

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
