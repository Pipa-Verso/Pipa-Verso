using System.Collections.Generic;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Missão introdutória da demo: chegada → Digo dá boas-vindas e convida →
    /// travessia da cidade com tutorial de movimento → evento na Praça do Vento
    /// (moradores empinando, o Digo corta uma pipa, o menino corre atrás dela
    /// e o cachorro atrás dele) → tutorial de pipa → disputa com o Digo →
    /// recuperar a pipa → conclusão → exploração livre.
    /// </summary>
    public class Missao : MonoBehaviour
    {
        /// <summary>Instante (s) em que a mão chega no objeto na animação "pegar_chao" (captura CMU 26_09 ajustada no Blender).</summary>
        const float T_PEGA = 2.03f;
        // (a ordem importa: a pipa só fica liberada a partir de TutorialPipa — JogoDemo.PipaLiberada)
        public enum Fase { Inativa, Chegada, Convite, IrArena, EsperaDigoArena, FalaEstatua, IrCentro, TutorialPlanar, IrLajeNova, FalaLajeNova, BuscarCarretel, IrParque, FalaParque, BuscarRabiola, IrPracaVento, FalaPraca, Travessia, Evento, EsperaFalar, TutorialPipa, Disputa, CortarMorador, Recuperar, Conclusao, Livre }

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
        public Vector3 spawn, praca, pontoDigo;
        public System.Action aoConcluir;
        /// <summary>O jogador está montado na bike (o Jogo preenche).</summary>
        public System.Func<bool> naBike;
        /// <summary>O jogador está planando com a pipa (o Jogo preenche).</summary>
        public System.Func<bool> planando;
        /// <summary>Ponto embaixo da estátua do Digo, na plataforma da Arena (missão 1), medido na cena.</summary>
        public Vector3 pontoEstatua;
        /// <summary>Distância (m) à frente da estátua onde o jogador espera: fora do pedestal, na plataforma.</summary>
        const float FRENTE_ESTATUA = 12f, RAIO_CHEGOU = 7f, ESPERA_DIGO = 4f;
        int dicaArena;
        float tDicaArena;

        class Empinador
        {
            public GameObject go;
            public Personagem p;
            public PersonagemMovel movel;
            public Pipa kite;
            public Rival bot;
            public Vector3 posto;
            public string nome;
            /// <summary>0 = Praça do Vento (onde o Digo corta); 1+ = Vila, Arena e Laje Nova.</summary>
            public int grupo;
            public bool correndo, voltando;
            public float perseguindo, repath;
            /// <summary>Tempo restante da animação de pegar a pipa do chão (0 = não está pegando).</summary>
            public float pegando, pegandoDur;
            /// <summary>Tempo somado enquanto a pipa está longe e pula passos (17/10, desempenho com ~130 pipas).</summary>
            public float acumulado; public int passo;
            /// <summary>Mão direita no instante da pega (espaço do NPC), medida uma vez na animação dele.</summary>
            public Vector3? maoPegar;
            /// <summary>Ponto (pés) de onde a mão alcança a pipa caída, fixado na primeira vez que ela fica perto.</summary>
            public Vector3? pontoPegar; public Vector3 frentePegar;
            /// <summary>Chuva etapa 4: 0 empinando, 1 recolhendo a pipa, 2 no abrigo (ou parado esperando sair da vista),
            /// 3 sumido (fora da vista), 4 voltando ao posto.</summary>
            public int chuva; public float chuvaEspera; public bool chuvaAbrigo;
        }

        readonly List<Empinador> praca_ = new List<Empinador>();
        readonly CombateLinha combate = new CombateLinha();
        Pipa digoKite;
        Rival digoRival;
        Cachorro cachorro;
        Empinador vitima;
        Interativo falarDigo;
        // 09/10 (Eduardo): "tem que ser possível falar com o Digo sempre… pra ele repetir o que tem que fazer"
        Dialogo.Fala[] repetirDigo;
        Interativo papoDigo;
        float t, avisoT;
        int passoTutorial;
        float gateT;
        bool pracaMontada;
        // tutorial de movimento
        int dicaMov;
        float distAndada, tCorrendo, camGirou;
        Vector3 ultimaPos;
        bool pulou, abriuMapa;
        // voz gravada do Digo
        VozDigo voz;
        bool saudou, chamouTutorial;
        static readonly string[] Criancas = { "Léo", "Bia", "Kauã", "Nina", "Rafa", "Duda", "Théo", "Lara", "Davi", "Malu" };

        public bool ControlaDigo => fase != Fase.Inativa && fase != Fase.Livre;

        VozDigo Voz()
        {
            if (voz == null && digoP != null) voz = VozDigo.Em(digoP.gameObject);
            return voz;
        }

        public void Iniciar()
        {
            fase = Fase.Chegada;
            t = 0f;
            saudou = chamouTutorial = false;
            jogador.Teleportar(spawn);
            // 13/10/2026 (Eduardo): a molecada já empina desde o início do jogo (Praça do Vento, Pracinha da Vila, Arena e Laje Nova),
            // sem precisar fazer ou pular o tutorial
            GarantirPracaViva();
            GarantirBairrosEmpinando();
            // o Digo vem ao encontro: começa uns metros à frente (norte) do jogador
            digo.Configurar();
            digo.agente.Warp(spawn + new Vector3(0, 0, -9f));
            digo.OlharPara(spawn);
            hud.Objetivo("Bem-vindo a Reelo City");
            digo.Ir(spawn + new Vector3(0.6f, 0, -2.2f), 2.0f, () =>
            {
                digo.OlharPara(jogador.Posicao);
                digo.travaAnim = true;
                digoP.Tocar("acenar", 0.2f);
                // o texto abre com a saudação gravada que tocou (cagonete / cara de linguiça); nunca "E aí, Pipeiro"
                var v = Voz();
                int qual = v != null ? v.Saudacao() : 0;
                saudou = true;
                fase = Fase.Convite;
                t = 0f;
                // 13/10/2026 (Eduardo): as missões são opcionais — no fim da explicação o Digo PERGUNTA se o jogador quer fazer o
                // tutorial ou pular (antes era um aviso "P pular", que ninguém lia)
                FalarDigo(() => dialogo.Perguntar("Digo", "E aí, bora fazer o tutorial comigo ou tu já manja e quer pular direto pra empinar?",
                        "Bora fazer o tutorial", ComecarIrArena, "Pular o tutorial", PularMissoes),
                    Dialogo.F("Digo", $"{VozDigo.TextoSaudacao[qual]} Chegou agora em Reelo City? Eu sou o Digo, o cara das pipas por aqui."),
                    Dialogo.F("Digo", "Tenho umas paradas pra te mostrar pela cidade. Pega aquela BMX vermelha ali e vai até a Arena."),
                    Dialogo.F("Digo", "Me espera embaixo da minha estátua, não tem como errar. Marquei no teu GPS. Já já eu chego lá."));
            });
        }

        /// <summary>
        /// 15/10/2026 — fim do Prólogo (Bíblia Mestra): depois do reencontro e da corrida, o Digo pergunta se o jogador quer o
        /// tutorial ou sair explorando (tutorial único e opcional). Por enquanto o tutorial é o roteiro da demo; ele sai quando
        /// o Capítulo 1 estiver pronto.
        /// </summary>
        /// <summary>Começa a campanha (Capítulo 1) — ligado pelo Jogo ao MotorHistoria.</summary>
        public System.Action aoComecarCampanha;

        /// <summary>A demo sai do caminho: o Digo e a pipa ficam livres para a campanha (sem mandar o Digo para a praça).</summary>
        public void SairDoConvite()
        {
            fase = Fase.Livre;
            // a molecada empinando na Pracinha da Vila e nos bairros (a campanha conversa com ela e lê o vento nas pipas dela)
            GarantirPracaViva();
            GarantirBairrosEmpinando();
            hud.Dica("");
            if (digo != null) digo.travaAnim = false;
        }

        public void PerguntarTutorialAposPrologo()
        {
            fase = Fase.Convite;
            t = 0f;
            saudou = true;
            chamouTutorial = false;
            GarantirPracaViva();
            GarantirBairrosEmpinando();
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
                digo.travaAnim = true;
            }
            if (digoP != null) digoP.Tocar(digoP.Tem("falar") ? "falar" : "idle_peso", 0.3f);
            hud.Objetivo("");
            // 15/10/2026: "Bora" começa o Capítulo 1 (ele ensina andar, conversar, interagir e recuperar pipa — o tutorial único da
            // Bíblia); "explorar" deixa o capítulo esperando na calçada da casa do Digo
            FalarDigo(() => dialogo.Perguntar("Digo", "Quer que eu te mostre as paradas de novo, ou tu prefere sair andando por aí?",
                    "Bora, me mostra", () => { SairDoConvite(); if (aoComecarCampanha != null) aoComecarCampanha(); else ComecarIrArena(); }, "Vou explorar sozinho", PularMissoes),
                Dialogo.F("Digo", "Tu tá estranho hoje, hein. Parece que esqueceu até o caminho da praça."));
        }

        /// <summary>
        /// 12/10/2026 (Eduardo: "missões opcionais; quem pular já tem tudo para empinar, na Vila, na Arena e na Laje Nova"): a intro conta
        /// como concluída (lojas e barbearia abertas, salvo), a pipa fica liberada em toda a cidade (fase Livre) e o Digo vai para a praça.
        /// </summary>
        void PularMissoes()
        {
            hud.Dica("");
            estado.introConcluida = true;
            estado.Salvar();
            FalarDigo(() =>
            {
                digo.travaAnim = false;
                IniciarLivre();
                hud.Toast("Pipa liberada! Aperte F para empinar.", "bom", 3f);
            },
                Dialogo.F("Digo", "Firmeza, então tu já manja! Tua pipa tá liberada: aperta F e solta ela aqui na Vila, na Arena ou na Laje Nova."),
                Dialogo.F("Digo", "Eu vou pra Praça do Vento. Quando quiser disputar, cola lá."));
        }

        // ------------------------------------------------------------ missão 1: bike até a estátua na Arena
        /// <summary>Ponto de espera: à frente da estátua (para o lado em que ela olha), no piso da plataforma.</summary>
        void MedirEstatua()
        {
            var e = GameObject.Find("Estatua_Digo");
            if (e == null) { Debug.LogWarning("[Missao] Estatua_Digo não encontrada na cena"); pontoEstatua = spawn; return; }
            var f = e.transform.forward; f.y = 0f; f.Normalize();
            var p = e.transform.position + f * FRENTE_ESTATUA;
            // o pivô fica no meio da estátua: a base é o ponto mais baixo das malhas
            float baseY = e.transform.position.y;
            foreach (var r in e.GetComponentsInChildren<Renderer>()) baseY = Mathf.Min(baseY, r.bounds.min.y);
            p.y = baseY;
            // raio de pouco acima da base: não bate no braço/pipa da estátua
            if (Physics.Raycast(new Vector3(p.x, baseY + 3f, p.z), Vector3.down, out var h, 8f)) p.y = h.point.y;
            pontoEstatua = p;
        }

        void ComecarIrArena()
        {
            fase = Fase.IrArena;
            t = 0f;
            digo.travaAnim = false;
            digo.animParado = "idle_peso";
            digoP.Tocar("idle_peso", 0.3f);
            MedirEstatua();
            hud.Objetivo("Pegue a bike e vá até a estátua do Digo, na Arena");
            gps.waypoints.Clear();
            gps.AlternarMundo(pontoEstatua.x, pontoEstatua.z);
            dicaArena = 0; tDicaArena = 0f;
            hud.Dica("Chegue perto da BMX vermelha e aperte E para montar");
        }

        void PassoIrArena(float dt)
        {
            t += dt;
            tDicaArena += dt;
            var p = jogador.Posicao;
            bool montado = naBike != null && naBike();
            // dicas: montar → mapa → some
            if (dicaArena == 0 && montado) { dicaArena = 1; tDicaArena = 0f; hud.Dica("M abre o mapa: o caminho até a estátua está marcado"); }
            else if (dicaArena == 1 && (entrada.acoes.mapToggle || tDicaArena > 15f)) { dicaArena = 2; hud.Dica(""); }
            // o Digo vai na frente por outro caminho: some quando o jogador se afasta (volta chegando de bike)
            if (digoP.gameObject.activeSelf && Vector3.Distance(p, digo.transform.position) > 40f) digoP.gameObject.SetActive(false);
            var d = pontoEstatua - p; d.y = 0f;
            if (d.magnitude < RAIO_CHEGOU && Mathf.Abs(pontoEstatua.y - p.y) < 2.5f) ComecarEsperaDigo();
        }

        void ComecarEsperaDigo()
        {
            fase = Fase.EsperaDigoArena;
            t = 0f;
            gps.Limpar();
            hud.Objetivo("Espere o Digo embaixo da estátua");
            hud.Dica("");
        }

        DigoNaBike digoNaBike;
        /// <summary>De onde o Digo vem pedalando (m antes de parar) e a que distância do lado do jogador ele para.</summary>
        const float DIGO_BIKE_DIST = 30f, DIGO_BIKE_LADO = 2.6f;

        void PassoEsperaDigo(float dt)
        {
            t += dt;
            if (t < ESPERA_DIGO || digoNaBike != null) return;
            // o Digo chega pedalando uma BMX (Eduardo, 06/10): para ao lado do jogador, desce e vem falar
            var p = jogador.Posicao;
            if (!CaminhoDeBike(p, out var inicio, out var parada)) { DigoChegouNaEstatua(null); return; }
            var bmx = GameObject.Find("BMX_Preta_mirante") ?? GameObject.Find("BMX_Lilas_campinho");
            digoNaBike = DigoNaBike.Comecar(inicio, parada, digoP, bmx, (pes, yaw) => DigoChegouNaEstatua(pes));
            if (digoNaBike == null) DigoChegouNaEstatua(null);
        }

        /// <summary>
        /// Caminho reto e plano para a bike chegar: a parada fica DIGO_BIKE_LADO ao lado do jogador; o início, DIGO_BIKE_DIST antes,
        /// na direção (das 12 testadas) em que o chão a cada 1 m fica na mesma altura (±0,15 m) e não há nada na altura do corpo.
        /// </summary>
        bool CaminhoDeBike(Vector3 jog, out Vector3 inicio, out Vector3 parada)
        {
            inicio = parada = jog;
            for (int lado = 0; lado < 2; lado++)
                for (int k = 0; k < 12; k++)
                {
                    var dir = Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward;          // direção em que a bike anda
                    var ladoV = Vector3.Cross(Vector3.up, dir) * (lado == 0 ? 1f : -1f);
                    var par = jog + ladoV * DIGO_BIKE_LADO;
                    if (!Physics.Raycast(par + Vector3.up * 2f, Vector3.down, out var hp, 4f)) continue;
                    float y0 = hp.point.y; bool ok = true;
                    for (float d = 0f; d <= DIGO_BIKE_DIST + 0.01f && ok; d += 1f)
                    {
                        var q = par - dir * d;
                        ok = Physics.Raycast(q + Vector3.up * 2f, Vector3.down, out var h, 4f) && Mathf.Abs(h.point.y - y0) < 0.15f
                             && !Physics.CheckCapsule(h.point + Vector3.up * 0.5f, h.point + Vector3.up * 1.6f, 0.45f, ~0, QueryTriggerInteraction.Ignore);
                    }
                    if (!ok) continue;
                    parada = new Vector3(par.x, y0, par.z); inicio = parada - dir * DIGO_BIKE_DIST;
                    return true;
                }
            return false;
        }

        /// <summary>
        /// O Digo chega e fala a missão 2. PENDENTE: a chegada pedalando (precisa do pedalar no esqueleto do digo2,
        /// feito no Blender e aprovado); por ora ele aparece ao lado do jogador.
        /// </summary>
        void DigoChegouNaEstatua(Vector3? pes)
        {
            fase = Fase.FalaEstatua;
            var p = jogador.Posicao;
            var paraEstatua = GameObject.Find("Estatua_Digo") is GameObject e ? e.transform.position - p : Vector3.forward;
            paraEstatua.y = 0f; paraEstatua = paraEstatua.sqrMagnitude > 1e-4f ? paraEstatua.normalized : Vector3.forward;
            var lado = Vector3.Cross(Vector3.up, paraEstatua);
            // de bike: ele fica onde o corpo terminou de descer (ao lado esquerdo da bike estacionada)
            var pos = pes ?? p + lado * 1.8f + paraEstatua * 0.6f;
            if (Physics.Raycast(pos + Vector3.up * 2f, Vector3.down, out var h, 6f)) pos.y = h.point.y;
            digoP.gameObject.SetActive(true);
            // fora do NavMesh da Vila: o agente fica desligado e o Digo é posto direto
            if (digo.agente != null) digo.agente.enabled = false;
            digo.transform.position = pos;
            digo.OlharPara(p);
            digo.travaAnim = true;
            digoP.Tocar("acenar", 0.2f);
            jogador.personagem?.Tocar("acenar");
            hud.Objetivo("");
            FalarDigo(ComecarIrCentro,
                Dialogo.F("Digo", "Chegou antes de mim, hein! Curtiu a estátua? Um dia vai ter uma tua aqui também."),
                Dialogo.F("Digo", "Agora é o seguinte: tem uma pipa presa lá no alto do Centro, em cima do prédio mais alto."),
                Dialogo.F("Digo", "Entra na torre, pega o elevador até o topo e resgata ela pra mim. Marquei no teu GPS."));
        }

        // ------------------------------------------------------------ missão 2: a pipa no alto da torre mais alta
        // 09/10/2026: as escadas de escalar do Centro saíram — sobe-se pelo ELEVADOR da Torre T3 (ElevadorTorre). A pipa fica no
        // mesmo lugar de antes no telhado (100 m); o GPS marca primeiro a porta de vidro da torre e depois a pipa.
        static readonly Vector3 PIPA_T3 = new Vector3(408.0f, 100.05f, 454.6f);
        static readonly Vector3 ENTRADA_T3 = new Vector3(413.9f, 0.15f, 480.6f);
        GameObject pipaPresa;
        Interativo pegarPipaPresa;
        bool avisouTopo;

        void ComecarIrCentro()
        {
            fase = Fase.IrCentro;
            digo.travaAnim = false;
            digoP.Tocar("idle_peso", 0.3f);
            var p = PIPA_T3;
            if (Physics.Raycast(new Vector3(p.x, p.y + 5f, p.z), Vector3.down, out var h, 10f)) p.y = h.point.y;
            // a pipa caída no telhado, meio de lado, com a ponta enroscada para cima
            pipaPresa = new GameObject("PipaPresa_Missao2");
            var corpo = Pipa.ConstruirMalha(new Color(0.9f, 0.12f, 0.2f));
            corpo.transform.SetParent(pipaPresa.transform, false);
            pipaPresa.transform.position = p + Vector3.up * 0.12f;
            pipaPresa.transform.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward) * Quaternion.Euler(0f, 0f, 25f) * Quaternion.Euler(-70f, 0f, 0f);
            pegarPipaPresa = Interativos.Criar("pipa_presa", p, "resgatar a pipa", 2.5f, ResgatouPipa);
            hud.Objetivo("Resgate a pipa no alto do prédio mais alto do Centro");
            hud.Dica("Entre pela porta de vidro da Torre T3, chame o elevador (E) e suba até o topo");
            gps.waypoints.Clear();
            gps.AlternarMundo(ENTRADA_T3.x, ENTRADA_T3.z);
            gps.AlternarMundo(p.x, p.z);
            avisouTopo = false;
        }

        void PassoIrCentro(float dt)
        {
            var p = jogador.Posicao;
            if (digoP.gameObject.activeSelf && Vector3.Distance(p, digo.transform.position) > 40f) digoP.gameObject.SetActive(false);
            // chegou lá em cima: a dica vira a do telhado
            if (!avisouTopo && pipaPresa != null && p.y > pipaPresa.transform.position.y - 5f)
            {
                avisouTopo = true;
                hud.Dica("Saia do elevador e vá até a pipa no telhado (E)");
            }
        }

        void ResgatouPipa()
        {
            if (fase != Fase.IrCentro) return;
            if (pipaPresa != null) Destroy(pipaPresa);
            if (pegarPipaPresa != null) Destroy(pegarPipaPresa.gameObject);
            gps.Limpar();
            jogador.personagem?.Tocar("comemorar");
            hud.Toast("Pipa resgatada!", "bom", 2.4f);
            ComecarTutorialPlanar();
        }

        // ------------------------------------------------------------ tutorial de planar (descer da torre)
        int passoPlanar;
        float tPlanar;

        void ComecarTutorialPlanar()
        {
            fase = Fase.TutorialPlanar;
            passoPlanar = 0; tPlanar = 0f;
            hud.Objetivo("Desça da torre planando com a pipa");
            hud.Dica("Suba no parapeito da beira do telhado e pule, ou dê um pulo duplo (Espaço duas vezes): a pipa abre sozinha e você plana");
        }

        void PassoTutorialPlanar(float dt)
        {
            bool voando = planando != null && planando();
            tPlanar += dt;
            if (passoPlanar == 0 && voando) { passoPlanar = 1; hud.Dica("W A S D guiam o voo. Sem tecla, você segue reto e vai descendo devagar"); }
            else if (passoPlanar == 1 && !voando && jogador.grounded)
            {
                // pousou: a pipa se guarda sozinha ao tocar o chão
                if (jogador.Posicao.y < 20f) { passoPlanar = 2; hud.Toast("Mandou bem! Ao tocar o chão a pipa se guarda sozinha", "bom", 3f); ComecarIrLajeNova(); }
                else { passoPlanar = 0; hud.Dica("Pousou num telhado: pule de novo (pulo duplo ou da borda) para continuar planando"); }
            }
        }

        // ------------------------------------------------------------ missão 3: Laje Nova → carretel no fundo do lago
        /// <summary>Onde o Digo espera: chão aberto da entrada da Laje Nova, vindo da Vila (medido: y 0,3).</summary>
        static readonly Vector3 DIGO_LAJE_NOVA = new Vector3(-33.5f, 0.3f, 233f);   // 07/10: Laje Nova +33 z (malha viária)
        /// <summary>Carretel no fundo do lago da cidade (fundo medido a −4,27; água em −0,2 → ~4 m).</summary>
        static readonly Vector2 CARRETEL_LAGO = new Vector2(-112f, -232f);
        const float PERTO_DIGO = 10f;
        GameObject carretelLago;
        Interativo pegarCarretel;

        /// <summary>Põe o Digo parado num ponto fora do NavMesh da Vila (agente desligado), olhando para um lado.</summary>
        void DigoEm(Vector3 p, Vector3 olhar)
        {
            digoP.gameObject.SetActive(true);
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 8f)) p.y = h.point.y;
            if (digo.agente != null && NavMesh.SamplePosition(p, out var nh, 2f, NavMesh.AllAreas)) { digo.agente.enabled = true; digo.agente.Warp(nh.position); }
            else { if (digo.agente != null) digo.agente.enabled = false; digo.transform.position = p; }
            digo.OlharPara(p + olhar);
            digo.travaAnim = false;
            digoP.Tocar("idle_peso", 0.3f);
        }

        void ComecarIrLajeNova()
        {
            fase = Fase.IrLajeNova;
            DigoEm(DIGO_LAJE_NOVA, Vector3.back);
            hud.Objetivo("Encontre o Digo na Laje Nova");
            hud.Dica("O Digo está marcado no GPS (M abre o mapa)");
            gps.waypoints.Clear();
            gps.AlternarMundo(DIGO_LAJE_NOVA.x, DIGO_LAJE_NOVA.z);
        }

        void PassoIrLajeNova()
        {
            if (dialogo.Ativo) return;
            var d = jogador.Posicao - digo.transform.position; d.y = 0f;
            if (d.magnitude > PERTO_DIGO) return;
            fase = Fase.FalaLajeNova;
            gps.Limpar();
            hud.Dica("");
            digo.OlharPara(jogador.Posicao);
            digo.travaAnim = true;
            digoP.Tocar("acenar", 0.2f);
            FalarDigo(ComecarBuscarCarretel,
                Dialogo.F("Digo", "Aí sim! Resgatou a pipa lá do alto da torre e ainda desceu planando. Tá ficando bom nisso."),
                Dialogo.F("Digo", "Agora me ajuda com outra: eu tava testando linha na beira do lago e o meu carretel escorregou da mão."),
                Dialogo.F("Digo", "Ele afundou no lago grande, lá depois da Vila. Marquei no teu GPS. Mergulha até o fundo e traz ele pra mim!"));
        }

        void ComecarBuscarCarretel()
        {
            fase = Fase.BuscarCarretel;
            digo.travaAnim = false;
            digoP.Tocar("idle_peso", 0.3f);
            var p = new Vector3(CARRETEL_LAGO.x, -4.27f, CARRETEL_LAGO.y);
            // fundo do lago: o ponto mais baixo do raio (a água pode ter colisor)
            float fundo = float.MaxValue;
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, 20f, p.z), Vector3.down, 60f)) fundo = Mathf.Min(fundo, h.point.y);
            if (fundo < float.MaxValue) p.y = fundo;
            carretelLago = carretel?.Invoke() ?? GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            carretelLago.name = "CarretelLago_Missao3";
            foreach (var c in carretelLago.GetComponentsInChildren<Collider>()) Destroy(c);
            carretelLago.SetActive(true);
            // deitado no fundo
            carretelLago.transform.SetPositionAndRotation(p + Vector3.up * 0.06f, Quaternion.Euler(90f, 30f, 0f));
            pegarCarretel = Interativos.Criar("carretel_lago", p + Vector3.up * 0.2f, "pegar o carretel", 2.5f, PegouCarretel);
            hud.Objetivo("Mergulhe no lago e pegue o carretel do Digo");
            hud.Dica("Entre no lago nadando e clique com o botão esquerdo para mergulhar. W nada para onde a câmera olha, Espaço sobe. Fôlego: 30 s");
            gps.waypoints.Clear();
            gps.AlternarMundo(p.x, p.z);
        }

        void PegouCarretel()
        {
            if (fase != Fase.BuscarCarretel) return;
            if (carretelLago != null) Destroy(carretelLago);
            if (pegarCarretel != null) Destroy(pegarCarretel.gameObject);
            gps.Limpar();
            hud.Toast("Carretel resgatado!", "bom", 2.4f);
            ComecarIrParque();
        }

        // ------------------------------------------------------------ missão 4: rabiola perdida no Parque Solto
        /// <summary>Digo logo depois do Portão Principal do Parque (piso medido em 770; 340,5), olhando para a entrada.</summary>
        static readonly Vector3 DIGO_PARQUE = new Vector3(812f, 0.1f, 265f);   // 07/10: Parque +42 x −85 z
        /// <summary>Área do sorteio da rabiola e os chãos do parque onde ela pode cair (nunca telhado, barraca, deck).</summary>
        static readonly Rect AREA_RABIOLA = new Rect(634f, 261f, 288f, 188f);
        static readonly string[] CHAO_RABIOLA = { "Gramado_campo", "Alameda_piso", "Praca_palco", "Passeio_lago", "Chao_grama_cidade" };
        GameObject rabiolaPerdida;
        Interativo pegarRabiola;

        void ComecarIrParque()
        {
            fase = Fase.IrParque;
            DigoEm(DIGO_PARQUE, Vector3.back);
            hud.Objetivo("Encontre o Digo no Parque Solto");
            hud.Dica("O Digo está no portão principal do Parque, marcado no GPS");
            gps.waypoints.Clear();
            gps.AlternarMundo(DIGO_PARQUE.x, DIGO_PARQUE.z);
        }

        void PassoIrParque()
        {
            if (dialogo.Ativo) return;
            var d = jogador.Posicao - digo.transform.position; d.y = 0f;
            if (d.magnitude > PERTO_DIGO) return;
            fase = Fase.FalaParque;
            gps.Limpar();
            hud.Dica("");
            digo.OlharPara(jogador.Posicao);
            digo.travaAnim = true;
            digoP.Tocar("acenar", 0.2f);
            FalarDigo(ComecarBuscarRabiola,
                Dialogo.F("Digo", "Achou o carretel no fundo do lago? Brabo demais! Valeu, era o meu preferido."),
                Dialogo.F("Digo", "Só falta uma coisa: hoje cedo o vento levou uma rabiola minha e ela caiu em algum canto aqui do Parque Solto."),
                Dialogo.F("Digo", "Sem rabiola a pipa fica rodando, não dá pra empinar direito. Marquei no teu GPS onde ela caiu. Vai lá buscar!"));
        }

        /// <summary>Sorteia um ponto de chão do parque, livre em volta e longe do Digo.</summary>
        Vector3 SortearPontoRabiola()
        {
            for (int i = 0; i < 300; i++)
            {
                float x = AREA_RABIOLA.xMin + Random.value * AREA_RABIOLA.width, z = AREA_RABIOLA.yMin + Random.value * AREA_RABIOLA.height;
                if (new Vector2(x - DIGO_PARQUE.x, z - DIGO_PARQUE.z).magnitude < 25f) continue;
                if (!Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out var h, 120f)) continue;
                if (h.point.y < -0.2f || h.point.y > 0.5f) continue;
                if (System.Array.IndexOf(CHAO_RABIOLA, h.collider.name) < 0) continue;
                // 1,2 m livres em volta (árvore, banco, poste): esfera acima do chão, ignorando o próprio chão
                bool livre = true;
                foreach (var c in Physics.OverlapSphere(h.point + Vector3.up * 1.4f, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                    if (c != h.collider) { livre = false; break; }
                if (!livre) continue;
                return h.point;
            }
            return new Vector3(820.85f, 0f, 372f);  // centro do gramado do campo
        }

        /// <summary>Rabiola caída: linha em curva deitada no chão com os laços das pipas (duas cores alternadas).</summary>
        static GameObject CriarRabiolaNoChao(Vector3 p)
        {
            const int N = 22; const float SEG = 0.3f;
            var raiz = new GameObject("RabiolaPerdida_Missao4");
            raiz.transform.position = p;
            var lr = raiz.AddComponent<LineRenderer>();
            lr.positionCount = N; lr.widthMultiplier = 0.014f; lr.useWorldSpace = true;
            lr.material = Pipa.MaterialLit(new Color(0.33f, 0.33f, 0.33f));
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float giro = Random.value * 360f;
            var pts = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                // S suave: a direção vira devagar ao longo da linha
                float ang = giro + 35f * Mathf.Sin(i * 0.35f);
                var dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                pts[i] = i == 0 ? p : pts[i - 1] + dir * SEG;
                if (Physics.Raycast(pts[i] + Vector3.up * 1f, Vector3.down, out var h, 3f)) pts[i].y = h.point.y;
                pts[i].y += 0.02f;
            }
            lr.SetPositions(pts);
            var laco = Rabiola.MalhaLaco();
            var matA = Rabiola.MaterialLaco(new Color(0.96f, 0.95f, 0.92f));   // 17/10/2026: tira de sacola realista
            var matB = Rabiola.MaterialLaco(new Color(0.9f, 0.22f, 0.27f));
            for (int i = 0; i < N - 1; i++)
            {
                var b = new GameObject("laco");
                b.transform.SetParent(raiz.transform, false);
                b.AddComponent<MeshFilter>().mesh = laco;
                b.AddComponent<MeshRenderer>().material = i % 2 == 1 ? matA : matB;
                var meio = (pts[i] + pts[i + 1]) * 0.5f;
                var f = (pts[i + 1] - pts[i]).normalized;
                // deitado: o laço fica de lado sobre o chão, atravessado na linha
                b.transform.position = meio + Vector3.up * 0.035f;
                b.transform.rotation = Quaternion.LookRotation(f, Vector3.up) * Quaternion.Euler(0f, 0f, 80f + Random.value * 20f);
            }
            return raiz;
        }

        void ComecarBuscarRabiola()
        {
            fase = Fase.BuscarRabiola;
            digo.travaAnim = false;
            digoP.Tocar("idle_peso", 0.3f);
            var p = SortearPontoRabiola();
            rabiolaPerdida = CriarRabiolaNoChao(p);
            pegarRabiola = Interativos.Criar("rabiola", p + Vector3.up * 0.3f, "pegar a rabiola", 3f, PegouRabiola);
            hud.Objetivo("Ache a rabiola do Digo no Parque Solto");
            hud.Dica("Ela está marcada no GPS. Chegando perto, aperte E para pegar");
            gps.waypoints.Clear();
            gps.AlternarMundo(p.x, p.z);
        }

        void PegouRabiola()
        {
            if (fase != Fase.BuscarRabiola) return;
            if (rabiolaPerdida != null) Destroy(rabiolaPerdida);
            if (pegarRabiola != null) Destroy(pegarRabiola.gameObject);
            gps.Limpar();
            jogador.personagem?.Tocar("comemorar");
            hud.Toast("Rabiola resgatada!", "bom", 2.4f);
            ComecarIrPracaVento();
        }

        // ------------------------------------------------------------ missão 5: treinamento na Praça do Vento (Campão)
        /// <summary>Centro do Campão (platô de grama da Praça do Vento, medido: c 740; 147, ±101 × ±55 m).</summary>
        static readonly Vector3 PRACA_VENTO = new Vector3(775f, 0.4f, 36f);   // 07/10: Praça +35 x −111 z
        /// <summary>Digo no Campão, perto da escadaria sul.</summary>
        static readonly Vector3 DIGO_PRACA = new Vector3(775f, 0.4f, 1f);
        Fase faseAntesRecuperar = Fase.Disputa;

        void ComecarIrPracaVento()
        {
            fase = Fase.IrPracaVento;
            praca = PRACA_VENTO;
            DigoEm(DIGO_PRACA, Vector3.back);
            // o pessoal já está empinando quando o jogador chega
            GarantirPracaViva();
            hud.Objetivo("Encontre o Digo na Praça do Vento");
            hud.Dica("Ele está no Campão, marcado no GPS");
            gps.waypoints.Clear();
            gps.AlternarMundo(DIGO_PRACA.x, DIGO_PRACA.z);
        }

        void PassoIrPracaVento()
        {
            if (dialogo.Ativo) return;
            var d = jogador.Posicao - digo.transform.position; d.y = 0f;
            if (d.magnitude > PERTO_DIGO) return;
            fase = Fase.FalaPraca;
            gps.Limpar();
            hud.Dica("");
            digo.OlharPara(jogador.Posicao);
            digo.travaAnim = true;
            digoP.Tocar("acenar", 0.2f);
            FalarDigo(ComecarTutorialPipa,
                Dialogo.F("Digo", "Trouxe a rabiola! Agora sim. Bem-vindo à Praça do Vento: aqui é onde a gente empina de verdade."),
                Dialogo.F("Digo", "Chegou a hora do treinamento. Vou te ensinar a empinar e a cortar: primeiro a minha pipa, depois a do pessoal."));
        }

        /// <summary>Depois de cortar a do Digo: cortar a pipa de um dos moradores que estão empinando.</summary>
        void ComecarCortarMorador()
        {
            fase = Fase.CortarMorador;
            t = 0f;
            pipaJogador.canBeCut = true;
            pipaJogador.requiresActivePull = false;
            foreach (var e in praca_) e.kite.canBeCut = true;
            digoRival.aggression = 0.2f;
            hud.Objetivo("Agora corte a pipa de um dos moradores da praça");
            hud.Dica("Dê linha (botão direito), cruze a sua linha na de um morador e segure o botão esquerdo para serrar");
            FalarDigo(null,
                Dialogo.F("Digo", "Cortou a minha, hein! Agora mostra pro pessoal: escolhe uma pipa aí no céu e vai pra cima dela."));
        }

        void PassoCortarMorador(float dt)
        {
            t += dt;
            foreach (var ev in combate.Update(dt, PipasEmCombate()))
            {
                if (!ev.corte || ev.loser == null) continue;
                if (ev.loser == pipaJogador)
                {
                    hud.Toast($"{Dono(ev.winner)} cortou sua pipa!", "ruim", 2.6f);
                    faseAntesRecuperar = Fase.CortarMorador;
                    fase = Fase.Recuperar;
                    hud.Objetivo("Sua pipa caiu! Siga o marcador e aperte F perto dela para pegar");
                    hud.Dica("A pipa cortada vai com o vento e pousa por perto. O marcador mostra onde.");
                }
                else if (ev.winner == pipaJogador && ev.loser != digoKite)
                {
                    hud.Toast($"Você cortou a pipa de {Dono(ev.loser)}!", "bom", 2.6f);
                    jogador.personagem?.Tocar("comemorar");
                    Concluir(true);
                }
            }
            RecolherPipasCortadas();
            if (fase == Fase.CortarMorador && !pipaJogador.InWorld) hud.Dica("Aperte F para soltar a pipa e continuar");
        }

        void DepoisDoConvite()
        {
            fase = Fase.Travessia;
            t = 0f;
            digo.travaAnim = false;
            digo.animParado = "idle_peso";
            digo.Ir(praca + new Vector3(3f, 0, 2f), 4.8f, AoDigoChegarNaPraca);
            hud.Objetivo("Siga o Digo até a Praça do Vento");
            gps.waypoints.Clear();
            gps.AlternarMundo(praca.x, praca.z);
            dicaMov = 0;
            distAndada = 0f;
            ultimaPos = jogador.Posicao;
            MostrarDicaMovimento();
        }

        void MostrarDicaMovimento()
        {
            string[] dicas =
            {
                "Ande com W A S D (ou o analógico)",
                "Segure Shift para correr (o Digo é rápido!)",
                "Espaço pula. Perto de uma mureta, o pulo vira escalada",
                "Mova o mouse (ou arraste na tela) para girar a câmera · V troca 1ª/3ª pessoa",
                "M abre o mapa: a rota até a praça está marcada",
                "E interage com pessoas, lojas e objetos",
            };
            hud.Dica(dicaMov < dicas.Length ? dicas[dicaMov] : "");
        }

        void AoDigoChegarNaPraca()
        {
            digo.OlharPara(jogador.Posicao);
            GarantirInteracaoDigo();
        }

        void GarantirInteracaoDigo()
        {
            if (falarDigo != null) return;
            falarDigo = Interativos.Criar("digo", digo.transform.position, "falar com o Digo", 3.8f, ComecarTutorialPipa);
            falarDigo.transform.SetParent(digo.transform, true);
        }

        // ------------------------------------------------------------ evento
        void ComecarEvento()
        {
            fase = Fase.Evento;
            t = 0f;
            hud.Objetivo("Veja o pessoal empinando na Praça do Vento");
            hud.Dica("");
            gps.Limpar();
            GarantirPracaViva();
        }

        void GarantirPracaViva()
        {
            if (pracaMontada) return;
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
            for (int i = 0; i < n; i++)
            {
                float u = n > 1 ? (i - (n - 1) * 0.5f) / ((n - 1) * 0.5f) : 0f; // −1..1 ao longo da borda
                var pos = PRACA_VENTO + contraVento * (6f + (i % 2) * 4.5f + Rand() * 2f) + lado * (u * 26f + (Rand() - 0.5f) * 1.5f);
                if (NavMesh.SamplePosition(pos, out var hit, 4f, NavMesh.AllAreas)) pos = hit.position;
                CriarEmpinador(i, NomeCrianca(i), pos, 0, Rand, desvio: u * 22f + (Rand() - 0.5f) * 6f);
            }
            Debug.Log($"[Missao] {n} empinadores na Praça do Vento");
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

        // 13/10/2026 (Eduardo): com a pipa liberada, a molecada empina também na Vila do Relo, na Arena e na Laje Nova
        // (os pontos abertos onde a pipa do jogador subiu no teste de 12/10)
        static readonly string[] CriancasBairros = { "Gui", "Ana", "Pedro", "Sofia", "Enzo", "Yasmin", "Caio", "Lívia", "Igor", "Bela", "João", "Mel", "Biel", "Luna", "Vitor" };
        /// <summary>17/10/2026 (Eduardo): "de 20 a 30 NPCs empinando" em cada lugar de empinar.</summary>
        const int EMPINADORES_MIN = 20, EMPINADORES_MAX = 30;
        /// <summary>Soltos pelas ruas (calçadas, vielas e lajes abertas) da Vila, da Laje Nova e da Praça do Vento.</summary>
        const int SOLTOS_POR_BAIRRO = 10;
        static int PorLugar(System.Func<float> Rand) => EMPINADORES_MIN + Mathf.Min(EMPINADORES_MAX - EMPINADORES_MIN, (int)(Rand() * (EMPINADORES_MAX - EMPINADORES_MIN + 1)));
        static readonly string[] NomesExtras = { "Kaique", "Manu", "Lucas", "Isa", "Arthur", "Clara", "Miguel", "Alice", "Heitor", "Valentina",
            "Samuel", "Helena", "Gael", "Laura", "Bento", "Cecília", "Noah", "Maitê", "Ravi", "Lorena", "Juninho", "Bruna", "Wesley", "Taís",
            "Diego", "Jade", "Matheus", "Pietra", "Ryan", "Agatha", "Erick", "Vitória", "Nicolas", "Larissa", "Kevin", "Bianca", "Felipe", "Sara",
            "Gabriel", "Yara", "Thiago", "Rebeca", "Murilo", "Esther", "Breno", "Ayla", "Danilo", "Giovana", "Otávio", "Maria" };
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

        void GarantirBairrosEmpinando()
        {
            if (bairrosMontados || criancas == null || criancas.Length == 0) return;
            bairrosMontados = true;
            // pipa liberada: a molecada não corta a linha uma da outra (na praça 7 de 10 viviam correndo atrás de pipa caída);
            // quem corta é o jogador e o Digo
            foreach (var e in praca_) e.kite.canCutLines = false;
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
                float abre = 1f + i / 80f;
                var pos = PRACINHA_VILA + contraVento * (4f + Rand() * 7f * abre) + lado * ((Rand() - 0.5f) * 20f * abre);
                if (!NavMesh.SamplePosition(pos, out var hv, 4f, NavMesh.AllAreas)) continue;
                pos = hv.position;
                if (praca_.Exists(e => e.grupo == 1 && (e.posto - pos).sqrMagnitude < 2.2f * 2.2f)) continue;
                CriarEmpinador(idx, NomeCrianca(idx), pos, 1, Rand, desvio: Vector3.Dot(pos - PRACINHA_VILA, lado) * 1.2f + (Rand() - 0.5f) * 8f);
                idx++; naVila++;
            }
            Debug.Log($"[Missao] {naVila} empinadores na Pracinha da Vila");
            for (int g = 1; g < lugares.Length; g++)
            {
                int postos = 0, quer = PorLugar(Rand);
                for (int tent = 0; tent < 400 && postos < quer; tent++)
                {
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
                    CriarEmpinador(idx, NomeCrianca(idx), pos, g + 1, Rand, desvio: Vector3.Dot(pos - lugares[g], lado) * 1.2f + (Rand() - 0.5f) * 8f);
                    idx++; postos++;
                }
                Debug.Log($"[Missao] {postos} empinadores no lugar {g + 1} ({lugares[g]})");
            }
            PovoarSoltos(ref idx, Rand);
        }

        /// <summary>
        /// 17/10/2026 (Eduardo): alguns soltos pelas ruas da Vila, da Laje Nova e da Praça do Vento — na calçada, na viela ou na laje,
        /// nunca no asfalto (por onde passa carro), com céu aberto em cima e o caminho da pipa livre até onde ela fica.
        /// </summary>
        void PovoarSoltos(ref int idx, System.Func<float> Rand)
        {
            var bairros = new[] { ("Vila", new Vector3(0f, 0f, -50f), new Vector2(150f, 180f)), ("Laje Nova", new Vector3(-10f, 0f, 323f), new Vector2(165f, 125f)),
                ("Praça do Vento", new Vector3(771f, 0f, 40f), new Vector2(184f, 124f)) };
            var aFavor = vento.DirecaoBase();
            for (int b = 0; b < bairros.Length; b++)
            {
                var (nomeB, c, meia) = bairros[b];
                int grupo = 4 + b, postos = 0;
                for (int tent = 0; tent < 600 && postos < SOLTOS_POR_BAIRRO; tent++)
                {
                    var pos = new Vector3(c.x + (Rand() * 2f - 1f) * meia.x * 0.9f, 0f, c.z + (Rand() * 2f - 1f) * meia.y * 0.9f);
                    if (!Physics.Raycast(new Vector3(pos.x, 120f, pos.z), Vector3.down, out var chao, 200f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (chao.normal.y < 0.8f) continue;
                    var nc = chao.collider.name.ToLowerInvariant();
                    if (nc.Contains("asfalto") || nc.Contains("estrada") || nc.Contains("pista") || nc.Contains("agua") || nc.Contains("água") || nc.Contains("lago")) continue;
                    if (!NavMesh.SamplePosition(chao.point, out var hit, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - chao.point.y) > 0.6f) continue;
                    var p = hit.position;
                    // longe dos lugares de empinar (30 m) e de outro solto (25 m)
                    if (praca_.Exists(e => (e.posto - p).sqrMagnitude < (e.grupo >= 4 ? 25f * 25f : 30f * 30f))) continue;
                    // o caminho da pipa (a favor do vento, subindo) livre: não nasce para dentro de parede, fio ou árvore
                    float alcance = 14f + Rand() * 10f, altura = 10f + Rand() * 8f;
                    var mao = p + Vector3.up * 1.4f;
                    var ate = aFavor * alcance + Vector3.up * altura;
                    if (Physics.Raycast(mao, ate.normalized, ate.magnitude, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.Raycast(mao, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    CriarEmpinador(idx, NomeCrianca(idx), p, grupo, Rand, alcance, altura, (Rand() - 0.5f) * 6f);
                    idx++; postos++;
                }
                Debug.Log($"[Missao] {postos} empinadores soltos na rua ({nomeB})");
            }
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
                var kite = new Pipa(vento, cor) { owner = nome, tail = true };
                kite.canCutLines = grupo == 0;
                kite.canBeCut = true;
                kite.CoresRabiola(cor, i % 3 == 0 ? new Color(0.98f, 0.97f, 0.94f) : Color.HSVToRGB(Rand(), 0.8f, 0.95f));
                float al = 16f + Rand() * 18f, at = 12f + Rand() * 15f, de = (Rand() - 0.5f) * 16f;
                var bot = new Rival(p, kite, vento) { aggression = 0f, assist = 9f, alcance = alcance ?? al, altura = altura ?? at, desvio = desvio ?? de };
                if (!p.PosicaoMaoDireita(out var mao)) mao = pos + Vector3.up * 1.3f;
                kite.Lancar(mao);
                var e = new Empinador { go = raiz, p = p, movel = mv, kite = kite, bot = bot, posto = pos, nome = nome, grupo = grupo };
                praca_.Add(e);
            }
        }

        void PassoEvento(float dt)
        {
            t += dt;
            // o Digo escolhe o vizinho mais perto e vai para cima da linha dele
            if (vitima == null && t > 5f)
            {
                float md = float.MaxValue;
                foreach (var e in praca_)
                {
                    if (!e.kite.Active || e.correndo || e.grupo != 0) continue;
                    float d = Vector3.Distance(e.go.transform.position, digo.transform.position);
                    if (d < md) { md = d; vitima = e; }
                }
                if (vitima != null) corte = new Corte { cortador = null, vitima = vitima, t = 0f };
            }
            if (vitima != null && ((t > 26f && !vitima.correndo) || t > 60f) && falarDigo == null)
            {
                if (digoKite != null) digoKite.Recolher();
                fase = Fase.EsperaFalar;
                hud.Objetivo("Fale com o Digo para aprender a empinar (E)");
                falarDigo = Interativos.Criar("digo", digo.transform.position, "falar com o Digo", 3.2f, ComecarTutorialPipa);
                falarDigo.transform.SetParent(digo.transform, true);
            }
            else if (fase == Fase.EsperaFalar && falarDigo != null)
            {
                falarDigo.ativo = true;
            }
        }

        // ------------------------------------------------------------ cortes e perseguições
        /// <summary>Um corte em andamento: quem caça (null = Digo) vai para cima da linha da vítima.</summary>
        class Corte
        {
            public Empinador cortador, vitima;
            public float t;
            public bool feito;
        }
        Corte corte;
        readonly CombateLinha combateCorte = new CombateLinha();
        float proximoCorte = 35f;

        Pipa PipaDe(Empinador e) => e == null ? digoKite : e.kite;
        string NomeDe(Empinador e) => e == null ? "o Digo" : e.nome;

        /// <summary>Passo fixo do corte: cruzamento de linhas de verdade; se demorar, a linha cede.</summary>
        void PassoCorte(float dt)
        {
            if (corte == null || corte.feito) return;
            corte.t += dt;
            var pc = PipaDe(corte.cortador);
            var pv = corte.vitima.kite;
            if (pc == null || !pv.Active || !pc.Active) { if (corte.t > 20f) corte = null; return; }
            bool cortou = false;
            foreach (var ev in combateCorte.Update(dt, new[] { pc, pv }))
                if (ev.corte && ev.loser == pv) cortou = true;
            if (!cortou && corte.t > 14f) { pv.Cortar(); cortou = true; }
            if (!cortou) return;
            corte.feito = true;
            if (pv.Active) pv.Cortar();
            if (corte.cortador == null) { digoP.Tocar("comemorar", 0.2f); Voz()?.CortouPipa(); }
            else corte.cortador.p.Tocar("comemorar", 0.2f);
            if (Vector3.Distance(jogador.Posicao, corte.vitima.go.transform.position) < 70f)
                hud.Toast($"{Primeira(NomeDe(corte.cortador))} cortou a pipa do {corte.vitima.nome}!", "bom", 2.6f);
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
                    v.movel.Ir(new Vector3(k.position.x, v.go.transform.position.y, k.position.z), 5.4f);
                }
                var a = k.position; a.y = 0f;
                var b = v.go.transform.position; b.y = 0f;
                float d = Vector3.Distance(a, b);
                if (pousou && d < 3.5f && v.p.Tem("pegar_chao") && v.pegandoDur == 0f)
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
                if ((pousou && d < 1.8f) || v.pegandoDur > 0f || v.perseguindo > 45f || k.state == EstadoPipa.Guardada)
                {
                    v.pegandoDur = 0f; v.pontoPegar = null;
                    v.movel.travaAnim = false;
                    if (k.state == EstadoPipa.Cortada) k.state = EstadoPipa.Perdida;
                    if (k.state == EstadoPipa.Perdida) k.Pegar();
                    v.movel.Parar();
                    v.p.Tocar("comemorar", 0.2f);
                    if (Vector3.Distance(jogador.Posicao, v.go.transform.position) < 50f) hud.Toast($"{v.nome} pegou a pipa de volta!", "neutro", 2f);
                    v.voltando = true;
                    if (cachorro != null && v.grupo == 0) cachorro.Seguir(null);
                    var vv = v;
                    vv.movel.Ir(vv.posto, 2.4f, () => { vv.movel.animParado = "pipa_parado"; vv.movel.travaAnim = true; vv.correndo = false; vv.voltando = false; vv.bot.AoCortar(true); });
                }
            }
        }

        /// <summary>Na praça, só o Digo inicia cortes entre os NPCs.</summary>
        void AgendarCortes(float dt)
        {
            if (corte != null && !corte.feito) return;
            proximoCorte -= dt;
            if (proximoCorte > 0f) return;
            proximoCorte = 40f + Random.value * 30f;
            var livres = praca_.FindAll(e => e.grupo == 0 && e.kite.Active && !e.correndo && e.kite.lineLength > 15f);
            if (livres.Count == 0) return;
            livres.Sort((x, y) => Vector3.Distance(x.go.transform.position, digo.transform.position).CompareTo(Vector3.Distance(y.go.transform.position, digo.transform.position)));
            corte = new Corte { cortador = null, vitima = livres[0], t = 0f };
        }

        // ------------------------------------------------------------ tutorial de pipa
        void SoltarPipaDoDigo()
        {
            if (digoKite != null) return;
            digoKite = new Pipa(vento, new Color(0.35f, 0.8f, 0.45f)) { owner = "Digo", tail = true };
            digoKite.canCutLines = true;
            digoKite.canBeCut = true;
            digoKite.CoresRabiola(new Color(1f, 0.84f, 0.2f), new Color(0.2f, 0.7f, 0.35f));
            if (digoP.GetComponent<CarretelNaMao>() == null)
            {
                var cn = Objetos.Carretel(digoP.transform, carretel?.Invoke());
                // Digo novo: carretel de manivela na frente da barriga, mão esquerda no eixo (pipa_parado_APROVADA, 11/10)
                if (cn != null) cn.ManivelaFixaNoCorpo(DigoNaBike.CARRETEL_DIGO);
            }
            digoRival = new Rival(digoP, digoKite, vento) { aggression = 0f, assist = 12f };
            digo.travaAnim = true;
        }

        void ComecarTutorialPipa()
        {
            if (fase != Fase.EsperaFalar && fase != Fase.Evento && fase != Fase.FalaPraca) return;
            SoltarPipaDoDigo();
            fase = Fase.TutorialPipa;
            if (falarDigo != null) falarDigo.ativo = false;
            digo.OlharPara(jogador.Posicao);
            FalarDigo(() =>
            {
                passoTutorial = 0;
                gateT = 0f;
                hud.Objetivo("Tutorial: solte a pipa");
                hud.Dica("Aperte F (ou o botão Pipa) para soltar a pipa a favor do vento");
            },
                Dialogo.F("Digo", "Viu o pessoal? Agora é a sua vez. Pega a tua pipa branca e joga ela pro vento."),
                Dialogo.F("Digo", "A regra é simples: linha esticada ela obedece, linha frouxa ela gira. Vou te mostrar passo a passo."));
        }

        void PassoTutorial(float dt)
        {
            var a = entrada.acoes;
            switch (passoTutorial)
            {
                case 0:
                    if (pipaJogador.Active) { passoTutorial = 1; gateT = 0f; hud.Objetivo("Tutorial: dê linha"); hud.Dica("Dê linha aos poucos: toques curtos no botão direito do mouse, esperando a linha esticar, até uns 15 m · W A S D giram a câmera"); }
                    break;
                case 1:
                    if (pipaJogador.lineLength >= 15f) { passoTutorial = 2; gateT = 0f; hud.Objetivo("Tutorial: puxe a linha"); hud.Dica("Dê puxadas curtas com o botão esquerdo do mouse: a pipa acelera para onde o bico aponta"); }
                    break;
                case 2:
                    if (a.pull) gateT += dt;
                    if (gateT > 0.6f) { passoTutorial = 3; gateT = 0f; hud.Objetivo("Tutorial: vire o bico"); hud.Dica("Mova o mouse para os lados para virar o bico. Com a linha frouxa ela gira sozinha; puxe (botão esquerdo) quando o bico apontar para onde você quer ir"); }
                    break;
                case 3:
                    // o mouse vira o bico pela mão da linha (Jogo.MaoDaLinha), não por a.steer: vale a direção que chegou na pipa
                    if (Mathf.Abs(pipaJogador.direcaoPedida) > 0.2f) gateT += dt;
                    if (gateT > 1f)
                    {
                        passoTutorial = 4;
                        hud.Dica("");
                        FalarDigo(ComecarDisputa,
                            Dialogo.F("Digo", "Boa! Já pegou o jeito. Agora vamos ver quem corta quem."),
                            Dialogo.F("Digo", "Dá bastante linha, cruza a tua linha na minha e puxa firme: quem corre a linha mais rápido serra a do outro. Se a tua cair, a gente vai buscar."));
                    }
                    break;
            }
            if (pipaJogador.state == EstadoPipa.Caida && passoTutorial > 0 && passoTutorial < 4)
                hud.Dica("A pipa caiu! Um clique esquerdo puxa ela de volta para o ar");
            if (!pipaJogador.InWorld && passoTutorial > 0 && passoTutorial < 4)
            {
                passoTutorial = 0;
                hud.Objetivo("Tutorial: solte a pipa");
                hud.Dica("Aperte F para soltar a pipa de novo");
            }
        }

        // ------------------------------------------------------------ disputa
        void ComecarDisputa()
        {
            fase = Fase.Disputa;
            t = 0f;
            // o Digo se afasta uns 12 m para o lado (perpendicular ao vento): as linhas
            // não nascem cruzadas; a disputa vale depois de alguns segundos
            var ventoDir = vento.DirecaoBase();
            var lateral = new Vector3(-ventoDir.z, 0f, ventoDir.x);
            var alvo = jogador.Posicao + lateral * 12f;
            if (!NavMesh.SamplePosition(alvo, out var hit, 5f, NavMesh.AllAreas)) { alvo = jogador.Posicao - lateral * 12f; NavMesh.SamplePosition(alvo, out hit, 5f, NavMesh.AllAreas); }
            digoKite.Recolher();
            digo.travaAnim = false;
            digo.Ir(hit.position, 3.5f, () => { digo.travaAnim = true; digo.OlharPara(jogador.Posicao); digoRival.AoCortar(true); });
            pipaJogador.canBeCut = true;
            digoKite.canBeCut = true;
            pipaJogador.requiresActivePull = false;
            hud.Objetivo("Disputa com o Digo: corte a linha dele (ou não deixe ele cortar a sua)");
            hud.Dica("Dê linha (botão direito) até passar de 20 m, cruze na linha do Digo e segure o botão esquerdo para serrar · o desgaste aparece no painel");
            digoRival.aggression = 0.6f;
            digoRival.assist = 10f;
        }

        void PassoDisputa(float dt)
        {
            t += dt;
            if (t < 8f) return; // carência: cada um sobe a sua pipa
            foreach (var ev in combate.Update(dt, PipasEmCombate()))
            {
                if (!ev.corte || ev.loser == null) continue;
                if (ev.loser == pipaJogador)
                {
                    hud.Toast("O Digo cortou sua pipa!", "ruim", 2.6f);
                    digoRival.AoCortar(false);
                    if (ev.winner == digoKite) Voz()?.CortouPipa();
                    faseAntesRecuperar = Fase.Disputa;
                    fase = Fase.Recuperar;
                    hud.Objetivo("Sua pipa caiu! Siga o marcador e aperte F perto dela para pegar");
                    hud.Dica("A pipa cortada vai com o vento e pousa por perto. O marcador mostra onde.");
                }
                else if (ev.loser == digoKite)
                {
                    hud.Toast("Você cortou a pipa do Digo!", "bom", 2.6f);
                    digoRival.AoCortar(true);
                    Voz()?.PipaCortada();
                    jogador.personagem?.Tocar("comemorar");
                    ComecarCortarMorador();
                }
            }
            RecolherPipasCortadas();
            if (fase == Fase.Disputa && !pipaJogador.InWorld)
            {
                hud.Dica("Aperte F para soltar a pipa e continuar a disputa");
            }
        }

        /// <summary>Exploração livre: o Digo continua empinando e a disputa vale (sem roteiro).</summary>
        Pipa[] PipasEmCombate()
        {
            var pipas = new List<Pipa> { pipaJogador };
            if (digoKite != null) pipas.Add(digoKite);
            foreach (var e in praca_) pipas.Add(e.kite);
            return pipas.ToArray();
        }

        string Dono(Pipa kite)
        {
            if (kite == pipaJogador) return "você";
            if (kite == digoKite) return "Digo";
            foreach (var e in praca_) if (e.kite == kite) return e.nome;
            return "morador";
        }

        void RecolherPipasCortadas()
        {
            foreach (var e in praca_)
                if (!e.correndo && (e.kite.state == EstadoPipa.Cortada || e.kite.state == EstadoPipa.Perdida)) CorrerAtras(e);
        }

        void PassoLivre(float dt)
        {
            foreach (var ev in combate.Update(dt, PipasEmCombate()))
            {
                if (!ev.corte || ev.loser == null) continue;
                if (ev.loser == pipaJogador) hud.Toast($"{Dono(ev.winner)} cortou sua pipa! Vá buscar.", "ruim", 2.4f);
                else if (ev.winner == pipaJogador)
                {
                    hud.Toast($"Você cortou a pipa de {Dono(ev.loser)}!", "bom", 2.4f);
                    jogador.personagem?.Tocar("comemorar");
                }
                if (digoRival != null && ev.loser == digoKite) { digoRival.AoCortar(true); Voz()?.PipaCortada(); }
                if (digoRival != null && ev.winner == digoKite) { digoRival.AoCortar(false); Voz()?.CortouPipa(); }
            }
            RecolherPipasCortadas();
        }

        public bool EmContato(Pipa k) => combate.EmContato(k);

        /// <summary>18/10/2026 (missão 2.5): durante o amistoso com o Bruninho a molecada da praça não corta ninguém.</summary>
        public void MolecadaCorta(bool v) { foreach (var e in praca_) e.kite.canCutLines = v && e.grupo == 0; }

        void PassoRecuperar()
        {
            if (pipaJogador.state != EstadoPipa.Guardada) return;
            hud.Toast("Pegou a pipa de volta! Pipa cortada a gente busca, não abandona.", "bom", 2.6f);
            if (faseAntesRecuperar == Fase.CortarMorador) ComecarCortarMorador(); else ComecarDisputa();
        }

        void Concluir(bool venceu)
        {
            fase = Fase.Conclusao;
            hud.Dica("");
            hud.Objetivo("");
            FalarDigo(() =>
            {
                estado.introConcluida = true;
                estado.reeloCoins += 100;
                estado.Salvar();
                hud.Toast("+100 Reelo Coins", "bom", 2.5f);
                fase = Fase.Livre;
                GarantirBairrosEmpinando();
                pipaJogador.canBeCut = true;
                pipaJogador.requiresActivePull = true;
                digoKite.canBeCut = true;
                digoRival.aggression = 0.2f;
                digo.travaAnim = true;
                aoConcluir?.Invoke();
            },
                Dialogo.F("Digo", "Cortou a minha e ainda a do pessoal! Tá vendo? Agora você é da Praça do Vento."),
                Dialogo.F("Digo", "Toma 100 Reelo Coins pelo treinamento. Gasta nas lojas e na barbearia, e volta aqui pra empinar quando quiser."),
                Dialogo.F("Digo", "Ah, e fica de olho no chão: sempre tem carretel e rabiola caídos por aí."));
        }

        // ------------------------------------------------------------ laço
        bool DigoEmpina()
        {
            return fase == Fase.TutorialPipa || fase == Fase.Disputa || fase == Fase.CortarMorador || fase == Fase.Recuperar || fase == Fase.Conclusao || fase == Fase.Livre;
        }

        /// <summary>Passo fixo: pipas dos empinadores e do Digo.</summary>
        public void PassoFixo(float dt)
        {
            if (fase == Fase.Inativa) return;
            // 17/10/2026 (desempenho, placa de 2 GB): pipa a mais de 150 m do jogador (100 m em PC fraco) é calculada 1 passo a cada 3,
            // com o tempo somado — de longe o movimento é o mesmo; perto, todo passo
            float longe = MenuInicial.MaquinaFraca ? 100f : 150f;
            var olho = jogador.Posicao;
            ChuvaEmpinadores(dt);                                    // chuva etapa 4
            foreach (var e in praca_)
            {
                bool cacando = corte != null && !corte.feito && corte.cortador == e;
                e.acumulado += dt;
                bool distante = !cacando && !e.correndo && (e.kite.position - olho).sqrMagnitude > longe * longe && (e.go.transform.position - olho).sqrMagnitude > longe * longe;
                if (distante && (++e.passo % 3) != 0) continue;
                float h = Mathf.Min(e.acumulado, 0.1f);
                e.acumulado = 0f;
                if (!e.correndo && e.chuva == 0)                      // chuva etapa 4: na chuva o Rival não relança
                {
                    e.bot.aggression = cacando ? 1f : 0f;
                    e.bot.Update(h, cacando ? corte.vitima.kite : null);
                }
                e.kite.Update(h, e.bot.hand, e.bot.controls);
            }
            PassoCorte(dt);
            if (digoRival != null && DigoEmpina() && digoChuva == 0)
            {
                digoRival.contact = combate.EmContato(digoKite);
                if (corte != null && !corte.feito && corte.cortador == null && !digo.Andando)
                {
                    // vai para cima da pipa do vizinho
                    digoRival.aggression = 1f;
                    digoRival.Update(dt, corte.vitima.kite);
                }
                else if (!digo.Andando) digoRival.Update(dt, fase == Fase.Disputa ? pipaJogador : null);
                digoKite.Update(dt, digoRival.hand, digoRival.controls);
            }
            if (fase == Fase.Disputa) PassoDisputa(dt);
            else if (fase == Fase.CortarMorador) PassoCortarMorador(dt);
            else if (fase != Fase.TutorialPipa) PassoLivre(dt);
        }

        // ------------------------------------------------------------ chuva (etapa 4, 19/10/2026)
        int digoChuva; Vector3 digoChuvaVolta; static readonly ControlesPipa controlesParados = new ControlesPipa();

        /// <summary>
        /// Chuva etapa 4: com chuva (fora de missão e de cena — GTA4.ChuvaPopulacao), cada empinador recolhe a pipa no seu tempo
        /// (1–21 s), vai andando para a vaga de abrigo mais perto (marquise/toldo até 60 m, AbrigosChuva) e fica lá olhando a rua;
        /// sem vaga, fica parado e some quando sai da vista. Secou: quem sumiu volta ao posto FORA DA VISTA; quem se abrigou volta
        /// andando; os dois soltam a pipa de novo (o Rival relança sozinho). O Digo fora de missão recolhe e se abriga, nunca some.
        /// </summary>
        void ChuvaEmpinadores(float dt)
        {
            bool recolher = GTA4.ChuvaPopulacao.EmpinadoresRecolhem, seco = GTA4.ChuvaPopulacao.Seco;
            foreach (var e in praca_)
            {
                if (e.go == null) continue;
                switch (e.chuva)
                {
                    case 0:
                        if (!recolher || e.correndo || e.pegandoDur > 0f) { e.chuvaEspera = 0f; break; }
                        if (e.chuvaEspera <= 0f) e.chuvaEspera = Time.time + 1f + GTA4.ChuvaPopulacao.Sorteio(e.go.GetInstanceID(), 31) * 20f;
                        if (Time.time < e.chuvaEspera) break;
                        e.chuva = 1;
                        e.bot.controls.pull = false; e.bot.controls.release = false; e.bot.controls.baixar = false; e.bot.controls.steer = 0f;
                        if (e.kite.Active) e.kite.Recolher();
                        break;
                    case 1:                                              // a linha vem enrolando (kite.Update no laço) até a pipa chegar na mão
                        if (seco) { e.chuva = 0; e.chuvaEspera = 0f; break; }   // parou antes: o Rival segue (ou relança)
                        if (e.kite.state == EstadoPipa.Perdida && GTA4.VistaCamera.Escondido(e.kite.position, 25f)) e.kite.Pegar();
                        if (e.kite.Active && Time.time > e.chuvaEspera + 30f && GTA4.VistaCamera.Escondido(e.kite.position, 25f)) e.kite.Guardar();
                        if (e.kite.Active || e.kite.state == EstadoPipa.Cortada) break;
                        e.movel.travaAnim = false; e.movel.animParado = "idle_peso";
                        Vector3 ab = default, olhar = default;
                        e.chuvaAbrigo = e.movel.agente != null && e.movel.agente.enabled && e.movel.agente.isOnNavMesh
                                        && GTA4.AbrigosChuva.Reservar(e, e.go.transform.position, 60f, out ab, out olhar);
                        if (e.chuvaAbrigo)
                        {
                            var ee = e; var ol = olhar;
                            e.movel.Ir(ab, 2.6f, () => ee.movel.OlharPara(ol));
                        }
                        else e.p.Tocar("idle_peso", 0.3f);
                        e.chuva = 2;
                        break;
                    case 2:
                        if (seco)
                        {
                            GTA4.AbrigosChuva.Liberar(e);
                            if (e.chuvaAbrigo && e.movel.agente != null && e.movel.agente.enabled && e.movel.agente.isOnNavMesh)
                            {
                                var ee = e; e.chuva = 4;
                                e.movel.Ir(e.posto, 2.2f, () => RetomarEmpinador(ee));
                            }
                            else RetomarEmpinador(e);
                        }
                        else if (!e.chuvaAbrigo && GTA4.VistaCamera.Escondido(e.go.transform.position, 25f)) { e.go.SetActive(false); e.chuva = 3; }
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
            // o Digo (só na exploração livre; nas fases da missão a chuva nem cai)
            if (digoKite == null || digoRival == null || digo == null || fase != Fase.Livre) { digoChuva = 0; return; }
            bool agenteOk = digo.agente != null && digo.agente.enabled && digo.agente.isOnNavMesh;
            switch (digoChuva)
            {
                case 0:
                    if (!recolher) break;
                    if (digoKite.Active) digoKite.Recolher();
                    digoChuva = 1; break;
                case 1:
                    if (digoKite.Active) { digoKite.Update(dt, digoRival.hand, controlesParados); break; }
                    if (seco) { digoChuva = 0; digoRival.AoCortar(false); break; }
                    digoChuvaVolta = digo.transform.position; digo.travaAnim = false;
                    if (agenteOk && GTA4.AbrigosChuva.Reservar(digo, digo.transform.position, 60f, out var abD, out var olD)) digo.Ir(abD, 2.6f, () => digo.OlharPara(olD));
                    else if (digoP != null) digoP.Tocar("idle_peso", 0.3f);
                    digoChuva = 2; break;
                case 2:
                    if (!seco) break;
                    GTA4.AbrigosChuva.Liberar(digo);
                    if (agenteOk && (digo.transform.position - digoChuvaVolta).sqrMagnitude > 1f) { digoChuva = 3; digo.Ir(digoChuvaVolta, 2f, () => { digo.travaAnim = true; digoChuva = 0; digoRival.AoCortar(false); }); }
                    else { digo.travaAnim = true; digoChuva = 0; digoRival.AoCortar(false); }
                    break;
                case 3:
                    if (!digo.Andando) { digo.travaAnim = true; digoChuva = 0; digoRival.AoCortar(false); }
                    break;
            }
        }

        void RetomarEmpinador(Empinador e)
        {
            e.movel.animParado = "pipa_parado"; e.movel.travaAnim = true;
            e.chuva = 0; e.chuvaEspera = 0f; e.chuvaAbrigo = false;
            e.bot.AoCortar(false);                                       // relança na hora (o Rival vê a pipa guardada)
        }

        /// <summary>Toda fala do Digo fica guardada: chegando perto dele, "E falar com o Digo" repete a última instrução.</summary>
        void FalarDigo(System.Action aoTerminar, params Dialogo.Fala[] falas)
        {
            if (falas != null && falas.Length > 0) repetirDigo = falas;
            dialogo.Falar(aoTerminar, falas);
        }

        void RepetirDigo()
        {
            if (repetirDigo == null || dialogo.Ativo) return;
            dialogo.Falar(null, repetirDigo);
        }

        /// <summary>Opção de falar com o Digo sempre que o jogador está perto dele (fora de diálogo e de outra conversa da missão).</summary>
        void AtualizarPapoDigo()
        {
            if (digo == null) return;
            if (papoDigo == null)
            {
                papoDigo = Interativos.Criar("papo_digo", digo.transform.position, "falar com o Digo", 3.2f, RepetirDigo);
                papoDigo.transform.SetParent(digo.transform, true);
            }
            papoDigo.transform.position = digo.transform.position;
            bool outraConversa = falarDigo != null && falarDigo.ativo;
            papoDigo.ativo = repetirDigo != null && !dialogo.Ativo && !outraConversa && digo.gameObject.activeInHierarchy && !digo.Andando;
        }

        /// <summary>Quadro visual: roteiro, dicas e verificações.</summary>
        public void Atualizar(float dt)
        {
            AtualizarPapoDigo();
            AtualizarPerseguicoes(dt);
            if (fase == Fase.Livre) AgendarCortes(dt);
            switch (fase)
            {
                case Fase.Convite:
                    // acena uma vez e, enquanto conversa, gesticula falando (não fica acenando o diálogo todo)
                    // (o clipe de acenar é em laço: conta o tempo de um aceno)
                    t += dt;
                    if (digoP != null && digoP.Animacao == "acenar" && t >= Mathf.Max(1.2f, digoP.Duracao("acenar")))
                        digoP.Tocar(digoP.Tem("falar") ? "falar" : "idle_peso", 0.35f);
                    break;
                case Fase.IrArena: PassoIrArena(dt); break;
                case Fase.EsperaDigoArena: PassoEsperaDigo(dt); break;
                case Fase.IrCentro: PassoIrCentro(dt); break;
                case Fase.TutorialPlanar: PassoTutorialPlanar(dt); break;
                case Fase.IrLajeNova: PassoIrLajeNova(); break;
                case Fase.IrParque: PassoIrParque(); break;
                case Fase.IrPracaVento: PassoIrPracaVento(); break;
                case Fase.Travessia: PassoTravessia(dt); break;
                case Fase.Evento: PassoEvento(dt); break;
                case Fase.EsperaFalar: if (falarDigo != null) falarDigo.transform.position = digo.transform.position; break;
                case Fase.TutorialPipa: PassoTutorial(dt); break;
                case Fase.Recuperar: PassoRecuperar(); break;
            }
            if (fase == Fase.Disputa || fase == Fase.CortarMorador || fase == Fase.Livre || fase == Fase.Evento || fase == Fase.TutorialPipa || fase == Fase.EsperaFalar || fase == Fase.Recuperar || fase == Fase.Conclusao)
            {
                if (digoRival != null && !digo.Andando) digo.travaAnim = true;
            }
            AtualizarVoz(dt);
        }

        /// <summary>Perto do Digo na praça: saudação (se a partida começou já na praça) e falas soltas.</summary>
        void AtualizarVoz(float dt)
        {
            var v = Voz();
            if (v == null || digo == null) return;
            bool naPraca = Vector3.Distance(digo.transform.position, praca) < 30f;
            bool perto = Vector3.Distance(jogador.Posicao, digo.transform.position) < v.distanciaPerto;
            bool fasePraca = fase == Fase.Evento || fase == Fase.EsperaFalar || fase == Fase.Livre;
            bool pode = fasePraca && naPraca && perto && !dialogo.Ativo;
            if (pode && !saudou) { saudou = true; v.Saudacao(); }
            v.AtualizarAleatorias(dt, pode);
        }

        void PassoTravessia(float dt)
        {
            t += dt;
            var p = jogador.Posicao;
            distAndada += new Vector2(p.x - ultimaPos.x, p.z - ultimaPos.z).magnitude;
            ultimaPos = p;
            if (jogador.speed > 4f) tCorrendo += dt;
            if (!jogador.grounded) pulou = true;
            if (Mathf.Abs(entrada.acoes.lookDX) > 2f) camGirou += dt;
            if (entrada.acoes.mapToggle) abriuMapa = true;
            bool ok = dicaMov == 0 ? distAndada > 3f : dicaMov == 1 ? tCorrendo > 1f : dicaMov == 2 ? pulou : dicaMov == 3 ? camGirou > 0.5f : dicaMov == 4 ? abriuMapa : t > 60f;
            if (ok && dicaMov < 6) { dicaMov++; MostrarDicaMovimento(); }

            // o Digo espera se o jogador ficar para trás
            float d = Vector3.Distance(digo.transform.position, p);
            float dPraca = Vector3.Distance(digo.transform.position, praca + new Vector3(3f, 0, 2f));
            // chegando na praça, o Digo chama para o tutorial
            if (!chamouTutorial && dPraca < 6f) { chamouTutorial = true; Voz()?.ChamarTutorial(); }
            if (dPraca > 2f)
            {
                if (d > 22f && digo.Andando)
                {
                    digo.Parar();
                    digo.OlharPara(p);
                    if (Time.time > avisoT) { hud.Toast("Digo: Vem, é logo ali!", "neutro", 1.8f); Voz()?.Aviso("aviso_vem"); avisoT = Time.time + 6f; }
                }
                else if (d < 14f && !digo.Andando) digo.Ir(praca + new Vector3(3f, 0, 2f), 4.8f, AoDigoChegarNaPraca);
            }
            else if (d < 20f) ComecarEvento();
            else if (Time.time > avisoT) { hud.Toast("Digo: Chega aqui na praça!", "neutro", 1.8f); Voz()?.Aviso("aviso_praca"); avisoT = Time.time + 6f; }
        }

        /// <summary>Estado "já explorando" (progresso salvo): praça viva, Digo empinando, sem roteiro.</summary>
        public void IniciarLivre()
        {
            // partida salva começa na praça: a saudação toca quando o jogador chega perto do Digo
            saudou = false;
            chamouTutorial = true;
            praca = PRACA_VENTO;
            digo.Configurar();
            digo.agente.Warp(praca + new Vector3(3f, 0, 2f));
            GarantirPracaViva();
            GarantirBairrosEmpinando();
            SoltarPipaDoDigo();
            GarantirInteracaoDigo();
            ComecarEvento();
            digoRival.aggression = 0.2f;
            fase = Fase.Livre;
            hud.Objetivo("");
            aoConcluir?.Invoke();
        }
    }
}
