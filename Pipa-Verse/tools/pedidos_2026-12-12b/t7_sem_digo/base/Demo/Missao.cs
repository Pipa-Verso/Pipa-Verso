using System.Collections.Generic;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Mundo vivo da campanha: a molecada empinando nos lugares de empinar (Praça do Vento, Pracinha da Vila, Arena, Laje Nova e
    /// soltos pelas ruas), cortes entre ela, quem corre atrás da pipa cortada, a volta para casa à noite, e a pergunta do Digo no fim do Prólogo.
    /// 19/10/2026 (Eduardo): a missão antiga da demo (bike até a Arena, torre do Centro, carretel na Laje Nova, rabiola no Parque,
    /// treinamento na Praça do Vento) foi APAGADA — "ela não serve mais pra nada". As missões são as do Modo História (MotorHistoria),
    /// começadas nos marcadores do mapa (JogoMarcadores).
    /// </summary>
    public class Missao : MonoBehaviour
    {
        /// <summary>Instante (s) em que a mão chega no objeto na animação "pegar_chao" (captura CMU 26_09 ajustada no Blender).</summary>
        const float T_PEGA = 2.03f;
        /// <summary>Inativa = antes do mundo ligar (menu, Prólogo); Livre = mundo ligado (molecada empinando, cortes valendo).</summary>
        public enum Fase { Inativa, Livre }

        public Fase fase = Fase.Inativa;
        // referências (o Jogo preenche)
        public Jogador jogador;
        public Personagem digoP;
        public PersonagemMovel digo;
        public Dialogo dialogo;
        public HudUI hud;
        public GpsMapa gps;
        public Pipa pipaJogador;
        public Vento vento;
        public Entrada entrada;
        public EstadoDemo estado;
        public ModeloJogavel[] criancas;
        public System.Action<Transform, int> vestir;
        public System.Func<GameObject> carretel;
        public ModeloJogavel modeloCachorro;
        /// <summary>O jogador cortou uma pipa (o Jogo dá a recompensa: JogoRecompensas).</summary>
        public System.Action aoJogadorCortar;
        /// <summary>29/10/2026 (item 9): o jogador aparou a pipa de um empinador (nome do dono); o Jogo põe a pipa na bag.</summary>
        public System.Action<string> aoJogadorAparar;
        /// <summary>29/10/2026 (item 9): segundos que a pipa do jogador fica embolada na linha do moleque antes de se soltar e cair.</summary>
        const float SOLTA_DO_MOLEQUE = 5f;

        void OnEnable() => Pipa.AoAparar += AoAparar;
        void OnDisable() => Pipa.AoAparar -= AoAparar;

        /// <summary>29/10/2026 (item 9): a pipa cortada embolada na linha do jogador chegou na mão dele (recolheu a linha).</summary>
        void AoAparar(Pipa quem, Pipa aparada)
        {
            if (quem == null || quem != pipaJogador) return;
            var dono = praca_.Find(e => e.kite == aparada);
            // 07/12/2026 (reformulação do combate, item 13): QUALQUER cortada que chega na mão entra no inventário uma vez (antes só as
            // crianças da praça_: a do desafio, do rival ou de outro dono sumia sem entrar)
            if (dono == null) { aoJogadorAparar?.Invoke(string.IsNullOrEmpty(aparada?.owner) ? "morador" : aparada.owner); return; }
            dono.bot.AoCortar(true);   // a criança solta outra pipa daqui a 7 s
            aoJogadorAparar?.Invoke(dono.nome);
        }
        public Vector3 spawn;

        class Empinador
        {
            public GameObject go;
            public Personagem p;
            public PersonagemMovel movel;
            public Pipa kite;
            public Rival bot;
            public Vector3 posto;
            public string nome;
            /// <summary>0 = Praça do Vento (onde a molecada corta entre si); 1+ = Vila, Arena e Laje Nova; 4+ = soltos nas ruas.</summary>
            public int grupo;
            public bool correndo, voltando;
            public float perseguindo, repath;
            /// <summary>Tempo restante da animação de pegar a pipa do chão (0 = não está pegando).</summary>
            public float pegando, pegandoDur;
            /// <summary>Tempo somado enquanto a pipa está longe e pula passos (17/10, desempenho com ~130 pipas).</summary>
            public float acumulado; public int passo;
            /// <summary>04/11/2026: fora da tela e longe — não calculada neste passo (nem entra no combate de linhas).</summary>
            public bool parada;
            /// <summary>Mão direita no instante da pega (espaço do NPC), medida uma vez na animação dele.</summary>
            public Vector3? maoPegar;
            /// <summary>Ponto (pés) de onde a mão alcança a pipa caída, fixado na primeira vez que ela fica perto.</summary>
            public Vector3? pontoPegar; public Vector3 frentePegar;
            /// <summary>Volta para casa à noite (RecolherNoite): 0 empinando, 1 recolhendo a pipa, 2 indo para a porta de casa (ou parado
            /// esperando sair da vista), 3 sumido (fora da vista), 4 voltando ao posto. indoPraCasa = andando até a porta.</summary>
            public int etapaCasa; public float esperaCasa; public bool indoPraCasa;
            /// <summary>03/11/2026: passeando em volta do posto com a pipa no ar (PassearEmpinadores) e quando sai o próximo passeio.</summary>
            public bool passeando; public float proximoPasseio = -1f;
            /// <summary>07/12/2026 (npcs5): na ida do passeio (ao chegar, volta ao posto) e o desvio do agente guardado para devolver.</summary>
            public bool passeioIda; public UnityEngine.AI.ObstacleAvoidanceType desvioAntes;
            /// <summary>11/11/2026 (tarefa 4b): em cruzamento agora e se, neste cruzamento, ela serra (sorteado uma vez).</summary>
            public bool emCruz, serra;
            /// <summary>18/11/2026 (T1): passos até medir de novo a distância da vista (CuidarDescarga) e a última medida (m).</summary>
            public int passoDescarga; public float distVista;
            /// <summary>26/11/2026 (t03_pipas_setor): último instante em que a célula do posto estava na regra do anel perto
            /// (StreamingSetores.SetorPertoCarregado) e quando a pipa voltou ao mundo (a linha entra aos poucos).</summary>
            public float setorEm = -999f, carregouEm = -999f;
            /// <summary>09/12/2026 (Eduardo: "quero vida, quero inteligência nesses NPCs"): o cérebro da criança (manobras de jogador, disputas
            /// de 2–3 e ataque à pipa do jogador). Só na Praça do Vento (grupo 0) e na Pracinha da Vila (grupo 1); null = como antes.</summary>
            public CerebroEmpinador cerebro;
        }

        readonly List<Empinador> praca_ = new List<Empinador>();
        /// <summary>21/10/2026 (Eduardo: pipas espalhadas): onde cada pipa da molecada fica no céu (EspacoPipas), na mesma ordem de
        /// praca_. Toda criança entra "vazia" e ganha o lugar na corrotina PlanejarCeu.</summary>
        readonly List<EspacoPipas.Ocupada> pipasNoCeu = new List<EspacoPipas.Ocupada>();
        /// <summary>A corrotina do céu está rodando (PlanejarCeu).</summary>
        bool planejandoCeu;
        /// <summary>Conta do céu por quadro (ms): o planejamento roda aos poucos, sem travar o jogo.</summary>
        const float MS_CEU_POR_QUADRO = 4f;
        Camera camPassos;
        readonly CombateLinha combate = new CombateLinha();
        Cachorro cachorro;
        bool pracaMontada;
        /// <summary>Centro do Campão (platô de grama da Praça do Vento, medido: c 740; 147, ±101 × ±55 m).</summary>
        static readonly Vector3 PRACA_VENTO = new Vector3(775f, 0.4f, 36f);   // 07/10: Praça +35 x −111 z
        /// <summary>09/12/2026: distância mínima (m) entre os centros dos grupinhos da Praça do Vento.</summary>
        const float GRUPINHO_DIST = 11f;
        static readonly string[] Criancas = { "Léo", "Bia", "Kauã", "Nina", "Rafa", "Duda", "Théo", "Lara", "Davi", "Malu" };

        /// <summary>Liga o mundo: a molecada empinando em todos os lugares e os cortes valendo (fim do Prólogo, jogo salvo).</summary>
        public void IniciarLivre()
        {
            // 04/11/2026 (plano de otimização, travadas): as ~120 crianças (praça, bairros e soltos) eram criadas TODAS no quadro do
            // "Continuar" — medido: 3,0 s na build (5,3 s depois de recarregar a cidade; 8,1 s no editor: Personagem.Awake, malhas,
            // pipas, raios de busca). Agora a mesma criação, na mesma ordem e com as mesmas sementes, roda aos poucos
            // (MS_CRIANCAS_POR_QUADRO por quadro); o céu é planejado quando a última criança existe. Ninguém a menos.
            if (!montandoMundo && (!pracaMontada || !bairrosMontados)) StartCoroutine(MontarMundo());
            // 21/10/2026 (Eduardo: pipas espalhadas): o lugar de cada pipa no céu, aos poucos (alguns ms por quadro)
            else if (!montandoMundo && !planejandoCeu && pipasNoCeu.Exists(o => o.vazia)) StartCoroutine(PlanejarCeu());
            fase = Fase.Livre;
            if (digo != null) digo.travaAnim = false;
        }

        /// <summary>Entrada da campanha (retomar um capítulo): o mundo liga e o Digo fica livre para a missão.</summary>
        public void SairDoConvite()
        {
            IniciarLivre();
            hud.Dica("");
        }

        /// <summary>Começa a campanha (Capítulo 1) — ligado pelo Jogo ao MotorHistoria.</summary>
        /// <summary>09/12/2026 (documento "Tutorial e Missões do Otávio"): fim do Prólogo = o Digo espera o jogador para o tutorial curto
        /// (Jogo.OferecerTutorialDigo, JogoTutorialDigo.cs). Era o aoComecarCampanha da pergunta "Bora, me mostra" (Capítulo 1).</summary>
        public System.Action aoTutorialDigo;
        /// <summary>09/12/2026: tutorial do Digo e missões "A roda da Vila": a pipa do jogador fica fora do combate da molecada (o relô
        /// da M01 é só entre o jogador e o Otávio, JogoRodaVilaDuelo.cs).</summary>
        public bool jogadorForaDoCombate;

        /// <summary>
        /// Fim do Prólogo (ou "Continuar" num save parado logo depois dele): mundo livre e o Digo do lado do jogador.
        /// 09/12/2026 (documento "Tutorial e Missões do Otávio"): o Digo espera o jogador falar com ele para o tutorial curto; o Capítulo 1
        /// continua no marcador do mapa.
        /// </summary>
        public void PerguntarTutorialAposPrologo()
        {
            IniciarLivre();
            if (digo != null)
            {
                digo.gameObject.SetActive(true);
                // o Digo pergunta de perto (se ficou para trás na corrida, chega junto do jogador)
                if (Vector3.Distance(digo.transform.position, jogador.Posicao) > 4f)
                {
                    var perto = jogador.Posicao + jogador.transform.forward * 1.8f;
                    if (digo.agente != null && digo.agente.isOnNavMesh) digo.agente.Warp(perto); else digo.transform.position = perto;
                }
                digo.OlharPara(jogador.Posicao);
                digo.travaAnim = false;
            }
            hud.Objetivo("");
            // 09/12/2026 (documento "Tutorial e Missões do Otávio"): a pergunta "Bora, me mostra" (Capítulo 1) / "Vou explorar sozinho"
            // saiu da introdução; o Digo espera o jogador falar com ele e o tutorial curto acontece ali perto (JogoTutorialDigo.cs)
            aoTutorialDigo?.Invoke();
        }

        /// <summary>04/11/2026: ms de criação de crianças por quadro (cada uma custa ~25 ms na build: sai uma por quadro).</summary>
        const float MS_CRIANCAS_POR_QUADRO = 6f;
        readonly System.Diagnostics.Stopwatch relogioCriar = new System.Diagnostics.Stopwatch();
        bool montandoMundo;
        /// <summary>04/11/2026: a molecada ainda está sendo criada aos poucos (a tela de carregamento pode esperar por isto).</summary>
        public bool MontandoMundo => montandoMundo;
        /// <summary>Crianças já criadas (praça, bairros e soltos).</summary>
        public int CriancasCriadas => praca_.Count;
        bool Estourou() => relogioCriar.Elapsed.TotalMilliseconds >= MS_CRIANCAS_POR_QUADRO;

        /// <summary>04/11/2026: a praça, os bairros e os soltos (mesma ordem e sementes de antes), aos poucos; depois o céu.</summary>
        System.Collections.IEnumerator MontarMundo()
        {
            montandoMundo = true;
            try
            {
                relogioCriar.Restart();
                if (ModoJogo.Online)
                {
                    // 01/12/2026 (Eduardo, Modo Online): só os soltos pelas ruas; os quatro grupos grandes não são criados
                    var o = SoltosDoOnline(); while (o.MoveNext()) { yield return o.Current; relogioCriar.Restart(); }
                }
                else
                {
                    var a = GarantirPracaViva(); while (a.MoveNext()) { yield return a.Current; relogioCriar.Restart(); }
                    var b = GarantirBairrosEmpinando(); while (b.MoveNext()) { yield return b.Current; relogioCriar.Restart(); }
                }
            }
            finally { montandoMundo = false; relogioCriar.Stop(); }
            if (!planejandoCeu && pipasNoCeu.Exists(o => o.vazia)) StartCoroutine(PlanejarCeu());
        }

        System.Collections.IEnumerator GarantirPracaViva()
        {
            if (pracaMontada) yield break;
            // 07/12/2026 (sessão 0f182f76): a praça era marcada como montada ANTES de haver modelos de criança — com a lista ainda
            // vazia (modo livre pedido antes do Jogo configurar a Missao) CriarEmpinador dividia por criancas.Length = 0
            // (DivideByZeroException em CriarEmpinador, i % criancas.Length) e a Praça do Vento ficava sem ninguém para sempre.
            // Agora espera os modelos chegarem e só então marca e monta.
            while (criancas == null || criancas.Length == 0) yield return null;
            if (pracaMontada) yield break;
            pracaMontada = true;
            // sempre na Praça do Vento (13/10: agora monta desde o início, quando "praca" ainda é a Pracinha da Vila)
            // dez moradores empinando ao redor da praça
            int seed = 11;
            float Rand() { seed = (int)((seed * 16807L) % 2147483647L); return seed / 2147483647f; }
            // do lado de onde vem o vento: as pipas sobem por cima da praça, sem bater nas casas
            var contraVento = -vento.DirecaoBase();
            var lado = new Vector3(-contraVento.z, 0f, contraVento.x);
            // 17/10/2026 (Eduardo): de 20 a 30 empinando em cada lugar — duas fileiras ao longo da borda de onde vem o vento
            int n = PorLugar(Rand);
            // 09/12/2026 (Eduardo: "espalhe os NPCs, quero disputa de reelos entre dois e três NPCs"): antes eram duas fileiras na borda de onde
            // vem o vento (52 m de largura, 2,2 m entre um e outro). Agora grupinhos de 2 ou 3 (2,2–3,5 m entre eles, quem disputa junto)
            // espalhados pela praça: centros a ≥ GRUPINHO_DIST m um do outro, de −8 m (a favor) a +26 m (contra o vento) e ±40 m para os
            // lados do centro (o Campão tem ±55 m no lado menor: 47,6 m no canto mais longe). Cada posto passa pelas mesmas conferências
            // dos outros lugares: chão de verdade (raio de cima, normal ≥ 0,8, nunca rua/calçada), NavMesh, céu aberto, sem objeto pousado.
            var centros = new List<Vector3>();
            int i = 0;
            bool PostoBom(Vector3 c, out Vector3 pos)
            {
                pos = c;
                if (!Physics.Raycast(new Vector3(c.x, c.y + 60f, c.z), Vector3.down, out var chao, 120f, ~0, QueryTriggerInteraction.Ignore)) return false;
                if (chao.normal.y < 0.8f || !NavMesh.SamplePosition(chao.point, out var hv, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hv.position.y - chao.point.y) > 0.6f) return false;
                var nc = chao.collider.name.ToLowerInvariant();
                if (nc.Contains("asfalto") || nc.Contains("rua") || nc.Contains("calcada") || nc.Contains("calçada") || nc.Contains("guia") || nc.Contains("estrada") || nc.Contains("pista")) return false;
                pos = hv.position;
                var pp = pos;
                if (praca_.Exists(e => e.grupo == 0 && (e.posto - pp).sqrMagnitude < 2.2f * 2.2f)) return false;
                return EspacoPipas.TemCeu(pos + Vector3.up * 1.3f, vento.DirecaoBase());
            }
            for (int tent = 0; tent < 800 && i < n; tent++)
            {
                var c = PRACA_VENTO + contraVento * Mathf.Lerp(-8f, 26f, Rand()) + lado * ((Rand() - 0.5f) * 80f);
                if (centros.Exists(o => (o - c).sqrMagnitude < GRUPINHO_DIST * GRUPINHO_DIST)) continue;
                if (!PostoBom(c, out var p0)) continue;
                centros.Add(c);
                int tam = Mathf.Min(n - i, Rand() < 0.45f ? 3 : 2);
                for (int j = 0, t2 = 0; j < tam && t2 < 30; t2++)
                {
                    var pos = j == 0 ? p0 : p0 + Quaternion.Euler(0f, Rand() * 360f, 0f) * Vector3.forward * Mathf.Lerp(2.2f, 3.5f, Rand());
                    if (j > 0 && !PostoBom(pos, out pos)) continue;
                    pos = LivreDeObjeto(pos);
                    CriarEmpinador(i, NomeCrianca(i), pos, 0, Rand, desvio: Vector3.Dot(pos - PRACA_VENTO, lado) * 0.9f + (Rand() - 0.5f) * 8f);
                    i++; j++;
                    if (Estourou()) yield return null;
                }
            }
            Debug.Log($"[Missao] {i} de {n} empinadores na Praça do Vento, em {centros.Count} grupinhos");
            // cachorro dormindo perto da praça
            if (modeloCachorro != null && modeloCachorro.prefab != null)
            {
                var cgo = new GameObject("Cachorro");
                cgo.transform.position = PRACA_VENTO + new Vector3(-9f, 0f, 6f);
                cachorro = cgo.AddComponent<Cachorro>();
                cachorro.Configurar(modeloCachorro);
            }
            if (pipaJogador != null)
            {
                pipaJogador.canCutLines = true;
                pipaJogador.canBeCut = true;
                pipaJogador.requiresActivePull = true;
            }
        }

        /// <summary>
        /// 01/12/2026 (Eduardo, PipaVerse_Plano_Beta.html, "Modo História e Modo Online, separados"): no Modo Online a Praça do Vento,
        /// a Pracinha da Vila, a Arena e a Laje Nova (20 a 30 cada: <see cref="GarantirPracaViva"/> e <see cref="GarantirBairrosEmpinando"/>)
        /// NÃO são criadas — grupo com mais de <see cref="ModoJogo.MAX_GRUPO_ONLINE"/> fica de fora. Ficam só os soltos pelas ruas
        /// (<see cref="PovoarSoltos"/>, sozinhos, a 25 m um do outro). A pipa do jogador corta e pode ser cortada, como no fim da
        /// <see cref="GarantirPracaViva"/>. O Modo História não passa por aqui.
        /// </summary>
        System.Collections.IEnumerator SoltosDoOnline()
        {
            if (pracaMontada && bairrosMontados) yield break;
            pracaMontada = bairrosMontados = true;
            if (pipaJogador != null)
            {
                pipaJogador.canCutLines = true;
                pipaJogador.canBeCut = true;
                pipaJogador.requiresActivePull = true;
            }
            if (criancas == null || criancas.Length == 0) yield break;
            int seed = 29;
            float Rand() { seed = (int)((seed * 16807L) % 2147483647L); return seed / 2147483647f; }
            idxSoltos = praca_.Count;
            var soltos = PovoarSoltos(Rand); while (soltos.MoveNext()) yield return soltos.Current;
            Debug.Log($"[Missao] Modo Online: {praca_.Count} empinadores, só soltos (sem os grupos da Praça do Vento, Pracinha da Vila, Arena e Laje Nova)");
        }

        // 13/10/2026 (Eduardo): com a pipa liberada, a molecada empina também na Vila do Relo, na Arena e na Laje Nova
        // (os pontos abertos onde a pipa do jogador subiu no teste de 12/10)
        static readonly string[] CriancasBairros = { "Gui", "Ana", "Pedro", "Sofia", "Enzo", "Yasmin", "Caio", "Lívia", "Igor", "Bela", "João", "Mel", "Biel", "Luna", "Vitor" };
        /// <summary>17/10/2026 (Eduardo): "de 20 a 30 NPCs empinando" em cada lugar de empinar.</summary>
        const int EMPINADORES_MIN = 20, EMPINADORES_MAX = 30;
        /// <summary>20/10/2026 (60 fps em PC com placa de 2 GB): na máquina fraca, 10 a 14 por lugar e 4 soltos por bairro.</summary>
        const int EMPINADORES_MIN_FRACA = 10, EMPINADORES_MAX_FRACA = 14, SOLTOS_FRACA = 4;
        /// <summary>Soltos pelas ruas (calçadas, vielas e lajes abertas) da Vila, da Laje Nova e da Praça do Vento.</summary>
        const int SOLTOS_POR_BAIRRO = 10;
        static int PorLugar(System.Func<float> Rand)
        {
            int min = MenuInicial.MaquinaFraca ? EMPINADORES_MIN_FRACA : EMPINADORES_MIN, max = MenuInicial.MaquinaFraca ? EMPINADORES_MAX_FRACA : EMPINADORES_MAX;
            if (Mundo.OrcamentoVideo.Minimo) { min = Mathf.Min(min, 6); max = Mathf.Min(max, 8); }   // 06/11 (RR): perfil mínimo
            return min + Mathf.Min(max - min, (int)(Rand() * (max - min + 1)));
        }
        static readonly string[] NomesExtras = { "Kaique", "Manu", "Lucas", "Isa", "Arthur", "Clara", "Miguel", "Alice", "Heitor", "Valentina",
            "Samuel", "Helena", "Gael", "Laura", "Bento", "Cecília", "Noah", "Maitê", "Ravi", "Lorena", "Juninho", "Bruna", "Wesley", "Taís",
            "Diego", "Jade", "Matheus", "Pietra", "Ryan", "Agatha", "Erick", "Vitória", "Nicolas", "Larissa", "Kevin", "Bianca", "Felipe", "Sara",
            "Gabriel", "Yara", "Thiago", "Rebeca", "Murilo", "Esther", "Breno", "Ayla", "Danilo", "Giovana", "Joaquim", "Maria" };   // 09/12/2026: "Otávio" agora é só o NPC 01 da roda da Vila
        /// <summary>Nome da i-ésima criança: os da praça, os dos bairros e os extras; se acabar, repete com número.</summary>
        static string NomeCrianca(int i)
        {
            int total = Criancas.Length + CriancasBairros.Length + NomesExtras.Length;
            int k = i % total;
            string n = k < Criancas.Length ? Criancas[k] : k < Criancas.Length + CriancasBairros.Length ? CriancasBairros[k - Criancas.Length] : NomesExtras[k - Criancas.Length - CriancasBairros.Length];
            return i < total ? n : $"{n} {i / total + 1}";
        }
        /// <summary>Pracinha da Vila: onde a molecada empinava antes das missões novas (ponto "praca" do manifesto, x espelhado).</summary>
        static readonly Vector3 PRACINHA_VILA = new Vector3(-26f, 6f, -26f);
        bool bairrosMontados;

        System.Collections.IEnumerator GarantirBairrosEmpinando()
        {
            if (bairrosMontados || criancas == null || criancas.Length == 0) yield break;
            bairrosMontados = true;
            // pipa liberada: a molecada não corta a linha uma da outra (na praça 7 de 10 viviam correndo atrás de pipa caída);
            // quem corta é o jogador e o Digo
            // 11/11/2026 (Eduardo: "precisa ser justo, as crianças precisam poder cortar, o jogador não pode ganhar sempre"): config
            foreach (var e in praca_) e.kite.canCutLines = AjustesCorteLinha.Atual.criancasCortam;
            var lugares = new[] { PRACINHA_VILA, new Vector3(371f, 0f, 49f), new Vector3(-33.5f, 0.3f, 233f) };
            int seed = 29, idx = praca_.Count;
            float Rand() { seed = (int)((seed * 16807L) % 2147483647L); return seed / 2147483647f; }
            var contraVento = -vento.DirecaoBase();
            var lado = new Vector3(-contraVento.z, 0f, contraVento.x);
            // Vila (13/10, Eduardo: "no mesmo lugar do NPC que varre e do que fica sentado na cadeira, como era antes das missões novas"):
            // a Pracinha da Vila (ponto "praca" do reelo_city.json), com o mesmo arranjo de antes — do lado de onde vem o vento
            // 17/10: 20 a 30 — a faixa abre para os lados e para trás conforme enche (2,2 m entre um e outro)
            int naVila = 0, querVila = PorLugar(Rand);
            for (int i = 0; i < 400 && naVila < querVila; i++)
            {
                if (Estourou()) yield return null;   // 04/11/2026: aos poucos (MontarMundo)
                float abre = 1f + i / 80f;
                var pos = PRACINHA_VILA + contraVento * (4f + Rand() * 7f * abre) + lado * ((Rand() - 0.5f) * 20f * abre);
                if (!NavMesh.SamplePosition(pos, out var hv, 4f, NavMesh.AllAreas)) continue;
                pos = hv.position;
                if (praca_.Exists(e => e.grupo == 1 && (e.posto - pos).sqrMagnitude < 2.2f * 2.2f)) continue;
                // 21/10/2026 (pipas espalhadas): colado em parede, debaixo de laje ou de árvore a linha entra no cenário — ali ninguém empina
                if (!EspacoPipas.TemCeu(pos + Vector3.up * 1.3f, vento.DirecaoBase())) continue;
                pos = LivreDeObjeto(pos); CriarEmpinador(idx, NomeCrianca(idx), pos, 1, Rand, desvio: Vector3.Dot(pos - PRACINHA_VILA, lado) * 1.2f + (Rand() - 0.5f) * 8f);
                idx++; naVila++;
            }
            Debug.Log($"[Missao] {naVila} empinadores na Pracinha da Vila");
            for (int g = 1; g < lugares.Length; g++)
            {
                int postos = 0, quer = PorLugar(Rand);
                for (int tent = 0; tent < 400 && postos < quer; tent++)
                {
                    if (Estourou()) yield return null;   // 04/11/2026: aos poucos (MontarMundo)
                    // do lado de onde vem o vento, espalhados numa faixa que abre conforme enche: as pipas sobem por cima do lugar
                    float abre = 1f + tent / 80f;
                    var pos = lugares[g] + contraVento * (3f + Rand() * 9f * abre) + lado * ((Rand() - 0.5f) * 30f * abre);
                    // a superfície de verdade (na Arena o gramado fica 3 m acima do NavMesh antigo): raio de cima, depois o NavMesh nela
                    if (!Physics.Raycast(new Vector3(pos.x, 80f, pos.z), Vector3.down, out var chao, 120f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!NavMesh.SamplePosition(chao.point, out var hit, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - chao.point.y) > 0.6f) continue;
                    pos = hit.position;
                    // céu aberto em cima: o raio de cima bateu no chão (não em laje, toldo ou árvore); longe dos outros do grupo
                    if (chao.normal.y < 0.8f) continue;
                    // nunca na rua nem na calçada
                    var nc = chao.collider.name.ToLowerInvariant();
                    if (nc.Contains("asfalto") || nc.Contains("rua") || nc.Contains("calcada") || nc.Contains("calçada") || nc.Contains("guia") || nc.Contains("estrada") || nc.Contains("pista")) continue;
                    if (praca_.Exists(e => e.grupo == g + 1 && (e.posto - pos).sqrMagnitude < 2.5f * 2.5f)) continue;
                    if (!EspacoPipas.TemCeu(pos + Vector3.up * 1.3f, vento.DirecaoBase())) continue;   // 21/10/2026: idem
                    pos = LivreDeObjeto(pos); CriarEmpinador(idx, NomeCrianca(idx), pos, g + 1, Rand, desvio: Vector3.Dot(pos - lugares[g], lado) * 1.2f + (Rand() - 0.5f) * 8f);
                    idx++; postos++;
                }
                Debug.Log($"[Missao] {postos} empinadores no lugar {g + 1} ({lugares[g]})");
            }
            idxSoltos = idx;
            var soltos = PovoarSoltos(Rand); while (soltos.MoveNext()) yield return soltos.Current;
        }

        // ---- 26/11/2026 (P04 SOLA DO APOIO, Empinador_Alice com a sola 13 mm dentro do skate do jogador): posto livre de objeto pousado.
        // O sorteio do posto conferia NavMesh, os outros postos, o nome do chão e o céu — nunca um objeto baixo pousado ali (skate, bola, bike).
        /// <summary>m em volta do posto em que não pode haver objeto pousado no chão.</summary>
        public static float POSTO_RAIO_LIVRE = 0.8f;
        /// <summary>Chave (vale na montagem do mundo): false = como antes, o posto não confere objetos no chão.</summary>
        public static bool POSTO_LIVRE_DE_OBJETO = true;
        /// <summary>Para a conferência: quantos postos foram deslocados por objeto pousado.</summary>
        public static int PostosDeslocados;
        static readonly Collider[] postoCols = new Collider[24];

        /// <summary>Há objeto BAIXO pousado (até 35 cm de altura e 2 m de largura, ou skate/bike/bmx/bola pelo nome) a menos de POSTO_RAIO_LIVRE de pos?</summary>
        static bool TemObjetoPousado(Vector3 pos)
        {
            int n = Physics.OverlapSphereNonAlloc(pos + Vector3.up * 0.3f, POSTO_RAIO_LIVRE, postoCols, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = postoCols[i]; if (c == null) continue; var b = c.bounds;
                if (b.max.y < pos.y + 0.03f) continue;                                   // não sai do chão
                if (c.GetComponentInParent<Personagem>() != null) continue;              // gente e bicho não são objeto pousado
                var nm = c.transform.root == c.transform ? c.name.ToLowerInvariant() : (c.name + " " + c.transform.parent.name).ToLowerInvariant();
                bool peloNome = nm.Contains("skate") || nm.Contains("bike") || nm.Contains("bmx") || nm.Contains("bicicleta") || nm.Contains("bola");
                bool baixo = b.size.y <= 0.35f && b.size.x <= 2f && b.size.z <= 2f;      // chão, guia, muro, banco e casa ficam de fora
                if (peloNome || baixo) return true;
            }
            return false;
        }

        /// <summary>O posto, ou o ponto livre de objeto pousado mais próximo no NavMesh (8 direções, 0,6 a 2,4 m). Não usa o sorteio.</summary>
        static Vector3 LivreDeObjeto(Vector3 pos)
        {
            if (!POSTO_LIVRE_DE_OBJETO || !TemObjetoPousado(pos)) return pos;
            for (int r = 1; r <= 4; r++)
                for (int a = 0; a < 8; a++)
                {
                    var d = Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward * (0.6f * r);
                    if (!NavMesh.SamplePosition(pos + d, out var h, 0.6f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - pos.y) > 0.3f) continue;
                    if (!TemObjetoPousado(h.position)) { PostosDeslocados++; return h.position; }
                }
            return pos;
        }

        /// <summary>11/12/2026 (item 14): empinadores no gramado do Parque Solto e a distância mínima (m) entre eles.</summary>
        const int GRAMADO_EMPINADORES = 5;
        const float GRAMADO_DIST = 35f;

        /// <summary>04/11/2026: próximo índice de criança para os soltos (era <c>ref int idx</c>; corrotina não aceita ref).</summary>
        int idxSoltos;

        /// <summary>
        /// 17/10/2026 (Eduardo): alguns soltos pelas ruas da Vila, da Laje Nova e da Praça do Vento — na calçada, na viela ou na laje,
        /// nunca no asfalto (por onde passa carro), com céu aberto em cima e o caminho da pipa livre até onde ela fica.
        /// </summary>
        System.Collections.IEnumerator PovoarSoltos(System.Func<float> Rand)
        {
            var bairros = new[] { ("Vila", new Vector3(0f, 0f, -50f), new Vector2(150f, 180f)), ("Laje Nova", new Vector3(-10f, 0f, 323f), new Vector2(165f, 125f)),
                ("Praça do Vento", new Vector3(771f, 0f, 40f), new Vector2(184f, 124f)),
                // 11/12/2026 (Eduardo, item 14: "nesse gramado grande tem que ter pelo menos 4 NPCs empinando, bem longe uns dos outros"):
                // o gramado do Parque Solto (Gramado_campo, centro 827/378, 166 × 124 m)
                ("Parque Solto (gramado)", new Vector3(827f, 0f, 378f), new Vector2(70f, 52f)) };
            var aFavor = vento.DirecaoBase();
            for (int b = 0; b < bairros.Length; b++)
            {
                var (nomeB, c, meia) = bairros[b];
                int grupo = 4 + b, postos = 0;
                bool gramado = b == 3;   // 11/12/2026 (item 14): no gramado, 5 empinadores a 35 m um do outro (máquina fraca também)
                int quer = gramado ? GRAMADO_EMPINADORES : (MenuInicial.MaquinaFraca ? SOLTOS_FRACA : SOLTOS_POR_BAIRRO);
                for (int tent = 0; tent < 3000 && postos < quer; tent++)
                {
                    if (Estourou()) yield return null;   // 04/11/2026: aos poucos (MontarMundo)
                    var pos = new Vector3(c.x + (Rand() * 2f - 1f) * meia.x * 0.9f, 0f, c.z + (Rand() * 2f - 1f) * meia.y * 0.9f);
                    if (!Physics.Raycast(new Vector3(pos.x, 120f, pos.z), Vector3.down, out var chao, 200f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (chao.normal.y < 0.8f) continue;
                    var nc = chao.collider.name.ToLowerInvariant();
                    if (nc.Contains("asfalto") || nc.Contains("estrada") || nc.Contains("pista") || nc.Contains("agua") || nc.Contains("água") || nc.Contains("lago")) continue;
                    if (!NavMesh.SamplePosition(chao.point, out var hit, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - chao.point.y) > 0.6f) continue;
                    var p = hit.position;
                    // longe dos lugares de empinar (30 m) e de outro solto (25 m)
                    if (praca_.Exists(e => (e.posto - p).sqrMagnitude < (gramado && e.grupo == grupo ? GRAMADO_DIST * GRAMADO_DIST : e.grupo >= 4 ? 25f * 25f : 30f * 30f))) continue;
                    // o caminho da pipa (a favor do vento, subindo) livre: não nasce para dentro de parede, fio ou árvore
                    float alcance = 14f + Rand() * 10f, altura = 10f + Rand() * 8f;
                    var mao = p + Vector3.up * 1.4f;
                    var ate = aFavor * alcance + Vector3.up * altura;
                    if (Physics.Raycast(mao, ate.normalized, ate.magnitude, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.Raycast(mao, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!EspacoPipas.TemCeu(p + Vector3.up * 1.3f, aFavor, 5)) continue;   // 21/10/2026: idem (solto escolhe o lado)
                    p = LivreDeObjeto(p); CriarEmpinador(idxSoltos, NomeCrianca(idxSoltos), p, grupo, Rand, alcance, altura, (Rand() - 0.5f) * 6f);
                    idxSoltos++; postos++;
                }
                Debug.Log($"[Missao] {postos} empinadores soltos na rua ({nomeB})");
            }
        }

        /// <summary>
        /// 21/10/2026 (Eduardo: "Precisa espalhar mais essas pipas pelo céu, elas não podem ficar muito perto umas das outras."):
        /// o lugar no céu de cada criança ainda "vazia", aos poucos (MS_CEU_POR_QUADRO ms de conta por quadro), pelo
        /// EspacoPipas.PlanejarCeu: primeiro o lugar espalhado pelas molas de cada turma (Praça do Vento, Pracinha da Vila, Arena,
        /// Laje Nova), depois a busca de cada uma e por fim os soltos. Mesmo código, ordem e sementes da medição (tools/ue/rs/t17_medir3.cs).
        /// </summary>
        System.Collections.IEnumerator PlanejarCeu()
        {
            planejandoCeu = true;
            var aFavor = vento.DirecaoBase();
            int n = Mathf.Min(praca_.Count, pipasNoCeu.Count);
            var grupoDe = new int[n]; var al = new float[n]; var at = new float[n]; var de = new float[n];
            for (int k = 0; k < n; k++) { var b = praca_[k].bot; grupoDe[k] = praca_[k].grupo; al[k] = b.alcance; at[k] = b.altura; de[k] = b.desvio; }
            var planos = new List<EspacoPipas.Plano>(); int semCeu = 0;
            var passos = EspacoPipas.PlanejarCeu(grupoDe, pipasNoCeu, aFavor, al, at, de, MS_CEU_POR_QUADRO, k =>
            {
                var b = praca_[k].bot; b.alcance = al[k]; b.altura = at[k]; b.desvio = de[k];
                var lugar = EspacoPipas.Alvo(pipasNoCeu[k].mao, aFavor, al[k], at[k], de[k]);
                b.fase = EspacoPipas.FaseOnda(lugar, aFavor);
                // 30/10/2026: lugar com prédio, árvore, poste ou fio no caminho da linha: essa criança não empina (enroscaria na subida)
                b.esperarCeu = !EspacoPipas.CeuLivre(pipasNoCeu[k].mao, lugar);
                if (b.esperarCeu) semCeu++;
            }, planos);
            float t0 = Time.realtimeSinceStartup;
            while (passos.MoveNext()) yield return null;
            foreach (var p in planos)
                Debug.Log($"[Missao] céu da turma {p.grupo}: {p.alcance.Length} pipas, menor folga {p.folgaMin:0.00}, {p.ruins} abaixo do mínimo, {p.msConta} ms de conta");
            Debug.Log($"[Missao] céu de {n} pipas pronto em {Time.realtimeSinceStartup - t0:0.0} s; {semCeu} sem céu livre (não empinam)");
            planejandoCeu = false;
        }

        /// <summary>Uma criança empinando no posto: modelo da praça, carretel, pipa colorida e a IA de empinar (Rival).</summary>
        void CriarEmpinador(int i, string nome, Vector3 pos, int grupo, System.Func<float> Rand, float? alcance = null, float? altura = null, float? desvio = null)
        {
            {
                var mj = criancas[i % criancas.Length];
                var prefab = mj.prefab;
                var raiz = new GameObject($"Empinador_{nome}");
                raiz.layer = Tri.CamadaMoradores;
                raiz.transform.position = pos;
                var inst = Instantiate(prefab, raiz.transform);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                var p = raiz.AddComponent<Personagem>();
                // (o Awake já rodou no AddComponent: reconfigura com os clipes deste modelo)
                p.Reconfigurar(mj.clipes, mj.meta, "idle_peso");
#if GENIES_SDK
                // 15/10/2026: sem corpo Meshy — a criança aparece quando o Genies dela monta (NpcsGenies, perto do jogador)
                Avatares.NpcsGenies.RemoverMeshy(raiz);
#endif
                var mv = raiz.AddComponent<PersonagemMovel>();
                mv.Configurar();
                mv.animParado = "pipa_parado";
                mv.travaAnim = true;
                p.TocarAgora("idle_peso");
                vestir?.Invoke(raiz.transform, i);
                Objetos.Carretel(raiz.transform, carretel?.Invoke());
                var cor = Color.HSVToRGB(Rand(), 0.75f, 0.95f);
                var kite = new Pipa(vento, cor) { owner = nome, tail = true, leve = true };   // 20/10/2026: pipa leve (Pipa.leve)
                kite.canCutLines = grupo == 0 || AjustesCorteLinha.Atual.criancasCortam;   // 11/11/2026: todas cortam (config)
                kite.canBeCut = true;
                kite.cerol = AjustesCorteLinha.Atual.cerolCrianca;
                // 07/12/2026 (reformulação do combate, item 6; decisão do Eduardo 07/12): nível da linha e ritmo de puxada fixos por
                // criança (pelo nome, nada sorteado na hora): bairros e praça 1–3, Arena 3–6; puxadas entre mín. e máx. por segundo
                {
                    var ajc = AjustesCorteLinha.Atual;
                    bool arena = grupo == GRUPO_ARENA;
                    kite.NivelERitmoDoNome(nome, arena ? ajc.nivelArenaMin : ajc.nivelCriancaMin, arena ? ajc.nivelArenaMax : ajc.nivelCriancaMax,
                        ajc.puxadaCriancaMin, ajc.puxadaCriancaMax);
                }
                kite.CoresRabiola(cor, i % 3 == 0 ? new Color(0.98f, 0.97f, 0.94f) : Color.HSVToRGB(Rand(), 0.8f, 0.95f));
                // 28/10/2026 (Eduardo: "cada NPC esteja com um modelo de pipa diferente"): cada criança com uma das 49 pipas-modelo
                // aprovadas, dadas em sequência de um baralho embaralhado (a mesma turma nunca repete)
                // 11/11/2026 (agente 1A, Eduardo: "Fica somente o formato [quadrada] [...] Coloca rabiola em todas. Sorteia tudo."):
                // ~85 % quadradas de 3 varetas, ~15 % personalizadas; modelo, cor da vela (quadrada lisa) e cores da rabiola sorteados
                // sem repetir o vizinho; rabiola com física em toda pipa cujo modelo não traz cauda (Resources/PipasModelos/npc_distribuicao.json)
                var escolha = PipasModelos.SortearNpc();
                if (escolha.modelo != null) PipasModelos.AplicarNpc(kite, escolha);
                else Debug.LogError("[Missao] sem catálogo de pipas-modelo: " + nome + " fica sem a pipa sorteada");
                kite.MalhaSobDemanda();   // 07/11/2026 (agente QQ, b10): o corpo só existe à mostra e perto da câmera
                float al = 16f + Rand() * 18f, at = 12f + Rand() * 15f, de = (Rand() - 0.5f) * 16f;
                // 21/10/2026 (Eduardo: "Precisa espalhar mais essas pipas pelo céu, elas não podem ficar muito perto umas das outras."):
                // carretel de EspacoPipas.LINHA_NPC m; o lugar no céu sai do EspacoPipas na corrotina PlanejarCeu (aqui entra "vazia" e
                // fica com o jeito sorteado só enquanto a pipa ainda está subindo — a subida leva ≥ 7 s, o céu fica pronto antes)
                float fal = alcance ?? al, fat = altura ?? at, fde = desvio ?? de;
                kite.maxLine = EspacoPipas.LINHA_NPC;
                var maoPlano = pos + Vector3.up * 1.3f;
                pipasNoCeu.Add(new EspacoPipas.Ocupada { mao = maoPlano, alvo = maoPlano, vazia = true });
                var bot = new Rival(p, kite, vento) { aggression = 0f, assist = 9f, alcance = fal, altura = fat, desvio = fde,
                    firmeza = EspacoPipas.FIRMEZA, sobraLinha = EspacoPipas.SOBRA_LINHA, relogioUnico = true, vivo = true,
                    ancoraCeu = maoPlano };   // 03/11/2026: o lugar no céu sai da mão do posto (passeando, a pipa fica no lugar)
                // 20/10/2026 (Eduardo: "os NPCs precisam ter as mesmas animações do jogador. Tem que ser idêntico."): os clipes, as
                // poses calculadas e o carretel de manivela do jogador, com a linha saindo do punho (EmpinarComoJogador)
                raiz.AddComponent<EmpinarComoJogador>().Configurar(bot, null);
                bot.esperarCeu = true;   // 30/10/2026: só solta a pipa quando o PlanejarCeu der o lugar dela (livre de poste e fio)
                bot.AoSoltarDoFio = ReplanejarLongeDoFio;   // 23/11/2026 (P07): tirou a pipa do fio = lugar novo longe dele
                var e = new Empinador { go = raiz, p = p, movel = mv, kite = kite, bot = bot, posto = pos, nome = nome, grupo = grupo,
                    passoDescarga = praca_.Count % PASSOS_DESCARGA,
                    cerebro = grupo <= 1 ? new CerebroEmpinador(nome, grupo, kite) : null };   // 09/12/2026: Praça do Vento e Pracinha da Vila   // 18/11/2026 (T1): a medida da distância escalonada entre as crianças
                praca_.Add(e);
            }
        }

        // ------------------------------------------------------------ cortes e perseguições
        /// <summary>Um corte em andamento: quem caça vai para cima da linha da vítima.</summary>
        class Corte
        {
            public Empinador cortador, vitima;
            public float t;
            public bool feito;
            /// <summary>03/11/2026: o cortador só ganha canCutLines durante o corte (fora dele vale o da turma, que também
            /// decide o combate com a pipa do jogador); <c>defende</c> = a vítima dá linha quando a pipa dele chega.</summary>
            public bool podiaCortar, defende;
        }

        /// <summary>Fecha o corte em andamento: o cortador volta ao canCutLines da turma.</summary>
        void FimCorte()
        {
            if (corte?.cortador?.kite != null) corte.cortador.kite.canCutLines = corte.podiaCortar;
            corte = null;
        }
        Corte corte;
        readonly CombateLinha combateCorte = new CombateLinha();
        float proximoCorte = 35f;

        Pipa PipaDe(Empinador e) => e?.kite;
        string NomeDe(Empinador e) => e == null ? "alguém" : e.nome;

        /// <summary>02/12/2026 (lote 02/12, item 07): nome do empinador mais perto de <paramref name="p"/> (até <paramref name="raio"/> m),
        /// quem pega a pipa caída do jogador quando acaba o tempo; null = nenhum.</summary>
        public string EmpinadorPerto(Vector3 p, float raio)
        {
            Empinador melhor = null; float md = raio * raio;
            foreach (var e in praca_)
            {
                if (e == null || e.go == null || string.IsNullOrEmpty(e.nome)) continue;
                float d = (e.go.transform.position - p).sqrMagnitude;
                if (d < md) { md = d; melhor = e; }
            }
            return melhor != null ? Primeira(melhor.nome) : null;
        }

        /// <summary>Passo fixo do corte: cruzamento de linhas de verdade; se demorar, a linha cede.</summary>
        void PassoCorte(float dt)
        {
            if (corte == null || corte.feito) return;
            // 23/11/2026 (P07): quem está tirando a pipa do fio sai do corte (o corte seguia e ele prendia de novo no mesmo fio)
            if ((corte.cortador != null && corte.cortador.bot.Desenroscando) || (corte.vitima != null && corte.vitima.bot.Desenroscando)) { FimCorte(); return; }
            corte.t += dt;
            var pc = PipaDe(corte.cortador);
            var pv = corte.vitima.kite;
            if (pc == null || !pv.Active || !pc.Active) { if (corte.t > 20f) FimCorte(); return; }
            bool cortou = false;
            foreach (var ev in combateCorte.Update(dt, new[] { pc, pv }))
                if (ev.corte && ev.loser == pv) cortou = true;
            // 11/11/2026 (tarefa 4): a linha cedeu no tempo do roteiro: o "tec" da linha arrebentando no ponto mais perto das duas
            // 22/11/2026 (T25): a linha só cede se as duas pipas estão na mesma altura (AjustesCorteLinha.difAlturaCorte); sem
            // chegar à mesma altura em 40 s, o corte desiste (o cortador volta ao jeito da turma)
            // 06/12/2026 (item 4, regra do Eduardo): o corte roteirizado também só cede com as duas acima de 30 m de linha
            // 07/12/2026 (item 6): a linha só cede no roteiro se o nível do cortador alcança o da vítima (até 2 acima)
            if (!cortou && corte.t > 14f && combateCorte.MesmaAltura(pc, pv) && CombateLinha.AcimaDoMinimo(pc, pv)
                && CorteLinhaCalculo.PodeCortar(pc.nivelLinha, pv.nivelLinha, AjustesCorteLinha.Atual.combate ?? new CorteLinhaCalculo.Parametros()))
            { var onde = CombateLinha.PontoEntre(pc, pv); CombateLinha.LogCorte(pc, pv, true, "roteiro"); pv.Cortar(); cortou = true; PipaVerse.Audio.SomLinhaCortando.Tocar(onde, false); }
            if (!cortou && corte.t > 40f) { FimCorte(); return; }
            if (!cortou) return;
            corte.feito = true;
            if (corte.cortador?.kite != null) corte.cortador.kite.canCutLines = corte.podiaCortar;
            if (pv.Active) pv.Cortar();
            if (Vector3.Distance(jogador.Posicao, pv.position) < 90f) PipaVerse.Audio.SomPlim.Tocar(pv.position);   // 29/10/2026 (item 9): "plim" do corte
            if (corte.cortador != null) corte.cortador.p.Tocar("comemorar", 0.2f);
            if (Vector3.Distance(jogador.Posicao, corte.vitima.go.transform.position) < 70f)
                hud.Toast($"{Primeira(NomeDe(corte.cortador))} cortou a pipa de {corte.vitima.nome}!", "bom", 2.6f);
            CorrerAtras(corte.vitima);
        }

        static string Primeira(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        /// <summary>A vítima corre atrás da pipa cortada (acompanhando a queda) e o cachorro vai junto.</summary>
        void CorrerAtras(Empinador v)
        {
            v.correndo = true;
            v.voltando = false;
            v.perseguindo = 0f;
            v.repath = 0f;
            v.movel.travaAnim = false;
            v.movel.animParado = "idle";
            v.p.Tocar("frustrado", 0.15f);
            if (cachorro != null && v.grupo == 0) cachorro.Seguir(v.go.transform);
        }

        /// <summary>Quadro a quadro: persegue a pipa enquanto cai; pega quando ela pousa perto.</summary>
        void AtualizarPerseguicoes(float dt)
        {
            foreach (var v in praca_)
            {
                if (!v.correndo || v.voltando) continue;
                // abaixa e pega a pipa caída; ela vai para a mão no meio do movimento
                if (v.pegando > 0f)
                {
                    float antes = v.pegando;
                    v.pegando -= dt;
                    // a pipa vai para a mão no instante em que a mão chega nela (T_PEGA da animação)
                    float marco = v.pegandoDur - T_PEGA;
                    // a mão vai até a pipa real (IK depois da animação), com peso subindo até o instante da pega
                    float ta = v.pegandoDur - v.pegando;
                    var ik = MaoAlcanca.Em(v.go);
                    ik.alvo = v.kite.position + Vector3.up * 0.03f;
                    ik.descidaAlvo = Mathf.Clamp((v.maoPegar?.y ?? 0.3f) - 0.06f, 0f, 0.35f);
                    ik.peso = ta <= T_PEGA ? Mathf.SmoothStep(0f, 1f, (ta - (T_PEGA - 0.8f)) / 0.8f)
                                           : Mathf.SmoothStep(0f, 1f, ((T_PEGA + 0.5f) - ta) / 0.5f);
                    if (antes > marco && v.pegando <= marco && v.kite.state == EstadoPipa.Perdida)
                    {
                        if (ik.mao != null) MaoAlcanca.distanciaNaPega = Vector3.Distance(ik.mao.position, ik.alvo);
                        v.kite.Pegar();
                    }
                    if (v.pegando <= 0f) ik.peso = 0f;
                    if (v.pegando > 0f) continue;
                }
                v.perseguindo += dt;
                var k = v.kite;
                v.repath -= dt;
                bool pousou = k.state == EstadoPipa.Perdida;
                if (v.repath <= 0f && v.perseguindo > 0.8f && !(pousou && v.maoPegar.HasValue))
                {
                    v.repath = 0.5f;
                    // 07/12/2026 (npcs_passos, Empinador_Duda no Play: 5,40 m/s = ritmo 1,10): corre na velocidade natural do correr NO CORPO DELA
                    // (6,2 × escala, a do 0cd2b318c): ritmo 1,0 = 3,0 passos/s, a passada do clipe na escala da criança (0,79: 4,90 m/s, 1,63 m)
                    v.movel.Ir(new Vector3(k.position.x, v.go.transform.position.y, k.position.z), v.p != null && v.p.VelocidadeNatural("correr") is float vCorre && vCorre > 1f ? vCorre : 5.4f);
                }
                var a = k.position; a.y = 0f;
                var b = v.go.transform.position; b.y = 0f;
                float d = Vector3.Distance(a, b);
                // 23/11 (P07, 2ª): passados 45 s (pipa num lugar que o NavMesh não alcança) a aproximação fina não segura mais: a
                // desistência de 45 s logo abaixo vale (Vitor ficou preso aqui > 3 min no Play)
                if (pousou && d < 3.5f && v.p.Tem("pegar_chao") && v.pegandoDur == 0f && v.perseguindo <= 45f)
                {
                    // ponto exato: virado para a pipa, a mão direita (no instante da pega) cai sobre ela
                    if (!v.maoPegar.HasValue && v.p.MaoDireitaNoInstante("pegar_chao", T_PEGA, out var mao)) v.maoPegar = mao;
                    var m = v.maoPegar ?? new Vector3(0.15f, 0f, 0.25f);
                    if (!v.pontoPegar.HasValue)
                    {
                        var fr = a - b; fr = fr.sqrMagnitude > 1e-4f ? fr.normalized : v.go.transform.forward;
                        var dir = Vector3.Cross(Vector3.up, fr);
                        var pt = a - fr * m.z - dir * m.x; pt.y = v.go.transform.position.y;
                        v.pontoPegar = pt; v.frentePegar = fr;
                    }
                    var alvo = v.pontoPegar.Value; var frente = v.frentePegar;
                    var aqui = v.go.transform.position; aqui.y = alvo.y;
                    if (Vector3.Distance(aqui, alvo) > 0.12f)
                    {
                        // aproximação fina: o agente para a 5 cm do ponto (o padrão é 40 cm)
                        if (v.movel.agente != null) v.movel.agente.stoppingDistance = 0.05f;
                        if (v.repath <= 0f) { v.repath = 0.3f; v.movel.Ir(alvo, 1.6f); }
                        continue;
                    }
                    v.movel.Parar();
                    if (v.movel.agente != null) v.movel.agente.stoppingDistance = 0.4f;
                    // último ajuste (até 25 cm): o NPC fica exatamente no ponto em que a mão cai sobre a pipa
                    if (v.movel.agente != null && v.movel.agente.enabled) v.movel.agente.Warp(alvo); else v.go.transform.position = alvo;
                    v.movel.OlharPara(v.go.transform.position + frente);
                    v.pegandoDur = Mathf.Max(0.8f, v.p.Duracao("pegar_chao"));
                    v.pegando = v.pegandoDur;
                    v.movel.travaAnim = true; // o PersonagemMovel não troca para a espera no meio
                    v.p.TocarAgora("pegar_chao");
                    continue;
                }
                // 06/12/2026 (item 4, "aparecem/somem"): a desistência de 45 s fazia Pegar() de longe, com a pipa no chão À VISTA (ela
                // sumia na frente do jogador). Agora desistir só recolhe a pipa fora da vista; à vista, a criança segue tentando.
                bool desisteFora = v.perseguindo > 45f && (k.state == EstadoPipa.Guardada || GTA4.VistaCamera.Escondido(k.position, 25f));
                if ((pousou && d < 1.8f) || v.pegandoDur > 0f || desisteFora || k.state == EstadoPipa.Guardada)
                {
                    // 11/11/2026 (tarefa 4): "pegou a pipa de volta" só quando pegou mesmo (pousou perto / animação de pegar). Saía
                    // também quando ela desistia (45 s) e quando a pipa já estava guardada (o jogador aparou), parecendo que as linhas
                    // tinham se soltado sem corte
                    bool pegou = (pousou && d < 1.8f) || v.pegandoDur > 0f;
                    v.pegandoDur = 0f; v.pontoPegar = null;
                    v.movel.travaAnim = false;
                    if (k.state == EstadoPipa.Cortada) k.state = EstadoPipa.Perdida;
                    if (k.state == EstadoPipa.Perdida) k.Pegar();
                    v.movel.Parar();
                    v.p.Tocar("comemorar", 0.2f);
                    if (pegou && Vector3.Distance(jogador.Posicao, v.go.transform.position) < 50f) hud.Toast($"{v.nome} pegou a pipa de volta!", "neutro", 2f);
                    v.voltando = true;
                    if (cachorro != null && v.grupo == 0) cachorro.Seguir(null);
                    var vv = v;
                    vv.movel.Ir(vv.posto, 2.4f, () => { vv.movel.animParado = "pipa_parado"; vv.movel.travaAnim = true; vv.correndo = false; vv.voltando = false; vv.bot.AoCortar(true); });
                }
            }
        }

        /// <summary>De tempos em tempos uma criança vai para cima da linha de outra da mesma turma (cortes entre a molecada).
        /// 03/11/2026 (Eduardo: "não vejo nenhum NPC tentando cortar a pipa um do outro"): era só na Praça do Vento, a cada 40–70 s,
        /// em qualquer canto do mapa. Agora em todas as turmas, a cada CORTE_INTERVALO, e só com o cortador onde o jogador vê.</summary>
        /// <summary>06/12/2026 (item 4): o par do corte agendado (cortador × vítima), que sempre pode cruzar.</summary>
        bool ParDoCorte(Pipa a, Pipa b) => corte != null && !corte.feito && corte.cortador != null && corte.vitima != null &&
            ((corte.cortador.kite == a && corte.vitima.kite == b) || (corte.cortador.kite == b && corte.vitima.kite == a));

        /// <summary>09/12/2026: pares que sempre podem cruzar (fora do limite de cruzamentos entre crianças): o corte agendado e as disputas
        /// decididas pelos cérebros (CerebroEmpinador.EmDisputa).</summary>
        bool ParPermitido(Pipa a, Pipa b) => ParDoCorte(a, b) || CerebroEmpinador.EmDisputa(a, b);

        // ------------------------------------------------------------ 09/12/2026: cérebros das turmas (Praça do Vento e Pracinha da Vila)
        readonly List<Pipa>[] vizinhosTurma = { new List<Pipa>(), new List<Pipa>() };
        readonly List<CerebroEmpinador.Membro> membrosTurma = new List<CerebroEmpinador.Membro>();
        float proximaCoordenacao;

        /// <summary>Pipas no ar de cada turma com cérebro (o tamanho da varrida respeita o vizinho).</summary>
        void JuntarVizinhos()
        {
            vizinhosTurma[0].Clear(); vizinhosTurma[1].Clear();
            foreach (var e in praca_) if (e.cerebro != null && e.kite.Active && !e.kite.Descarregada) vizinhosTurma[e.grupo].Add(e.kite);
        }

        /// <summary>A cada CerebroEmpinador.DECIDIR_CADA s: quem briga com quem em cada turma e quem vai para cima da pipa do jogador. Só
        /// entram as crianças livres e à vista (até CORTE_RAIO_VISIVEL m do jogador).</summary>
        void CoordenarTurmas()
        {
            if (!CerebroEmpinador.Ligado || jogador == null || Time.time < proximaCoordenacao) return;
            proximaCoordenacao = Time.time + CerebroEmpinador.DECIDIR_CADA;
            var olho = jogador.Posicao; float r2 = EspacoPipas.CORTE_RAIO_VISIVEL * EspacoPipas.CORTE_RAIO_VISIVEL;
            for (int g = 0; g <= 1; g++)
            {
                membrosTurma.Clear();
                foreach (var e in praca_)
                {
                    if (e.cerebro == null || e.grupo != g) continue;
                    var k = e.kite;
                    if (k.state != EstadoPipa.Voando || k.Descarregada || e.parada || e.correndo || e.etapaCasa != 0 || e.bot.Desenroscando) continue;
                    if (!CombateLinha.LinhaAcima(k) || (k.position - olho).sqrMagnitude > r2) continue;
                    if (corte != null && !corte.feito && (corte.cortador == e || corte.vitima == e)) continue;
                    membrosTurma.Add(new CerebroEmpinador.Membro { c = e.cerebro, kite = k, mao = e.bot.hand, livre = true });
                }
                CerebroEmpinador.Coordenar(membrosTurma, jogadorForaDoCombate ? null : pipaJogador, g);
            }
        }

        void AgendarCortes(float dt)
        {
            if (corte != null && !corte.feito) return;
            proximoCorte -= dt;
            if (proximoCorte > 0f) return;
            proximoCorte = Random.Range(EspacoPipas.CORTE_INTERVALO_MIN, EspacoPipas.CORTE_INTERVALO_MAX);
            if (corte != null) FimCorte();
            // 06/12/2026 (item 4): cortador e vítima só entre pipas com a linha acima do mínimo do corte (30 m, como o rótulo)
            // 09/12/2026: nas turmas com cérebro (Praça do Vento e Pracinha da Vila) quem decide brigar é a própria criança (CerebroEmpinador)
            var livres = praca_.FindAll(e => e.kite.Active && !e.kite.Descarregada && !e.correndo && CombateLinha.LinhaAcima(e.kite) && e.etapaCasa == 0
                                             && (e.cerebro == null || !CerebroEmpinador.Ligado));   // 18/11 (T1)
            var olho = jogador.Posicao;
            float raio2 = EspacoPipas.CORTE_RAIO_VISIVEL * EspacoPipas.CORTE_RAIO_VISIVEL;
            var perto = livres.FindAll(e => (e.kite.position - olho).sqrMagnitude < raio2 && livres.Exists(o => o != e && o.grupo == e.grupo));
            if (perto.Count == 0) { proximoCorte = 5f; return; }   // ninguém à vista: tenta de novo logo
            var cortador = perto[Random.Range(0, perto.Count)];
            var turma = livres.FindAll(e => e != cortador && e.grupo == cortador.grupo);
            // a vítima é a da pipa mais perto da pipa do cortador (é a linha que ele alcança), não a da mão mais perto
            turma.Sort((x, y) => (x.kite.position - cortador.kite.position).sqrMagnitude.CompareTo((y.kite.position - cortador.kite.position).sqrMagnitude));
            corte = new Corte { cortador = cortador, vitima = turma[0], t = 0f, podiaCortar = cortador.kite.canCutLines, defende = Random.value < EspacoPipas.DEFESA_CHANCE };
            combate.ParProgramado = ParPermitido;   // 06/12/2026 (item 4): o corte agendado passa pelo limite de cruzamentos entre crianças
            // 07/12/2026 (reformulação do combate): o par do corte agendado é calculado SÓ no combateCorte (antes as duas instâncias
            // gastavam a mesma linha no mesmo passo: desgaste em dobro)
            combate.IgnorarPar = ParDoCorte;
            cortador.kite.canCutLines = true;
        }

        // ------------------------------------------------------------ combate da pipa do jogador com a molecada
        /// <summary>
        /// Pipas que entram no combate de linhas neste passo. 04/11/2026 (medido: o combate, que compara todo par de linhas, era
        /// 6 ms do quadro e 86 ms com as pipas paradas encostadas): ficam de fora as paradas (fora da tela) e as que estão a mais de
        /// <see cref="EspacoPipas.COMBATE_RAIO"/> do jogador — menos o corte programado (cortador e vítima) e quem está engatado.
        /// </summary>
        Pipa[] PipasEmCombate()
        {
            combatentes.Clear();
            if (!jogadorForaDoCombate) combatentes.Add(pipaJogador);   // 09/12/2026: tutorial do Digo e missões da roda da Vila
            var olho = jogador != null ? jogador.Posicao : Vector3.zero;
            float r2 = EspacoPipas.COMBATE_RAIO * EspacoPipas.COMBATE_RAIO;
            foreach (var e in praca_)
            {
                var k = e.kite;
                bool doCorte = corte != null && !corte.feito && (corte.cortador == e || corte.vitima == e);
                // 11/11/2026 (tarefa 4): cruzada (presa até o corte) fica no combate mesmo longe/fora da tela
                bool engate = k.EngateEm != null || (pipaJogador != null && pipaJogador.EngateEm == k) || combate.Cruzada(k);
                if (doCorte || engate || (!e.parada && (k.position - olho).sqrMagnitude < r2)) combatentes.Add(k);
            }
            // quem está engatado leva junto a pipa em que está preso (o par continua sendo calculado)
            for (int i = 0, n = combatentes.Count; i < n; i++) { var em = combatentes[i] != null ? combatentes[i].EngateEm : null; if (em != null && !combatentes.Contains(em)) combatentes.Add(em); }
            // 07/12/2026 (item 18, desempenho): era ToArray() a cada passo (lixo 60×/s); agora o vetor só muda quando muda a quantidade
            if (combatentesArr.Length != combatentes.Count) combatentesArr = new Pipa[combatentes.Count];
            combatentes.CopyTo(combatentesArr);
            return combatentesArr;
        }
        readonly List<Pipa> combatentes = new List<Pipa>();
        Pipa[] combatentesArr = new Pipa[0];

        string Dono(Pipa kite)
        {
            if (kite == pipaJogador) return "você";
            foreach (var e in praca_) if (e.kite == kite) return e.nome;
            return "morador";
        }

        void RecolherPipasCortadas()
        {
            foreach (var e in praca_)
                if (!e.correndo && !e.kite.Embolada && (e.kite.state == EstadoPipa.Cortada || e.kite.state == EstadoPipa.Perdida)) CorrerAtras(e);   // embolada na linha do jogador: não corre (item 9)
        }

        void PassoLivre(float dt)
        {
            foreach (var ev in combate.Update(dt, PipasEmCombate()))
            {
                if (!ev.corte || ev.loser == null) continue;
                // 29/10/2026 (item 9): "plim" no corte; a cortada fica embolada pela rabiola na linha de quem ganhou o Rélo
                bool comJogador = ev.loser == pipaJogador || ev.winner == pipaJogador;
                if (comJogador) PipaVerse.Audio.SomPlim.Tocar();
                else if (Vector3.Distance(jogador.Posicao, ev.loser.position) < 90f) PipaVerse.Audio.SomPlim.Tocar(ev.loser.position);
                if (ev.loser == pipaJogador)
                {
                    hud.Toast($"{Dono(ev.winner)} cortou sua pipa! Vá buscar.", "ruim", 2.4f);
                    // na linha do moleque ela embola uns segundos e se solta (cai para o jogador buscar, como sempre): NPC não captura
                    ev.loser.Embolar(ev.winner, ev.fracaoVencedor, SOLTA_DO_MOLEQUE);
                }
                else if (ev.winner == pipaJogador)
                {
                    aoJogadorCortar?.Invoke();
                    hud.Toast($"Você cortou a pipa de {Dono(ev.loser)}! {Jogo.TextoRecompensaCorte}. Recolha a linha para aparar.", "bom", 3f);
                    jogador.personagem?.Tocar("comemorar");
                    ev.loser.Embolar(ev.winner, ev.fracaoVencedor);   // fica na linha do jogador até ele recolher (aparar)
                }
                // 11/11/2026 (tarefa 4): corte entre a molecada perto do jogador também é avisado (como no corte roteirizado)
                if (ev.winner != pipaJogador) { var ganhou = praca_.Find(x => x.kite == ev.winner); if (ganhou != null && !ganhou.correndo) ganhou.p.Tocar("comemorar", 0.2f); }   // 09/12/2026
                if (!comJogador && Vector3.Distance(jogador.Posicao, ev.loser.position) < 70f)
                    hud.Toast($"{Primeira(Dono(ev.winner))} cortou a pipa de {Dono(ev.loser)}!", "bom", 2.6f);
            }
            RecolherPipasCortadas();
        }

        public bool EmContato(Pipa k) => combate.EmContato(k);

        /// <summary>18/10/2026 (missão 2.5): durante o amistoso com o Bruninho a molecada da praça não corta ninguém.</summary>
        public void MolecadaCorta(bool v) { foreach (var e in praca_) e.kite.canCutLines = v && (e.grupo == 0 || AjustesCorteLinha.Atual.criancasCortam); }

        /// <summary>Passo fixo: pipas dos empinadores, cortes entre eles e o combate com a pipa do jogador.</summary>
        public void PassoFixo(float dt)
        {
            if (fase == Fase.Inativa) return;
            // 17/10/2026 (desempenho, placa de 2 GB): pipa a mais de 150 m do jogador (100 m em PC fraco) é calculada 1 passo a cada 3,
            // com o tempo somado — de longe o movimento é o mesmo; perto, todo passo
            // 20/10/2026 (60 fps, PC de 2 GB): o cálculo das pipas era ~8 ms do quadro. Escalonado por distância ao jogador (como nos
            // jogos de mundo aberto): até 50 m todo passo, até 120 m 1 em 2, até 250 m 1 em 4, além 1 em 8 (tempo somado). Quem caça
            // ou corre atrás de pipa é calculado sempre.
            float esc = MenuInicial.MaquinaFraca ? 0.7f : 1f;
            if (camPassos == null) camPassos = Camera.main;
            var olho = jogador.Posicao;
            RecolherEmpinadores(dt);                                 // t15: à noite a molecada vai para casa
            combate.ParProgramado = ParPermitido;                    // 09/12/2026: disputas dos cérebros cruzam fora do limite
            JuntarVizinhos(); CoordenarTurmas();
            PM_Pipas.Begin();
            foreach (var e in praca_)
            {
                bool cacando = corte != null && !corte.feito && corte.cortador == e;
                e.acumulado += dt;
                float d2 = Mathf.Min((e.kite.position - olho).sqrMagnitude, (e.go.transform.position - olho).sqrMagnitude);
                bool vitimaAgora = corte != null && !corte.feito && corte.vitima == e;
                e.parada = false;
                // 18/11/2026 (T1): longe da vista a pipa não existe no mundo (nem física, nem IA, nem desenho): CuidarDescarga
                if (CuidarDescarga(e, cacando || vitimaAgora)) { e.acumulado = 0f; e.parada = true; continue; }
                // 01/12/2026 (bug 12): no máximo 1 passo em 4 (15/s): com 1 em 8 (7,5/s) além de 250 m a pipa e a rabiola andavam aos
                // trancos. Fora da tela, além de PARADA_FORA_DA_TELA, a pipa continua parada (abaixo): só as que se veem custam
                int cada = cacando || e.correndo ? 1 : d2 < 50f * 50f * esc * esc ? 1 : d2 < 120f * 120f * esc * esc ? 2 : 4;
                // 04/11/2026 (medido: as 120 pipas eram 9,7 ms do quadro no editor, 80% do Jogo.Update): fora da tela e a mais de
                // PARADA_FORA_DA_TELA m a pipa não é calculada — fica onde está e volta a andar ao entrar na tela (no máximo
                // ACUMULADO_MAX do tempo parado é dado de uma vez). Quem caça, é a vítima ou corre atrás de pipa segue sempre.
                if (PararForaDaTela && !cacando && !vitimaAgora && !e.correndo && !e.bot.Desenroscando && camPassos != null && d2 > EspacoPipas.PARADA_FORA_DA_TELA * EspacoPipas.PARADA_FORA_DA_TELA)
                {
                    // 11/12/2026 (item 14): pipa guardada fica em (0,0,0) — fora da tela para sempre, ela nunca relançava longe do
                    // jogador (no gramado do Parque Solto só a mais perto subia); guardada, vale o posto da criança
                    var vp = camPassos.WorldToViewportPoint(e.kite.InWorld ? e.kite.position : e.posto + Vector3.up * 20f);
                    if (vp.z < 0f || vp.x < -0.2f || vp.x > 1.2f || vp.y < -0.2f || vp.y > 1.3f) { e.acumulado = Mathf.Min(e.acumulado, EspacoPipas.ACUMULADO_MAX); e.parada = true; continue; }
                }
                if (cada > 1 && (++e.passo % cada) != 0) continue;
                // 03/11/2026: o tempo somado é dado todo, em pedaços de até PASSO_MAX (antes cortado em 0,1 s: a pipa de longe
                // andava em câmera lenta e parecia travada); acima de ACUMULADO_MAX (travada do jogo) o resto é descartado
                float resto = Mathf.Min(e.acumulado, EspacoPipas.ACUMULADO_MAX);
                e.acumulado = 0f;
                bool vitima = corte != null && !corte.feito && corte.vitima == e;
                // 11/11/2026 (tarefa 4b): no cruzamento a criança serra (o Rival puxa com contact) com a chance da config, sorteada
                // uma vez por cruzamento: nem sempre ganha, nem sempre perde
                bool emc = combate.EmContato(e.kite) || combateCorte.EmContato(e.kite);
                // 07/12/2026 (reformulação, item 5: nada sorteado): no contato a criança sempre puxa, no ritmo fixo dela (Pipa.frequenciaPuxoes)
                if (emc && !e.emCruz) e.serra = true;
                e.emCruz = emc;
                e.bot.contact = emc && e.serra;
                while (resto > 1e-5f)
                {
                    float h = Mathf.Min(resto, EspacoPipas.PASSO_MAX);
                    resto -= h;
                    if (!e.correndo && e.etapaCasa == 0)                      // indo para casa o Rival não relança
                    {
                        e.bot.aggression = cacando ? 1f : 0f;
                        // 09/12/2026: o cérebro decide antes (fora do corte agendado, que é das turmas sem cérebro)
                        if (e.cerebro != null && !cacando && !vitima) e.cerebro.Passo(h, e.bot, vento, vizinhosTurma[e.grupo]);
                        e.bot.Update(h, cacando ? corte.vitima.kite : null);
                        // a vítima que se defende dá linha quando a pipa do cortador chega (a pipa dela foge para longe)
                        if (vitima && corte.defende && corte.cortador.kite.Active
                            && (corte.cortador.kite.position - e.kite.position).sqrMagnitude < EspacoPipas.DEFESA_DIST * EspacoPipas.DEFESA_DIST
                            && e.kite.lineLength < e.kite.maxLine - 1f)
                        { e.bot.controls.release = true; e.bot.controls.pull = false; }
                    }
                    // 20/10/2026: sem o Rival neste passo (recolhendo para ir para casa), a linha continua presa ao punho/manivela de agora,
                    // como a do jogador (Jogador.PosicaoMao a cada passo) — antes ficava no ponto do último passo do Rival
                    else if (e.kite.Active && e.p != null && e.p.PosicaoMaoDireita(out var maoAgora)) e.bot.hand = maoAgora;
                    e.kite.Update(h, e.bot.hand, e.bot.controls);
                }
            }
            PM_Pipas.End();
            PM_Corte.Begin(); PassoCorte(dt); PM_Corte.End();
            PM_Livre.Begin(); PassoLivre(dt); PM_Livre.End();
        }
        /// <summary>Teste de desempenho: falso = toda pipa calculada mesmo fora da tela (como antes de 04/11/2026).</summary>
        public static bool PararForaDaTela = true;

        // ------------------------------------------------------------ 18/11/2026 (T1): pipas longe descarregadas
        // Eduardo: "Olha o tanto de pipa carregando do outro lado da cidade, isso vai pesar o jogo" / "está aparecendo as pipas lá do
        // outro lado da cidade… vai sobrecarregar". Antes, as ~120 pipas da molecada (Praça do Vento, Pracinha da Vila, Arena, Laje
        // Nova e soltos) ficavam no mundo a cidade inteira: o corpo saía longe (MalhaSobDemanda), mas a linha (largura mínima de
        // 1,2 px na tela, Pipa.LINHA_PX) era desenhada a qualquer distância — o leque de linhas do outro lado no vídeo dele.
        // Agora cada pipa só existe perto da vista: distância da câmera (ou do jogador, a menor) até a LINHA dela (da mão à pipa).
        //  - até PipasRaioEntra = anel médio do cenário (StreamingSetores.Medio: 110/150/170 m) + FOLGA_PIPAS: carregada;
        //  - além de PipasRaioEntra + HISTERESE_PIPAS: descarregada (Pipa.Descarregar: corpo devolvido, linha/rabiola/cauda fora do
        //    desenho, sem física, IA nem combate); entre os dois fica como está (não fica pisca-pisca na borda);
        //  - sem pipocar: a linha nasce invisível na borda e engrossa até a largura normal nos FAIXA_LINHA_PIPAS m seguintes; o corpo
        //    monta já a ≥ PipasRaioEntra m (a 1,3 m de pipa dá ~6 px na tela a 200 m).
        // Quem está num corte, é vítima, corre atrás da pipa, está engatado/embolado ou cruzado nunca é descarregado.
        // 26/11/2026 (t03_pipas_setor): o RAIO acima foi trocado pelo SETOR (CuidarDescarga, abaixo). PipasRaioEntra, FOLGA_PIPAS e
        // FAIXA_LINHA_PIPAS ficam só para quem mede; HISTERESE_PIPAS não decide mais nada.
        /// <summary>18/11/2026 (T1): falso = como antes (toda pipa no mundo a cidade inteira) — só para a medição antes/depois.</summary>
        public static bool DescarregarLonge = true;
        /// <summary>18/11/2026 (T1): folga (m) além do anel médio do cenário até onde a pipa existe.</summary>
        public const float FOLGA_PIPAS = 30f;
        /// <summary>18/11/2026 (T1): a pipa só sai quando passa disto (m) além do raio em que entra.</summary>
        public const float HISTERESE_PIPAS = 30f;
        /// <summary>18/11/2026 (T1): faixa (m) da borda para dentro em que a linha vai de invisível à largura normal.</summary>
        public const float FAIXA_LINHA_PIPAS = 40f;
        /// <summary>18/11/2026 (T1): de quantos em quantos passos fixos a distância de cada pipa à vista é medida de novo.</summary>
        const int PASSOS_DESCARGA = 8;
        /// <summary>18/11/2026 (T1): até esta distância (m, da vista até a linha) a pipa de NPC existe.</summary>
        public static float PipasRaioEntra => Mundo.StreamingSetores.Medio + FOLGA_PIPAS;

        /// <summary>Distância (m) da câmera ou do jogador (a menor) até a linha da criança (da mão do posto até a pipa).</summary>
        float DistanciaVista(Empinador e)
        {
            var mao = e.posto + Vector3.up * 1.3f;
            var ponta = e.kite.InWorld ? e.kite.position : mao;
            float d = jogador != null ? EspacoPipas.DistPontoSeg(jogador.Posicao, mao, ponta) : float.MaxValue;
            if (camPassos != null) d = Mathf.Min(d, EspacoPipas.DistPontoSeg(camPassos.transform.position, mao, ponta));
            return d;
        }

        // ------------------------------------------------------------ 26/11/2026 (t03_pipas_setor): pipa só no setor dela
        // Eduardo: "Tem pipa do outro lado da cidade carregando no mapa todo, não pode acontecer isso. As pipas só carregam nos seus
        // setores; a cidade é dividida por setores e as pipas de cada setor só carregam nos próprios setores."
        // Causa: a regra de 18/11 (T1, acima) era um RAIO inventado, não o setor — PipasRaioEntra = anel médio (110/150/170 m) + 30 m,
        // e só saía a +30 m disso (até 230 m), medido da câmera até QUALQUER ponto da linha (a linha de 40 m de quem empina no
        // bairro vizinho entra no raio). Com as turmas da Pracinha da Vila (−26; −26), Laje Nova (−33; 233), Arena (371; 49) e os
        // soltos, o céu da Vila ficava com as pipas e linhas dos outros bairros. Agora a pipa pertence à célula do posto do dono e só
        // existe enquanto ESSA célula está com o anel perto carregado (StreamingSetores.SetorPertoCarregado: o estado real da cena
        // perto; sem cena de setor, a mesma regra do anel perto). Célula saiu = pipa, linha, rabiola e cauda fora do mundo.
        /// <summary>26/11/2026 (t03_pipas_setor): segundos em que a linha vai de invisível à largura normal ao voltar ao mundo.</summary>
        public const float ENTRADA_LINHA_S = 1f;

        /// <summary>26/11/2026 (t03_pipas_setor): carrega/descarrega a pipa pelo setor do posto do dono (não pela distância).
        /// Devolve verdadeiro se ela está descarregada neste passo (não é calculada).</summary>
        bool CuidarDescarga(Empinador e, bool emCorte)
        {
            var k = e.kite;
            if (!DescarregarLonge) { if (k.Descarregada) k.Descarregar(false); k.LinhaPx = Pipa.LINHA_PX; return false; }
            // o setor muda pouco entre passos: conferido a cada PASSOS_DESCARGA (0,16 s; a cena perto fica SEGURA_S = 4 s depois de
            // sair da regra); corte e perseguição são vistos na hora
            if (--e.passoDescarga > 0 && !emCorte && !e.correndo) return k.Descarregada;
            e.passoDescarga = PASSOS_DESCARGA;
            e.distVista = DistanciaVista(e);   // só medição
            // 29/11/2026 (i02, Eduardo: "a pipa dependendo da distância some da câmera"): o setor do posto conta como carregado também
            // pelo anel MÉDIO (à vista até 110–170 m), não só pelo perto (50–75 m): a pipa continua sendo do setor dela e não some mais
            // na frente da câmera deixando o rótulo de metros sozinho no céu
            bool noSetor = Mundo.StreamingSetores.SetorVistoCarregado(e.posto, ref e.setorEm);
            if (k.Descarregada)
            {
                if (!noSetor) return true;
                k.Descarregar(false); e.carregouEm = Time.time;
            }
            else if (!noSetor)
            {
                // já no mundo e em jogo com alguém (corte, perseguição, engatada/embolada/cruzada, pegando, tirando do fio): termina o
                // que começou e sai no primeiro passo livre — nunca some no meio do corte com a pipa do jogador
                bool emJogo = emCorte || e.correndo || e.pegandoDur > 0f || e.bot.Desenroscando || k.EngateEm != null || k.Embolada
                              || (pipaJogador != null && pipaJogador.EngateEm == k) || combate.Cruzada(k);
                if (!emJogo) { k.Descarregar(true); return true; }
            }
            k.LinhaPx = Pipa.LINHA_PX * Mathf.Max(0.02f, Mathf.Clamp01((Time.time - e.carregouEm) / ENTRADA_LINHA_S));
            return false;
        }

        /// <summary>18/11/2026 (T1): pipas da molecada no mundo agora e descarregadas (medição).</summary>
        public int PipasCarregadas => praca_.FindAll(e => !e.kite.Descarregada).Count;
        static readonly Unity.Profiling.ProfilerMarker PM_Pipas = new Unity.Profiling.ProfilerMarker("PV.Missao.Pipas"),
            PM_Corte = new Unity.Profiling.ProfilerMarker("PV.Missao.Corte"), PM_Livre = new Unity.Profiling.ProfilerMarker("PV.Missao.Combate");

        // ------------------------------------------------------------ volta para casa à noite (t15, 12/11/2026)
        // (26/11/2026, T14: a chuva saiu do jogo — esta máquina era da chuva e ficou só a saída da noite)

        /// <summary>
        /// 12/11/2026 (t15, Eduardo: "ficou de noite, essa galera tem que ir pra casa, ficar um ou dois só"): RecolherNoite diz
        /// quem vai (1–2 ficam por lugar) pela hora do jogo. Quem vai recolhe a pipa no seu tempo (1–21 s), anda até a porta de
        /// casa e entra; sem caminho, fica parado e some quando sai da vista. De manhã: quem sumiu volta ao posto FORA DA VISTA;
        /// quem ainda andava volta andando; os dois soltam a pipa de novo (o Rival relança sozinho).
        /// </summary>
        void RecolherEmpinadores(float dt)
        {
            foreach (var e in praca_)
            {
                if (e.go == null) continue;
                bool noite = RecolherNoite.VaiParaCasa(e.go, e.posto, e.grupo);
                bool recolher = noite, seco = !noite;
                switch (e.etapaCasa)
                {
                    case 0:
                        if (!recolher || e.correndo || e.pegandoDur > 0f) { e.esperaCasa = 0f; break; }
                        if (e.esperaCasa <= 0f) e.esperaCasa = Time.time + 1f + RecolherNoite.Sorteio(e.go.GetInstanceID(), 31) * 20f;
                        if (Time.time < e.esperaCasa) break;
                        e.etapaCasa = 1;
                        e.bot.controls.pull = false; e.bot.controls.release = false; e.bot.controls.baixar = false; e.bot.controls.steer = 0f;
                        if (e.kite.Active) e.kite.Recolher();
                        break;
                    case 1:                                              // a linha vem enrolando (kite.Update no laço) até a pipa chegar na mão
                        if (seco) { e.etapaCasa = 0; e.esperaCasa = 0f; break; }   // parou antes: o Rival segue (ou relança)
                        if (e.kite.state == EstadoPipa.Perdida && GTA4.VistaCamera.Escondido(e.kite.position, 25f)) e.kite.Pegar();
                        if (e.kite.Active && Time.time > e.esperaCasa + 30f && GTA4.VistaCamera.Escondido(e.kite.position, 25f)) e.kite.Guardar();
                        if (e.kite.Active || e.kite.state == EstadoPipa.Cortada) break;
                        e.movel.travaAnim = false; e.movel.animParado = "idle_peso";
                        Vector3 porta = default;                         // t15: vai andando até a porta de casa e entra
                        e.indoPraCasa = e.movel.agente != null && e.movel.agente.enabled && e.movel.agente.isOnNavMesh && RecolherNoite.Porta(e.go.transform.position, out porta);
                        if (e.indoPraCasa) { var ec = e; e.movel.Ir(porta, RecolherNoite.VelocidadeAndar, () => { ec.go.SetActive(false); ec.etapaCasa = 3; }); }
                        else e.p.Tocar("idle_peso", 0.3f);
                        e.etapaCasa = 2;
                        break;
                    case 2:
                        if (seco)
                        {
                            if (e.indoPraCasa && e.movel.agente != null && e.movel.agente.enabled && e.movel.agente.isOnNavMesh)
                            {
                                var ee = e; e.etapaCasa = 4;
                                e.movel.Ir(e.posto, 2.2f, () => RetomarEmpinador(ee));
                            }
                            else RetomarEmpinador(e);
                        }
                        else if (GTA4.VistaCamera.Escondido(e.go.transform.position, 25f)) { e.go.SetActive(false); e.etapaCasa = 3; }
                        break;
                    case 3:
                        if (seco && GTA4.VistaCamera.Escondido(e.posto, 25f))
                        {
                            e.go.SetActive(true);
                            if (e.movel.agente != null && e.movel.agente.enabled) { e.movel.agente.Warp(e.posto); e.movel.Parar(); }
                            else e.go.transform.position = e.posto;
                            RetomarEmpinador(e);
                        }
                        break;
                    case 4:                                              // voltando ao posto (RetomarEmpinador ao chegar)
                        if (!e.movel.Andando) RetomarEmpinador(e);
                        break;
                }
            }
        }

        /// <summary>
        /// 03/11/2026 (Eduardo: "os NPCs que empinam estão todos parados; eles precisam andar enquanto empinam"): com a pipa no ar,
        /// cada criança perto do jogador dá uns passos em volta do posto (até EspacoPipas.PASSEIO_RAIO), devagar, pelo NavMesh
        /// (NavMesh.Raycast: o caminho reto não passa por parede/obstáculo), longe dos vizinhos (PASSEIO_DIST_VIZINHO), e para de
        /// novo virada para a pipa. Pernas da caminhada + braços de empinar: EmpinarComoJogador. A pipa fica no lugar planejado.
        /// Quem caça, é a vítima, corre atrás de pipa, está indo para casa ou pegando a pipa não passeia.
        /// </summary>
        void PassearEmpinadores()
        {
            var olho = jogador != null ? jogador.Posicao : Vector3.zero;
            float alc2 = EspacoPipas.PASSEIO_ALCANCE_JOGADOR * EspacoPipas.PASSEIO_ALCANCE_JOGADOR;
            for (int i = 0; i < praca_.Count; i++)
            {
                var e = praca_[i];
                if (e.go == null || e.movel == null || e.movel.agente == null) continue;
                bool emCorte = corte != null && !corte.feito && (corte.cortador == e || corte.vitima == e);
                bool pode = !e.correndo && !e.voltando && e.etapaCasa == 0 && e.pegandoDur <= 0f && !emCorte
                            && e.kite.state == EstadoPipa.Voando && e.kite.lineLength > 20f && e.go.activeInHierarchy
                            && e.movel.agente.enabled && e.movel.agente.isOnNavMesh;
                if (e.passeando)
                {
                    // parou de poder (corte, pipa caiu...): para; quem assume (CorrerAtras, ida para casa) dá o próximo Ir
                    if (!pode && !e.correndo && e.etapaCasa == 0) e.movel.Parar();
                    // 07/12/2026 (npcs5): chegou ao fim da ida -> volta ao posto, na mesma velocidade natural
                    if (pode && !e.movel.Andando && e.passeioIda)
                    {
                        e.passeioIda = false;
                        if ((e.posto - e.go.transform.position).sqrMagnitude > 0.36f)
                        { e.movel.Ir(e.posto, EspacoPipas.VelocidadeNaturalAndar(e.movel.personagem)); e.bot.andando = true; continue; }
                    }
                    if (!pode || !e.movel.Andando) { e.passeando = false; e.passeioIda = false; e.bot.andando = false; DevolverDesvio(e); }
                    else e.bot.andando = true;
                    continue;
                }
                e.bot.andando = false;
                if (!pode) { e.proximoPasseio = -1f; continue; }
                if (e.proximoPasseio < 0f) { e.proximoPasseio = Time.time + Random.Range(EspacoPipas.PASSEIO_LONGO_ESPERA_MIN, EspacoPipas.PASSEIO_LONGO_ESPERA_MAX); continue; }
                if (Time.time < e.proximoPasseio) continue;
                e.proximoPasseio = Time.time + Random.Range(EspacoPipas.PASSEIO_LONGO_ESPERA_MIN, EspacoPipas.PASSEIO_LONGO_ESPERA_MAX);
                var aqui = e.go.transform.position;
                if ((aqui - olho).sqrMagnitude > alc2) continue;          // longe do jogador: fica parado (ninguém vê)
                if (!AcharPasseio(e, i, aqui, out var destino)) continue;
                // 07/12/2026 (npcs5): ida de 2–4 m e volta, na velocidade natural do andar deste corpo (sem freada: PersonagemMovel.SEM_FREIO_ATE) e
                // sem o desvio entre agentes (ele freava a criança para 0,2–0,6 m/s; o caminho já foi conferido livre de vizinhos e obstáculos)
                e.passeando = true; e.passeioIda = true; e.bot.andando = true;
                e.desvioAntes = e.movel.agente.obstacleAvoidanceType;
                e.movel.agente.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.NoObstacleAvoidance;
                e.movel.Ir(destino, EspacoPipas.VelocidadeNaturalAndar(e.movel.personagem));
            }
        }

        /// <summary>07/12/2026 (npcs5): o desvio entre agentes volta ao que era antes do passeio.</summary>
        static void DevolverDesvio(Empinador e)
        {
            if (e.movel != null && e.movel.agente != null && e.movel.agente.obstacleAvoidanceType == UnityEngine.AI.ObstacleAvoidanceType.NoObstacleAvoidance
                && e.desvioAntes != UnityEngine.AI.ObstacleAvoidanceType.NoObstacleAvoidance)
                e.movel.agente.obstacleAvoidanceType = e.desvioAntes;
        }

        /// <summary>Ponto da ida do passeio: a PASSEIO_IDA_MIN…MAX m do posto, no NavMesh, com caminho reto livre (daqui até lá e de lá ao posto) e
        /// longe dos outros empinadores (no ponto e no meio dos dois trechos).</summary>
        bool AcharPasseio(Empinador e, int idx, Vector3 aqui, out Vector3 destino)
        {
            destino = aqui;
            float viz2 = EspacoPipas.PASSEIO_DIST_VIZINHO * EspacoPipas.PASSEIO_DIST_VIZINHO;
            for (int tent = 0; tent < 8; tent++)
            {
                float ang = Random.value * Mathf.PI * 2f, dist = Random.Range(EspacoPipas.PASSEIO_IDA_MIN, EspacoPipas.PASSEIO_IDA_MAX);
                var c = e.posto + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
                if ((c - aqui).sqrMagnitude < EspacoPipas.PASSEIO_IDA_MIN * EspacoPipas.PASSEIO_IDA_MIN) continue;   // ida curta: nunca passo de 0,4 m
                if (!NavMesh.SamplePosition(c, out var hit, 0.6f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - e.posto.y) > 0.5f) continue;   // nada de descer da laje nem subir no banco
                if (NavMesh.Raycast(aqui, hit.position, out _, NavMesh.AllAreas)) continue;   // parede, borda ou obstáculo no caminho
                if (NavMesh.Raycast(hit.position, e.posto, out _, NavMesh.AllAreas)) continue;   // a volta também reta e livre
                var meioIda = (aqui + hit.position) * 0.5f; var meioVolta = (hit.position + e.posto) * 0.5f;
                bool perto = false;
                for (int j = 0; j < praca_.Count && !perto; j++)
                {
                    if (j == idx || praca_[j].go == null) continue;
                    var o = praca_[j];
                    if ((o.posto - e.posto).sqrMagnitude > 400f) continue;
                    var op = o.go.transform.position;
                    foreach (var q in new[] { hit.position, meioIda, meioVolta })
                        if ((op - q).sqrMagnitude < viz2 || (o.posto - q).sqrMagnitude < viz2) { perto = true; break; }
                }
                if (perto) continue;
                // 23/11/2026 (P07): passeando, a linha sai de outra mão; o lugar no céu foi conferido só da mão do posto. A linha da
                // mão nova até a pipa tem que continuar livre de poste e fio (com 1,5 m de passeio ela encostava no fio e prendia)
                if (e.kite.Active && EspacoPipas.FioNoCaminho(hit.position + Vector3.up * 1.3f, e.kite.position, 0.6f)) continue;
                destino = hit.position;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------ 23/11/2026 (P07): a pipa voltou do fio
        /// <summary>Quantas crianças ficaram sem lugar livre depois de tirar a pipa do fio (não empinam; medição).</summary>
        public int SemCeuDepoisDoFio { get; private set; }

        /// <summary>
        /// 23/11/2026 (P07): a criança tirou a pipa do fio (Rival.PassoDesenroscar). Antes de soltar de novo, um lugar novo no céu
        /// (EspacoPipas.EscolherAosPoucos, aos poucos, com a folga das vizinhas) com a linha a pelo menos LONGE_DO_FIO_PRESO m do
        /// ponto em que prendeu e livre de prédio, árvore, poste e fio. Sem lugar assim ela não solta (fica olhando): nunca o laço
        /// de prender no mesmo fio.
        /// </summary>
        void ReplanejarLongeDoFio(Rival bot, Vector3 gancho)
        {
            int i = praca_.FindIndex(x => x.bot == bot);
            if (i < 0 || i >= pipasNoCeu.Count) return;
            bot.esperarCeu = true;
            if (isActiveAndEnabled) StartCoroutine(ReplanejarLongeDoFioAosPoucos(i, gancho));
        }

        System.Collections.IEnumerator ReplanejarLongeDoFioAosPoucos(int i, Vector3 gancho)
        {
            var b = praca_[i].bot;
            var aFavor = vento.DirecaoBase();
            var mao = pipasNoCeu[i].mao;
            // 23/11 (P07, 2ª): medido no Play, 2 de 7 ficavam sem lugar para sempre. Tenta com a linha a 10 m do fio em que prendeu,
            // depois 6 m, depois só céu livre (o mesmo critério do planejamento de sempre), de 15 em 15 s: ela sempre volta a empinar
            float[] longe = { EspacoPipas.LONGE_DO_FIO_PRESO, 6f, 0f };
            for (int tent = 0; tent < longe.Length; tent++)
            {
                var r = new EspacoPipas.Escolha { alcance = b.alcance, altura = b.altura, desvio = b.desvio };
                var it = EspacoPipas.EscolherAosPoucos(mao, aFavor, pipasNoCeu, 977 * (i + 1) + 31 * b.Enroscos + 7 * tent, r, i, MS_CEU_POR_QUADRO,
                    longe[tent] > 0f ? gancho : (Vector3?)null, longe[tent]);
                while (it.MoveNext()) yield return null;
                var lugar = EspacoPipas.Alvo(mao, aFavor, r.alcance, r.altura, r.desvio);
                bool livre = r.folga >= 0f && EspacoPipas.CeuLivre(mao, lugar) && (longe[tent] <= 0f || EspacoPipas.DistPontoCurva(gancho, mao, lugar) >= longe[tent]);
                if (livre)
                {
                    b.alcance = r.alcance; b.altura = r.altura; b.desvio = r.desvio; b.fase = EspacoPipas.FaseOnda(lugar, aFavor);
                    b.esperarCeu = false;
                    yield break;
                }
                SemCeuDepoisDoFio++;
                yield return new WaitForSeconds(15f);
            }
            b.esperarCeu = false;   // nada passou nem sem o fio: volta ao lugar de antes (o desvio do fio cuida do resto)
        }

        void RetomarEmpinador(Empinador e)
        {
            e.movel.animParado = "pipa_parado"; e.movel.travaAnim = true;
            e.etapaCasa = 0; e.esperaCasa = 0f; e.indoPraCasa = false;
            e.bot.AoCortar(false);                                       // relança na hora (o Rival vê a pipa guardada)
        }

        /// <summary>Quadro visual: quem corre atrás da pipa cortada e os cortes agendados.</summary>
        public void Atualizar(float dt)
        {
            AtualizarPerseguicoes(dt);
            PassearEmpinadores();
            VigiarLinhasNasParedes();   // 11/12/2026 (item 5)
            if (fase == Fase.Livre) AgendarCortes(dt);
            LogNoAr();
        }

        // ------------------------------------------------------------ 11/12/2026 (Eduardo, item 5: "nenhum NPC pode empinar de dentro
        // de um prédio, e nenhuma linha pode passar pela parede"): a cada quadro 4 empinadores (todos em ~1 s) têm a linha (mão → pipa)
        // conferida contra o cenário. Bateu em parede/prédio duas vezes seguidas: a pipa é recolhida e ganha um lugar novo no céu com a
        // linha a 10 m (depois 6 m, depois só céu livre) do ponto em que bateu — ReplanejarLongeDoFio, o mesmo do fio. Sem nenhum
        // lugar livre (criança dentro de prédio, colada em parede) ela fica sem soltar.
        int vigiaLinhaIdx;
        readonly Dictionary<Rival, int> linhaNaParede = new Dictionary<Rival, int>();
        /// <summary>Quantas vezes uma linha de empinador bateu em parede e a pipa foi replanejada (medição).</summary>
        public int LinhasReplanejadasNaParede { get; private set; }

        void VigiarLinhasNasParedes()
        {
            int n = Mathf.Min(praca_.Count, pipasNoCeu.Count);
            if (n == 0) return;
            for (int c = 0; c < 4 && c < n; c++)
            {
                int i = vigiaLinhaIdx = (vigiaLinhaIdx + 1) % n;
                var e = praca_[i];
                if (e?.kite == null || e.bot == null || e.bot.esperarCeu || e.kite.state != EstadoPipa.Voando) continue;
                var mao = pipasNoCeu[i].mao; var k = e.kite.position; var d = k - mao; float L = d.magnitude;
                if (L < 4f) continue;
                var de = mao + d / L * 1.5f;   // o primeiro 1,5 m é o corpo/mão da própria criança
                bool bateu = Physics.Linecast(de, k - d / L * 1f, out var hit, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                linhaNaParede.TryGetValue(e.bot, out var vezes);
                vezes = bateu ? vezes + 1 : 0;
                linhaNaParede[e.bot] = vezes;
                if (vezes < 2) continue;
                linhaNaParede[e.bot] = 0;
                LinhasReplanejadasNaParede++;
                ReplanejarLongeDoFio(e.bot, hit.point);
            }
        }

        /// <summary>06/12/2026 (item 4): grupo da Arena (lugares[1] do <see cref="GarantirBairrosEmpinando"/>: grupo = índice + 1).</summary>
        const int GRUPO_ARENA = 2;
        float logNoArEm;
        /// <summary>06/12/2026 (item 4, prova "poucas pipas", meta ≥ 20 de 26 na Arena): a cada 10 s, quantas pipas da turma da Arena
        /// estão no ar (voando ou recolhendo) e quantas de todas as turmas.</summary>
        void LogNoAr()
        {
            if (Time.unscaledTime - logNoArEm < 10f || praca_.Count == 0) return;
            logNoArEm = Time.unscaledTime;
            int arN = 0, arAr = 0, todasAr = 0, cortadas = 0, chao = 0;
            foreach (var e in praca_)
            {
                if (e?.kite == null) continue;
                bool noAr = e.kite.state == EstadoPipa.Voando || e.kite.state == EstadoPipa.Recolhendo;
                if (noAr) todasAr++;
                if (e.kite.state == EstadoPipa.Cortada) cortadas++;
                if (e.kite.state == EstadoPipa.Perdida) chao++;
                if (e.grupo != GRUPO_ARENA) continue;
                arN++; if (noAr) arAr++;
            }
            Debug.Log($"[Missao] no ar={arAr}/{arN} (Arena) todas={todasAr}/{praca_.Count} cortadas={cortadas} no chão={chao} cruzadas={combate.Cruzamentos} cortes={combate.Cortes} passagensAbaixoMin={combate.PassagensAbaixoMin}");
        }
    }
}
