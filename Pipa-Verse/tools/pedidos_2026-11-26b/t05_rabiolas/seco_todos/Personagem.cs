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
        float fadeDur, fadeT;

        Transform quadril, cabeca, maoDireita;
        Vector3 quadrilRepouso;
        Quaternion cabecaRepouso;
        float pesoOlhar;
        bool sombra = true;

        /// <summary>Nome pedido da animação atual (antes dos apelidos).</summary>
        public string Animacao { get; private set; }
        /// <summary>26/11/2026 (ANDAR_NPCS): nome do clipe que está de fato tocando (o rótulo pedido fica em <see cref="Animacao"/>).</summary>
        public string ClipeReal => nomeReal;
        /// <summary>26/11/2026 (ANDAR_NPCS): velocidade natural (m/s, avatar na escala 1) do "correr" no NPC — multiplica pela escala do corpo,
        /// como a do andar. Mediana do recuo do pé de apoio ÷ ritmo ÷ escala nos NPCs de perto (Lívia 2,67; Ana 1,90). O jogador não usa.</summary>
        public static float NaturalCorrerNpc = 2.29f;
        public Animator Animator => animator;
        public Transform MaoDireita => maoDireita;

        /// <summary>Para de tocar (outro componente passa a animar este Animator), mantendo o rig.</summary>
        public void Pausar()
        {
            if (graph.IsValid()) graph.Destroy();
            temAtual = temAnterior = false;
            preparoAdiado = false;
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
            porNome.Clear(); meta = SemMeta;
            preparoAdiado = false;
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
        public const string ANDAR_NOVO_NPC = "andar_jogador";
        /// <summary>Velocidade natural (m/s, avatar na escala 1) do andar_jogador no NPC: 2,6 m/s do jogador × (0,910 / 1,21), a mesma razão do
        /// "andar" (1,21 m/s no jogador, 0,910 medido na escala 1). Ajustável; o deslize medido em Play diz se está certa.</summary>
        public static float NaturalAndarNovoNpc = 2.292f;   // 26/11: MEDIDA no NPC (era 1,955 estimada): recuo do pé plantado ÷ ritmo ÷ escala, mediana de 16 NPCs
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
            graph.SetTimeUpdateMode(manual ? DirectorUpdateMode.Manual : DirectorUpdateMode.GameTime);
            // 25/11/2026 (P04 SENTAR, banco; só NPC: quem chama é o LodPersonagens, que pula o jogador): no modo manual o grafo fica sem tocar
            // (censo: IsPlaying falso em 18 de 18 manuais) e voltava ao tempo do jogo PARADO — NPC que vinha de longe virava estátua com o
            // tempo do clipe em 0,000 (sonda do banco: 827 e 782 quadros). Ao voltar, toca de novo.
            if (!manual && !graph.IsPlaying()) graph.Play();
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
            porNome.Clear();
            meta = SemMeta;
            preparoAdiado = false;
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
                var c = Classificar(nome);
                return NpcAndarNovo && c == "andar" && porNome.ContainsKey(ANDAR_NOVO_NPC) ? ANDAR_NOVO_NPC : c;   // 25/11 JOGADOR-BIO (chave desligada por padrão)
            }
            if (porNome.ContainsKey(nome)) return nome;
            if (nome.StartsWith("andar_") && porNome.ContainsKey("andar")) return "andar";
            if (nome.StartsWith("espera"))
            {
                if (porNome.ContainsKey("idle_peso")) return "idle_peso";
                if (porNome.ContainsKey("idle")) return "idle";
            }
            if (porNome.ContainsKey(nome + "_cmu")) return nome + "_cmu";
            if (humanoideDireto) return Classificar(nome);
            return null;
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
            if (npcGenies && real == ANDAR_NOVO_NPC) return Jogador.VEL_CLIPE_ANDAR_NOVO * (animator != null ? animator.transform.lossyScale.y : 1f);   /* 26/11 ANDAR_NPCS: constante do jogador (2,6), sem número próprio. A ESCALA fica: o corpo do NPC mede 0,83–1,03 do jogador e a passada escala junto (sem ela o pé andaria 3–20 % errado) */   // 25/11 JOGADOR-BIO: só com NpcAndarNovo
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
        public float Tempo => temAtual ? (float)atual.GetTime() : 0f;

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
        public float Progresso => temAtual && nomeReal != null && porNome.TryGetValue(nomeReal, out var clp) && clp.length > 0f ? Mathf.Clamp01((float)atual.GetTime() / clp.length) : 0f;

        public void Tocar(string nome, float fade = 0.2f, float velocidade = 1f)
        {
            var real = Resolver(nome);
            if (real == null) return;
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
                temAnterior = true;
                graph.Connect(anterior, 0, mixer, 1);
            }
            atual = novo;
            temAtual = true;
            graph.Connect(atual, 0, mixer, 0);
            nomeReal = real;
            Animacao = nome;
            atualUmaVez = UmaVez.Contains(real.Replace("_cmu", ""));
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

        void Update()
        {
            if (!temAtual) return;
            fadeT += Time.deltaTime;
            if (!pesosFinais || !mixerDosPesos.Equals(mixer)) AplicarPesos();
            if (clipeDoLen != nomeReal) { clipeDoLen = nomeReal; lenAtual = porNome[nomeReal].length; }
            var len = lenAtual;
            var t = atual.GetTime();
            if (atualUmaVez)
            {
                if (t > len) atual.SetTime(len);
            }
            else if (t >= len && len > 0)
            {
                atual.SetTime(t % len);
            }
            if (temAnterior)
            {
                var lenA = anterior.GetAnimationClip().length;
                var ta = anterior.GetTime();
                if (ta >= lenA && lenA > 0) anterior.SetTime(ta % lenA);
            }
        }

        void LateUpdate()
        {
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
