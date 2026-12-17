using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// IK de pés: planta os pés do corpo visível na superfície que se vê (degrau, calçada,
    /// laje), não na cápsula de colisão. A colisão das escadarias é uma rampa por cima dos
    /// degraus e a cápsula apoia pela curva nas bordas; sem isto o personagem flutua.
    ///
    /// A cada quadro, depois da animação (e do espelho do avatar Genies): um raio por pé na
    /// camada <see cref="Tri.CamadaSoCamera"/> (a malha visível da cidade, com colisão só
    /// para consultas) acha o piso; o quadril desce o necessário para o pé mais baixo alcançar,
    /// as pernas dobram (IK de dois ossos, joelho para a frente) e a sola acompanha a
    /// inclinação do piso. A altura que a animação dá ao pé (passo, corrida) é preservada.
    /// Desliga suave no ar, sentado e escalando.
    /// </summary>
    [DefaultExecutionOrder(10001)]
    public class PesNoChao : MonoBehaviour
    {
        /// <summary>Referência de chão do personagem (os pés do motor / transform com o CharacterController).</summary>
        public Transform raiz;
        /// <summary>Personagem cuja animação atual decide se o IK vale (sentado, pulando…).</summary>
        public Personagem personagem;
        /// <summary>Condição extra de fora (ex.: jogador no chão); null = sempre.</summary>
        public System.Func<bool> ativo;
        /// <summary>Folga da cápsula (skinWidth): sem piso visual achado, o pé desce isto.</summary>
        public float folga = 0.02f;
        /// <summary>Quanto o quadril pode descer / subir para os pés alcançarem o piso (m).</summary>
        public float desceMax = 0.32f, sobeMax = 0.2f;
        /// <summary>Distância da câmera além da qual o IK não roda (economia).</summary>
        public float distanciaMax = 40f;

        Transform quadril, coxaE, joelhoE, peE, coxaD, joelhoD, peD;
        // tornozelo: do osso do pé até a sola (posiciona o pé apoiado no piso)
        float tornozeloE = 0.08f, tornozeloD = 0.08f;
        float pernaE, pernaD; // coxa + canela (m), para saber até onde a perna alcança
        float animE, animD;
        // apoio de cada pé (1 = no chão, 0 = em balanço) e posição animada do quadro anterior
        float apoioE = 1f, apoioD = 1f;
        Vector3 antE, antD;
        float offQuadril, peso;
        float chaoE, chaoD;
        Vector3 normalE = Vector3.up, normalD = Vector3.up;
        bool pronto, temChaoE, temChaoD, calibrado;
        float tempoParado;
        // 15/11/2026 (t17 rodada11): base do quadro anterior (salto da cápsula no degrau) e o IK relativo deste quadro
        float baseAnt = float.NaN; bool relQ;
        // 16/11/2026 (t17 rodada12): menor altura do tornozelo do clipe no apoio (IK relativo, chão plano) e salto da cápsula no quadro
        float minRelE = float.NaN, minRelD = float.NaN; bool saltoQ;
        // 16/11/2026 (t17 rodada20): tempo desde que o IK relativo começou (entrada parado→andando)
        float tRel;
        // 02/12/2026 (lote 01/12 item 07, pouso planando): o IK religa sem a memória de antes de desligar (chão do patamar de onde pulou)
        bool religar = true;
        /// <summary>02/12/2026 (item 07): quadros em que o chão de um pé saiu da faixa possível (memória velha) e foi preso; tem de ficar 0.</summary>
        public int chaoForaDaFaixa;
        /// <summary>Estado do último quadro (testes).</summary>
        public string depuracao;
        static int mascara;
        Renderer[] visuais = new Renderer[0];
        // cache dos raios (calcanhar/ponta de cada pé): pé parado não consulta a física de novo
        readonly Vector3[] cacheXZ = new Vector3[4];
        readonly float[] cacheY = new float[4];
        readonly Vector3[] cacheN = new Vector3[4];
        readonly bool[] cacheAchou = new bool[4];
        readonly bool[] cacheOk = new bool[4];
        bool perto = true;
        static readonly RaycastHit[] acertos = new RaycastHit[8];

        static readonly string[] Bloqueadas =
        {
            "sentar", "sentado", "sentado_conversando", "levantar", "pular", "pular_correndo",
            "escalar_pular", "escalar_pendurado", "escalar_subir", "pegar_chao", "nadar", "boiar",
            // 16/11/2026 (t17 rodada15): o IK piorava estes (pé de ponta afundando, corpo deitado puxado) — medido NOVO × sem IK
            "cadeira_sentar", "cadeira_sentado", "cadeira_levantar", "reacao_cambalear", "reacao_cair", "reacao_levantar",
        };

        /// <summary>Ossos pelo Animator humanoide (Genies) ou pelos nomes Mixamo (modelos Meshy).</summary>
        public bool Configurar(Transform raiz, Personagem personagem, Animator humanoide = null)
        {
            this.raiz = raiz;
            this.personagem = personagem;
            anTz = humanoide; neutroTz = null;   // 25/11/2026 (P04 TORNOZELO_JOGADOR)
            if (humanoide != null) { var lt = GetComponent<LimiteTornozeloJogador>(); if (lt == null) lt = gameObject.AddComponent<LimiteTornozeloJogador>(); lt.pes = this; lt.an = humanoide; }   // P04 FIX4: depois da pose calculada; 25/11 JOGADOR-BIO: quadril e pé fora do plano
            if (humanoide != null && humanoide.isHuman)
            {
                quadril = humanoide.GetBoneTransform(HumanBodyBones.Hips);
                coxaE = humanoide.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                joelhoE = humanoide.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                peE = humanoide.GetBoneTransform(HumanBodyBones.LeftFoot);
                coxaD = humanoide.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                joelhoD = humanoide.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                peD = humanoide.GetBoneTransform(HumanBodyBones.RightFoot);
            }
            else
            {
                quadril = Tri.Achar(transform, "Hips");
                coxaE = Tri.Achar(transform, "LeftUpLeg");
                joelhoE = Tri.Achar(transform, "LeftLeg");
                peE = Tri.Achar(transform, "LeftFoot");
                coxaD = Tri.Achar(transform, "RightUpLeg");
                joelhoD = Tri.Achar(transform, "RightLeg");
                peD = Tri.Achar(transform, "RightFoot");
            }
            pronto = raiz != null && quadril && coxaE && joelhoE && peE && coxaD && joelhoD && peD;
            if (!pronto) { Debug.LogWarning($"PesNoChao: ossos das pernas não achados em {name}"); return false; }
            pernaE = Vector3.Distance(coxaE.position, joelhoE.position) + Vector3.Distance(joelhoE.position, peE.position);
            pernaD = Vector3.Distance(coxaD.position, joelhoD.position) + Vector3.Distance(joelhoD.position, peD.position);
            // altura do tornozelo acima da sola: medida na própria malha (vértice mais baixo sob
            // cada pé, na pose atual), independente da pose e de onde a raiz está; sem malha,
            // pela raiz se estiver em pé
            bool emPe = personagem == null || System.Array.IndexOf(Bloqueadas, personagem.Animacao) < 0;
            var m = GetComponentInParent<AvatarProprio.AvatarMontado>();
            // 05/11/2026 (agente K, ativação travada): as duas solas saem de UMA malha assada (antes: duas), e as cópias do mesmo
            // modelo na mesma pose de repouso (os ~76 moradores extras do PovoarCidade, no quadro da ativação da cidade) reusam a
            // medida — mesmo resultado, sem assar a malha de cada cópia (Personagem.Awake: ~4 ms/morador na build)
            float? sE, sD;
            string chave = m == null ? ChaveSola() : null;
            if (chave != null && solaPorModelo.TryGetValue(chave, out var guardada)) { sE = guardada.e; sD = guardada.d; solasReusadas++; }
            else
            {
                SolasAte(out sE, out sD);
                if (chave != null) { if (solaPorModelo.Count > 512) solaPorModelo.Clear(); solaPorModelo[chave] = (sE, sD); }
            }
            tornozeloE = sE ?? (emPe ? Mathf.Clamp(peE.position.y - raiz.position.y, 0.03f, 0.2f) : 0.08f);
            tornozeloD = sD ?? (emPe ? Mathf.Clamp(peD.position.y - raiz.position.y, 0.03f, 0.2f) : 0.08f);
            // mapa novo (Reelo City, 05/10): a malha visível tem colisor na camada do cenário; interiores seguem em SoCamera
            if (mascara == 0) mascara = Tri.MascaraCamera;
            visuais = GetComponentsInChildren<Renderer>(true);
            // 03/11/2026 (Eduardo: "nem encosta no chão"): o avatar próprio REMONTA as peças (roupa da loja, chapéu, capa) depois
            // deste Configurar — os renderers guardados morriam, Liberado() não achava nenhum visível e o IK ficava desligado para
            // sempre. Na remontagem: renderers relidos e a sola (calçado novo) medida de novo
            if (montado != m)
            {
                if (montado != null) montado.Remontado -= AoRemontar;
                montado = m;
                if (montado != null) montado.Remontado += AoRemontar;
            }
            for (int i = 0; i < 4; i++) cacheOk[i] = false;
            antE = peE.position; antD = peD.position;
            apoioE = apoioD = 1f;
            offQuadril = 0f;
            peso = 0f;
            minRelE = minRelD = float.NaN;
            calibrado = false;
            tempoParado = 0f;
            chaoE = chaoD = raiz.position.y;
            return true;
        }

        AvatarProprio.AvatarMontado montado;

        /// <summary>Peças remontadas: relê os renderers e mede a sola de novo (agora e, exata, no próximo parado).</summary>
        void AoRemontar()
        {
            if (this == null || !pronto) return;
            visuais = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < 4; i++) cacheOk[i] = false;
            bool emPe = personagem == null || System.Array.IndexOf(Bloqueadas, personagem.Animacao) < 0;
            if (emPe)
            {
                SolasAte(out var sE, out var sD);
                if (sE.HasValue) tornozeloE = sE.Value;
                if (sD.HasValue) tornozeloD = sD.Value;
            }
            calibrado = false;
            tempoParado = 0f;
        }

        void OnDestroy()
        {
            if (montado != null) montado.Remontado -= AoRemontar;
            montado = null;
        }

        // medida da sola por modelo + pose de repouso (ver Configurar); zerada a cada Play
        static readonly System.Collections.Generic.Dictionary<string, (float? e, float? d)> solaPorModelo =
            new System.Collections.Generic.Dictionary<string, (float? e, float? d)>();
        /// <summary>Quantas vezes a sola veio da medida de uma cópia igual (diagnóstico).</summary>
        public static int solasReusadas;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarSolas() { solaPorModelo.Clear(); solasReusadas = 0; }

        /// <summary>
        /// Chave do modelo: malhas ligadas, escala e onde os pés e o quadril estão em relação à raiz (0,1 mm) — duas cópias com a
        /// mesma chave assam a mesma malha na mesma pose (a sola é distância vertical: não muda com posição nem giro em volta do
        /// eixo vertical). Null se a raiz não está de pé (aí mede sempre).
        /// </summary>
        string ChaveSola()
        {
            if (Vector3.Dot(raiz.up, Vector3.up) < 0.9999f) return null;
            var sb = new System.Text.StringBuilder(128);
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
                if (smr.enabled && smr.sharedMesh != null) sb.Append(smr.sharedMesh.GetInstanceID()).Append(',');
            if (sb.Length == 0) return null;
            void P(Vector3 v) => sb.Append(Mathf.RoundToInt(v.x * 1e4f)).Append(';').Append(Mathf.RoundToInt(v.y * 1e4f)).Append(';').Append(Mathf.RoundToInt(v.z * 1e4f)).Append('|');
            P(raiz.lossyScale); P(raiz.InverseTransformPoint(peE.position)); P(raiz.InverseTransformPoint(peD.position));
            P(raiz.InverseTransformPoint(quadril.position)); P(raiz.InverseTransformPoint(joelhoE.position)); P(raiz.InverseTransformPoint(joelhoD.position));
            return sb.ToString();
        }

        /// <summary>Distância vertical de cada osso do pé até a sola (vértice mais baixo da malha sob ele), numa malha assada só.</summary>
        void SolasAte(out float? solaE, out float? solaD)
        {
            float minE = float.MaxValue, minD = float.MaxValue;
            var pE = peE.position; var pD = peD.position;
            var malha = new Mesh();
            try
            {
                foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!smr.enabled || smr.sharedMesh == null) continue;
                    smr.BakeMesh(malha, true);
                    var mt = smr.transform.localToWorldMatrix;
                    var vs = malha.vertices;
                    for (int i = 0; i < vs.Length; i++)
                    {
                        var v = mt.MultiplyPoint3x4(vs[i]);
                        float ex = v.x - pE.x, ez = v.z - pE.z, dx = v.x - pD.x, dz = v.z - pD.z;
                        float e2 = ex * ex + ez * ez, d2 = dx * dx + dz * dz;
                        // só o que é deste pé (mais perto dele que do outro)
                        if (e2 < 0.16f * 0.16f && e2 < d2 && v.y < pE.y && v.y < minE) minE = v.y;
                        if (d2 < 0.16f * 0.16f && d2 < e2 && v.y < pD.y && v.y < minD) minD = v.y;
                    }
                }
            }
            finally { Destroy(malha); }
            solaE = minE == float.MaxValue ? (float?)null : Mathf.Clamp(pE.y - minE, 0.02f, 0.25f);
            solaD = minD == float.MaxValue ? (float?)null : Mathf.Clamp(pD.y - minD, 0.02f, 0.25f);
        }

        bool Liberado()
        {
            if (ativo != null && !ativo()) return false;
            if (personagem != null)
            {
                var a = personagem.Animacao;
                if (a != null) foreach (var b in Bloqueadas) if (a == b) return false;
            }
            var cam = Camera.main;
            float d2 = cam == null ? 0f : (cam.transform.position - raiz.position).sqrMagnitude;
            if (d2 > distanciaMax * distanciaMax) return false;
            perto = d2 < 15f * 15f;
            // fora da tela (atrás da câmera, encoberto por prédio): ninguém vê o pé
            bool algum = false;
            foreach (var r in visuais) { if (r == null) continue; algum = true; if (r.isVisible) return true; }
            // todos os renderers guardados morreram (peças trocadas sem aviso): relê; vale a partir do próximo quadro
            if (!algum) visuais = GetComponentsInChildren<Renderer>(true);
            return false;
        }

        // 25/11/2026 (P04 TORNOZELO_JOGADOR): LEI −35…+20° em todo quadro, com a mesma medida do censo (canela × pé − neutro do repouso do Avatar).
        public static float TZ_CIMA = 19f, TZ_BAIXO = -34f;
        /// <summary>02/12/2026 (item 07): joelho dobra no máximo 140° (LEI / classe Biomecanica) = ângulo interno coxa×canela ≥ 40°.</summary>
        public static float JOELHO_MAX_GRAUS_INTERNO = 180f - 140f;
        Animator anTz; float[] neutroTz;
        float[] NeutroTornozelos()
        {
            var r = new[] { float.NaN, float.NaN };
            if (anTz == null || anTz.avatar == null || !anTz.avatar.isHuman) return r;
            var hd = anTz.avatar.humanDescription; var sk = new System.Collections.Generic.Dictionary<string, SkeletonBone>();
            foreach (var b in hd.skeleton) sk[b.name] = b;
            Vector3 Repouso(Transform t)
            {
                var cadeia = new System.Collections.Generic.List<Transform>(); for (var x = t; x != null && x != anTz.transform; x = x.parent) cadeia.Add(x);
                var m = Matrix4x4.identity;
                for (int i = cadeia.Count - 1; i >= 0; i--) { var x = cadeia[i]; m = sk.TryGetValue(x.name, out var b) ? m * Matrix4x4.TRS(b.position, b.rotation, b.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }
                return m.GetColumn(3);
            }
            for (int k = 0; k < 2; k++)
            {
                var j = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var p = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                var d = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                if (j == null || p == null || d == null) continue;
                Vector3 J = Repouso(j), P = Repouso(p), D = Repouso(d); r[k] = Vector3.Angle(P - J, D - P);
            }
            return r;
        }
        /// <summary>P04 TORNOZELO_JOGADOR: traz cada pé de volta a −34…+19° girando só o osso do pé (o mínimo). Público para a medida da vaga.</summary>
        public void LimitarTornozelos()
        {
            if (anTz == null) return;
            if (neutroTz == null) neutroTz = NeutroTornozelos();
            for (int k = 0; k < 2; k++)
            {
                if (float.IsNaN(neutroTz[k])) continue;
                var j = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var p = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                var d = anTz.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes); if (j == null || p == null || d == null) continue;
                Vector3 canela = p.position - j.position, pe = d.position - p.position;
                float rel = Vector3.Angle(canela, pe) - neutroTz[k];
                float alvo = rel > TZ_CIMA ? TZ_CIMA : rel < TZ_BAIXO ? TZ_BAIXO : rel; if (Mathf.Abs(alvo - rel) < 0.05f) continue;
                var eixo = Vector3.Cross(canela, pe); if (eixo.sqrMagnitude < 1e-10f) continue;
                p.rotation = Quaternion.FromToRotation(pe, Quaternion.AngleAxis(alvo - rel, eixo.normalized) * pe) * p.rotation;
            }
        }

        void LateUpdate()
        {
            LateUpdateIK();
            if (pronto && anTz != null) LimitarTornozelos();   // P04 TORNOZELO_JOGADOR: depois do IK
        }

        void LateUpdateIK()
        {
            if (!pronto || raiz == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float alvoPeso = Liberado() ? 1f : 0f;
            peso = Mathf.MoveTowards(peso, alvoPeso, dt * 5f);
            if (peso <= 0f)
            {
                offQuadril = 0f; baseAnt = float.NaN;
                // 02/12/2026 (item 07): desligado = esquece o chão, o apoio e a posição dos pés (no pouso do planador o chão guardado era o
                // da laje de onde pulou, metros acima: as pernas dobravam para cima por trás do corpo)
                temChaoE = temChaoD = false; normalE = normalD = Vector3.up; apoioE = apoioD = 1f;
                minRelE = minRelD = float.NaN; tRel = 0f; religar = true;
                return;
            }
            // 01/12/2026 (b20, vídeo: ao soltar a escada de agarrar as pernas dobravam até a cabeça por 1–3 quadros; trazido da PipaVerse-Web
            // em 02/12 e juntado ao item 07 — uma religação só): voltando a ligar, o piso dos pés recomeça na raiz e o cache das sondas
            // (piso do topo da laje, 3 m acima) é jogado fora, como no Configurar
            if (religar)
            {
                antE = peE.position; antD = peD.position; religar = false;
                chaoE = chaoD = raiz.position.y;
                for (int i = 0; i < 4; i++) cacheOk[i] = false;
            }

            float baseY = raiz.position.y;
            relQ = Relativo();
            tRel = relQ ? tRel + dt : 0f;
            // 15/11/2026 (t17 rodada11): a cápsula sobe/desce o meio-fio de uma vez (stepOffset): no IK relativo o quadril visível fica
            // onde estava no mundo e vai ao lugar novo suave (antes pulava junto com a cápsula ~12 cm num quadro)
            if (relQ && !float.IsNaN(baseAnt)) { float db = baseY - baseAnt; if (Mathf.Abs(db) > 0.01f && Mathf.Abs(db) < 0.35f) offQuadril -= db; }
            saltoQ = !float.IsNaN(baseAnt) && Mathf.Abs(baseY - baseAnt) > 0.002f;
            baseAnt = baseY;
            // piso visual sob cada pé (suavizado: ao passar a quina do degrau o pé não "pula")
            var fr = raiz.forward;
            AcharChao(0, peE.position, fr, baseY, ref chaoE, ref normalE, ref temChaoE, dt);
            AcharChao(2, peD.position, fr, baseY, ref chaoD, ref normalD, ref temChaoD, dt);

            // Pé apoiado ou em balanço pela velocidade dele no mundo (pé apoiado quase não anda;
            // o que está no ar anda ~2× a velocidade do corpo). Pela altura não dá: a animação de
            // escada, por exemplo, apoia o pé bem acima da raiz.
            var aE = peE.position; var aD = peD.position;
            ApoioPorVelocidade(aE, ref antE, ref apoioE, dt);
            ApoioPorVelocidade(aD, ref antD, ref apoioD, dt);
            animE = aE.y; animD = aD.y;
            // 16/11/2026 (t17 rodada12): aprende no plano a altura do tornozelo do clipe no apoio (o avatar do jogo pisa 2,7 cm abaixo da sola)
            if (relQ && !saltoQ)
            {
                if (apoioE >= 0.9f && Mathf.Abs(chaoE - baseY) < 0.015f && normalE.y > 0.999f) { float h = aE.y - baseY; if (float.IsNaN(minRelE) || h < minRelE) minRelE = h; }
                if (apoioD >= 0.9f && Mathf.Abs(chaoD - baseY) < 0.015f && normalD.y > 0.999f) { float h = aD.y - baseY; if (float.IsNaN(minRelD) || h < minRelD) minRelD = h; }
            }

            // quanto o quadril precisa andar para cada pé apoiado encostar no piso
            float pisoE = chaoE + tornozeloE, pisoD = chaoD + tornozeloD;
            bool rel = Relativo();   // 15/11 (t17 rodada10): o andar_jogador já pisa certo no plano: só soma o desnível do chão sob cada pé
            if (rel) { pisoE = aE.y + (chaoE - baseY); pisoD = aD.y + (chaoD - baseY); }
            float querE = pisoE - aE.y, querD = pisoD - aD.y;
            float precisa;
            if (apoioE + apoioD < 0.1f) precisa = offQuadril; // os dois no ar (corrida): segura
            else
            {
                // O corpo fica na altura MÉDIA dos pés apoiados (numa escada, entre os dois degraus)
                // e só desce além disso o que a perna esticada precisa para alcançar o pé mais
                // baixo. Pelo pé mais baixo (como antes), descer escada virava agachamento.
                float media = (querE * apoioE + querD * apoioD) / (apoioE + apoioD);
                float fracA = FracAlcance();   // 13/11 (t17): o andar de 2,6 m/s pisa com a perna quase reta
                float alcance = Mathf.Min(Alcance(coxaE, aE, pisoE, pernaE, apoioE, fracA), Alcance(coxaD, aD, pisoD, pernaD, apoioD, fracA));
                precisa = Mathf.Min(media, alcance);
            }
            if (rel)
            {
                // 16/11/2026 (t17 rodada12): o corpo todo sobe o que falta para a sola do apoio encostar como parado (+4 mm); pernas como antes
                float cE = ExtraSola, cD = cE;   // 16/11/2026 (t17 rodada14): fixo e medido (o "aprender" da rodada 12 não corrigia)
                if (apoioE + apoioD >= 0.1f) precisa += (cE * apoioE + cD * apoioD) / (apoioE + apoioD);
                pisoE += cE; pisoD += cD;
                // 16/11/2026 (t17 rodada20): entrada parado→andando (o clipe parado ainda mistura ~0,3 s): pé apoiado nunca abaixo do piso absoluto
                if (tRel < 0.35f) { pisoE = Mathf.Max(pisoE, chaoE + tornozeloE); pisoD = Mathf.Max(pisoD, chaoD + tornozeloD); }   // r21: os dois pés
            }
            precisa = Mathf.Clamp(precisa, -desceMax, sobeMax);
            float offAntes = offQuadril;
            offQuadril = Mathf.Lerp(offQuadril, precisa, 1f - Mathf.Exp(-dt * 12f));
            if (relQ) offQuadril = Mathf.MoveTowards(offAntes, offQuadril, 1.5f * dt);   // 15/11 (t17 rodada11): ≤ 2,5 cm por quadro a 60/s
            float desloc = offQuadril * peso;
            quadril.position += Vector3.up * desloc;

            // alvo de cada pé: apoiado → no piso; em balanço → como a animação (já com o quadril), nunca abaixo do piso
            float alvoE = Mathf.Lerp(Mathf.Max(aE.y + desloc, pisoE), pisoE, apoioE);
            float alvoD = Mathf.Lerp(Mathf.Max(aD.y + desloc, pisoD), pisoD, apoioD);
            var frente = raiz.forward;
            if (!rel || Mathf.Abs(alvoE - (aE.y + desloc)) > 0.0005f || normalE.y < 0.999f) Perna(coxaE, joelhoE, peE, alvoE, normalE, apoioE, frente);
            if (!rel || Mathf.Abs(alvoD - (aD.y + desloc)) > 0.0005f || normalD.y < 0.999f) Perna(coxaD, joelhoD, peD, alvoD, normalD, apoioD, frente);
            depuracao = $"alvoE={alvoE:F3} peE={peE.position.y:F3} apoioE={apoioE:F2} alvoD={alvoD:F3} peD={peD.position.y:F3} apoioD={apoioD:F2} quadril={offQuadril:F3} chaoE={chaoE - baseY:F3} chaoD={chaoD - baseY:F3} foraFaixa={chaoForaDaFaixa}";
            Calibrar(dt);
        }

        /// <summary>
        /// Quanto o quadril precisa descer (negativo) para a perna, quase esticada, alcançar o pé
        /// apoiado no piso. 0 se já alcança ou se o pé está no ar.
        /// </summary>
        /// <summary>13/11/2026 (t17): fração da perna que o apoio pode usar antes de o quadril descer. O andar_jogador (Blender,
        /// 2,6 m/s) pisa com o joelho a 1–5° (99,8 % da perna): com 97 % o quadril descia ~2 cm e o pé do fim do balanço era
        /// preso no piso andando (pé escorregando). Demais animações: 97 % como antes.</summary>
        /// <summary>15/11/2026 (t17 rodada10): animações cujo pé já encosta no chão plano pela própria animação (sola a ≤ 1 mm no
        /// Blender): o IK só soma o desnível do chão visual sob cada pé em relação à base (degrau, rampa, calçada), sem prender o
        /// pé numa altura absoluta — prender fazia o pé do fim do balanço/rolamento escorregar 25–28 cm por apoio.</summary>
        bool Relativo() => personagem != null && personagem.Animacao == "andar_jogador";

        /// <summary>16/11/2026 (t17 rodada12): quanto o IK relativo sobe o corpo para a sola do apoio encostar (0…3,5 cm; 0 até aprender).</summary>
        static float CorrRel(float minRel, float tornozelo) => float.IsNaN(minRel) ? 0f : Mathf.Clamp(tornozelo - minRel, 0f, 0.035f);

        /// <summary>16/11/2026 (t17 rodada14): altura do tornozelo dos clipes/poses do Blender no apoio (= sola do calçado do Blender), medida
        /// no Play com o IK desligado (prova da sola da rodada 14).</summary>
        public static float SolaBlender = 0.0781f;
        /// <summary>16/11/2026 (t17 rodada14): quanto o corpo sobe para a sola do calçado DESTE avatar encostar onde a do Blender encostava
        /// (+1 mm): sola medida na malha (tornozeloE/D, −4 mm da calibração) − <see cref="SolaBlender"/>. Usado no IK relativo e na pose
        /// calculada (PoseCalculadaGenies). 0…4 cm.</summary>
        public float ExtraSola => Mathf.Clamp((tornozeloE + tornozeloD) * 0.5f - (calibrado ? 0.004f : 0f) + 0.001f - SolaBlender, 0f, 0.04f);

        float FracAlcance() => personagem != null && personagem.Animacao == "andar_jogador" ? 1f : 0.97f;

        static float Alcance(Transform coxa, Vector3 pe, float pisoY, float perna, float apoio, float frac)
        {
            if (apoio < 0.5f || perna < 0.1f) return 0f;
            var c = coxa.position;
            float dx = pe.x - c.x, dz = pe.z - c.z;
            float l = perna * frac;
            float alturaMax = Mathf.Sqrt(Mathf.Max(0f, l * l - dx * dx - dz * dz));
            return Mathf.Min(0f, pisoY + alturaMax - c.y);
        }

        static void ApoioPorVelocidade(Vector3 agora, ref Vector3 antes, ref float apoio, float dt)
        {
            var d = agora - antes;
            antes = agora;
            float v = new Vector2(d.x, d.z).magnitude / dt + Mathf.Abs(d.y) / dt * 0.5f;
            float alvo = 1f - Mathf.Clamp01((v - 0.35f) / 0.5f);
            // apoiar é rápido (o pé chega no chão), soltar é imediato (o passo começa)
            apoio = alvo > apoio ? Mathf.MoveTowards(apoio, alvo, dt * 10f) : alvo;
        }

        /// <summary>
        /// Uma vez, com o personagem parado em pé há meio segundo e o IK valendo: mede a sola na
        /// pose real (a de repouso do modelo pode ter o pé em outro ângulo) e corrige o tornozelo
        /// pelo erro medido contra o piso. Fica exato para qualquer modelo (Meshy ou Genies).
        /// </summary>
        void Calibrar(float dt)
        {
            if (calibrado) return;
            var a = personagem != null ? personagem.Animacao : null;
            bool parado = peso >= 1f && a != null && a.StartsWith("idle") && temChaoE && temChaoD;
            tempoParado = parado ? tempoParado + dt : 0f;
            if (tempoParado < 0.5f) return;
            calibrado = true;
            // tornozelo exato na pose real (+4 mm: a sola encosta sem afundar)
            SolasAte(out var solaE, out var solaD);
            if (solaE.HasValue) tornozeloE = solaE.Value + 0.004f;
            if (solaD.HasValue) tornozeloD = solaD.Value + 0.004f;
        }

        /// <summary>
        /// Piso sob o pé: raio no calcanhar (tornozelo) e na ponta; vale o mais alto. Na quina de
        /// degrau ou calçada, com a ponta já no patamar e o calcanhar sobre o vão, o pé fica no patamar.
        /// </summary>
        void AcharChao(int slot, Vector3 pe, Vector3 frente, float baseY, ref float chao, ref Vector3 normal, ref bool tem, float dt)
        {
            bool a1 = PisoEm(slot, pe, baseY, out float y1, out Vector3 n1);
            // longe da câmera basta o raio do calcanhar
            float y2 = 0f; Vector3 n2 = Vector3.up;
            bool a2 = perto && PisoEm(slot + 1, pe + frente * 0.13f, baseY, out y2, out n2);
            float y; Vector3 n;
            if (a1 && (!a2 || y1 >= y2)) { y = y1; n = n1; }
            else if (a2) { y = y2; n = n2; }
            else
            {
                // sem malha visual aqui (interiores, lajes sem piso): só compensa a folga da cápsula
                y = baseY - folga;
                n = Vector3.up;
            }
            if (relQ)
            {
                // 15/11/2026 (t17 rodada11, IK relativo do andar_jogador; chão plano: mesmo resultado de antes)
                if ((slot == 0 ? apoioE : apoioD) >= 0.5f)
                {
                    // apoiado numa RAMPA: tornozelo e ponta no mesmo plano → vale o plano sob o tornozelo (o raio mais alto, o da ponta,
                    // deixava o pé flutuando 0,13·tg θ na subida)
                    if (a1 && a2 && n1.y < 0.999f && n1.y > 0.5f && Vector3.Dot(n1, n2) > 0.9995f)
                    {
                        float yp = y1 - (n1.x * frente.x + n1.z * frente.z) * 0.13f / n1.y;
                        if (Mathf.Abs(y2 - yp) < 0.006f) { y = y1; n = n1; }
                    }
                }
                else
                {
                    // em BALANÇO: olha o chão até onde vai pisar (0,4 m à frente do quadril); degrau (≥ 2 cm acima do plano do chão sob o
                    // pé) levanta o pé antes de a ponta chegar na quina; rampa não. O piso do pé no ar vai ao alvo a ≤ 1,5 m/s.
                    if (perto && quadril != null)
                    {
                        var de = pe + frente * 0.13f; var ate = quadril.position + frente * 0.4f; de.y = ate.y = baseY;
                        if (Vector3.Dot(ate - de, frente) > 0.05f)
                            for (int i = 1; i <= 3; i++)
                            {
                                var q = Vector3.Lerp(de, ate, i / 3f);
                                if (!PisoEm(slot + 1, q, baseY, out float yi, out Vector3 ni)) continue;
                                float plano = a1 && n1.y > 0.5f ? y1 - (n1.x * (q.x - pe.x) + n1.z * (q.z - pe.z)) / n1.y : y;
                                if (yi > plano + 0.02f && yi > y) { y = yi; n = Vector3.up; }
                            }
                    }
                    // 16/11/2026 (t17 rodada20): a PONTA do tênis (22 cm à frente do tornozelo) também; chão sob a ponta acima do piso → sobe na
                    // hora; senão sobe a 4 m/s (a ponta passava 18,8 mm dentro da quina); descer continua 1,5 m/s
                    bool pontaAcima = a2 && y2 > chao + 0.003f;
                    if (perto && PisoEm(slot + 1, pe + frente * 0.22f, baseY, out float y3, out _) && y3 > y + 0.003f) { y = y3; n = Vector3.up; if (y3 > chao + 0.003f) pontaAcima = true; }
                    chao = tem ? Mathf.MoveTowards(chao, y, (y > chao ? (pontaAcima ? float.MaxValue : 4f) : 1.5f) * dt) : y;
                    chao = NaFaixa(chao, baseY);
                    normal = Vector3.Slerp(normal, n, 1f - Mathf.Exp(-dt * 18f)).normalized;
                    tem = true;
                    return;
                }
            }
            float k = 1f - Mathf.Exp(-dt * 18f);
            // 16/11/2026 (t17 rodada21): IK relativo — o pé APOIADO sobe na hora (pousando no degrau o piso vinha do balanço ~2 cm abaixo e
            // subia a 18/s: o calcanhar entrava 18,8 → 1,6 mm nos 5 quadros do pouso); descer continua suave
            chao = tem ? (relQ && y > chao ? y : Mathf.Lerp(chao, y, k)) : y;
            chao = NaFaixa(chao, baseY);
            normal = Vector3.Slerp(normal, n, k).normalized;
            tem = true;
        }

        /// <summary>02/12/2026 (item 07): o chão do pé fica na mesma faixa que <see cref="PisoEm"/> aceita; fora dela só pode ser memória
        /// velha — prende e conta (<see cref="chaoForaDaFaixa"/>).</summary>
        float NaFaixa(float chao, float baseY)
        {
            float min = baseY - desceMax - 0.03f, max = baseY + sobeMax + 0.03f;
            if (chao >= min && chao <= max) return chao;
            chaoForaDaFaixa++;
            return Mathf.Clamp(chao, min, max);
        }

        bool PisoEm(int slot, Vector3 pe, float baseY, out float y, out Vector3 n)
        {
            var origem = new Vector3(pe.x, baseY + 0.6f, pe.z);
            // mesmo ponto (menos de 1 cm) e mesma base: reaproveita
            if (cacheOk[slot] && (cacheXZ[slot] - origem).sqrMagnitude < 0.0001f)
            {
                y = cacheY[slot]; n = cacheN[slot];
                return cacheAchou[slot];
            }
            y = 0f; n = Vector3.up;
            // o piso válido é o mais alto dentro da faixa em que um pé pode estar (ignora topo
            // de mureta, banco ou peitoril ao lado, e superfícies muito abaixo)
            int k0 = Physics.RaycastNonAlloc(origem, Vector3.down, acertos, 1.4f, mascara, QueryTriggerInteraction.Ignore);
            bool achou = false;
            for (int i = 0; i < k0; i++)
            {
                float hy = acertos[i].point.y;
                if (hy > baseY + sobeMax + 0.03f || hy < baseY - desceMax - 0.03f || acertos[i].normal.y < 0.55f) continue;
                if (!achou || hy > y) { y = hy; n = acertos[i].normal; achou = true; }
            }
            var esc = Escadas.Achar(new Vector3(pe.x, baseY, pe.z), out float sEsc, out float tEsc);
            if (esc != null && esc.piso > 0.05f && esc.espelho > 0.05f && esc.degraus > 1)
            {
                int deg = Mathf.Clamp(Mathf.FloorToInt((sEsc - esc.sIni) / esc.piso), 0, esc.degraus - 1);
                float degrau = esc.baseY + (deg + 1) * esc.espelho;
                if (!achou || Mathf.Abs(degrau - y) < esc.espelho + 0.08f)
                {
                    y = degrau;
                    n = Vector3.up;
                    achou = true;
                }
            }
            cacheXZ[slot] = origem; cacheY[slot] = y; cacheN[slot] = n; cacheAchou[slot] = achou; cacheOk[slot] = true;
            return achou;
        }

        void Perna(Transform coxa, Transform joelho, Transform pe, float alvoY, Vector3 normal, float apoioPe, Vector3 frente)
        {
            var alvo = pe.position;
            alvo.y = Mathf.Lerp(alvo.y, alvoY, peso);
            // 02/12/2026 (item 07, LEI do CLAUDE.md: joelho só 0…140°): o pé nunca fica mais perto do quadril do que a perna alcança com o
            // joelho a 140° (ângulo interno 40°), nem acima da coxa — IK.DoisOssos aceitava fechar o joelho até ~180°
            var c = coxa.position;
            float la = (joelho.position - c).magnitude, lb = (pe.position - joelho.position).magnitude;
            float dMin2 = la * la + lb * lb - 2f * la * lb * Mathf.Cos(JOELHO_MAX_GRAUS_INTERNO * Mathf.Deg2Rad);
            float hx = alvo.x - c.x, hz = alvo.z - c.z;
            alvo.y = Mathf.Min(alvo.y, c.y - Mathf.Sqrt(Mathf.Max(0f, dMin2 - hx * hx - hz * hz)));
            // joelho sempre para a frente do corpo
            var dica = joelho.position + frente * 0.5f;
            var rotPe = pe.rotation;
            IK.DoisOssos(coxa, joelho, pe, alvo, dica, 1f);
            // a sola acompanha o piso quando o pé está apoiado (no ar, fica como a animação fez)
            float apoio = peso * apoioPe;
            var inclinacao = Quaternion.FromToRotation(Vector3.up, normal);
            pe.rotation = Quaternion.Slerp(rotPe, inclinacao * rotPe, apoio);
        }
    }
}
