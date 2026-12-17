using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PipaVerse
{
    /// <summary>
    /// Toca os clipes de um personagem (GLB importado pelo glTFast) do mesmo
    /// jeito que o CharacterModel do jogo Three.js: Tocar(nome, fade, velocidade)
    /// com transição cruzada, clipes de "uma vez" que param no último quadro,
    /// apelidos (andar_* → andar, espera* → idle_peso), o quadril travado no
    /// lugar (quem desloca o personagem é o código de movimento) e a cabeça
    /// que acompanha um alvo.
    /// </summary>
    public class Personagem : MonoBehaviour
    {
        [Tooltip("Clipes do GLB (preenchido pelo importador)")]
        public AnimationClip[] clipes = new AnimationClip[0];
        [Tooltip("JSON gerado junto com o GLB: velocidade natural dos ciclos, movimento de raiz")]
        public TextAsset metaJson;
        public string animacaoInicial = "idle_peso";
        public bool aguardarHumanoide;
        /// <summary>Alvo no mundo para a cabeça olhar (null desliga).</summary>
        public Vector3? alvoOlhar;

        /// <summary>Movimento de raiz de um clipe: o jogo move o personagem com ele.</summary>
        public class MovRaiz
        {
            public List<Vector3> pontos;
            public float fps;
            public float duracao;
        }

        class Meta
        {
            public float? velocidadeNatural;
            public List<Vector3> raiz;
            public float fps;
        }

        /// <summary>Animações que tocam uma vez e param no último quadro.</summary>
        static readonly HashSet<string> UmaVez = new HashSet<string>
        {
            "pular", "pular_correndo", "idle_tedio", "idle_olhar", "idle_bocejo",
            "escalar_pular", "escalar_subir", "sentar", "levantar", "comemorar",
            "frustrado", "duvida", "cumprimentar", "espreguicar", "tropecar",
        };

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        Animator animator;
        bool humanoideDireto;
        readonly Dictionary<string, AnimationClip> porNome = new Dictionary<string, AnimationClip>();
        // 04/11/2026 (agente E, picos): o JSON de metadados é o mesmo para todos os personagens do mesmo modelo; lido UMA vez por
        // TextAsset e compartilhado (só leitura). Antes cada personagem fazia JObject.Parse do texto inteiro a cada Preparar.
        Dictionary<string, Meta> meta = SemMeta;
        static readonly Dictionary<string, Meta> SemMeta = new Dictionary<string, Meta>();
        static readonly Dictionary<int, Dictionary<string, Meta>> metaLido = new Dictionary<int, Dictionary<string, Meta>>();
        // Awake de um Personagem vazio (AddComponent sem clipes): o Preparar fica para o Start, se ninguém configurar antes
        bool preparoAdiado;

        AnimationClipPlayable atual;
        AnimationClipPlayable anterior;
        bool temAtual, temAnterior;
        string nomeReal;
        bool atualUmaVez;
        // 04/12/2026 (ep. 6, Empinador_Caio): clipe atual/anterior em laço (isLooping e não UmaVez), gravado no Tocar: o Update não enrola o tempo deles
        bool atualLoop, anteriorLoop;
        float fadeDur, fadeT;
        int quadroFade = -1;   // 04/12/2026 (ep. 6): quadro em que o Update já somou o dt em fadeT (PesoMistura lido antes ou depois do Update dá o mesmo k)

        Transform quadril, cabeca, maoDireita;
        Vector3 quadrilRepouso;
        Quaternion cabecaRepouso;
        float pesoOlhar;
        bool sombra = true;

        /// <summary>Nome pedido da animação atual (antes dos apelidos).</summary>
        public string Animacao { get; private set; }
        /// <summary>26/11/2026 (ANDAR_NPCS): nome do clipe que está de fato tocando (o rótulo pedido fica em <see cref="Animacao"/>).</summary>
        public string ClipeReal => nomeReal;
        public Animator Animator => animator;
        public Transform MaoDireita => maoDireita;

        /// <summary>Para de tocar (outro componente passa a animar este Animator), mantendo o rig.</summary>
        public void Pausar()
        {
            if (graph.IsValid()) graph.Destroy();
            temAtual = temAnterior = false;
            preparoAdiado = false;
            ZerarGuarda();   // 04/12/2026: outro componente anima o esqueleto — a guarda não fica presa ligada
            enabled = false;
        }

        /// <summary>Desliga o grafo antes de remover ou remontar um rig.</summary>
        public void Suspender()
        {
            if (graph.IsValid()) graph.Destroy();
            temAtual = temAnterior = false;
            quadril = cabeca = maoDireita = null;
            animator = null;
            nomeReal = Animacao = null;
            clipes = System.Array.Empty<AnimationClip>();
            metaJson = null;
            porNome.Clear(); meta = SemMeta; classificado.Clear();   // 04/12/2026: classificação guardada vale para estes clipes
            preparoAdiado = false;
            ZerarGuarda();   // 04/12/2026: UsarHumanoide/VoltarAoRig passam por aqui (montagem e desmontagem do corpo Genies)
            enabled = false;
        }

        /// <summary>Clipes Humanoid avaliados exclusivamente no rig fornecido, sem modelo intermediário.</summary>
        /// <summary>Este Personagem é de morador com rig Genies direto (as animações passam pela classificação de NPC).</summary>
        public bool npcGenies;
        /// <summary>24/11/2026 (P04): velocidade natural medida (m/s, avatar na escala 1) dos clipes do jogador usados pelos NPCs.</summary>
        public static readonly Dictionary<string, float> NaturalGenies = new Dictionary<string, float> { { "andar", 0.910f }, { "correr", 6.200f } };
        /// <summary>25/11/2026 (JOGADOR-BIO, teste para o dono decidir): ligada, o NPC Genies que tocaria "andar" (e os rótulos andar_*) toca
        /// <see cref="ANDAR_NOVO_NPC"/>, o andar aprovado do jogador (0 juntas fora ao vivo), no lugar do "andar" cru, que tem a perna direita
        /// fora da lei da biomecânica (medidas/biomecanica_npcs_andar.txt). LIGADA por padrão desde 25/11 23:45 (ordem do dono: usar nos NPCs as
        /// animações prontas do jogador). Desligar aqui devolve o "andar" antigo.</summary>
        public static bool NpcAndarNovo = true;
        /// <summary>01/12/2026 (Eduardo, vídeo do andar, braço de avião): o andar do NPC é o mesmo do jogador (<see cref="Jogador.ANDAR_NOVO"/>):
        /// o andar_natural (Walk_Loop da Quaternius, braço solto rente ao corpo) quando o clipe existe em Resources; sem ele, o andar_jogador
        /// como antes. LimitePernasNpc e PesNoChaoNpc comparam o ClipeReal com este nome.</summary>
        public static string ANDAR_NOVO_NPC => Jogador.ANDAR_NOVO;
        // 04/12/2026 (item 11): NaturalCorrerNpc (2,29) e NaturalAndarNovoNpc (2,292) APAGADOS — não eram lidos em lugar nenhum (grep); a
        // velocidade natural do NPC é a constante do jogador × escala (VelocidadeNatural: correr 6,2, andar_natural 0,88, andar_jogador 2,6).
        string pedidoPausado;   // 24/11/2026 (P04 patch 5)
        /// <summary>
        /// Digo novo (11/10/2026): as animações foram feitas à mão no corpo dele, com braço/mão já medidos contra a malha
        /// (mãos na cabeça, palmas, pegada na manopla); o ajuste genérico de braços (SemPenetracao) não pode mexer nelas.
        /// </summary>
        public bool semAjusteBracos;

        public void UsarHumanoide(Animator rig, AnimationClip[] movimentos)
        {
            if (rig == null || rig.avatar == null || !rig.avatar.isValid || !rig.avatar.isHuman)
                throw new System.ArgumentException("Rig humanoide inválido");
            Suspender();
            preparoAdiado = false;
            humanoideDireto = true;
            animator = rig;
            clipes = movimentos;
            animacaoInicial = "idle_peso";
            enabled = true;
            Preparar();
            TocarAgora(animacaoInicial);
        }

        /// <summary>Rig de antes do Genies que o <see cref="VoltarAoRig"/> devolveu (null = o 1º Animator dos filhos, como sempre).</summary>
        Animator rigMotor;

        /// <summary>
        /// 06/11/2026 (agente VV, desmontagem dos moradores longe): o morador cujo avatar Genies foi desmontado volta ao rig de ANTES
        /// da montagem (o motor invisível do modelo antigo, com os clipes e o meta dele) — o mesmo estado de quem ainda não foi montado.
        /// Nenhuma pose nova: os mesmos clipes de antes; quem pede a animação (Morador, NavegacaoNpc) continua pedindo pelo nome.
        /// </summary>
        public void VoltarAoRig(Animator rig, AnimationClip[] movimentos, TextAsset metaAntes, string inicial)
        {
            Suspender();
            humanoideDireto = false;
            npcGenies = false;
            rigMotor = rig;
            clipes = movimentos ?? System.Array.Empty<AnimationClip>();
            metaJson = metaAntes;
            animacaoInicial = inicial;
            if (rig != null) rig.enabled = true;
            enabled = true;
            Preparar();
        }

        void Awake()
        {
            if (aguardarHumanoide) { humanoideDireto = true; enabled = false; return; }
            // 04/11/2026 (agente E): AddComponent<Personagem>() sem clipes (Missao, Cachorro, capítulos) é sempre seguido de
            // Reconfigurar, que destruía e refazia tudo — grafo, SemPenetracao e PesNoChao (malha "assada" duas vezes por personagem).
            // Vazio, o preparo espera o Start; quem chamar Reconfigurar/UsarHumanoide/Preparar antes faz o único preparo.
            if ((clipes == null || clipes.Length == 0) && metaJson == null) { preparoAdiado = true; return; }
            Preparar();
        }

        void Start()
        {
            if (preparoAdiado) { preparoAdiado = false; Preparar(); }
        }

        /// <summary>
        /// 23/11/2026 (P04, Eduardo: "NPC andando zoado", "NPC de braço aberto"): animação por distância do LodPersonagens. Medido no Play:
        /// com o Animator DESLIGADO, nem Animator.Update nem graph.Evaluate mexem um osso (0,0°) — a saída do grafo para um Animator
        /// desligado é ignorada. Quem ficava a mais de 35 m da câmera ou fora da tela congelava na última pose e deslizava; quem montava o
        /// corpo Genies já longe nunca era avaliado e ficava na pose de ligação (pose T). Agora o Animator fica LIGADO e o grafo passa a
        /// avançar só quando o LodPersonagens manda (<see cref="AvaliarManual"/>), a cada 2–4 quadros, com o tempo somado.
        /// </summary>
        public bool ModoManual(bool manual)
        {
            if (!graph.IsValid()) return false;
            // 26/11/2026 (t02): grafo recém-feito (montagem/remontagem do corpo Genies, UsarHumanoide → Preparar) só vai para o manual
            // depois de passar por um quadro inteiro da animação no tempo do jogo — o Animator humanoide recém-instanciado só fica com o
            // esqueleto ligado na 1ª passada da animação; trocado para manual no mesmo quadro (LodPersonagens: busca terminando no quadro
            // da montagem e decisão logo em seguida, LodPersonagens.cs:166 proximo = 0) ele nunca recebia pose. false = tente depois.
            if (manual && Time.frameCount <= quadroGrafo + 1) return false;
            if (!manual && graph.IsPlaying()) graph.Stop();   // 04/12/2026 (ep. 6, Empinador_Bento 2 congelado): Play num grafo que já toca não o põe de volta no laço do tempo de jogo
            graph.SetTimeUpdateMode(manual ? DirectorUpdateMode.Manual : DirectorUpdateMode.GameTime);
            // 25/11/2026 (P04 SENTAR, banco; só NPC: quem chama é o LodPersonagens, que pula o jogador): no modo manual o grafo fica sem tocar
            // (censo: IsPlaying falso em 18 de 18 manuais) e voltava ao tempo do jogo PARADO — NPC que vinha de longe virava estátua com o
            // tempo do clipe em 0,000 (sonda do banco: 827 e 782 quadros). Ao voltar, toca de novo.
            if (!manual) graph.Play();   // 04/12/2026: depois do Stop acima, volta de verdade ao tempo de jogo
            // 26/11/2026 (t02, Eduardo: "NPCs de longe em pose T, só andam quando chego perto"): o mesmo grafo PARADO valia também NO modo
            // manual — a troca para Manual deixa o grafo sem tocar (IsPlaying falso, medido acima) e o Evaluate de um grafo parado não
            // avança o clipe (tempo 0,000) nem garante pose: o corpo Genies montado longe (a até 180 m, NpcsGenies.Raio), que entra no
            // manual antes de o Animator ter tocado um quadro no tempo do jogo, ficava na pose de ligação (pose T) até chegar a 35 m
            // (LodPersonagens.Perto), quando o ModoManual(false) dava o Play. Agora o grafo manual também TOCA (padrão do Unity para grafo
            // Manual: Play + Evaluate) e é avaliado já na troca — a pose animada vale desde o 1º quadro do manual.
            if (manual)
            {
                if (!graph.IsPlaying()) graph.Play();
                graph.Evaluate(0f);
            }
            return true;
        }
        /// <summary>26/11/2026 (t02): quadro em que o grafo atual foi criado (Preparar).</summary>
        int quadroGrafo = -10;

        /// <summary>P04: avança o grafo <paramref name="dt"/> s — só se ele está em modo manual (sem avanço dobrado quando o grafo foi
        /// refeito em GameTime por UsarHumanoide/Reconfigurar).</summary>
        public void AvaliarManual(float dt)
        {
            if (!graph.IsValid() || graph.GetTimeUpdateMode() != DirectorUpdateMode.Manual) return;
            if (!graph.IsPlaying()) graph.Play();   // 26/11 t02: grafo parado não avança o clipe (pose T / estátua longe)
            graph.Evaluate(dt);
        }

        /// <summary>Avança a animação por fora do laço do jogo (verificação no editor).</summary>
        public void Avancar(float dt)
        {
            if (!graph.IsValid()) Preparar();
            if (!graph.IsValid()) return;
            fadeT += dt;
            AplicarPesos();
            graph.Evaluate(dt);
            LateUpdate();
        }

        /// <summary>Troca o modelo/clipes (criação de personagem, barbearia): refaz o grafo.</summary>
        public void Reconfigurar(AnimationClip[] novosClipes, TextAsset novoMeta, string inicial)
        {
            if (graph.IsValid()) graph.Destroy();
            temAtual = temAnterior = false;
            nomeReal = null;
            porNome.Clear(); classificado.Clear();   // 04/12/2026
            meta = SemMeta;
            preparoAdiado = false;
            ZerarGuarda();   // 04/12/2026
            clipes = novosClipes;
            metaJson = novoMeta;
            animacaoInicial = inicial;
            pesoOlhar = 0f;
            Preparar();
        }

        public void Preparar()
        {
            preparoAdiado = false;
            if (graph.IsValid()) return;
            if (humanoideDireto && animator == null) return;
            if (!humanoideDireto) animator = rigMotor != null ? rigMotor : GetComponentInChildren<Animator>();
            if (animator == null) animator = gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // braços nunca atravessam o corpo (Digo e modelos do Meshy)
            if (!humanoideDireto && !semAjusteBracos && GetComponent<Avatares.SemPenetracao>() == null) gameObject.AddComponent<Avatares.SemPenetracao>();
            foreach (var c in clipes) if (c != null) porNome[c.name] = c;
            classificado.Clear();   // 04/12/2026: clipes novos, classificação nova
            LerMeta();

            graph = PlayableGraph.Create($"{name}_anim");
            quadroGrafo = Time.frameCount;   // 26/11 t02: ver ModoManual
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            var saida = AnimationPlayableOutput.Create(graph, "anim", animator);
            saida.SetSourcePlayable(mixer);
            graph.Play();

            quadril = humanoideDireto ? animator.GetBoneTransform(HumanBodyBones.Hips) : Tri.Achar(transform, "Hips");
            cabeca = humanoideDireto ? animator.GetBoneTransform(HumanBodyBones.Head) : Tri.Achar(transform, "Head");
            maoDireita = humanoideDireto ? animator.GetBoneTransform(HumanBodyBones.RightHand) : Tri.Achar(transform, "RightHand");
            if (quadril != null) quadrilRepouso = quadril.localPosition;
            if (cabeca != null) cabecaRepouso = cabeca.localRotation;
            // pés no piso visível (degraus, calçada): bípedes com ossos Mixamo; ossos relidos a cada troca de modelo
            if (!humanoideDireto && Tri.Achar(transform, "LeftUpLeg") != null)
            {
                var pes = GetComponent<PesNoChao>();
                if (pes == null) pes = gameObject.AddComponent<PesNoChao>();
                pes.Configurar(transform, this);
            }
            if (!string.IsNullOrEmpty(animacaoInicial)) Tocar(animacaoInicial, 0f);
            // 24/11/2026 (P04 patch 5): o último pedido feito enquanto estava pausado vale ao religar
            if (!string.IsNullOrEmpty(pedidoPausado)) { var pp = pedidoPausado; pedidoPausado = null; Tocar(pp, 0f); }
        }

        void LerMeta()
        {
            if (metaJson == null) return;
            int id = metaJson.GetInstanceID();
            if (metaLido.TryGetValue(id, out var lido)) { meta = lido; return; }
            meta = new Dictionary<string, Meta>();
            try
            {
                var o = JObject.Parse(metaJson.text);
                foreach (var p in o.Properties())
                {
                    var m = new Meta();
                    var v = p.Value["velocidade_natural"];
                    if (v != null) m.velocidadeNatural = (float)v;
                    var fps = p.Value["fps"];
                    if (fps != null) m.fps = (float)fps;
                    if (p.Value["raiz"] is JArray raiz)
                    {
                        m.raiz = new List<Vector3>();
                        foreach (var pt in raiz) m.raiz.Add(new Vector3((float)pt[0], (float)pt[1], (float)pt[2]));
                    }
                    meta[p.Name] = m;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"{name}: meta inválido ({e.Message})");
            }
            metaLido[id] = meta;
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        /// <summary>Nome real do clipe (conjunto Mixamo, com recuo para a captura CMU).</summary>
        /// <summary>NPC (rig Genies direto, sem jogador): só estas animações do jogador servem para morador; o resto nunca toca nele.</summary>
        static readonly HashSet<string> PermitidasNpc = new HashSet<string> { "andar", "correr", "idle", "idle_peso", "sentado", "sentar", "levantar",
            "cadeira_sentado", "cadeira_sentar", "cadeira_levantar", "reacao_cambalear", "reacao_cair", "reacao_levantar" };

        /// <summary>
        /// 20/10/2026 (Eduardo: "Os NPCs não estão segurando a linha quando empinam as pipas, eles precisam ter as mesmas animações
        /// do jogador"): a classificação abaixo trocava "pipa_parado"/"puxar_linha" por "idle_peso" em todo NPC Genies — a criança
        /// empinava de braço caído. Com este sinal (ligado pelo EmpinarComoJogador) os três clipes de pipa do jogador
        /// (AnimacoesJogadorGenies/pipa_parado, puxar_linha, recolher) passam direto; o resto continua classificado.
        /// </summary>
        public bool empinaPipa;
        static readonly HashSet<string> ClipesPipa = new HashSet<string> { "pipa_parado", "puxar_linha", "recolher" };

        /// <summary>
        /// Classificação das animações dos moradores (08/10/2026, Eduardo: "npc com animação de bike e entrando no chão, npc subindo
        /// escadas no ar, npc flutuando"). O morador pede nomes do modelo antigo (andar_apressado, espera_b, conversar, varrer,
        /// telefone, amarelinha, escada…); cada um vira uma animação APROVADA do jogador que faz sentido no chão onde ele está:
        /// andar*/caminhar/varrer/escada/rampa → andar (os pés seguem o chão pelo PesNoChaoNpc; o ciclo de subir escada do jogador
        /// levanta o corpo sozinho e deixava o morador no ar); corr* → correr; sentad*/sentar/levantar → os do banco; o resto
        /// (espera, olhar, conversar, telefone, beber, amarelinha…) → parado (idle_peso). Bike, pipa, nadar, pular, travessia,
        /// escada etc. NUNCA tocam em morador.
        /// </summary>
        string Classificar(string nome)
        {
            // 20/10/2026: quem empina (EmpinarComoJogador) toca as animações de pipa do jogador, iguais às dele
            if (empinaPipa && ClipesPipa.Contains(nome) && porNome.ContainsKey(nome)) return nome;
            var n = nome.ToLowerInvariant();
            string r;
            if (n.StartsWith("reacao_")) r = nome;
            else if (npcGenies && n.StartsWith("cadeira_") && porNome.ContainsKey(nome)) r = nome;   // 25/11/2026 (P04 SENTAR, só NPC): "cadeira_sentado" caía em "sentado" na linha de baixo
            else if (n.Contains("sentad")) r = "sentado";
            else if (n == "sentar" || n.StartsWith("sentar_")) r = "sentar";
            else if (n == "levantar" || n.StartsWith("levantar_")) r = "levantar";
            else if (n.StartsWith("cadeira_")) r = nome;
            else if (n.Contains("corr")) r = "correr";
            else if (n.Contains("andar") || n.Contains("caminh") || n.Contains("varr") || n.Contains("escada") || n.Contains("rampa") || n.Contains("passear")) r = "andar";
            else r = "idle_peso";
            if (!PermitidasNpc.Contains(r) || !porNome.ContainsKey(r)) r = porNome.ContainsKey("idle_peso") ? "idle_peso" : null;
            return r;
        }

        string Resolver(string nome)
        {
            if (nome == null) return null;
            if (humanoideDireto && npcGenies)
            {
                var c = ClassificarGuardado(nome);
                // 25/11 JOGADOR-BIO (chave desligada por padrão); 01/12: o andar_natural (Quaternius) e, sem ele, o andar_jogador como antes
                if (NpcAndarNovo && c == "andar")
                {
                    // 01/12/2026: o andar_natural foi gravado a 0,88 m/s; acima de ~1,8 m/s × escala (criança voltando ao ponto,
                    // Digo alcançando o jogador) passaria do limite de reprodução e o pé escorregaria. Nessa faixa usa o andar_jogador (2,6).
                    if (andarRapido && porNome.ContainsKey(Jogador.ANDAR_JOGADOR)) return Jogador.ANDAR_JOGADOR;
                    if (porNome.ContainsKey(Jogador.ANDAR_NATURAL)) return Jogador.ANDAR_NATURAL;
                    if (porNome.ContainsKey(Jogador.ANDAR_JOGADOR)) return Jogador.ANDAR_JOGADOR;
                }
                return c;
            }
            if (porNome.ContainsKey(nome)) return nome;
            if (nome.StartsWith("andar_") && porNome.ContainsKey("andar")) return "andar";
            if (nome.StartsWith("espera"))
            {
                if (porNome.ContainsKey("idle_peso")) return "idle_peso";
                if (porNome.ContainsKey("idle")) return "idle";
            }
            if (porNome.ContainsKey(nome + "_cmu")) return nome + "_cmu";
            if (humanoideDireto) return ClassificarGuardado(nome);
            return null;
        }

        /// <summary>04/12/2026 (item 7): a classificação (ToLowerInvariant + buscas) feita uma vez por nome pedido. Depende de porNome,
        /// npcGenies e empinaPipa: esvaziada em Preparar/Suspender/Reconfigurar (porNome muda) e quando empinaPipa muda.</summary>
        readonly Dictionary<string, string> classificado = new Dictionary<string, string>();
        bool classificadoEmpina, classificadoNpc;
        string ClassificarGuardado(string nome)
        {
            if (classificadoEmpina != empinaPipa || classificadoNpc != npcGenies) { classificado.Clear(); classificadoEmpina = empinaPipa; classificadoNpc = npcGenies; }
            if (classificado.TryGetValue(nome, out var c)) return c;
            c = Classificar(nome);
            classificado[nome] = c;
            return c;
        }

        public bool Tem(string nome) => Resolver(nome) != null;

        public float Duracao(string nome)
        {
            var real = Resolver(nome);
            return real != null ? porNome[real].length : 0f;
        }

        /// <summary>Velocidade (m/s) em que o ciclo de andar/correr foi gravado, se conhecida.</summary>
        public float? VelocidadeNatural(string nome)
        {
            var real = Resolver(nome);
            if (npcGenies && (real == Jogador.ANDAR_NATURAL || real == Jogador.ANDAR_JOGADOR)) return (real == Jogador.ANDAR_NATURAL ? Jogador.VEL_CLIPE_ANDAR_NATURAL : Jogador.VEL_CLIPE_ANDAR_JOGADOR) * (animator != null ? animator.transform.lossyScale.y : 1f);   /* 01/12: cada andar com a sua constante do jogador */   /* 26/11 ANDAR_NPCS: constante do jogador (2,6), sem número próprio. A ESCALA fica: o corpo do NPC mede 0,83–1,03 do jogador e a passada escala junto (sem ela o pé andaria 3–20 % errado) */   // 25/11 JOGADOR-BIO: só com NpcAndarNovo
            if (npcGenies && real == "correr") return NaturalGenies["correr"] * (animator != null ? animator.transform.lossyScale.y : 1f);   /* 26/11 ANDAR_NPCS: constante do jogador (6,2 desde 26/11, 0cd2b318c: a velocidade em que o clipe correr foi feito) × escala, sem número próprio */   // 26/11 ANDAR_NPCS: só NPC
            if (real != null && meta.TryGetValue(real, out var m)) return m.velocidadeNatural;
            // 24/11/2026 (P04): clipe do jogador no NPC Genies sem meta — velocidade natural MEDIDA (pé de apoio no quadril), na escala do corpo
            if (real != null && NaturalGenies.TryGetValue(real, out var vg) && vg > 0.05f) return vg * (animator != null ? animator.transform.lossyScale.y : 1f);   // P04 FIX6: patch 15 devolvido (linha de antes das 16:00)
            return null;
        }

        public MovRaiz MovimentoRaiz(string nome)
        {
            var real = Resolver(nome);
            if (real == null || !meta.TryGetValue(real, out var m) || m.raiz == null || m.fps <= 0) return null;
            return new MovRaiz { pontos = m.raiz, fps = m.fps, duracao = (m.raiz.Count - 1) / m.fps };
        }

        /// <summary>Tempo (s) dentro do clipe atual.</summary>
        // 04/12/2026 (ep. 6): clipe em laço não tem mais o tempo enrolado no Update (perdia um quadro na emenda): o tempo lido é dentro do ciclo
        public float Tempo => !temAtual ? 0f : atualLoop ? Mathf.Repeat((float)atual.GetTime(), atual.GetAnimationClip().length) : (float)atual.GetTime();

        /// <summary>true enquanto uma animação de tocar-uma-vez ainda roda.</summary>
        public bool Ocupado => temAtual && atualUmaVez && !Terminou();

        public bool Terminou()
        {
            if (!temAtual || !atualUmaVez) return false;
            return atual.GetTime() >= porNome[nomeReal].length - 1e-3;
        }

        /// <summary>Carretel na mão (a linha da pipa sai dele).</summary>
        public CarretelNaMao carretel;

        public bool PosicaoMaoDireita(out Vector3 p)
        {
            if (carretel != null && carretel.isActiveAndEnabled) { p = carretel.PontoLinha; return true; }
            if (maoDireita == null) { p = Vector3.zero; return false; }
            p = maoDireita.position;
            return true;
        }

        /// <summary>
        /// Onde fica a mão direita (no espaço do personagem) no instante <paramref name="t"/> de um clipe: toca o
        /// clipe parado nesse instante e avalia a pose. Serve para ajustar a posição do corpo ao objeto (pegar do chão).
        /// </summary>
        public bool MaoDireitaNoInstante(string nome, float t, out Vector3 local)
        {
            local = Vector3.zero;
            if (maoDireita == null || Resolver(nome) == null) return false;
            Tocar(nome, 0f, 0f);
            atual.SetTime(t);
            graph.Evaluate(0f);
            local = transform.InverseTransformPoint(maoDireita.position);
            return true;
        }

        /// <summary>26/11/2026 (P04 SENTAR, só leitura): peso no mixer, AGORA, dos clipes cujo nome real começa por <paramref name="prefixo"/>
        /// (o atual e o anterior ainda na mistura). Não muda nada na animação.</summary>
        public float PesoDoClipe(string prefixo)
        {
            if (!temAtual || !graph.IsValid()) return 0f;
            float p = 0f;
            if (nomeReal != null && nomeReal.StartsWith(prefixo)) p += mixer.GetInputWeight(0);
            if (temAnterior) { var c = anterior.GetAnimationClip(); if (c != null && c.name.StartsWith(prefixo)) p += mixer.GetInputWeight(1); }
            return Mathf.Clamp01(p);
        }

        /// <summary>26/11/2026 (P04 SENTAR, só leitura): fração 0…1 já tocada do clipe atual.</summary>
        public float Progresso => temAtual && nomeReal != null && porNome.TryGetValue(nomeReal, out var clp) && clp.length > 0f ? (atualLoop ? Mathf.Repeat((float)atual.GetTime(), clp.length) / clp.length : Mathf.Clamp01((float)atual.GetTime() / clp.length)) : 0f;   // 04/12/2026: Repeat no laço
        /// <summary>04/12/2026 (ep. 6, NPCs sem deslizar): peso do clipe atual no mixer NESTE quadro (o mesmo k = fadeT/fadeDur do AplicarPesos).
        /// Quem lê antes do Update deste Personagem recebe o fadeT já com o dt do quadro. Quem troca de clipe com a raiz mudando de
        /// referencial leva a raiz junto com este peso.</summary>
        public float PesoMistura => fadeDur > 0f ? Mathf.Clamp01((fadeT + (quadroFade == Time.frameCount ? 0f : Time.deltaTime)) / fadeDur) : 1f;

        public void Tocar(string nome, float fade = 0.2f, float velocidade = 1f)
        {
            var real = Resolver(nome);
            if (real == null) return;
            // 04/12/2026 (guarda anti-deslize): o corpo está andando e quem pediu quer um clipe parado — fica guardado para quando parar
            // 04/12/2026 (revisão): só com o grafo vivo e um clipe já tocando — senão o Preparar/UsarHumanoide (remontagem do corpo Genies)
            // tinha o idle_peso inicial engolido e o NPC ficava sem clipe nenhum (pose T), com a guarda presa ligada
            // 04/12/2026 (item 10): só desvia o pedido NORMAL de clipe parado (fade > 0 e velocidade > 0). Tocar(nome, 0, 0) do
            // MaoDireitaNoInstante, o TocarAgora (fade 0) e a troca sem mistura (cadeira, Reposicionar) passam: quem os pede vai mexer no
            // tempo/pose desse clipe já neste quadro; a guarda vê o clipe trocado e sai sem tocar nada.
            if (guardaAndando && !guardaTocando && fade > 0f && velocidade > 0f && enabled && temAtual && graph.IsValid() && !ClipeDeslocamento(real)) { antesGuarda = nome; return; }
            // 04/12/2026 (item 3): outro código pediu um clipe de deslocamento (andar, correr, sentado…) — ele é o dono da locomoção agora
            if (!guardaTocando && ClipeDeslocamento(real)) quadroLocoAlheia = Time.frameCount;
            // 24/11/2026 (P04 patch 5): pausado (Pausar: outro componente anima este esqueleto e o grafo foi destruído) não cria playable
            // em grafo inválido ("PlayableGraph is invalid", PeladaPES.Andar); guarda o pedido para quando religar. Ligado e sem grafo: prepara.
            if (!graph.IsValid())
            {
                if (!enabled) { pedidoPausado = nome; return; }
                Preparar(); if (!graph.IsValid()) return;
            }
            if (temAtual && real == nomeReal)
            {
                atual.SetSpeed(velocidade);
                Animacao = nome;
                return;
            }
            var clip = porNome[real];
            var novo = AnimationClipPlayable.Create(graph, clip);
            novo.SetSpeed(velocidade);
            novo.SetApplyFootIK(false);

            if (temAnterior)
            {
                graph.Disconnect(mixer, 1);
                anterior.Destroy();
                temAnterior = false;
            }
            if (temAtual)
            {
                graph.Disconnect(mixer, 0);
                anterior = atual;
                anteriorLoop = atualLoop;   // 04/12/2026 (ep. 6)
                // 07/12/2026 (npcs_passos2): NPC saindo do andar/correr para um clipe parado — o clipe que sai fica no quadro em que estava
                // (velocidade 0) durante a mistura. Seguindo no ritmo de antes, o pé de apoio dele continuava recuando com o corpo já parado:
                // a 0,8 m/s × metade da mistura de 0,3 s = 12 cm de arrasto em cada parada.
                if (npcGenies && Locomocao(nomeReal) && !Locomocao(real)) anterior.SetSpeed(0);
                temAnterior = true;
                graph.Connect(anterior, 0, mixer, 1);
            }
            atual = novo;
            temAtual = true;
            graph.Connect(atual, 0, mixer, 0);
            nomeReal = real;
            Animacao = nome;
            atualUmaVez = UmaVez.Contains(real.Replace("_cmu", ""));
            atualLoop = !atualUmaVez && clip.isLooping;   // 04/12/2026 (ep. 6): o Unity dá a volta sozinho nele
            fadeDur = Mathf.Max(0f, fade);
            fadeT = 0f;
            AplicarPesos();
        }

        /// <summary>Toca e aplica a pose imediatamente (para medir ossos).</summary>
        public void TocarAgora(string nome)
        {
            Tocar(nome, 0f);
            if (graph.IsValid()) graph.Evaluate(0f);
        }

        /// <summary>Põe o clipe atual num instante qualquer (moradores fora de fase).</summary>
        public void DefinirTempo(float t)
        {
            if (temAtual) atual.SetTime(t);
        }

        void AplicarPesos()
        {
            float k = fadeDur > 0f ? Mathf.Clamp01(fadeT / fadeDur) : 1f;
            mixer.SetInputWeight(0, temAtual ? k : 0f);
            mixer.SetInputWeight(1, temAnterior ? 1f - k : 0f);
            if (temAnterior && k >= 1f)
            {
                graph.Disconnect(mixer, 1);
                anterior.Destroy();
                temAnterior = false;
            }
            // 06/11/2026 (agente KK): pesos finais (1 e 0) gravados num mixer que não muda mais — o Update para de regravar
            pesosFinais = temAtual && !temAnterior && k >= 1f; mixerDosPesos = mixer;
            // sempre relido aqui (o Tocar de clipe novo passa por aqui): o Reconfigurar pode trazer outro clipe com o mesmo nome
            if (temAtual && nomeReal != null && porNome.TryGetValue(nomeReal, out var cl)) { clipeDoLen = nomeReal; lenAtual = cl.length; }
        }
        // 06/11/2026 (agente KK, 60 fps): 247 personagens × (2 SetInputWeight + busca do clipe por nome no dicionário) por quadro
        bool pesosFinais; AnimationMixerPlayable mixerDosPesos; string clipeDoLen; float lenAtual;

        // 01/12/2026: velocidade real do corpo (horizontal, suavizada) para escolher entre andar_natural e andar_jogador (Resolver)
        Vector3 posAntVel; bool temPosAntVel; float velCorpo; bool andarRapido;
        /// <summary>04/12/2026: quadro em que quem move o corpo informou a velocidade (<see cref="InformarVelocidade"/>); nele e no seguinte a
        /// troca andar_natural/andar_jogador segue essa velocidade, não a velCorpo suavizada (atrasada ~1/6 s).</summary>
        int quadroVelInformada = -10;

        /// <summary>
        /// 04/12/2026 (item 6 do avaliador): limites da troca andar_natural ↔ andar_jogador no NPC Genies, pela MESMA velocidade do ritmo.
        /// O andar_natural (0,88 × escala) só acompanha o corpo até o teto do ritmo: 2,2 × 0,88 × escala = 1,936 × escala → acima disso
        /// andar_jogador. Volta abaixo de 2,0 × 0,88 × escala = 1,76 × escala (faixa de 0,176 × escala sem troca; o andar_jogador nessa faixa
        /// toca a 1,76/2,6 = 0,68 … 1,936/2,6 = 0,74, dentro de 0,08…2,2).
        /// </summary>
        void DecidirAndarRapido(float v)
        {
            float esc = animator != null ? animator.transform.lossyScale.y : 1f;
            float sobe = Demo.PersonagemMovel.RITMO_CORRER_MAX * Jogador.VEL_CLIPE_ANDAR_NATURAL * esc;   // 2,2 × 0,88 × esc
            float desce = 2.0f * Jogador.VEL_CLIPE_ANDAR_NATURAL * esc;                                      // 2,0 × 0,88 × esc
            if (!andarRapido && v > sobe) andarRapido = true;
            else if (andarRapido && v < desce) andarRapido = false;
        }

        /// <summary>04/12/2026: quem move o corpo informa a velocidade (m/s) antes de pedir o andar — a escolha do andar e o ritmo saem do mesmo número.</summary>
        public void InformarVelocidade(float v)
        {
            quadroVelInformada = Time.frameCount;
            DecidirAndarRapido(v);
        }

        void MedirVelocidadeCorpo()
        {
            float dt = Time.deltaTime;
            if (dt < 1e-5f) return;
            var p = transform.position;
            if (temPosAntVel)
            {
                var d = p - posAntVel; d.y = 0f;
                float v = d.magnitude / dt;
                if (v < 15f) velCorpo = Mathf.Lerp(velCorpo, v, 1f - Mathf.Exp(-dt * 6f));   // acima de 15 m/s é Warp/teleporte: ignora
            }
            posAntVel = p; temPosAntVel = true;
            // 04/12/2026: quem informou a velocidade (TocarLocomocao) manda; a velCorpo só vale para quem pede o andar sem informar
            // (Morador, RecolherNoite, MultidaoGenies — todos abaixo de 1,5 m/s, longe da troca). Mesmos limites de DecidirAndarRapido.
            if (Time.frameCount - quadroVelInformada > 1) DecidirAndarRapido(velCorpo);
        }

        void Update()
        {
            if (npcGenies && humanoideDireto && NpcAndarNovo) MedirVelocidadeCorpo();
            if (!temAtual) return;
            fadeT += Time.deltaTime; quadroFade = Time.frameCount;   // 04/12/2026 (ep. 6)
            if (!pesosFinais || !mixerDosPesos.Equals(mixer)) AplicarPesos();
            if (clipeDoLen != nomeReal) { clipeDoLen = nomeReal; lenAtual = porNome[nomeReal].length; }
            var len = lenAtual;
            var t = atual.GetTime();
            if (atualUmaVez)
            {
                if (t > len) atual.SetTime(len);
            }
            // 04/12/2026 (ep. 6, Empinador_Caio a 2,4 m/s: na emenda do andar_jogador o tempo foi de 0,600 a 0,034 e a pose ficou IGUAL num quadro —
            // o pé de apoio andou 10 cm junto com a raiz, todo ciclo): SetTime faz o quadro seguinte sair sem o avanço do dt. Clipe em laço já dá a
            // volta sozinho: só se enrola depois de 1000 voltas (precisão do float). Quem lê o tempo usa Tempo/Progresso (com Repeat).
            else if (t >= len && len > 0 && (!atualLoop || t >= len * 1000.0))
            {
                atual.SetTime(t % len);
            }
            if (temAnterior)
            {
                var lenA = anterior.GetAnimationClip().length;
                var ta = anterior.GetTime();
                if (ta >= lenA && lenA > 0 && (!anteriorLoop || ta >= lenA * 1000.0)) anterior.SetTime(ta % lenA);   // 04/12/2026: idem
            }
        }

        // ------------------------------------------------ 04/12/2026: guarda anti-deslize (Eduardo: "um monte de NPC deslizando no chão
        // em vez de andar, mandei arrumar mais de 20 vezes"). Vale para o NPC Genies e para o Digo, seja qual for o código que move o corpo
        // (roteiro, PersonagemMovel fora da malha, Rival, cutscene): o corpo saiu do lugar (no espaço do pai: dentro de carro/ônibus não
        // conta) com um clipe que não anda → toca o andar/correr do jogador com o ritmo casado com a velocidade; parou → volta ao clipe
        // que pediram nesse meio-tempo.
        // 04/12/2026 (revisão do avaliador):
        //  • dono único: a guarda CEDE quando outro sistema de locomoção está ativo — PersonagemMovel na malha, NavegacaoNpc com o agente
        //    ligado, CorpoNpcBasquete com pose, TocadorPES tocando, ReacaoNpc/RevideNpc, CorpoAtivo fora do Animado — e quando qualquer
        //    outro código pediu um clipe de deslocamento neste quadro ou no anterior (Morador, RecolherNoite, MultidaoGenies, PeladaPES…);
        //  • só escreve enquanto o clipe que toca é o que ELA pôs (clipeGuarda); se outro trocou, sai sem tocar nada;
        //  • o ritmo sai do deslocamento REAL do quadro (menor de 2 quadros seguidos, sem suavização exponencial) e ela sai depois de
        //    GUARDA_QUADROS_PARA quadros seguidos abaixo de GUARDA_PARA. Conta do atraso antigo: com a suavização de constante 1/6 s, ao parar
        //    de 1,3 m/s o pé seguia andando ∫ v·e^(−6t) dt = 1,3/6 = 0,22 m (0,6 m vindo de 3,7 m/s) com o corpo parado; agora são no
        //    máximo 3 quadros a ≤ 0,08 m/s × 1/60 s = 4 mm.
        Transform paiGuarda; Vector3 posLocalGuarda; bool temPosGuarda, guardaAndando, guardaTocando; float vGuarda, vQuadroAntGuarda; string antesGuarda;
        string clipeGuarda; int quadrosAbaixoGuarda; int quadroLocoAlheia = -10; bool donosBuscados; float vyAntGuarda;
        Demo.PersonagemMovel movelGuarda; NavegacaoNpc navGuarda; Quadras.CorpoNpcBasquete basqGuarda; FutebolPES.TocadorPES pesGuarda;
        ReacaoNpc reacaoGuarda; RevideNpc revideGuarda; GTA4.CorpoAtivo corpoGuarda;
        int ehDigo = -1;   // -1 = ainda não conferido
        /// <summary>Velocidade (m/s) acima da qual o corpo parado anda / abaixo da qual volta ao clipe de antes.
        /// 04/12/2026 (revisão): 0,15 = o mesmo <see cref="Demo.PersonagemMovel.VEL_ANDA"/> de todo o resto (era 0,3: entre 0,15 e 0,3 m/s o
        /// corpo escorregava no idle e o EmpinarComoJogador já soltava as pernas da pose — pernas paradas com o corpo andando). A saída a
        /// 0,08 m/s = o ritmo mínimo (RITMO_MIN 0,08) × o andar_natural (0,88 × escala ≈ 0,7–0,9) ≈ 0,06–0,07 m/s: abaixo disso nem o clipe
        /// mais lento acompanha, e a 0,08 o erro máximo do pé é 0,08 m/s (8 cm/s, menos que 1 cm por quadro a 60 fps).</summary>
        public static float GUARDA_ANDA = 0.15f, GUARDA_PARA = 0.08f;
        /// <summary>04/12/2026: quadros seguidos abaixo de <see cref="GUARDA_PARA"/> para soltar (um quadro sem deslocamento não troca o clipe).</summary>
        public static int GUARDA_QUADROS_PARA = 3;
        /// <summary>04/12/2026: faixa (m/s) entre entrar no correr e voltar ao andar (histerese: sem tremor andar↔correr no limite).</summary>
        public static float HISTERESE_CORRER = 0.4f;
        /// <summary>04/12/2026: a guarda está tocando o andar/correr agora (lido pelo EmpinarComoJogador para tirar a pose de cima das pernas).</summary>
        public bool PernasNaGuarda => guardaAndando;

        // ------------------------------------------------ 07/12/2026 (npcs_passos2): sem marcha no lugar
        // Medido no Play (Praça do Vento): Empinador_Enzo parado (0,00 m/s) com 3,4 passos/s. Um clipe de andar/correr que ninguém mais
        // renova (quem o pôs parou de pedir: chegou, estacionou, desligou) segue no último ritmo para sempre com o corpo parado. Regra única
        // aqui, por onde passa toda animação: andar/correr tocando, corpo abaixo de GUARDA_PARA por GUARDA_QUADROS_PARA quadros seguidos e
        // NINGUÉM pediu locomoção nem informou velocidade neste quadro ou no anterior → volta ao clipe parado. Quem pede o andar todo quadro
        // (PersonagemMovel, NavegacaoNpc, pelada, multidão) continua dono do ritmo; a guarda (guardaAndando) sai pelo próprio caminho.
        int quadrosMarcha;
        /// <summary>Diagnóstico: quantas vezes um andar/correr parado sem dono voltou ao clipe parado.</summary>
        public static int MarchasParadas;
        /// <summary>Clipe de passos (andar*, correr*, escada*): só nesses o pé de apoio anda com o ritmo.</summary>
        static bool Locomocao(string real) => real != null && (real.StartsWith("andar", System.StringComparison.Ordinal) || real.StartsWith("correr", System.StringComparison.Ordinal)
                                                               || real.StartsWith("escada", System.StringComparison.Ordinal));
        void MarchaNoLugar(float vf)
        {
            bool alheio = Time.frameCount - quadroLocoAlheia <= 1 || Time.frameCount - quadroVelInformada <= 1;
            if (guardaAndando || alheio || Ocupado || vf >= GUARDA_PARA || !Locomocao(nomeReal)) { quadrosMarcha = 0; return; }
            if (++quadrosMarcha < GUARDA_QUADROS_PARA) return;
            quadrosMarcha = 0; MarchasParadas++;
            Tocar(Tem("idle_peso") ? "idle_peso" : "idle", 0.3f);
        }

        /// <summary>04/12/2026: zera a guarda (troca de rig, pausa, reconfiguração): nenhum pedido fica engolido para depois.</summary>
        void ZerarGuarda()
        {
            guardaAndando = guardaTocando = false; temPosGuarda = false; vGuarda = 0f; vQuadroAntGuarda = 0f; antesGuarda = null; paiGuarda = null;
            clipeGuarda = null; quadrosAbaixoGuarda = 0; quadroLocoAlheia = -10; donosBuscados = false; vyAntGuarda = 0f; locoCorrendo = false;
        }

        // ------------------------------------------------ 04/12/2026: locomoção única (andar/correr com histerese e ritmo pela velocidade)
        bool locoCorrendo;

        /// <summary>Maior velocidade natural (m/s) entre os andares que este personagem pode tocar no rótulo <paramref name="andar"/>: no NPC
        /// Genies o andar_jogador (2,6 × escala) quando existe, que é o que cobre a faixa alta; nos outros (Digo: meta 0,656) o próprio andar.</summary>
        float NaturalAndarMaximo(string andar)
        {
            if (npcGenies && humanoideDireto && NpcAndarNovo && porNome.ContainsKey(Jogador.ANDAR_JOGADOR) && Resolver(andar) is string r
                && (r == Jogador.ANDAR_NATURAL || r == Jogador.ANDAR_JOGADOR))
                return Jogador.VEL_CLIPE_ANDAR_JOGADOR * (animator != null ? animator.transform.lossyScale.y : 1f);
            return VelocidadeNatural(andar) ?? 0f;
        }

        /// <summary>
        /// 04/12/2026 (itens 1 e 5 do avaliador): limites andar↔correr deste personagem, pelos clipes que ele tem.
        ///  lo = RITMO_CORRER_MIN × v_nat_correr (abaixo disso o correr, preso no piso 0,6, põe o pé mais rápido que o corpo);
        ///  hi = RITMO_CORRER_MAX × v_nat_andar_máx (acima disso o andar, preso no teto 2,2, põe o pé mais devagar que o corpo).
        ///  saída = max(lo, min(mínimo do chamador, hi − H)); entrada = min(saída + H, hi), H = HISTERESE_CORRER (0,4 m/s).
        /// Contas: NPC adulto (escala 1): lo = 0,6 × 6,2 = 3,72; hi = 2,2 × 2,6 = 5,72; mínimo 3,2 → saída 3,72, entrada 4,12.
        /// Criança (0,83): lo = 3,09; hi = 4,75; mínimo 3,2 → saída 3,2, entrada 3,6. Digo (meta: andar 0,656, correr 1,895): lo = 1,137;
        /// hi = 1,443; mínimo 3,2 → saída 1,137, entrada 1,443 (antes corria só acima de 3,2: o andar a 2,2 × 0,656 = 1,44 m/s com o corpo a
        /// 3,2 deixava 1,76 m/s de escorregão). Se hi ≤ lo nenhum clipe cobre a faixa (entrada = saída + 0,05; fica registrado no risco).
        /// </summary>
        public void LimitesCorrer(string andar, string correr, float minimo, out float sai, out float entra)   // 04/12/2026 (N4): público (PeladaPES)
        {
            float natC = VelocidadeNatural(correr) ?? 0f;
            if (natC <= 0.05f) { sai = entra = float.MaxValue; return; }
            float lo = Demo.PersonagemMovel.RITMO_CORRER_MIN * natC;
            float hi = Demo.PersonagemMovel.RITMO_CORRER_MAX * NaturalAndarMaximo(andar);
            sai = Mathf.Max(lo, Mathf.Min(minimo, hi - HISTERESE_CORRER));
            entra = Mathf.Min(sai + HISTERESE_CORRER, hi);
            if (entra <= sai) entra = sai + 0.05f;
        }

        /// <summary>04/12/2026: velocidade (m/s) em que este personagem ENTRA no correr (ver <see cref="LimitesCorrer"/>).</summary>
        public float LimiarCorrer(float minimo)
        {
            LimitesCorrer("andar", "correr", minimo, out _, out float entra);
            return entra;
        }

        /// <summary>
        /// 04/12/2026: toca andar/correr (ou escada) no ritmo de <paramref name="vel"/> m/s — o caminho único de todo NPC que se desloca
        /// (PersonagemMovel, NavegacaoNpc, guarda, CorpoNpcBasquete, PeladaPES). Ritmo = vel / v_natural do clipe resolvido NESTE quadro
        /// (a escala do corpo já está na v_natural), limitado ao andar 0,08…2,2 e ao correr 0,6…2,2; correr com histerese (LimitesCorrer).
        /// </summary>
        public void TocarLocomocao(float vel, float vy = 0f, string andar = "andar", string correr = "correr", float correrMinimo = 3.2f,
                                   float fadeAndar = 0.3f, float fadeCorrer = 0.25f)
        {
            InformarVelocidade(vel);
            LimitesCorrer(andar, correr, correrMinimo, out float sai, out float entra);
            if (sai == float.MaxValue || !Tem(correr)) locoCorrendo = false;
            else if (locoCorrendo) { if (vel < sai) locoCorrendo = false; }
            else if (vel > entra) locoCorrendo = true;
            if (locoCorrendo)
            {
                float nc = VelocidadeNatural(correr) ?? 6.2f;
                Tocar(correr, fadeCorrer, Mathf.Clamp(vel / Mathf.Max(0.05f, nc), Demo.PersonagemMovel.RITMO_CORRER_MIN, Demo.PersonagemMovel.RITMO_CORRER_MAX));
                return;
            }
            string a = vy > vel * 0.3f && Tem("escada") ? "escada" : vy < -vel * 0.3f && Tem("escada_descer") ? "escada_descer" : andar;
            float na = VelocidadeNatural(a) ?? 1.5f;
            float ritmo = Mathf.Clamp(vel / Mathf.Max(0.05f, na), Demo.PersonagemMovel.RITMO_MIN, Demo.PersonagemMovel.RITMO_CORRER_MAX);
            // 07/12/2026 (npcs_passos2): andar_natural do NPC — ritmo pela FASE (o pé de apoio do clipe acompanha o corpo em cada instante) e
            // entrada vinda de parado na fase FASE_INICIO_PASSO com mistura de FADE_INICIO_PASSO s (ver PassoPorFase)
            bool natural = npcGenies && Resolver(a) == Jogador.ANDAR_NATURAL;
            bool vinhaParado = natural && !Locomocao(nomeReal);
            if (natural && !vinhaParado && nomeReal == Jogador.ANDAR_NATURAL) ritmo = RitmoPorFase(vel, ritmo);
            if (vinhaParado) fadeAndar = Mathf.Min(fadeAndar, FADE_INICIO_PASSO);
            Tocar(a, fadeAndar, ritmo);
            if (vinhaParado && temAtual && nomeReal == Jogador.ANDAR_NATURAL) atual.SetTime(FASE_INICIO_PASSO * porNome[nomeReal].length);
        }

        // ------------------------------------------------ 07/12/2026 (npcs_passos2): PASSO POR FASE no andar_natural dos NPCs
        // Conta (tools/pedidos_2026-12-07/npcs_passos2/conta): com o ritmo constante (v / 0,88 × escala) o pé de apoio do andar_natural recua
        // em velocidade variável dentro do apoio (0,90–1,51 u/s) e o pé plantado anda 6,0–6,8 cm por apoio em QUALQUER velocidade (o arrasto só
        // depende da razão corpo/ritmo). Ritmo por fase = v / (0,745 × escala × s(fase)), s = recuo do pé mais baixo do clipe naquele instante
        // (tabela VEL_APOIO_NATURAL, lida do .anim, 40 amostras), limitado a 0,5–2,0 × o ritmo médio: 2,1–3,4 cm (escala 0,79 e 1,0, 0,15–0,8 m/s).
        // O 0,88 (jogador e o ritmo médio) não muda.
        /// <summary>Recuo (u/s, humanScale) do pé mais baixo do andar_natural em 40 instantes do ciclo de 1,333 s (RootT + RootQ·FootT);
        /// negativo = troca de apoio (o pé de trás ainda é o mais baixo saindo do chão).</summary>
        static readonly float[] VEL_APOIO_NATURAL = {
            0.451f, 1.251f, 1.408f, 1.413f, 1.265f, 1.084f, 1.023f, 1.027f, 1.025f, 1.035f, 1.036f, 1.019f, 1.000f, 0.979f, 0.955f, 0.927f, 0.900f, -1.367f, -0.965f, -0.551f,
            0.478f, 1.362f, 1.510f, 1.494f, 1.352f, 1.164f, 1.100f, 1.108f, 1.105f, 1.105f, 1.110f, 1.091f, 1.067f, 1.048f, 1.034f, 1.024f, 0.994f, -1.305f, -0.887f, -0.471f };
        /// <summary>humanScale do esqueleto Genies (o mesmo do 0,88 = 1,18 u/s × 0,745).</summary>
        public const float HUMAN_SCALE_GENIES = 0.745f;
        /// <summary>Limites do ritmo por fase em relação ao ritmo médio.</summary>
        public const float RITMO_FASE_MIN = 0.5f, RITMO_FASE_MAX = 2.0f;
        /// <summary>Saindo de parado: o andar_natural entra nesta fração do ciclo, com esta mistura (s). Conta (troca.py/janelas.py, idle_peso →
        /// andar, 0,15–0,8 m/s, escalas 0,70–1,0, 1 quadro de atraso das pernas): pior arrasto 3,6 cm (com 0,3 s e entrada no 0: até 60 cm).</summary>
        public const float FASE_INICIO_PASSO = 0.1125f, FADE_INICIO_PASSO = 0.1f;
        /// <summary>Parando: frações do ciclo do andar_natural em que o andar congelado → idle_peso deixa o pé plantado ≤ 4,1 cm (fora delas,
        /// até 43 cm). Quem para o NPC (PersonagemMovel) termina o passo até uma delas.</summary>
        public const float PARAR_A0 = 0.0875f, PARAR_A1 = 0.1375f, PARAR_B0 = 0.825f, PARAR_B1 = 0.925f;

        /// <summary>O NPC está no andar_natural (o único com a tabela de fases).</summary>
        public bool AndandoNatural => npcGenies && temAtual && nomeReal == Jogador.ANDAR_NATURAL;
        /// <summary>Fração (0…1) do ciclo do clipe atual.</summary>
        float FaseAtual => temAtual && lenAtual > 0f ? Mathf.Repeat((float)atual.GetTime(), lenAtual) / lenAtual : 0f;
        /// <summary>No andar_natural, numa fase em que parar (andar congelado → clipe parado) deixa o pé plantado ≤ 5 cm.</summary>
        public bool FaseDeParar { get { if (!AndandoNatural) return true; float f = FaseAtual; return (f >= PARAR_A0 && f <= PARAR_A1) || (f >= PARAR_B0 && f <= PARAR_B1); } }

        float RitmoPorFase(float vel, float ritmoMedio)
        {
            float f = FaseAtual * VEL_APOIO_NATURAL.Length; int i = (int)f % VEL_APOIO_NATURAL.Length; float k = f - Mathf.Floor(f);
            float sv = Mathf.Lerp(VEL_APOIO_NATURAL[i], VEL_APOIO_NATURAL[(i + 1) % VEL_APOIO_NATURAL.Length], k);
            float esc = animator != null ? animator.transform.lossyScale.y : 1f;
            float r = sv > 1e-3f ? vel / (HUMAN_SCALE_GENIES * esc * sv) : RITMO_FASE_MAX * ritmoMedio;
            r = Mathf.Clamp(r, RITMO_FASE_MIN * ritmoMedio, RITMO_FASE_MAX * ritmoMedio);
            return Mathf.Clamp(r, Demo.PersonagemMovel.RITMO_MIN * RITMO_FASE_MIN, Demo.PersonagemMovel.RITMO_CORRER_MAX);
        }

        /// <summary>04/12/2026 (item 7): ClipeDeslocamento por nome, calculado uma vez por nome de clipe (sem ToLowerInvariant a cada quadro).</summary>
        static readonly Dictionary<string, bool> deslocamentoPorNome = new Dictionary<string, bool>();

        /// <summary>Clipe em que o corpo se desloca de propósito (andar, correr, escada, nadar, veículos, sentado em banco de veículo).</summary>
        static bool ClipeDeslocamento(string real)
        {
            if (string.IsNullOrEmpty(real)) return false;
            if (deslocamentoPorNome.TryGetValue(real, out var sim)) return sim;
            var a = real.ToLowerInvariant();
            sim = a.Contains("andar") || a.Contains("corr") || a.Contains("caminh") || a.Contains("escada") || a.Contains("subir") || a.Contains("descer")
                || a.Contains("nad") || a.Contains("pedal") || a.Contains("bike") || a.Contains("skate") || a.Contains("dirig") || a.Contains("moto")
                || a.Contains("sent") || a.Contains("pend") || a.Contains("escal") || a.Contains("pul") || a.Contains("cai") || a.Contains("planar")
                || a.Contains("mergul") || a.Contains("tromb") || a.Contains("empurr") || a.Contains("varr") || a.Contains("rampa") || a.Contains("passear")
                || a.Contains("reacao");   // 04/12/2026: reacao_cambalear/levantar (briga) — o corpo recua de propósito; não vira andar
            deslocamentoPorNome[real] = sim;
            return sim;
        }

        /// <summary>04/12/2026: a guarda vale para o NPC Genies e para o Digo (npcGenies falso, clipes do digo_novo com meta própria).</summary>
        bool GuardaVale()
        {
            if (npcGenies) return true;
            if (ehDigo < 0) ehDigo = transform.root.name.StartsWith("Digo", System.StringComparison.Ordinal) || GetComponentInParent<Avatares.DigoNovoVisual>(true) != null ? 1 : 0;
            return ehDigo == 1;
        }

        /// <summary>04/12/2026 (N5): componentes de locomoção procurados UMA vez; de novo só no ZerarGuarda (troca de rig, pausa da briga) ou
        /// quando quem acrescenta um dono avisa (<see cref="NovoDono"/>: PersonagemMovel e NavegacaoNpc ao ligar, pelada, basquete, CorpoAtivo).
        /// ReacaoNpc/RevideNpc pausam este Personagem (Pausar → ZerarGuarda), então são achados na volta.</summary>
        void BuscarDonos()
        {
            donosBuscados = true;
            movelGuarda = GetComponent<Demo.PersonagemMovel>();
            navGuarda = GetComponent<NavegacaoNpc>();
            basqGuarda = GetComponent<Quadras.CorpoNpcBasquete>();
            pesGuarda = GetComponent<FutebolPES.TocadorPES>();
            reacaoGuarda = GetComponent<ReacaoNpc>();
            revideGuarda = GetComponent<RevideNpc>();
            corpoGuarda = GetComponent<GTA4.CorpoAtivo>();
        }

        /// <summary>04/12/2026 (N5): um componente de locomoção foi acrescentado/ligado neste corpo — a guarda procura os donos de novo.</summary>
        public void NovoDono() { donosBuscados = false; }
        /// <summary>04/12/2026 (ep. 6): a raiz está sendo levada junto com a mistura de uma troca de clipe (levantar→idle, sentar): quem chama é o dono da
        /// locomoção neste quadro — a guarda anti-deslize não engata o andar por causa da raiz andando (~2,6 m/s com o idle_peso).</summary>
        public void RaizNaMistura() { quadroLocoAlheia = Time.frameCount; }   // 04/12/2026: quem leva a raiz junto com a mistura é o dono da locomoção

        /// <summary>04/12/2026 (item 3): outro sistema é dono da locomoção deste corpo agora — a guarda não escreve nada.</summary>
        bool OutroDono()
        {
            if (Time.frameCount - quadroLocoAlheia <= 1) return true;   // alguém pediu andar/correr/sentado/… neste quadro ou no anterior
            if (movelGuarda != null && movelGuarda.isActiveAndEnabled && movelGuarda.agente != null && movelGuarda.agente.enabled && movelGuarda.agente.isOnNavMesh) return true;
            if (navGuarda != null && navGuarda.isActiveAndEnabled && navGuarda.Ativa) return true;
            if (basqGuarda != null && basqGuarda.isActiveAndEnabled && basqGuarda.PoseAtiva) return true;
            if (pesGuarda != null && pesGuarda.isActiveAndEnabled && pesGuarda.TocandoPES) return true;
            if (reacaoGuarda != null && reacaoGuarda.Ativo) return true;
            if (revideGuarda != null && revideGuarda.Ativo) return true;
            if (corpoGuarda != null && corpoGuarda.Estado != GTA4.EstadoCorpo.Animado) return true;
            return false;
        }

        void GuardaDeslize(float dt)
        {
            if (dt <= 1e-4f || !temAtual || !GuardaVale()) return;
            if (!donosBuscados) BuscarDonos();
            var pai = transform.parent; var lp = transform.localPosition;
            if (!temPosGuarda || pai != paiGuarda) { paiGuarda = pai; posLocalGuarda = lp; temPosGuarda = true; vQuadroAntGuarda = 0f; return; }
            var d = lp - posLocalGuarda; posLocalGuarda = lp;
            if (pai != null) d = pai.TransformVector(d);
            float vy = d.y; d.y = 0f;
            float v = d.magnitude / dt;
            float vyq = vy / dt;
            if (v > 12f) { v = 0f; vyq = 0f; }   // teleporte / Warp: não é passo
            // 04/12/2026 (N3): a subida (escada × andar) com o mesmo filtro de 2 quadros: o de menor módulo (um degrau de 1 quadro não vira escada)
            float vyf = Mathf.Abs(vyq) < Mathf.Abs(vyAntGuarda) ? vyq : vyAntGuarda; vyAntGuarda = vyq;
            // menor de dois quadros seguidos (o mesmo filtro do PersonagemMovel e do NavegacaoNpc): um salto de um quadro só (Reposicionar do
            // levantar da cadeira: 0,15 m num quadro = 9 m/s) conta 0; o ritmo é o deslocamento real, sem suavização
            float vf = Mathf.Min(v, vQuadroAntGuarda); vQuadroAntGuarda = v;
            vGuarda = vf;
            MarchaNoLugar(vf);   // 07/12/2026 (npcs_passos2)
            bool outro = OutroDono();
            if (guardaAndando)
            {
                // outro sistema assumiu, ou trocou o clipe que a guarda pôs: sai sem tocar nada (não atropela o clipe dele)
                if (outro || nomeReal != clipeGuarda) { guardaAndando = false; antesGuarda = null; clipeGuarda = null; quadrosAbaixoGuarda = 0; return; }
                if (Ocupado) { SoltarGuarda(); return; }
                if (vf < GUARDA_PARA) { if (++quadrosAbaixoGuarda >= GUARDA_QUADROS_PARA) { SoltarGuarda(); return; } }
                else quadrosAbaixoGuarda = 0;
                TocarPasso(vf, vyf);
                return;
            }
            if (outro) return;
            if (vf > GUARDA_ANDA && !Ocupado && !ClipeDeslocamento(nomeReal))
            {
                antesGuarda = Animacao; guardaAndando = true; quadrosAbaixoGuarda = 0;
                TocarPasso(vf, vyf);
            }
        }

        void TocarPasso(float vel, float vy)
        {
            guardaTocando = true;
            TocarLocomocao(vel, vy);
            clipeGuarda = nomeReal;   // o clipe que a guarda pôs (o andar pode ter virado correr, ou andar_natural → andar_jogador)
            guardaTocando = false;
        }

        void SoltarGuarda()
        {
            guardaAndando = false;
            var volta = antesGuarda; antesGuarda = null;
            bool minha = nomeReal == clipeGuarda; clipeGuarda = null; quadrosAbaixoGuarda = 0;
            // só devolve o clipe de antes se o que toca ainda é o que a guarda pôs (senão outro sistema já escolheu)
            if (minha && !Ocupado) Tocar(string.IsNullOrEmpty(volta) || ClipeDeslocamento(Resolver(volta)) ? (Tem("idle_peso") ? "idle_peso" : "idle") : volta, 0.3f);
        }

        void LateUpdate()
        {
            GuardaDeslize(Time.deltaTime);
            // Trava o quadril no lugar: o código de movimento é quem desloca o personagem.
            if (!humanoideDireto && quadril != null)
            {
                var lp = quadril.localPosition;
                lp.x = quadrilRepouso.x;
                lp.z = quadrilRepouso.z;
                quadril.localPosition = lp;
            }
            // O olhar antigo presume os eixos locais Mixamo. Não aplicar ao rig Genies.
            if (!humanoideDireto) AtualizarOlhar(Time.deltaTime);
        }

        void AtualizarOlhar(float dt)
        {
            if (cabeca == null) return;
            float alvo = alvoOlhar.HasValue ? 1f : 0f;
            pesoOlhar += (alvo - pesoOlhar) * Mathf.Min(1f, dt * 6f);
            if (pesoOlhar < 1e-3f || !alvoOlhar.HasValue) return;
            var pai = cabeca.parent;
            var local = pai.InverseTransformPoint(alvoOlhar.Value) - cabeca.localPosition;
            if (local.sqrMagnitude < 1e-6f) return;
            local.Normalize();
            var frente = Vector3.forward;
            float ang = Vector3.Angle(frente, local);
            float limitado = Mathf.Min(ang, 70f);
            var eixo = Vector3.Cross(frente, local);
            if (eixo.sqrMagnitude < 1e-8f) return;
            eixo.Normalize();
            var q = Quaternion.AngleAxis(limitado, eixo) * cabecaRepouso;
            cabeca.localRotation = Quaternion.Slerp(cabeca.localRotation, q, pesoOlhar * 0.85f);
        }

        /// <summary>Liga/desliga a sombra projetada (longe da câmera não faz diferença).</summary>
        public void Sombra(bool on)
        {
            if (sombra == on) return;
            sombra = on;
            foreach (var r in GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11): personagem nunca projeta sombra (era on ? On : Off)
        }
    }
}
