using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (Eduardo: "quando a pipa do jogador cair quero alguns NPCs correndo atrás da pipa e pegando ela... o jogador vai
    /// ter que brigar com ele"): um morador que largou o que fazia para correr atrás da pipa cortada do jogador. Quem decide quem
    /// corre, quem pegou e quando acaba é o <see cref="PerseguicaoPipas"/>; aqui só o corpo:
    /// <list type="bullet">
    /// <item>corre (corrida APROVADA do jogador, AnimacoesJogadorGenies/correr, no avatar Genies visível — o mesmo do
    /// <see cref="RevideNpc"/>) pelo NavMesh até um ponto (onde a pipa vai cair / está);</item>
    /// <item>abaixa e pega do chão (pegar_chao APROVADA, a mesma das crianças da Missao): o corpo para no ponto em que a mão, no
    /// instante da pega, cai sobre a pipa (medido no esqueleto dele);</item>
    /// <item>foge do jogador (destinos do NavMesh longe dele, em chão alcançável a pé, muda de direção, cansa e para ofegando —
    /// idle APROVADO — e volta a fugir quando o jogador chega perto).</item>
    /// </list>
    /// Briga: os golpes do jogador acertam este morador como qualquer outro (Golpes → ReacaoNpc/CorpoAtivo/RevideNpc). Enquanto
    /// a briga manda no corpo (<see cref="EmBriga"/>), este componente não move nem anima nada. Anda com o CharacterController do
    /// morador (colide com paredes, carros e pessoas). Um MonoBehaviour só neste arquivo.
    /// </summary>
    [DefaultExecutionOrder(10003)] // depois da cópia de pose (EspelhoHumanoide 10000) e do RevideNpc (10002); antes da pose calculada (20000)
    public class CorredorPipa : MonoBehaviour
    {
        public enum Fase { Nada, Indo, Ajustando, Pegando, Fugindo, Cansado, Parado }

        const float GRAVIDADE = 22f;
        const string CORRER = "AnimacoesJogadorGenies/correr", PEGAR = "AnimacoesJogadorGenies/pegar_chao", PARADO = "AnimacoesJogadorGenies/idle";

        Morador morador; Personagem motor; ReacaoNpc reacao; CharacterController cc; Avatares.AvatarJogador av;
        RevideNpc revide; PipaVerse.GTA4.CorpoAtivo corpo; PipaVerse.GTA4.LutadorGTA lutador;
        // 11/11/2026 (pipa-verse-db): os pedestres andam pelo NavMesh (NavegacaoNpc, que liga rotaPropria e desliga o CharacterController):
        // enquanto corre atrás da pipa a navegação fica suspensa e o CharacterController volta; no fim (ou depois da briga) tudo volta.
        NavegacaoNpc nav; bool navSuspensa, ccAntes;
        PlayableGraph graph; AnimationClipPlayable pCorrer, pPegar, pParado; AnimationPlayableOutput saida;
        HumanPoseHandler handler; HumanPose poseMotor, poseClip;
        Quaternion gCorrer = Quaternion.identity, gPegar = Quaternion.identity, gParado = Quaternion.identity;
        Vector3 pegar0;   // posição do corpo no 1º quadro do pegar (o deslocamento do clipe é relativo a ele)
        UnityEngine.Avatar avatarUsado; Transform quadrilUsado;
        Animator animVisivel;
        // 12/11/2026: fugindo com a pipa = corrida APROVADA segurando a pipa no alto (morador_correr_pipa, perseguicao_APROVADA_2026-11-12.blend)
        AnimationClipPlayable pCorrerPipa; Quaternion gCorrerPipa = Quaternion.identity; float durCorrerPipa, passoCorridaPipa; bool temCorrerPipa;
        // 16/11/2026 (t17 rodada18): posição média do corpo no ciclo da corrida com a pipa (o balanço em volta dela volta ao corpo)
        Vector3 mediaCorpoPipa;
        float durCorrer, durPegar, durParado, passoCorrida, faseCorrida, tClipe, tParado, vy, vel;
        bool rotaAntes, ativo, emBrigaAntes;
        Fase fase;
        float velAlvo;

        // caminho pelo NavMesh
        Vector3 destino; NavMeshPath caminho; int canto; float repath, travado; Vector3 ultimaPos;
        // pegar do chão
        Vector3 pontoPegar, pipaChao; bool maoMedida; Vector3 maoLocal; bool pegou; System.Action aoPegar;
        // fuga
        System.Func<Vector3> perseguidor; float folego, folegoMax, tempoRota, trocaMin, pausa; int ciclos; Vector3 dirAnterior;
        AjustesPerseguicao.Ladrao A => AjustesPerseguicao.Atual.ladrao;

        public Fase FaseAtual => fase;
        public bool Ativo => ativo;
        public Morador Morador => morador;
        /// <summary>A briga manda no corpo agora (cambaleando, caído, revidando, corpo ativo do GTA IV).</summary>
        public bool EmBriga { get { Refs(); return (reacao != null && reacao.Ativo) || (revide != null && revide.Ativo) || (corpo != null && corpo.Ocupado)
                               || (lutador != null && lutador.Caido); } }
        /// <summary>A ReacaoNpc e o RevideNpc só nascem no 1º golpe (Golpes / ReacaoNpc os acrescentam): procurados até existirem.</summary>
        bool Refs2() { Refs(); return true; }
        void Refs()
        {
            if (reacao == null) reacao = GetComponent<ReacaoNpc>();
            if (revide == null) revide = GetComponent<RevideNpc>();
            if (corpo == null) corpo = GetComponent<PipaVerse.GTA4.CorpoAtivo>();
            if (lutador == null) lutador = GetComponent<PipaVerse.GTA4.LutadorGTA>();
        }
        /// <summary>No chão (caiu com o golpe): a hora do "E resgatar a pipa".</summary>
        public bool Caido => Refs2() && (reacao != null && reacao.Caido) || (corpo != null && corpo.NoChao) || (lutador != null && lutador.Caido);
        /// <summary>Terminou de abaixar e pegar (a pipa já está na mão).</summary>
        public bool PegarTerminou => fase != Fase.Pegando && pegou;
        /// <summary>12/11/2026: neste quadro o corpo está na corrida com a pipa no alto (a pipa vai na mão pelo referencial do clipe).</summary>
        public bool CorrendoComPipa { get; private set; }
        /// <summary>Animator do avatar visível (ossos da mão para a pipa).</summary>
        public Animator AnimatorVisivel => animVisivel;
        /// <summary>Passo (m) do ciclo da corrida com a pipa medido no esqueleto deste morador (0 = sem o clipe).</summary>
        public float PassoCorridaPipa => temCorrerPipa ? passoCorridaPipa : 0f;
        /// <summary>Mão direita do avatar visível (onde a pipa vai).</summary>
        public Transform MaoDireita => animVisivel != null ? animVisivel.GetBoneTransform(HumanBodyBones.RightHand) : null;
        /// <summary>Altura (m) da cabeça acima da raiz.</summary>
        public float AlturaCabeca { get { var h = animVisivel != null ? animVisivel.GetBoneTransform(HumanBodyBones.Head) : null; return h != null ? h.position.y - transform.position.y : 1.5f; } }
        /// <summary>Nome do morador (apelido da ficha).</summary>
        public string Nome { get { var v = GetComponent<VidaNpc>(); return v != null && v.ficha != null && !string.IsNullOrEmpty(v.ficha.apelido) ? v.ficha.apelido : "Um morador"; } }

        void Awake()
        {
            morador = GetComponent<Morador>(); motor = GetComponent<Personagem>(); cc = GetComponent<CharacterController>();
            av = GetComponent<Avatares.AvatarJogador>(); caminho = new NavMeshPath();
        }

        /// <summary>Pode virar corredor agora: pedestre com física, avatar visível pronto, mãos livres, sem briga, fora do banco.</summary>
        public static bool PodeCorrer(Morador m)
        {
            if (m == null || !m.isActiveAndEnabled || m.Parado || m.NoBanco || m.props.Count > 0) return false;
            if (m.rotaPropria) { var nv = m.GetComponent<NavegacaoNpc>(); if (nv == null || !nv.Ativa) return false; }   // rota do NavMesh: pode
            if (m.GetComponent<CharacterController>() == null || m.GetComponent<VarredorPraca>() != null || m.GetComponent<Varredor>() != null) return false;
            var a = m.GetComponent<Avatares.AvatarJogador>();
            if (a == null || !a.Pronto || a.AnimatorVisivel == null || a.AnimatorVisivel.avatar == null || !a.AnimatorVisivel.avatar.isHuman) return false;
            var r = m.GetComponent<ReacaoNpc>(); if (r != null && r.Ativo) return false;
            var rv = m.GetComponent<RevideNpc>(); if (rv != null && rv.Ativo) return false;
            var c = m.GetComponent<CorredorPipa>(); if (c != null && c.ativo) return false;
            return true;
        }

        /// <summary>Larga o que fazia e passa a correr até <paramref name="ponto"/>.</summary>
        public bool Comecar(Vector3 ponto)
        {
            reacao = GetComponent<ReacaoNpc>(); revide = GetComponent<RevideNpc>();
            corpo = GetComponent<PipaVerse.GTA4.CorpoAtivo>(); lutador = GetComponent<PipaVerse.GTA4.LutadorGTA>();
            if (!Montar()) return false;
            rotaAntes = morador.rotaPropria; morador.rotaPropria = true;
            nav = GetComponent<NavegacaoNpc>(); navSuspensa = false;
            if (nav != null && nav.Ativa) { nav.Suspender(true); navSuspensa = true; if (cc != null) { ccAntes = cc.enabled; cc.enabled = true; } }
            motor?.Pausar();   // o Personagem anima o mesmo esqueleto: quem manda agora é este componente
            ativo = true; restaurarDepois = false; vel = 0f; vy = 0f; pegou = false; aoPegar = null; perseguidor = null; emBrigaAntes = false;
            IrAte(ponto, A.velAtePipa);
            return true;
        }

        /// <summary>Corre até o ponto (refeito pelo gerente enquanto a pipa cai).</summary>
        public void IrAte(Vector3 ponto, float velocidade)
        {
            if (!ativo) return;
            if (fase != Fase.Indo) { fase = Fase.Indo; travado = 0f; }
            velAlvo = velocidade;
            if ((ponto - destino).sqrMagnitude > 1f || caminho.corners.Length == 0) { destino = ponto; repath = 0f; }
        }

        /// <summary>Abaixa e pega a pipa no chão: anda até o ponto em que a mão cai sobre ela e toca pegar_chao; no instante da mão chama <paramref name="noInstante"/>.</summary>
        public void Pegar(Vector3 pipaNoChao, System.Action noInstante)
        {
            if (!ativo) return;
            pipaChao = pipaNoChao; aoPegar = noInstante; pegou = false; maoMedida = false;
            fase = Fase.Ajustando; tClipe = 0f; travado = 0f;
        }

        /// <summary>Foge de quem persegue (posição a cada quadro).</summary>
        public void Fugir(System.Func<Vector3> quemPersegue)
        {
            if (!ativo) return;
            perseguidor = quemPersegue; folego = folegoMax = 1f; ciclos = 0; trocaMin = 0f; dirAnterior = Vector3.zero;
            ComecarCorrida();
        }

        /// <summary>Para no lugar ofegando (idle aprovado), olhando para o ponto.</summary>
        public void FicarParado() { if (ativo) { fase = Fase.Parado; tParado = 0f; } }

        /// <summary>Fim: devolve o morador ao que fazia (rota, animação de sempre).</summary>
        public void Parar()
        {
            if (!ativo) return;
            ativo = false; fase = Fase.Nada; perseguidor = null; aoPegar = null; CorrendoComPipa = false;
            if (graph.IsValid()) graph.Destroy();
            handler?.Dispose(); handler = null;
            if (morador != null && !EmBriga)
            {
                morador.rotaPropria = rotaAntes; DevolverNavegacao();
                var info = morador.info;
                if (motor != null) { motor.enabled = true; motor.Preparar(); motor.TocarAgora(info != null && !string.IsNullOrEmpty(info.espera) ? info.espera : motor.animacaoInicial); }
            }
            else restaurarDepois = true;   // a briga devolve o Personagem quando terminar; a rota volta depois dela (Update)
        }
        bool restaurarDepois;

        void DevolverNavegacao()
        {
            if (!navSuspensa) return;
            navSuspensa = false;
            if (cc != null) cc.enabled = ccAntes;
            if (nav != null) nav.Suspender(false);
        }

        // ------------------------------------------------------------ montagem (como o RevideNpc)
        static Quaternion Guinada(AnimationClipPlayable p, float dur, PlayableGraph g, HumanPoseHandler h)
        {
            var soma = Vector3.zero; var hp = new HumanPose();
            for (int i = 0; i < 8; i++)
            {
                p.SetTime(dur * i / 8f); g.Evaluate(0f); h.GetHumanPose(ref hp);
                var f = hp.bodyRotation * Vector3.forward; f.y = 0f; if (f.sqrMagnitude > 1e-6f) soma += f.normalized;
            }
            return soma.sqrMagnitude > 1e-6f ? Quaternion.Inverse(Quaternion.LookRotation(soma.normalized, Vector3.up)) : Quaternion.identity;
        }

        bool Montar()
        {
            if (av == null || !av.Pronto || av.AnimatorVisivel == null) return false;
            animVisivel = av.AnimatorVisivel;
            var cCorrer = Resources.Load<AnimationClip>(CORRER); var cPegar = Resources.Load<AnimationClip>(PEGAR); var cParado = Resources.Load<AnimationClip>(PARADO);
            if (cCorrer == null || cPegar == null || cParado == null || animVisivel.avatar == null || !animVisivel.avatar.isHuman) return false;
            if (graph.IsValid()) graph.Destroy();
            handler?.Dispose();
            graph = PlayableGraph.Create(name + "_corredorPipa");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            pCorrer = AnimationClipPlayable.Create(graph, cCorrer); pCorrer.SetApplyFootIK(false);
            pPegar = AnimationClipPlayable.Create(graph, cPegar); pPegar.SetApplyFootIK(false);
            pParado = AnimationClipPlayable.Create(graph, cParado); pParado.SetApplyFootIK(false);
            saida = AnimationPlayableOutput.Create(graph, "corredor", animVisivel);
            handler = new HumanPoseHandler(animVisivel.avatar, animVisivel.transform);
            avatarUsado = animVisivel.avatar; quadrilUsado = animVisivel.GetBoneTransform(HumanBodyBones.Hips);
            durCorrer = cCorrer.length; durPegar = cPegar.length; durParado = cParado.length;
            float alturaQuadril = quadrilUsado != null ? quadrilUsado.position.y - transform.position.y : 0.87f;
            float passoClip = cCorrer.averageSpeed.magnitude * cCorrer.length;
            passoCorrida = (passoClip > 0.8f ? passoClip : 2.4f) * (alturaQuadril > 0.3f ? alturaQuadril / 0.869f : 1f);
            // clipes importados com a orientação original: a guinada média de cada um é descontada (senão corre/abaixa de lado)
            saida.SetSourcePlayable(pCorrer); gCorrer = Guinada(pCorrer, durCorrer, graph, handler);
            saida.SetSourcePlayable(pPegar); gPegar = Guinada(pPegar, durPegar, graph, handler);
            pPegar.SetTime(0); graph.Evaluate(0f); var hp = new HumanPose(); handler.GetHumanPose(ref hp); pegar0 = hp.bodyPosition;
            saida.SetSourcePlayable(pParado); gParado = Guinada(pParado, durParado, graph, handler);
            // corrida com a pipa: o passo é medido NESTE esqueleto (o pé direito apoiado anda para trás em relação ao quadril)
            temCorrerPipa = false;
            var cPipa = string.IsNullOrEmpty(A.correrPipaClipe) ? null : Resources.Load<AnimationClip>(A.correrPipaClipe);
            if (cPipa != null && cPipa.humanMotion)
            {
                pCorrerPipa = AnimationClipPlayable.Create(graph, cPipa); pCorrerPipa.SetApplyFootIK(false);
                durCorrerPipa = cPipa.length;
                saida.SetSourcePlayable(pCorrerPipa); gCorrerPipa = Guinada(pCorrerPipa, durCorrerPipa, graph, handler);
                { var hpM = new HumanPose(); mediaCorpoPipa = Vector3.zero; for (int k = 0; k < 16; k++) { pCorrerPipa.SetTime(durCorrerPipa * k / 16f); graph.Evaluate(0f); handler.GetHumanPose(ref hpM); mediaCorpoPipa += hpM.bodyPosition / 16f; } }   // t17 r18
                var pe = animVisivel.GetBoneTransform(HumanBodyBones.RightToes) ?? animVisivel.GetBoneTransform(HumanBodyBones.RightFoot);
                var qd = animVisivel.GetBoneTransform(HumanBodyBones.Hips);
                if (pe != null && qd != null && A.correrPipaApoio.y > A.correrPipaApoio.x)
                {
                    float ta = A.correrPipaApoio.x * durCorrerPipa, tb = A.correrPipaApoio.y * durCorrerPipa;
                    pCorrerPipa.SetTime(ta); graph.Evaluate(0f); var da = pe.position - qd.position;
                    pCorrerPipa.SetTime(tb); graph.Evaluate(0f); var db = pe.position - qd.position;
                    da.y = 0f; db.y = 0f;
                    passoCorridaPipa = (db - da).magnitude / (tb - ta) * durCorrerPipa;
                    temCorrerPipa = passoCorridaPipa > 0.8f;
                }
            }
            saida.SetSourcePlayable(pCorrer);
            return true;
        }

        // ------------------------------------------------------------ passo
        void Update()
        {
            if (!ativo)
            {
                // parou no meio da briga: a ReacaoNpc/RevideNpc devolvem o rotaPropria que guardaram (o nosso, true) — a rota de
                // sempre volta quando a briga acabar
                if (restaurarDepois && !EmBriga && morador != null) { restaurarDepois = false; morador.rotaPropria = rotaAntes; DevolverNavegacao(); }
                return;
            }
            float dt = Time.deltaTime;
            bool briga = EmBriga;
            if (briga) { emBrigaAntes = true; vel = 0f; return; }   // a briga manda (ReacaoNpc / RevideNpc / CorpoAtivo)
            if (emBrigaAntes)
            {
                // a briga terminou e devolveu o Personagem: retoma o corpo (o Genies pode ter remontado o esqueleto)
                emBrigaAntes = false; morador.rotaPropria = true; motor?.Pausar();
                if (animVisivel != av.AnimatorVisivel || animVisivel == null || animVisivel.avatar != avatarUsado) { if (!Montar()) { Parar(); return; } }
            }
            if (av == null || !av.Pronto) { Parar(); return; }
            switch (fase)
            {
                case Fase.Indo: Correr(dt, velAlvo, 0.4f); break;
                case Fase.Ajustando: Ajustar(dt); break;
                case Fase.Pegando: PassoPegar(dt); break;
                case Fase.Fugindo: case Fase.Cansado: PassoFuga(dt); break;
                case Fase.Parado: tParado += dt; Mover(Vector3.zero, dt, Tri.YawDe(transform)); break;
            }
        }

        /// <summary>Segue o caminho do NavMesh até o destino na velocidade pedida; devolve a distância que falta.</summary>
        float Correr(float dt, float velocidade, float parada)
        {
            var p = transform.position;
            repath -= dt;
            if (repath <= 0f)
            {
                repath = 0.5f;
                if (NavMesh.SamplePosition(p, out var a, 2f, NavMesh.AllAreas) && NavMesh.SamplePosition(destino, out var b, 4f, NavMesh.AllAreas)
                    && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, caminho) && caminho.status != NavMeshPathStatus.PathInvalid) canto = 1;
                else { caminho.ClearCorners(); canto = 0; }
            }
            var c = caminho.corners;
            Vector3 alvo = c.Length > 1 && canto < c.Length ? c[canto] : destino;
            var d = alvo - p; d.y = 0f;
            while (c.Length > 1 && canto < c.Length - 1 && d.magnitude < 0.6f) { canto++; alvo = c[canto]; d = alvo - p; d.y = 0f; }
            var fim = (c.Length > 1 ? c[c.Length - 1] : destino) - p; fim.y = 0f;
            float falta = fim.magnitude;
            float v = falta > parada + 1.2f ? velocidade : Mathf.Lerp(0f, velocidade, (falta - parada) / 1.2f);
            vel = Mathf.MoveTowards(vel, Mathf.Max(0f, v), 9f * dt);
            var dir = d.sqrMagnitude > 1e-4f ? d.normalized : transform.forward;
            Mover(dir * Mathf.Min(vel * dt, Mathf.Max(0f, d.magnitude)), dt, Tri.YawDe(dir));
            // preso (carro parado, gente na frente): refaz o caminho
            float andou = (transform.position - ultimaPos).magnitude; ultimaPos = transform.position;
            travado = vel > 1f && andou < vel * dt * 0.25f ? travado + dt : 0f;
            if (travado > 0.8f) { travado = 0f; repath = 0f; }
            return falta;
        }

        void Ajustar(float dt)
        {
            if (!maoMedida) { vel = 0f; Mover(Vector3.zero, dt, Tri.YawDe(transform)); return; }   // a mão é medida no LateUpdate
            var p = transform.position; var d = pontoPegar - p; d.y = 0f;
            var olhar = pipaChao - p; olhar.y = 0f;
            float yaw = olhar.sqrMagnitude > 1e-3f ? Tri.YawDe(olhar) : Tri.YawDe(transform);
            if (d.magnitude > 0.06f && travado < 2.5f)
            {
                travado += dt;
                vel = Mathf.MoveTowards(vel, Mathf.Min(1.2f, d.magnitude * 3f), 6f * dt);
                Mover(d.normalized * Mathf.Min(vel * dt, d.magnitude), dt, yaw);
                return;
            }
            vel = 0f; Mover(Vector3.zero, dt, yaw);
            fase = Fase.Pegando; tClipe = 0f; pegou = false;
        }

        void PassoPegar(float dt)
        {
            var olhar = pipaChao - transform.position; olhar.y = 0f;
            Mover(Vector3.zero, dt, olhar.sqrMagnitude > 1e-3f ? Tri.YawDe(olhar) : Tri.YawDe(transform));
            tClipe += dt;
            if (!pegou && tClipe >= A.tPegaMao) { pegou = true; var cb = aoPegar; aoPegar = null; cb?.Invoke(); }
            if (tClipe >= durPegar) { fase = Fase.Parado; tParado = 0f; }
        }

        // ------------------------------------------------------------ fuga (o mesmo jeito do Cachorro do Cap. 1)
        static float XZ(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        void ComecarCorrida()
        {
            fase = Fase.Fugindo; trocaMin = 0f;
            EscolherDestino(perseguidor != null ? perseguidor() : transform.position);
        }

        void PassoFuga(float dt)
        {
            var pj = perseguidor != null ? perseguidor() : transform.position;
            float dj = XZ(pj, transform.position);
            trocaMin -= dt;
            if (fase == Fase.Fugindo)
            {
                folego -= dt / Mathf.Max(0.5f, A.folegoSegundos);
                float v = folego > 0.25f ? A.velFuga : Mathf.Lerp(A.velCansado, A.velFuga, Mathf.Clamp01(folego / 0.25f));
                tempoRota -= dt;
                float falta = Correr(dt, v, 0.5f);
                var rumo = destino - transform.position; rumo.y = 0f; var praJ = pj - transform.position; praJ.y = 0f;
                bool cortado = dj < 12f && rumo.sqrMagnitude > 0.01f && praJ.sqrMagnitude > 0.01f && Vector3.Dot(rumo.normalized, praJ.normalized) > 0.6f;
                if ((falta < 3f || tempoRota <= 0f || cortado) && trocaMin <= 0f) EscolherDestino(pj);
                if (folego <= 0f)
                {
                    folego = 0f; fase = Fase.Cansado; pausa = Random.Range(1.8f, 3.2f); ciclos++;
                    folegoMax = Mathf.Max(0.45f, 1f - 0.12f * ciclos);   // cada vez recupera menos (cansa de verdade)
                    tParado = 0f;
                }
            }
            else
            {
                // cansado: para ofegando olhando para o jogador
                var olhar = pj - transform.position; olhar.y = 0f;
                vel = 0f; Mover(Vector3.zero, dt, olhar.sqrMagnitude > 1e-3f ? Tri.YawDe(olhar) : Tri.YawDe(transform));
                tParado += dt;
                folego = Mathf.Min(folegoMax, folego + dt / Mathf.Max(0.5f, A.recuperaSegundos));
                pausa -= dt;
                if (dj < A.distAssusta) { folego = Mathf.Max(folego, 0.35f); ComecarCorrida(); }
                else if (pausa <= 0f) ComecarCorrida();
            }
        }

        /// <summary>Ponto do NavMesh a fugaMin–fugaMax m, chão alcançável a pé, com caminho completo, longe do perseguidor e mudando de direção.</summary>
        void EscolherDestino(Vector3 pj)
        {
            trocaMin = 1.2f; tempoRota = Random.Range(6f, 11f);
            var pos = transform.position;
            var fora = pos - pj; fora.y = 0f; if (fora.sqrMagnitude < 0.01f) fora = transform.forward; fora.Normalize();
            Vector3 melhor = pos; float nota0 = float.MinValue; bool achou = false;
            if (!NavMesh.SamplePosition(pos, out var aqui, 2f, NavMesh.AllAreas)) return;
            for (int k = 0; k < 10; k++)
            {
                var dir = Quaternion.Euler(0f, Random.Range(-110f, 110f), 0f) * fora;
                var cand = pos + dir * Random.Range(A.fugaMin, A.fugaMax);
                if (!NavMesh.SamplePosition(cand, out var hit, 10f, NavMesh.AllAreas)) continue;
                if (!ChaoAlcancavel.EhChao(hit.position)) continue;   // nada de telhado/laje/água
                if (!NavMesh.CalculatePath(aqui.position, hit.position, NavMesh.AllAreas, caminho) || caminho.status != NavMeshPathStatus.PathComplete) continue;
                float d = XZ(hit.position, pos); if (d < 12f) continue;
                var c = caminho.corners;
                var primeiro = (c.Length > 1 ? c[1] : hit.position) - pos; primeiro.y = 0f;
                float contra = primeiro.sqrMagnitude > 0.01f ? Vector3.Dot(primeiro.normalized, -fora) : 0f;
                var rumo = hit.position - pos; rumo.y = 0f; rumo.Normalize();
                float nota = XZ(hit.position, pj) + Mathf.Min(d, A.fugaMax) * 0.3f - Mathf.Max(0f, contra) * 60f - Mathf.Max(0f, Vector3.Dot(rumo, dirAnterior)) * 25f;
                if (nota > nota0) { nota0 = nota; melhor = hit.position; achou = true; }
            }
            if (!achou)
                for (int k = 0; k < 8 && !achou; k++)
                {
                    var dir = Quaternion.Euler(0f, Random.Range(-150f, 150f), 0f) * fora;
                    if (NavMesh.SamplePosition(pos + dir * Random.Range(10f, 20f), out var h2, 5f, NavMesh.AllAreas)
                        && NavMesh.CalculatePath(aqui.position, h2.position, NavMesh.AllAreas, caminho) && caminho.status == NavMeshPathStatus.PathComplete) { melhor = h2.position; achou = true; }
                }
            if (!achou) return;
            var r = melhor - pos; r.y = 0f; dirAnterior = r.sqrMagnitude > 0.01f ? r.normalized : Vector3.zero;
            destino = melhor; repath = 0f;
        }

        /// <summary>Anda com o CharacterController (colide, cai com a gravidade) e guarda posição/giro no morador.</summary>
        void Mover(Vector3 passo, float dt, float yaw)
        {
            float yawAtual = Tri.YawDe(transform);
            yaw = Mathf.LerpAngle(yawAtual * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 1f - Mathf.Exp(-12f * dt)) * Mathf.Deg2Rad;
            if (cc != null && cc.enabled)
            {
                vy = cc.isGrounded ? -0.4f / Mathf.Max(dt, 1e-4f) : vy - GRAVIDADE * dt;
                cc.Move(passo + Vector3.up * vy * dt);
            }
            else transform.position += passo;
            morador.Reposicionar(transform.position, yaw);
            float passoAgora = fase == Fase.Fugindo && temCorrerPipa ? passoCorridaPipa : passoCorrida;   // a passada do clipe que está tocando
            faseCorrida = Mathf.Repeat(faseCorrida + passo.magnitude / Mathf.Max(0.1f, passoAgora), 1f);
        }

        // ------------------------------------------------------------ pose no avatar visível
        void LateUpdate()
        {
            CorrendoComPipa = false;
            if (!ativo || EmBriga || !graph.IsValid() || handler == null || animVisivel == null) return;
            // esqueleto remontado pelo Genies: ler a pose com ossos destruídos derruba o Unity (crash nativo) — encerra
            if (animVisivel.avatar != avatarUsado || quadrilUsado == null || animVisivel.GetBoneTransform(HumanBodyBones.Hips) != quadrilUsado) { Parar(); return; }
            handler.GetHumanPose(ref poseMotor);
            if (fase == Fase.Ajustando && !maoMedida) MedirMao();
            bool correndo = (fase == Fase.Indo || fase == Fase.Fugindo || fase == Fase.Ajustando) && vel > 0.3f;
            if (correndo)
            {
                // fugindo com a pipa: a corrida APROVADA com a pipa no alto; senão a corrida de sempre
                bool comPipa = fase == Fase.Fugindo && temCorrerPipa;
                var pc = comPipa ? pCorrerPipa : pCorrer;
                saida.SetSourcePlayable(pc); pc.SetTime(faseCorrida * (comPipa ? durCorrerPipa : durCorrer)); graph.Evaluate(0f);
                handler.GetHumanPose(ref poseClip);
                var corpo = poseMotor.bodyPosition; corpo.y = poseClip.bodyPosition.y;   // quem anda é a raiz do morador
                // 16/11/2026 (t17 rodada18): com a pipa, o balanço do quadril do clipe em volta da média do ciclo volta (sem ele o pé apoiado
                // escorregava 1,6–3,5 cm de lado); a média é zero, o caminho continua o do motor
                if (comPipa) { var bal = poseClip.bodyPosition - mediaCorpoPipa; bal.y = 0f; corpo += gCorrerPipa * bal; }
                poseClip.bodyPosition = corpo; poseClip.bodyRotation = (comPipa ? gCorrerPipa : gCorrer) * poseClip.bodyRotation;
                CorrendoComPipa = comPipa;
            }
            else if (fase == Fase.Pegando)
            {
                saida.SetSourcePlayable(pPegar); pPegar.SetTime(Mathf.Min(tClipe, durPegar)); graph.Evaluate(0f);
                handler.GetHumanPose(ref poseClip);
                var rel = gPegar * (poseClip.bodyPosition - pegar0);   // o abaixar do clipe, a partir do corpo em pé do motor
                poseClip.bodyPosition = new Vector3(poseMotor.bodyPosition.x + rel.x, pegar0.y + rel.y, poseMotor.bodyPosition.z + rel.z);
                poseClip.bodyRotation = gPegar * poseClip.bodyRotation;
            }
            else
            {
                float t = fase == Fase.Cansado || fase == Fase.Parado ? tParado : Time.time;
                saida.SetSourcePlayable(pParado); pParado.SetTime(Mathf.Repeat(t, durParado)); graph.Evaluate(0f);
                handler.GetHumanPose(ref poseClip);
                var corpo = poseMotor.bodyPosition; corpo.y = poseClip.bodyPosition.y;
                poseClip.bodyPosition = corpo; poseClip.bodyRotation = gParado * poseClip.bodyRotation;
            }
            handler.SetHumanPose(ref poseClip);
        }

        /// <summary>
        /// Mede, no esqueleto deste morador, onde a mão direita fica no instante da pega (pegar_chao em <c>tPegaMao</c>) e escolhe o
        /// ponto do corpo em que essa mão cai sobre a pipa (virado para ela, vindo de onde ele está). A pose do instante só é aplicada
        /// para medir: o LateUpdate aplica a pose de verdade logo depois, no mesmo quadro (nada aparece na tela).
        /// </summary>
        void MedirMao()
        {
            saida.SetSourcePlayable(pPegar); pPegar.SetTime(A.tPegaMao); graph.Evaluate(0f);
            handler.GetHumanPose(ref poseClip);
            var rel = gPegar * (poseClip.bodyPosition - pegar0);
            poseClip.bodyPosition = new Vector3(poseMotor.bodyPosition.x + rel.x, pegar0.y + rel.y, poseMotor.bodyPosition.z + rel.z);
            poseClip.bodyRotation = gPegar * poseClip.bodyRotation;
            handler.SetHumanPose(ref poseClip);
            var mao = MaoDireita;
            var de = transform.position - pipaChao; de.y = 0f;
            var frente = de.sqrMagnitude > 1e-4f ? -de.normalized : transform.forward;
            if (mao != null)
            {
                maoLocal = Quaternion.Inverse(transform.rotation) * (mao.position - transform.position);
                // virado para a pipa: a mão (em relação aos pés) vai para cima dela
                var rot = Tri.Rot(Tri.YawDe(frente));
                var off = rot * new Vector3(maoLocal.x, 0f, maoLocal.z);
                pontoPegar = pipaChao - off; pontoPegar.y = transform.position.y;
            }
            else pontoPegar = pipaChao - frente * 0.3f;
            // o ponto tem que estar em chão andável a menos de 0,6 m do que se quer (senão fica onde dá)
            if (NavMesh.SamplePosition(pontoPegar, out var h, 0.6f, NavMesh.AllAreas)) pontoPegar = h.position;
            maoMedida = true; travado = 0f;
        }

        void OnDisable() => Parar();
        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); handler?.Dispose(); }
    }
}
