using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// O "cérebro" de luta de uma pessoa (jogador ou NPC): CTaskComplexMelee do GTA IV (EXE-19) em forma de componente.
    /// Não toca animação sozinho: decide QUAL golpe aprovado sai (tabela de ações, LUT-01/04/06), mede o tempo dele,
    /// expõe as flags de sincronia (EXE-19), cuida de bloqueio (LUT-11), esquiva (LUT-12), contra-ataque (LUT-13),
    /// dano/atordoamento/nocaute (LUT-07/21/22) e avisa por eventos. Quem toca a pose é o Golpes (jogador) e o
    /// RevideNpc (NPC), pelas alterações descritas em tools/gta4/importar/04_luta_armas.md.
    /// </summary>
    [DisallowMultipleComponent]
    public class LutadorGTA : MonoBehaviour
    {
        public static readonly List<LutadorGTA> Todos = new List<LutadorGTA>(64);

        [SerializeField] TabelaAcoesLuta tabela;          // vazio = TabelaAcoesLuta.Padrao (números do GTA IV)
        [SerializeField] bool ehJogador;                   // auto: tem componente "Jogador"
        [SerializeField] DadosArma arma;                   // vazio = punhos
        [SerializeField] Animator animatorOverride;        // vazio = acha o Animator visível
        [Header("LUT-05 encaixe próprio (Golpes/RevideNpc já deslizam até o contato pelo CorpoLuta)")]
        [SerializeField] bool encaixeProprio = false;
        [Header("LUT-11 bloqueio")]
        [SerializeField] float empurraoBloqueioM = 0.3f;   // AppliedPedMoveMomentum 1,0 → ~0,3 m
        [SerializeField] float metrosPorEmpurrao = 0.5f;   // AppliedPedMoveMomentum → metros (inferido)
        [SerializeField] float custoBloqueio = 10f;
        [SerializeField] float voltaAoLoopBloqueio = 0.4f; // DAM_Block volta ao loop em 0,396–0,5 s
        [Header("LUT-12 / LUT-13 esquiva e contra")]
        [SerializeField] float duracaoEsquiva = 1.4f;      // a esquiva dura até o fim da janela do contra
        [SerializeField] float distanciaEsquiva = 1.0f;    // Dodge move até 1,0 m (Long 1,2) — só se 'deslizarNaEsquiva'
        [SerializeField] bool deslizarNaEsquiva = false;   // sem animação de esquiva, deslizar o corpo fica feio: desligado
        [SerializeField] bool reviverSozinho = true;       // LUT-22: depois de VidaLuta.tempoNoChao levanta com 30% de vida
        [Header("LUT-06 recoil")]
        [SerializeField] float duracaoRecoil = 0.6f;       // janela do combo depois do golpe que acertou (Golpes.JANELA_COMBO)
        [SerializeField] float duracaoRecoilIA = 1.3f;     // IA: ramos abrem só em 0,3–1,1 s (LUT-06), a janela precisa ser maior
        float Recoil => ehJogador ? duracaoRecoil : Mathf.Min(duracaoRecoilIA, RitmoLuta.RecoilIA);   // 03/11 RitmoLuta

        public VidaLuta Vida { get; private set; }
        public EntradaLuta Entrada { get; private set; }
        public TravaAlvo Trava { get; private set; }
        public IALutaNpc IA { get; private set; }
        public TabelaAcoesLuta Tabela => tabela != null ? tabela : TabelaAcoesLuta.Padrao;
        public bool EhJogador => ehJogador;
        /// <summary>Troca a tabela de ações (null = padrão GTA IV).</summary>
        public void UsarTabela(TabelaAcoesLuta t) => tabela = t;
        public DadosArma Arma { get => arma; set => arma = value; }
        public ClasseArma ClasseDaArma => arma != null ? arma.classe : ClasseArma.Punhos;

        public EstadoLuta Estado { get; private set; }
        public ResultadoLuta Atual { get; private set; }     // golpe/defesa em curso
        public float Tempo { get; private set; }             // s dentro do resultado atual (já com a velocidade)
        public bool AcertouUltimo { get; private set; }
        public LutadorGTA AlvoAtual { get; set; }            // NPC: quem ele está enfrentando; jogador: trava ou o golpe
        public bool Correndo { get; set; }                   // preenchido por quem move (Jogo/Golpes) — LUT-15/18
        public Vector3 Velocidade { get; private set; }
        public bool Caido => Estado == EstadoLuta.Caido || (Vida != null && Vida.Nocauteado);
        public bool PararEncaixe { get; private set; }       // SetOpponentStopMovesHoming (a vítima esquivou)

        [SerializeField] float maxReacao = 1.2f;            // s: teto da reação se a ReacaoNpc/Golpes não avisar o fim
        float fimReacaoSeguro;
        float fimRecoil = -99f, inicioEsquiva = -99f, fimBloqueioHit = -99f;
        LutadorGTA esquivouDe; Vector3 ultimaPos; ResultadoLuta ultimoGolpe; float quadrosClipe;
        Vector3 empurraPendente;

        public event System.Action<ResultadoLuta> AoComecarGolpe;
        public event System.Action<LutadorGTA, ResultadoLuta, Vector3> AoAcertar;          // eu acertei (vítima, golpe, ponto)
        public event System.Action<LutadorGTA, ResultadoLuta, InfoReacao> AoApanhar;       // eu apanhei — gancho da animação de reação
        public event System.Action<LutadorGTA, ResultadoLuta, LadoDefesa> AoBloquear;      // eu bloqueei — gancho DAM_Block_*
        public event System.Action<LadoDefesa> AoEsquivar;                                 // gancho Dodge_L/R/Back (precisa de animação)
        public event System.Action<ResultadoLuta> AoRecoilNoBloqueio;                      // meu golpe bateu na guarda (taco: recoil)
        public event System.Action AoFicarGrogue;
        public event System.Action AoCair;

        void Awake()
        {
            Vida = GetComponent<VidaLuta>(); if (Vida == null) Vida = gameObject.AddComponent<VidaLuta>();
            Entrada = GetComponent<EntradaLuta>(); Trava = GetComponent<TravaAlvo>(); IA = GetComponent<IALutaNpc>();
            if (!ehJogador && GetComponent("Jogador") != null) ehJogador = true;
            Vida.AoFicarGrogue += () => { Estado = Estado == EstadoLuta.Neutro || Estado == EstadoLuta.Guarda ? EstadoLuta.Atordoado : Estado; AoFicarGrogue?.Invoke(); };
            Vida.AoNocaute += _ => { Estado = EstadoLuta.Caido; Atual = null; AoCair?.Invoke(); };
            Vida.AoLevantar += () => Estado = EstadoLuta.Neutro;
            ultimaPos = transform.position;
        }

        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() { Todos.Remove(this); }

        /// <summary>Animator visível (avatar Genies) para ossos de acerto e altura do peito.</summary>
        public Animator Animator
        {
            get
            {
                if (animatorOverride != null) return animatorOverride;
                foreach (var a in GetComponentsInChildren<Animator>()) if (a.isActiveAndEnabled && a.isHuman) return animatorOverride = a;
                return null;
            }
        }

        public float AlturaPeito => AcertoOssos.AlturaPeito(Animator, transform);

        // ------------------------------------------------------------------ flags de sincronia (EXE-19)
        public FlagsGolpe Flags
        {
            get
            {
                if (Atual == null || Estado != EstadoLuta.Atacando) return FlagsGolpe.Nenhuma;
                var f = FlagsGolpe.Nenhuma;
                if (Tempo <= Atual.TempoImpacto + 4f / 30f) f |= FlagsGolpe.JanelaAcerto;
                if (Tempo >= Atual.esquivaInicio && Tempo <= Atual.esquivaFim) f |= FlagsGolpe.VitimaPodeReagir;
                if (Tempo > Atual.TempoImpacto) f |= FlagsGolpe.VitimaPodeContra;
                return f;
            }
        }
        public bool Golpeando => Estado == EstadoLuta.Atacando && Atual != null && Atual.tipo != TipoResultado.Bloqueio;
        public bool Chutando => Golpeando && TabelaAcoesLuta.EhChute(Atual.clipe);

        // ------------------------------------------------------------------ contexto e escolha (LUT-01)
        public ContextoLuta Contexto(BotaoLuta botao, EstadoBotao estado, LutadorGTA alvo)
        {
            var c = new ContextoLuta
            {
                quem = ehJogador ? FiltroLutador.Jogador : FiltroLutador.IA,
                botao = botao, estadoBotao = estado,
                emLuta = Estado != EstadoLuta.Neutro || (Trava != null && Trava.Travado) || AlvoAtual != null,
                neutro = Estado == EstadoLuta.Neutro || Estado == EstadoLuta.Guarda || Estado == EstadoLuta.Atordoado,
                bloqueando = Estado == EstadoLuta.Bloqueando,
                acabouDeAcertar = AcertouUltimo && Time.time <= fimRecoil,
                vida01 = Vida.Vida01, multAtaque = Vida.multAtaque, multDefesa = Vida.multDefesa,
                arma = ClasseDaArma, correndo = Correndo, travado = Trava != null && Trava.Travado,
            };
            c.acaoLiberadaPorRamo = RamoAberto(botao);
            if (alvo != null)
            {
                c.temAlvo = true;
                var d = alvo.transform.position - transform.position; d.y = 0f;
                c.distancia = d.magnitude;
                c.angulo = d.sqrMagnitude > 1e-6f ? Vector3.SignedAngle(Flat(transform.forward), d, Vector3.up) : 0f;
                c.altura = alvo.AlturaPeito - AlturaPeito;
                c.resultadoOponente = alvo.Atual != null ? alvo.Atual.nome : null;
                c.oponenteGolpeando = alvo.Golpeando && (alvo.Flags & FlagsGolpe.VitimaPodeReagir) != 0;
                c.oponenteChutando = alvo.Chutando;
                c.tempoOponente = alvo.Tempo;
                c.alvoCaido = alvo.Caido;
                c.alvoAtordoado = alvo.Vida.Atordoado;
                c.alvoMachucado = alvo.Vida.Machucado;
                c.alvoArmado = alvo.ClasseDaArma == ClasseArma.Taco || alvo.ClasseDaArma == ClasseArma.Faca;
                // LUT-18: fugindo = correndo e se afastando de mim; de costas = me dá as costas
                var v = alvo.Velocidade; v.y = 0f;
                c.alvoFugindo = alvo.Correndo && v.magnitude > 2f && Vector3.Dot(v, d) > 0f;
                c.alvoDeCostas = Vector3.Dot(Flat(alvo.transform.forward), d.normalized) > 0.5f;
            }
            return c;
        }

        /// <summary>LUT-06: ação liberada por um ramo do golpe atual/recoil para este botão, dentro da janela.</summary>
        string RamoAberto(BotaoLuta botao)
        {
            var r = Estado == EstadoLuta.Esquivando || Estado == EstadoLuta.JanelaContra ? Tabela.Resultado("Esquiva") : ultimoGolpe;
            if (r == null || r.ramos == null || botao == BotaoLuta.Nenhum) return null;
            bool recoil = Estado == EstadoLuta.Recoil || (AcertouUltimo && Time.time <= fimRecoil);
            bool esquiva = Estado == EstadoLuta.Esquivando || Estado == EstadoLuta.JanelaContra;
            if (!recoil && !esquiva && !(Estado == EstadoLuta.Atacando && AcertouUltimo)) return null;
            float t = esquiva ? Time.time - inicioEsquiva : (Estado == EstadoLuta.Atacando ? 0f : Time.time - (fimRecoil - Recoil));
            foreach (var ramo in r.ramos)
            {
                if (ramo.botao != botao || t < ramo.inicio || t > ramo.fim) continue;
                var a = Tabela.Acao(ramo.acao);
                if (a == null) continue;
                // contra normal × KO (regra dos 170): o seletor confere exigeAlvoInteiro/Machucado
                return ramo.acao;
            }
            return null;
        }

        /// <summary>
        /// Pede um golpe/defesa pelo botão (jogador) ou botão virtual (IA). Devolve o resultado escolhido (já iniciado) ou
        /// null. O chamador toca o <see cref="ResultadoLuta.clipe"/> (sempre um golpe aprovado).
        /// </summary>
        public ResultadoLuta Pedir(BotaoLuta botao, LutadorGTA alvo = null, EstadoBotao estado = EstadoBotao.Apertado, float sorteio = -1f, bool iniciar = true)
        {
            if (Caido || Estado == EstadoLuta.Reagindo) return null;
            alvo = alvo != null ? alvo : AlvoPadrao();
            var c = Contexto(botao, estado, alvo);
            // ramo de contra/combo: tenta primeiro só o ramo (o nome volta na ação)
            AcaoLuta a = null;
            if (c.acaoLiberadaPorRamo != null)
            {
                var r = Tabela.Acao(c.acaoLiberadaPorRamo);
                if (r != null && SeletorDeAcao.Passa(r, c)) a = r;
                else if (botao != BotaoLuta.Nenhum)
                {
                    // contra: KO_B/Desarme podem não passar; tenta os outros ramos do mesmo botão
                    var res = Estado == EstadoLuta.Esquivando || Estado == EstadoLuta.JanelaContra ? Tabela.Resultado("Esquiva") : ultimoGolpe;
                    if (res != null) foreach (var ramo in res.ramos)
                        {
                            if (ramo.botao != botao) continue;
                            var x = Tabela.Acao(ramo.acao); var c2 = c; c2.acaoLiberadaPorRamo = ramo.acao;
                            if (x != null && SeletorDeAcao.Passa(x, c2)) { a = x; break; }
                        }
                }
            }
            if (a == null) { c.acaoLiberadaPorRamo = null; a = SeletorDeAcao.Escolher(Tabela, c, sorteio >= 0f ? sorteio : Random.value); }
            if (a == null || string.IsNullOrEmpty(a.resultado)) return null;
            var res2 = Tabela.Resultado(a.resultado);
            if (res2 == null) return null;
            if (res2.tipo == TipoResultado.Esquiva) { Esquivar(alvo, res2); return res2; }
            if (res2.tipo == TipoResultado.Bloqueio) { Bloquear(true); return res2; }
            AlvoAtual = alvo != null ? alvo : AlvoAtual;
            if (iniciar) Iniciar(res2); else Pendente = res2;   // pendente: começa quando a pose começar (Comecou)
            return res2;
        }

        LutadorGTA AlvoPadrao()
        {
            if (Trava != null && Trava.Travado) return Trava.Alvo;
            if (AlvoAtual != null && AlvoAtual.isActiveAndEnabled) return AlvoAtual;
            // o mais perto à frente até 4 m (alcance do gancho longo)
            LutadorGTA melhor = null; float md = 4f;
            foreach (var l in Todos)
            {
                if (l == this || l == null) continue;
                var d = l.transform.position - transform.position; if (Mathf.Abs(d.y) > 1.2f) continue; d.y = 0f;
                if (d.magnitude > md || Vector3.Angle(Flat(transform.forward), d) > 90f) continue;
                md = d.magnitude; melhor = l;
            }
            return melhor;
        }

        /// <summary>Escolhido mas ainda não começado (o Golpes/RevideNpc ainda está no golpe anterior ou no aviso).</summary>
        public ResultadoLuta Pendente { get; internal set; }

        /// <summary>
        /// A pose do golpe 'clipe' começou agora (Golpes.Comecar / RevideNpc.ProximoGolpe). Usa o pendente se for o mesmo clipe;
        /// senão acha o resultado pelo clipe (sequência antiga). Mantém o tempo do LutadorGTA igual ao da pose.
        /// </summary>
        public ResultadoLuta Comecou(string clipe)
        {
            var r = Pendente != null && Pendente.clipe == clipe ? Pendente : ResultadoPorClipe(clipe);
            Pendente = null;
            if (r != null) Iniciar(r);
            return r;
        }

        /// <summary>O resultado (golpe com dano) que usa este clipe, do lado certo da tabela (jogador ou IA_).</summary>
        public ResultadoLuta ResultadoPorClipe(string clipe)
        {
            if (string.IsNullOrEmpty(clipe)) return null;
            var t = Tabela;
            foreach (var r in t.resultados) if (r.clipe == clipe && r.dano > 0f && r.tipo == TipoResultado.Golpe && r.nome.StartsWith("IA_") != ehJogador) return r;
            foreach (var r in t.resultados) if (r.clipe == clipe && r.dano > 0f) return r;
            return null;
        }

        /// <summary>Começa um resultado (o chamador toca o clipe). Gasta estamina; anuncia GolpeVisto para a plateia.</summary>
        public void Iniciar(ResultadoLuta r)
        {
            if (r == null) return;
            Atual = r; ultimoGolpe = r; Tempo = 0f; PararEncaixe = false; AcertouUltimo = false;
            quadrosClipe = Quadros(r.clipe);
            Estado = EstadoLuta.Atacando;
            Vida.GastarEstamina(r.custoEstamina);
            AoComecarGolpe?.Invoke(r);
            if (r.dano > 0f) EventosUrbanos.Anunciar(TipoEvento.GolpeVisto, transform.position, gameObject, AlvoAtual != null ? AlvoAtual.gameObject : null);
        }

        /// <summary>Velocidade do golpe atual (playback do resultado × jogador × cansaço/grogue). Use para avançar o quadro.</summary>
        public float VelocidadeAtual
        {
            get
            {
                if (Atual == null) return 1f;
                float v = Atual.velocidade * (ehJogador ? Atual.multVelocidadeJogador * RitmoLuta.VelocidadeGolpeJogador : RitmoLuta.VelocidadeGolpeIA) * Vida.MultVelocidade;   // 03/11 RitmoLuta
                // LUT-21: golpe em alvo grogue toca a 0,5× nos primeiros quadros ("golpe final")
                if (AlvoAtual != null && AlvoAtual.Vida.Atordoado && Tempo < Atual.TempoImpacto * 0.6f) v *= 0.5f;
                return v;
            }
        }

        /// <summary>O golpe que estou dando acertou (chamado pela PonteLuta). Abre o recoil/combo (LUT-06).</summary>
        public void MarcarAcerto() { AcertouUltimo = true; fimRecoil = Time.time + Recoil + (Atual != null ? Mathf.Max(0f, quadrosClipe / 30f - Tempo) : 0f); }

        /// <summary>O clipe terminou (chamado por quem toca a pose, ou sozinho pelo tempo).</summary>
        public void TerminouClipe()
        {
            if (Estado != EstadoLuta.Atacando) return;
            if (AcertouUltimo) { Estado = EstadoLuta.Recoil; fimRecoil = Time.time + Recoil; }
            else Estado = Vida.Atordoado ? EstadoLuta.Atordoado : EstadoLuta.Guarda;   // errou: a cadeia morre
            Atual = null;
        }

        // ------------------------------------------------------------------ defesa
        /// <summary>LUT-11: entra/sai do bloqueio (guarda aprovada em laço). Sem estamina não bloqueia.</summary>
        public void Bloquear(bool sim)
        {
            if (sim && (Caido || Vida.SemEstamina || Estado == EstadoLuta.Atacando || Estado == EstadoLuta.Reagindo)) return;
            if (sim) { Estado = EstadoLuta.Bloqueando; Atual = Tabela.Resultado(ehJogador ? "Bloqueio" : "IA_Bloqueio"); Tempo = 0f; }
            else if (Estado == EstadoLuta.Bloqueando && Time.time > fimBloqueioHit) { Estado = EstadoLuta.Guarda; Atual = null; }
        }

        /// <summary>LUT-12: esquiva contra o golpe do oponente (já conferida a janela). O atacante para o encaixe e erra.</summary>
        public void Esquivar(LutadorGTA atacante, ResultadoLuta esquiva = null)
        {
            Estado = EstadoLuta.Esquivando; inicioEsquiva = Time.time; esquivouDe = atacante;
            Vida.GastarEstamina(esquiva != null ? esquiva.custoEstamina : 6f);
            var lado = atacante != null && atacante.Atual != null ? atacante.Atual.ladoEsquiva : LadoDefesa.Tras;
            if (atacante != null) atacante.PararEncaixe = true;
            if (deslizarNaEsquiva && atacante != null)
            {
                var fora = transform.position - atacante.transform.position; fora.y = 0f; fora.Normalize();
                var dir = lado == LadoDefesa.Direita ? Vector3.Cross(Vector3.up, fora) : lado == LadoDefesa.Esquerda ? -Vector3.Cross(Vector3.up, fora) : fora;
                empurraPendente += dir * (lado == LadoDefesa.Longe ? 1.2f : distanciaEsquiva);
            }
            AoEsquivar?.Invoke(lado);
        }

        /// <summary>Esquivei deste atacante há pouco (o golpe dele erra).</summary>
        public bool EsquivouDe(LutadorGTA a) => a != null && esquivouDe == a && Time.time - inicioEsquiva <= duracaoEsquiva;

        /// <summary>
        /// Recebe o golpe 'r' de 'atacante' (chamado pela PonteLuta quando a ponta encostou). Decide bloqueio/esquiva/dano.
        /// </summary>
        public DesfechoAcerto ReceberGolpe(LutadorGTA atacante, ResultadoLuta r, Vector3 ponto, string regiao, out InfoReacao reacao)
        {
            reacao = default;
            if (r == null || Caido) return DesfechoAcerto.Nada;
            if (EsquivouDe(atacante)) return DesfechoAcerto.Esquivou;
            Vector3 deOnde = atacante != null ? atacante.transform.position : ponto - transform.forward;
            var d = deOnde - transform.position; d.y = 0f;
            float ang = Vector3.Angle(Flat(transform.forward), d);
            // IA decide se bloqueia (LUT-17: 83% em chute para "tough"; socos pela personalidade)
            if (!ehJogador && IA != null && Estado != EstadoLuta.Atacando && IA.DecidirBloqueio(atacante, r)) Bloquear(true);
            // LUT-11: bloqueio cobre ±90° e até 3 m
            if (Estado == EstadoLuta.Bloqueando && ang <= 90f && d.magnitude <= 3f && !r.derrubar)
            {
                Vida.GastarEstamina(custoBloqueio);
                fimBloqueioHit = Time.time + (r.som == SomGolpe.Taco ? 0.324f : r.som == SomGolpe.Faca ? 0.264f : voltaAoLoopBloqueio);
                empurraPendente += -d.normalized * empurraoBloqueioM;
                AoBloquear?.Invoke(atacante, r, r.ladoBloqueio);
                if (atacante != null) atacante.AoRecoilNoBloqueio?.Invoke(r);
                EventosUrbanos.Anunciar(TipoEvento.Briga, transform.position, atacante != null ? atacante.gameObject : null, gameObject);
                return DesfechoAcerto.Bloqueou;
            }
            // dano (LUT-07 × LUT-20 × arma)
            float multArma = atacante != null && atacante.Arma != null && atacante.Arma.classe != ClasseArma.Punhos ? atacante.Arma.dano : 1f;
            float dano = VidaLuta.DanoFinal(r.dano * multArma, atacante != null ? atacante.Vida : null, Vida);
            bool eraGrogue = Vida.Atordoado;
            float rel = ponto.y - AlturaPeito;
            reacao = ReacaoGolpe.Calcular(transform, deOnde, regiao == "pernas" ? Mathf.Min(rel, -0.4f) : rel, r, !ehJogador, Caido);
            Vida.LevarDano(dano, atacante != null ? atacante.gameObject : null);
            if (Estado == EstadoLuta.Atacando && r.forcarReacaoImediata) Atual = null;   // ForceImmediateReaction
            if (Estado != EstadoLuta.Caido) { Estado = EstadoLuta.Reagindo; fimReacaoSeguro = Time.time + Mathf.Min(maxReacao, RitmoLuta.MaxReacao); }
            empurraPendente += -d.normalized * r.empurrao * metrosPorEmpurrao;
            if (r.desarmarOponente || r.largarArma) LargarArma();
            if (atacante != null) { atacante.MarcarAcerto(); atacante.AoAcertar?.Invoke(this, r, ponto); }
            AoApanhar?.Invoke(atacante, r, reacao);
            EventosUrbanos.Anunciar(TipoEvento.LevouGolpe, transform.position, atacante != null ? atacante.gameObject : null, gameObject);
            EventosUrbanos.Anunciar(TipoEvento.Briga, transform.position, atacante != null ? atacante.gameObject : null, gameObject);
            if (r.derrubar && !Vida.Nocauteado) Vida.Nocautear(atacante != null ? atacante.gameObject : null);
            if (Vida.Nocauteado) return DesfechoAcerto.Nocaute;
            if (!eraGrogue && Vida.Atordoado) return DesfechoAcerto.Atordoou;
            return DesfechoAcerto.Acertou;
        }

        /// <summary>Empurrão sem dano (shove da IA, LUT-15/17): desloca este lutador suavemente.</summary>
        public void Empurrar(Vector3 deslocamento) { empurraPendente += new Vector3(deslocamento.x, 0f, deslocamento.z); }

        /// <summary>A reação animada terminou (ReacaoNpc/Golpes.Apanhar acabou): volta à guarda ou ao grogue.</summary>
        public void FimDaReacao() { if (Estado == EstadoLuta.Reagindo) Estado = Vida.Atordoado ? EstadoLuta.Atordoado : EstadoLuta.Guarda; }

        /// <summary>ARM-01 / LUT-21: larga a arma (DropWeapon / DisarmOpponent).</summary>
        public void LargarArma() { arma = null; SendMessage("AoLargarArma", SendMessageOptions.DontRequireReceiver); }

        /// <summary>Sai da luta (fim da briga).</summary>
        public void Sossegar() { if (!Caido) { Estado = EstadoLuta.Neutro; Atual = null; AlvoAtual = null; } }

        // ------------------------------------------------------------------ quadro a quadro
        void Update()
        {
            float dt = Time.deltaTime;
            var p = transform.position; Velocidade = dt > 0f ? (p - ultimaPos) / dt : Vector3.zero; ultimaPos = p;
            if (Vida.Nocauteado)
            {
                Estado = EstadoLuta.Caido;
                if (reviverSozinho && Vida.PodeLevantar) Vida.Reviver(0.3f);   // LUT-22: levantar (getup precisa de animação no jogador)
                return;
            }
            if (Estado == EstadoLuta.Caido) Estado = EstadoLuta.Neutro;

            if (Estado == EstadoLuta.Atacando && Atual != null)
            {
                Tempo += dt * VelocidadeAtual;
                if (encaixeProprio && !PararEncaixe && AlvoAtual != null) Encaixar(dt);
                if (quadrosClipe > 0f && Tempo * 30f >= quadrosClipe - 1f) TerminouClipe();
            }
            else if (Estado == EstadoLuta.Recoil && Time.time > fimRecoil) { Estado = EstadoLuta.Guarda; AcertouUltimo = false; }
            else if (Estado == EstadoLuta.Esquivando && Time.time - inicioEsquiva >= 0.6f) Estado = EstadoLuta.JanelaContra;   // LUT-13: contra a partir de 0,6 s
            else if (Estado == EstadoLuta.JanelaContra && Time.time - inicioEsquiva > duracaoEsquiva) { Estado = EstadoLuta.Guarda; esquivouDe = null; }
            else if (Estado == EstadoLuta.Bloqueando) Tempo += dt;
            else if (Estado == EstadoLuta.Reagindo && Time.time > fimReacaoSeguro) FimDaReacao();   // segurança se ninguém avisar o fim

            if (ehJogador && Entrada != null) LerJogador();
            AplicarEmpurrao(dt);
        }

        /// <summary>Bloqueio (segurar) e esquiva (toque) do jogador; ataques continuam pelo Golpes (PonteLuta.ClipeDoJogador).</summary>
        void LerJogador()
        {
            bool segura = Entrada.Segurado(BotaoLuta.Bloquear);
            if (Entrada.NoBuffer(BotaoLuta.Bloquear, -1f, false) && Estado != EstadoLuta.Atacando)
            {
                var atacante = AtacanteNaJanela();
                if (atacante != null && Estado != EstadoLuta.Esquivando && Estado != EstadoLuta.JanelaContra)
                {
                    Entrada.NoBuffer(BotaoLuta.Bloquear);
                    var r = Pedir(BotaoLuta.Bloquear, atacante);   // a ação "Esquiva" (P40) vence o bloqueio (P8) dentro da janela
                    if (r != null && r.tipo == TipoResultado.Esquiva) return;
                }
            }
            if (segura && Estado != EstadoLuta.Bloqueando && Estado != EstadoLuta.Esquivando && Estado != EstadoLuta.JanelaContra) Bloquear(true);
            else if (!segura && Estado == EstadoLuta.Bloqueando) Bloquear(false);
        }

        /// <summary>Oponente a ≤1,8 m dentro da janela de esquiva do golpe dele (LUT-12).</summary>
        LutadorGTA AtacanteNaJanela()
        {
            foreach (var l in Todos)
            {
                if (l == this || l == null || !l.Golpeando || l.AlvoAtual != this && l.AlvoAtual != null) continue;
                if ((l.Flags & FlagsGolpe.VitimaPodeReagir) == 0) continue;
                if (Vector3.Distance(l.transform.position, transform.position) <= 1.8f) return l;
            }
            return null;
        }

        /// <summary>LUT-05: gira até 'giroGrausPorS' para encarar o alvo e desliza para a distância ideal; para no impacto.</summary>
        void Encaixar(float dt)
        {
            if (Atual.pararNoImpacto && Tempo >= Atual.TempoImpacto) return;
            if (Atual.pararDepoisDe > 0f && Tempo >= Atual.pararDepoisDe) return;
            var passo = EncaixeNoAlvo.Calcular(transform, AlvoAtual.transform.position, Atual, dt, out var novaRot);
            if (novaRot.HasValue) transform.rotation = novaRot.Value;
            empurraPendente += passo;
        }

        void AplicarEmpurrao(float dt)
        {
            if (empurraPendente.sqrMagnitude < 1e-6f) return;
            // a reação aprovada (cambalear/cair) já leva o corpo para trás: não somar empurrão por cima
            var rn = GetComponent<PipaVerse.ReacaoNpc>(); var gp = GetComponent<PipaVerse.Golpes>();
            if (rn != null && rn.Ativo || gp != null && gp.Apanhando) { empurraPendente = Vector3.zero; return; }
            var passo = Vector3.MoveTowards(Vector3.zero, empurraPendente, Mathf.Max(1.5f, empurraPendente.magnitude * 10f) * dt);
            empurraPendente -= passo;
            var cc = GetComponent<CharacterController>();
            if (cc != null && cc.enabled) cc.Move(passo); else transform.position += passo;
            var m = GetComponent<PipaVerse.Morador>();
            if (m != null) m.Reposicionar(transform.position, PipaVerse.Tri.YawDe(transform));   // o Morador reaplica a posição guardada
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

        /// <summary>Quadros do clipe aprovado (PoseCalculadaGenies). Sem o clipe: duração padrão de 20 quadros.</summary>
        public static float Quadros(string clipe)
        {
            if (string.IsNullOrEmpty(clipe)) return 20f;
            int q = PipaVerse.PoseCalculadaGenies.Quadros(clipe);
            return q > 0 ? q : 20f;
        }
    }
}
