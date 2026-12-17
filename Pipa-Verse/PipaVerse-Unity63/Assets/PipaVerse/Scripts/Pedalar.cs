using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Andar de BMX com as poses aprovadas no Blender em 06/10/2026 (bike_genies.blend):
    /// pedalar_sentado_bmx_APROVADA → pose_pedalar_sentado_bmx (devagar, sentado no selim) e
    /// pedalar_bmx_APROVADA → pose_pedalar_bmx (rápido, em pé), as duas no mesmo ciclo do pedivela (37 q = uma volta,
    /// θ = 0 pedal esquerdo embaixo); a velocidade mistura uma com a outra (mesmo quadro, pé no pedal).
    /// parado_bmx_APROVADA → pose_parado_bmx (60 q, laço com respiração: em pé por cima do tubo, os dois pés no chão; bike
    /// 2° para a esquerda, pedais na vertical, θ = 0).
    /// montar_bmx_APROVADA → pose_montar_bmx (46 q): puxa a bike até 38°, passa a perna por cima do tubo e endireita; a
    /// inclinação da bike é a do montar_bmx_bike_APROVADA (mesmas chaves, em <see cref="InclinacaoMontar"/>). Descer = o
    /// montar de trás para frente (a bike para antes, na pose parada).
    /// E perto de uma <see cref="Bicicleta"/> monta, E na bike desce; W pedala, S freia (e dá ré devagar), A/D vira,
    /// Shift acelera: em pé e, acima de 7 m/s, o SPRINT APROVADO (08/10/2026, pedalar_bmx_sprint_APROVADA → pose_pedalar_bmx_sprint):
    /// a BMX balança ±6° na linha das rodas no chão (bmx_balanco_sprint_APROVADA: + = esquerda = 6°·sin θ), o pedivela fica
    /// em no máximo 110 rpm e as rodas giram pela velocidade real.
    /// 13/10/2026: BUNNY HOP APROVADO (bmx_bunnyhop_APROVADA -> pose_bmx_bunnyhop, 42 q; a bike em bmx_bunnyhop_bike.json: inclinação
    /// para a frente e altura da traseira por quadro, girando em volta do contato da roda de trás). Espaço andando (> 1,5 m/s):
    /// pedais na horizontal (pé direito na frente), o corpo faz o arco aprovado e o jogador sobe junto (passa por cima de
    /// meio-fio). Entrada e saída misturadas em 4 quadros com o pedalar.
    /// Física calibrada pelo BMX Streets (engenharia reversa, 13/10/2026, extracao_re_skaterxl_bmxstreets.md): o pulo é uma
    /// troca de velocidade (normal do solo × para cima, 50/50) — numa rampa a bike sai pela perpendicular e o voo dura o que a
    /// gravidade mandar (o clipe segura a pose do pico até pousar); o guidão esterça 20° a 0 km/h, 5° a 50, 1° a 100, e a
    /// inclinação da curva vem de atan(v·ω/g) até 25°.
    /// 14/10/2026 — manobras do relatório completas: PULO LATERAL (A/D segurado no Espaço: sideHopDir = normal × frente, até 1,5 m/s
    /// de lado), REDUÇÃO NO VERT (decolando de superfície a mais de 45°, força × 0,6), EMPINAR/MANUAL (C ou Ctrl segurado acima de
    /// 1,5 m/s: o centro de massa vai para trás (+0,25 m), a frente sobe pivotando no contato da roda de trás com os quadros 0–15 do
    /// bunny hop aprovado — a mesma pose armada, sem pose nova; pedais travam na horizontal, não pedala, vira pela metade) e
    /// SUBIR MEIO-FIO (degrau de 5 a 25 cm à frente: a bike faz o bunny hop sozinha no instante em que a roda de trás vai cair
    /// depois do degrau, com a altura do degrau + 8 cm, em vez de o CharacterController 'teleportar' 15 cm para cima).
    /// Shift acelera. A bike inclina para o lado da curva, não entra em água funda (AguaMundo) e qualquer teleporte do
    /// jogador (missão, R/T) desmonta na hora, sem animação (Jogador.Teleportar).
    /// </summary>
    public class Pedalar : MonoBehaviour, IAjusteDepoisDaPose
    {
        const string DEVAGAR = "pose_pedalar_bmx" /* t02 13/11 (Eduardo "b"): devagar também em pé — sentado não cabe na lei com o tênis */, RAPIDO = "pose_pedalar_bmx", SPRINT = "pose_pedalar_bmx_sprint", PARADO = "pose_parado_bmx", MONTAR = "pose_montar_bmx", PULO = "pose_bmx_bunnyhop";
        [System.Serializable] class DadosPulo { public int quadros; public float[] pitch_graus, altura_tras, altura_frente; }
        static DadosPulo dadosPulo; static bool dadosLidos;
        const float PULO_VEL_MIN = 1.5f, THETA_PULO = Mathf.PI / 2f, MISTURA_PULO = 4f;   // pedais na horizontal, pé direito na frente
        /// <summary>Clipe do bunny hop: a traseira descola no q16, pico no q24, pousa no q31 (altura 0,305 m em chão plano).</summary>
        const float Q_DECOLA = 16f, Q_PICO = 24f, Q_POUSO = 31f, ALTURA_HOP = 0.305f, HOP_REL = 0.5f;
        /// <summary>Entre-eixos da BMX (m) e inclinação máxima na curva (°).</summary>
        const float L_EIXOS = 1.10f, INCLINA_FISICA_MAX = 40f;   // 16/10 (Eduardo): inclinação igual ao GTA IV (VEI-15, bike até 40°)
        /// <summary>BMX Streets: pulo lateral (m/s por unidade de A/D), redução no vert (normal a mais de 45°), empinar (quadro armado
        /// do bunny hop, tempo de subida) e meio-fio (degrau mínimo/máximo que a bike pula sozinha, folga).</summary>
        const float LADO_HOP_VEL = 1.5f, VERT_ANGULO = 45f, VERT_REDUTOR = 0.6f, Q_EMPINA = 15f, EMPINA_TEMPO = 0.35f, EMPINA_VEL_MIN = 1.5f;
        const float DEGRAU_MIN = 0.05f, DEGRAU_MAX = 0.25f, DEGRAU_FOLGA = 0.08f, DEGRAU_INTERVALO = 0.1f;
        /// <summary>Velocidades (m/s): normal (sentado), com Shift (em pé), ré; acelerações (m/s²); curva máxima (°/s).</summary>
        public float velNormal = 4.5f, velRapida = 11f, velRe = 1.5f, acelera = 3f, freia = 6f, solta = 1.5f, giroMax = 80f;
        /// <summary>23/11/2026 (P01): gravidade (m/s²) da componente AO LONGO da rampa de transição (quarter, bowl). Era a do pulo do
        /// jogo (Jogador.gravidade = 22, 2,24× a real): a bike perdia o embalo na subida como numa rampa 2,24× mais alta. No ar
        /// (acima do lábio) continua a do jogo.</summary>
        public float gravidadeRolar = 9.81f;
        /// <summary>P01 V2: potência do pedal por kg (W/kg) ao SUBIR chão inclinado: a aceleração do pedal fica ≤ potência ÷ v.
        /// Sentado 6 W/kg (~450 W), em pé (Shift) 12 W/kg (~900 W, arrancada forte). No plano o pedal segue as taxas do AjustesBike.</summary>
        public float potenciaPedal = 6f, potenciaPedalEmPe = 12f;
        /// <summary>Mistura sentado → em pé entre estas velocidades (m/s).</summary>
        const float EM_PE_DE = 5.0f, EM_PE_ATE = 6.5f;
        /// <summary>Sprint: mistura em pé → sprint entre estas velocidades (m/s); balanço da bike (°); cadência máxima (110 rpm, rad/s).</summary>
        const float SPRINT_DE = 7.0f, SPRINT_ATE = 9.0f, BALANCO = 6f, CADENCIA_MAX = 110f / 60f * 2f * Mathf.PI;
        const float ALCANCE_MONTAR = 1.6f, INCLINA_MAX = 12f, AGUA_MAX = 0.25f;
        /// <summary>21/10 (T14): depois de bater de lado (parede/prédio), A/D gira a bike no lugar (rad/s) por ENCOSTADO_TEMPO s,
        /// para sair sem ficar preso nem precisar dar ré (parado, o guidão sozinho quase não vira).</summary>
        const float GIRO_ENCOSTADO = 1.6f, ENCOSTADO_TEMPO = 0.5f;
        /// <summary>Parado: bike 2° para a esquerda, pedivela em θ = 0; entra depois de 0,25 s sem pedalar, troca em 0,35 s.</summary>
        const float INCLINA_PARADA = 2f, THETA_PARADO = 0f, ESPERA_PARAR = 0.25f, TROCA = 0.35f;
        /// <summary>Montar: 46 quadros; no quadro 0 o quadril está 0,22 m à esquerda e 0,33 m à frente da bike.</summary>
        const float Q_MONTAR = 45f;
        /// <summary>30/10/2026 (Eduardo: "a subida na bike ta muito lenta ... o jogador precisa subir na bike em menos de 1 segundo"):
        /// o montar roda a 56 q/s (45 quadros em 0,80 s; era 30 q/s = 1,5 s). O descer continua a 30 q/s.</summary>
        const float Q_POR_S_MONTAR = 56f;   // 03/11/2026: não usado — agora aj.tempoMontar (0,30 s) / aj.tempoDescer (0,25 s)
        static readonly Vector2 LADO_MONTAR = new Vector2(0.22f, 0.33f);
        /// <summary>O Jogo passa as teclas a cada quadro: frente (W/S), lado (A/D), correr (Shift).</summary>
        [System.NonSerialized] public float frente, lado; [System.NonSerialized] public bool correr;
        /// <summary>Espaço neste quadro (o Jogo liga; o Pedalar consome).</summary>
        [System.NonSerialized] public bool pular;
        /// <summary>
        /// 17/10/2026 (Reelo Bikes): multiplicador da peça instalada na bike montada ("rodas", "selim", "coroa", "guidao",
        /// "manoplas", "pedais"); o Jogo responde 1 para as BMX públicas e o nível comprado para a bike do jogador.
        /// </summary>
        public static System.Func<Bicicleta, string, float> MultPeca;
        float Mp(string id) => MultPeca != null && bike != null ? MultPeca(bike, id) : 1f;
        /// <summary>C/Ctrl segurado: empinar (manual) — o Jogo liga a cada quadro.</summary>
        [System.NonSerialized] public bool empinar;
        /// <summary>
        /// 18/10/2026 — MANOBRAS BMX APROVADAS (22, <see cref="ManobraBmx"/>): a de laço (manual, track stand, empinar andando…)
        /// vale enquanto a tecla da vaga estiver segurada — o Jogo liga a cada quadro; as de uma vez (barspin, 180, backflip…)
        /// pelo <see cref="PedirManobra"/>. A bike e o corpo tocam o clipe juntos, no chão de verdade, e misturam com o pedalar
        /// na entrada e na saída. Com o clipe do empinar andando, o C/Ctrl empina pedalando.
        /// </summary>
        [System.NonSerialized] public string manobraSegurada;
        /// <summary>Testes automáticos: manobra de laço segurada (vale no lugar da tecla).</summary>
        public static string ManobraSeguradaTeste;
        /// <summary>Pede uma manobra de uma vez: começa se der (andando, no chão, fora do pulo).</summary>
        public void PedirManobra(string id) => manobraPedida = id;
        string manobraPedida, manobraPendente, poseSaiMan; ManobraBmx.Clipe man; float qMan, tMan, thetaMan, saiMan, qSaiMan;
        Vector3 posSaiBike; Quaternion rotSaiBike = Quaternion.identity;
        const string WHEELIE = "wheelie_andando";
        /// <summary>Quadros de mistura com o pedalar na entrada e na saída; ré do fakie (m/s).</summary>
        const float MISTURA_MAN = 6f, VEL_FAKIE = 2f;
        /// <summary>12/11/2026 (t31): saindo de ré de uma manobra (180, fakie) com W: m/s² até voltar para a frente; a velocidade a retomar.</summary>
        const float REVERTE_MANOBRA = 25f; float retomaV;
        /// <summary>Manobras que não pedem velocidade para começar.</summary>
        static readonly System.Collections.Generic.HashSet<string> SEM_VELOCIDADE = new System.Collections.Generic.HashSet<string> { "track_stand", "fakie", "half_cab" };
        /// <summary>Manobra em andamento (id do clipe) e quanto já foi (0..1; laço = 1).</summary>
        public string ManobraAtual => man?.id;
        public float ProgressoManobra => man == null ? 0f : man.laco ? 1f : Mathf.Clamp01(qMan / (man.quadros - 1));
        /// <summary>Testes automáticos: quando definidos, valem no lugar das teclas.</summary>
        public static float? FrenteTeste, LadoTeste; public static bool? CorrerTeste, EmpinarTeste; public static bool PularTeste;

        enum Fase { Montando, Andando, Descendo }
        Jogador j; CharacterController cc;
        Bicicleta bike; Fase fase;
        /// <summary>Bike em que o jogador está (null a pé).</summary>
        public Bicicleta Bike => bike;
        Vector3 posBike; float yaw, v, vy, theta, roda, sprint, inclina, t, tPar, emPe, parado, semPedalar, qMontar, saiParado;
        bool pulando, noAr, decolou; float qPulo, hPulo, saiPulo, thetaPulo, tAr, tVoo, tEntraPulo = 0.133f; Vector3 normalSolo = Vector3.up; Quaternion caimentoVoo = Quaternion.identity;
        float ladoHop, alturaHop = ALTURA_HOP, empina, tDegrau, encostado; Vector3 vLadoAr; bool hopMeioFio;
        /// <summary>Empinando (0..1) e subindo meio-fio com o pulo automático (para testes e HUD).</summary>
        public float Empinando => empina; public bool PuloMeioFio => pulando && hopMeioFio;
        /// <summary>No ar do bunny hop (para testes e HUD).</summary>
        public bool Pulando => pulando;
        public bool Ativo => bike != null;
        /// <summary>Montando ou descendo (as teclas não valem).</summary>
        public bool Animando => Ativo && fase != Fase.Andando;

        /// <summary>03/11/2026: todos os números de controle (curva, guidão, montar/descer, pulo, batida, meio-fio, preso).</summary>
        [System.NonSerialized] public AjustesBike aj;
        /// <summary>03/11/2026: guidão esterçado de verdade e as mãos junto (<see cref="GuidaoBike"/>).</summary>
        readonly GuidaoBike guidaoBike = new GuidaoBike();
        float guidao, frAnt;
        /// <summary>03/11/2026 — pulo: segurando o Espaço (agachado esperando), carga (s), buffer do aperto, tempo desde o início.</summary>
        bool segurando, entrouDoPedal; float tSegurou, bufPulo, tPulo, bufMan;
        /// <summary>03/11/2026 — preso: tempo querendo andar sem sair do lugar; última posição.</summary>
        float tPreso; Vector3 alvoDes; bool desencalhando;
        /// <summary>Última batida lateral do CharacterController neste quadro (OnControllerColliderHit).</summary>
        bool bateu; Vector3 bateuNormal, bateuPonto;
        /// <summary>03/11/2026: Time.time da última batida DE VERDADE (de frente, contra parede mais alta que um degrau, acima de
        /// <see cref="AjustesBike.velQuedaFrontal"/>). A QuedaBicicleta deve derrubar só se isto for recente.</summary>
        public float UltimoImpactoReal { get; private set; } = -9f;
        /// <summary>03/11/2026: true por alguns décimos depois de subir degrau, raspar na parede ou desencalhar — o freio de
        /// posição desses quadros NÃO é batida (a QuedaBicicleta não deve derrubar).</summary>
        public bool AbsorveuBatida => Time.time - tAbsorveu < 0.25f;
        float tAbsorveu = -9f;
        /// <summary>03/11/2026: por que a última manobra pedida ainda não saiu (null = saiu/nada pedido), para o HUD.</summary>
        public string MotivoManobra { get; private set; }
        /// <summary>Testes automáticos: Espaço segurado (null = teclado/controle de verdade).</summary>
        public static bool? PularSeguradoTeste;
        /// <summary>12/11/2026 (t19): testes automáticos — true = batida na parede pela regra antiga (perdia velocidade a cada quadro
        /// de contato), para medir antes/depois no mesmo Play. Nunca ligado no jogo.</summary>
        public static bool BatidaAntigaTeste;

        void Awake() { j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); aj = AjustesBike.Carregar(); }

        float QpsMontar => Q_MONTAR / Mathf.Max(0.05f, aj.tempoMontar);
        float QpsDescer => Q_MONTAR / Mathf.Max(0.05f, aj.tempoDescer);
        /// <summary>Primeiro quadro do pulo usado (q0–q7 do clipe aprovado são iguais) e o quadro do agachado (quadril mais baixo).</summary>
        /// <summary>t02 15/11 rodada12: entrada do bunny hop — o pedivela volta à horizontal se ela está até VOLTA_PULO para trás, gira a
        /// VEL_PED_PULO × CADENCIA_MAX e a mistura pedalar→pulo dura no mínimo T_MISTURA_PULO (prova11: Δjoelho 11°/q no pulo 1).</summary>
        const float VOLTA_PULO = 0.9f * Mathf.PI, VEL_PED_PULO = 0.75f, T_MISTURA_PULO = 0.25f;
        const float Q_INICIO_PULO = 7f, Q_AGACHA = 11f, QPS_CLIPE = 30f;   // t02 13/11 rodada9: QPS_CLIPE = fps do clipe aprovado do bunny hop (pose_bmx_bunnyhop.json)

        /// <summary>Espaço/botão A segurado agora (toque: não há "segurar" — o pulo sai no toque).</summary>
        bool PuloSegurado()
        {
            if (PularSeguradoTeste.HasValue) return PularSeguradoTeste.Value;
            var kb = UnityEngine.InputSystem.Keyboard.current; var pad = UnityEngine.InputSystem.Gamepad.current;
            return (kb != null && kb.spaceKey.isPressed) || (pad != null && pad.buttonSouth.isPressed);
        }

        void OnControllerColliderHit(ControllerColliderHit h)
        {
            if (!Ativo || h.normal.y > 0.7f) return;                                   // chão/rampa não é batida
            bateu = true; bateuNormal = h.normal; bateuPonto = h.point;
        }

        /// <summary>Cápsula do jogador livre em <paramref name="pes"/> (cenário, sem gatilhos).</summary>
        bool Livre(Vector3 pes)
        {
            float r = cc.radius - 0.02f; var c = pes + cc.center; float meia = Mathf.Max(0f, cc.height * 0.5f - cc.radius);
            // T08c 26/11/2026: chão/espaço livre/roda da frente da bike = máscara do ChaoMundo (cenário SEM a camada 13 do corpo físico CorpoAtivo). Com a máscara crua do Tri o corpo físico do próprio ciclista (raiz "CorpoAtivo_<nome>", fora do filtro de Jogador) dava espaço ocupado/degrau alto/batida e o meio-fio derrubava.
            return !Physics.CheckCapsule(c + Vector3.up * (meia + 0.03f), c - Vector3.up * (meia - 0.03f), r, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
        }

        /// <summary>03/11/2026: depois do PoseCalculadaGenies: mãos seguem as manoplas do guidão esterçado.</summary>
        public void AjustarDepoisDaPose(Transform quadril)
        {
            if (!Ativo || quadril == null) return;
            if (NoClipeMontar) { SolaNoChao(quadril); MaosNaPegada(quadril, j.PesoCena); return; }   // t02 16/11 rodada15: montar/descer
            if (fase == Fase.Montando || (man != null && !SemPecasNoClipe)) return;
            SolaNoChao(quadril);   // t02 13/11 rodada9: antes das mãos (o IK das mãos volta a pôr as mãos nas manoplas)
            if (pesoPar > 0.001f) MaosNaPegada(quadril, pesoPar);   // t02 16/11 rodada16: pose parada com a mesma pegada do fim do montar (mão fora da ponta do guidão)
            guidaoBike.MaosNasManoplas(quadril.GetComponentInParent<Animator>());
        }

        /// <summary>t02 13/11 rodada10 (Play: pose parada aprovada com a sola ESQ 1,8 mm DENTRO do chão; no Blender 0,4 mm acima): mede
        /// a MALHA do avatar do jogo (a sola fica ~1,4–2,2 mm mais baixa que no Blender) a cada 10 quadros com a pose parada: vértice
        /// mais baixo de cada pé × chão de verdade embaixo dele, e sobe o corpo inteiro o que faltar para SOLA_FOLGA (≤ SOLA_SOBE_MAX),
        /// sem mudar a pose. Chamado antes do IK das mãos (as mãos voltam às manoplas).</summary>
        void SolaNoChao(Transform quadril)
        {
            if (pesoPar <= 0.001f || quadroPar != Time.frameCount) { sobeSola = 0f; proxSola = 0; return; }
            var an = quadril.GetComponentInParent<Animator>(); if (an == null || !an.isHuman) return;
            if (Time.frameCount >= proxSola || (NoClipeMontar && pesoPar < 0.999f))   // t02 16/11 rodada16: na entrada do montar mede a cada quadro (rodada15: só com peso 1)
            {
                proxSola = Time.frameCount + 10; float falta = 0f;
                var pe = an.GetBoneTransform(HumanBodyBones.LeftFoot); var pd = an.GetBoneTransform(HumanBodyBones.RightFoot);
                if (pe != null && pd != null)
                {
                    if (assadaSola == null) assadaSola = new Mesh();
                    float yE = float.MaxValue, yD = float.MaxValue; Vector3 bE = default, bD = default;
                    float yPes = Mathf.Min(pe.position.y, pd.position.y) + 0.05f;
                    foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        if (!r.enabled || !r.gameObject.activeInHierarchy || r.sharedMesh == null || r.bounds.min.y > yPes) continue;
                        r.BakeMesh(assadaSola, true); var vs = assadaSola.vertices; var tr = r.transform;
                        for (int i = 0; i < vs.Length; i++)
                        {
                            var w = tr.position + tr.rotation * vs[i];
                            float dE = (w - pe.position).sqrMagnitude, dD = (w - pd.position).sqrMagnitude;
                            if (dE < dD) { if (dE < 0.0625f && w.y < yE) { yE = w.y; bE = w; } }
                            else if (dD < 0.0625f && w.y < yD) { yD = w.y; bD = w; }
                        }
                    }
                    if (yE < float.MaxValue && Bicicleta.ChaoY(bE, out float cE)) falta = Mathf.Max(falta, cE + SOLA_FOLGA - yE);
                    if (yD < float.MaxValue && Bicicleta.ChaoY(bD, out float cD)) falta = Mathf.Max(falta, cD + SOLA_FOLGA - yD);
                }
                float sobeNovo = Mathf.Clamp(falta / Mathf.Max(0.05f, pesoPar), 0f, SOLA_SOBE_MAX);   // medido já com o peso desta mistura
                sobeSola = NoClipeMontar && pesoPar >= 0.999f ? Mathf.Max(sobeSola, sobeNovo) : sobeNovo;   // t02 16/11 rodada15/16: com a pose inteira nunca desce (passinho); na entrada segue o chão
            }
            if (sobeSola > 0f) quadril.position += Vector3.up * (sobeSola * pesoPar);
        }
        const float SOLA_SOBE_MAX = 0.02f, SOLA_FOLGA = 0.0004f; float chaoParY, pesoPar, sobeSola; int quadroPar = -1, proxSola; Mesh assadaSola;

        // ---------------------------------------------------------------- t02 16/11 rodada15: montar/descer (prova rodada14)
        /// <summary>No clipe do montar/descer (o corpo vai pela pose_montar_bmx).</summary>
        bool NoClipeMontar => Ativo && (fase == Fase.Montando || (fase == Fase.Descendo && qMontar < Q_MONTAR));
        /// <summary>Peso da entrada do montar (idle → pose) em aj.tempoMontar × 0,4 (0,12 s); o clipe espera no q0 até chegar a 1.</summary>
        float PesoEntrada => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.05f, aj.tempoEntradaMontar)));   // t02 16/11 rodada16: 0,25 s suave (0,12 s linear: cotovelo 28°/quadro)
        /// <summary>Testes: maior deslocamento (mm) e giro (°) que o IK pôs numa mão neste quadro (montar/descer).</summary>
        public float CorrecaoMaoMm { get; private set; }
        public float CorrecaoMaoGraus { get; private set; }
        /// <summary>Testes: maior giro (°) que a clavícula recebeu neste quadro para o braço alcançar a manopla (t02 rodada16).</summary>
        public float CorrecaoOmbroGraus { get; private set; }

        [System.Serializable] class DadosClipe { public int quadros; public string[] ossos; public float[] rot; }
        static readonly string[,] PAIS_CLIPE = {
            { "Spine", "Hips" }, { "Spine1", "Spine" }, { "Spine2", "Spine1" }, { "Neck", "Spine2" }, { "Head", "Neck" },
            { "LeftShoulder", "Spine2" }, { "LeftArm", "LeftShoulder" }, { "LeftForeArm", "LeftArm" }, { "LeftHand", "LeftForeArm" },
            { "RightShoulder", "Spine2" }, { "RightArm", "RightShoulder" }, { "RightForeArm", "RightArm" }, { "RightHand", "RightForeArm" },
            { "LeftUpLeg", "Hips" }, { "LeftLeg", "LeftUpLeg" }, { "LeftFoot", "LeftLeg" }, { "LeftToeBase", "LeftFoot" },
            { "RightUpLeg", "Hips" }, { "RightLeg", "RightUpLeg" }, { "RightFoot", "RightLeg" }, { "RightToeBase", "RightFoot" } };
        static float[] deltaMontar; static bool deltaLido;

        /// <summary>Maior giro de junta (°) em cada intervalo q→q+1 da pose_montar_bmx: rotação de cada osso relativa ao pai (não depende do
        /// repouso do avatar). Ex.: q18→19 65° (coxa D), q16→17 43° (joelho D). null se o JSON não existe.</summary>
        static float[] DeltasMontar()
        {
            if (deltaLido) return deltaMontar;
            deltaLido = true;
            var ta = Resources.Load<TextAsset>(MONTAR); if (ta == null) return null;
            DadosClipe d; try { d = JsonUtility.FromJson<DadosClipe>(ta.text); } catch { return null; }
            if (d == null || d.ossos == null || d.rot == null || d.quadros < 2) return null;
            int n = d.ossos.Length; if (d.rot.Length < d.quadros * n * 4) return null;
            var ix = new System.Collections.Generic.Dictionary<string, int>();
            for (int i = 0; i < n; i++) ix[d.ossos[i]] = i;
            Quaternion R(int f, int o) { int k = (f * n + o) * 4; return new Quaternion(d.rot[k], d.rot[k + 1], d.rot[k + 2], d.rot[k + 3]); }
            var res = new float[d.quadros - 1];
            for (int f = 0; f < d.quadros - 1; f++)
                for (int p = 0; p < PAIS_CLIPE.GetLength(0); p++)
                {
                    if (!ix.TryGetValue(PAIS_CLIPE[p, 0], out int o) || !ix.TryGetValue(PAIS_CLIPE[p, 1], out int pai)) continue;
                    var a = Quaternion.Inverse(R(f, pai)) * R(f, o); var b = Quaternion.Inverse(R(f + 1, pai)) * R(f + 1, o);
                    res[f] = Mathf.Max(res[f], Quaternion.Angle(a, b));
                }
            return deltaMontar = res;
        }

        /// <summary>Anda o clipe do montar (<paramref name="sentido"/> +1) ou do descer (−1) por <paramref name="dt"/> segundos: até
        /// <paramref name="qps"/> quadros/s, mas em cada intervalo do clipe nunca mais rápido que aj.velJuntaMontar / Δjunta do intervalo.</summary>
        float AvancarClipe(float q, float dt, float qps, float sentido)
        {
            var d = DeltasMontar();
            if (d == null || aj.velJuntaMontar <= 0f) return q + sentido * qps * dt;
            for (int guarda = 0; guarda < 64 && dt > 1e-6f; guarda++)
            {
                int i = sentido > 0f ? Mathf.FloorToInt(q + 1e-4f) : Mathf.CeilToInt(q - 1e-4f) - 1;   // intervalo i→i+1 em que q anda
                if (i < 0 || i >= d.Length) { q += sentido * qps * dt; break; }
                float taxa = Mathf.Min(qps, aj.velJuntaMontar / Mathf.Max(d[i], 0.01f));
                float borda = sentido > 0f ? i + 1 : i, falta = Mathf.Abs(borda - q), passo = taxa * dt;
                if (passo < falta) { q += sentido * passo; break; }
                q = borda; dt -= falta / taxa;
            }
            return q;
        }

        static readonly string[] MAOS_CLIPE = { "LeftHand", "RightHand" };
        readonly Vector3[] maoLocal = new Vector3[2]; readonly Quaternion[] maoRotLocal = new Quaternion[2]; bool maoTentada, maoPronta;

        /// <summary>No Blender as mãos ficam na pegada do parado, presas à bike, nos 46 quadros do montar ("mãos fechadas nas manoplas (a
        /// pegada do parado, girando com a bike)", montar_bmx_APROVADA_fonte.py). No jogo a pose crua deixava a mão E até 17,6 mm fora e a D
        /// 9,1 mm dentro da manopla (q20–q30, prova rodada14). Alvo = a mão do próprio clipe no q45 (= parado q0) NESTE avatar, no referencial
        /// da bike, subida junto com o SolaNoChao; IK de dois ossos com o cotovelo no plano da pose (nenhuma pose nova). Peso = o da entrada.</summary>
        void MaosNaPegada(Transform quadril, float w)
        {
            CorrecaoMaoMm = 0f; CorrecaoMaoGraus = 0f; CorrecaoOmbroGraus = 0f;
            var an = quadril.GetComponentInParent<Animator>(); if (an == null || bike == null || w <= 0.001f) return;
            var bt = bike.transform;
            if (!maoTentada)
            {
                maoTentada = true;
                var pc = quadril.GetComponentInParent<PoseCalculadaGenies>(); var ps = new Vector3[2]; var rs = new Quaternion[2];
                if (pc != null && pc.OssosNoQuadro(MONTAR, Mathf.RoundToInt(Q_MONTAR), MAOS_CLIPE, ps, rs))
                {
                    var inv = Quaternion.Inverse(Quaternion.AngleAxis(InclinacaoMontar(Q_MONTAR), Vector3.forward));   // bike no q45: 2°, raiz na origem
                    for (int i = 0; i < 2; i++)
                    {
                        maoLocal[i] = inv * ps[i]; maoRotLocal[i] = inv * rs[i];
                        // t02 16/11 rodada16: pegada um pouco para fora da ponta interna da manopla e da superfície (mão × Bars 1,3–4,1 mm)
                        var g = bike.PecaPorNome(i == 0 ? "Grip" : "Grip.001"); var rg = g != null ? g.GetComponent<Renderer>() : null;
                        if (rg == null) continue;
                        var c = bt.InverseTransformPoint(rg.bounds.center);
                        var raio = new Vector3(0f, maoLocal[i].y - c.y, maoLocal[i].z - c.z);
                        maoLocal[i] += Vector3.right * (Mathf.Sign(c.x) * aj.pegadaFora) + (raio.sqrMagnitude > 1e-8f ? raio.normalized * aj.pegadaRaio : Vector3.zero);
                    }
                    maoPronta = true;
                }
            }
            if (!maoPronta) return;
            var sobe = Vector3.up * (sobeSola * pesoPar);
            var chega = bt.rotation * Vector3.up * (0.05f * (NoClipeMontar ? 1f - PesoEntrada : 0f));   // entrada: a mão fechada chega por cima
            for (int i = 0; i < 2; i++)
            {
                bool e = i == 0;
                var clav = an.GetBoneTransform(e ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder);
                var ombro = an.GetBoneTransform(e ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var cot = an.GetBoneTransform(e ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var mao = an.GetBoneTransform(e ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                if (ombro == null || cot == null || mao == null) continue;
                var p0 = mao.position; var r0 = mao.rotation;
                var alvo = Vector3.Lerp(p0, bt.position + bt.rotation * maoLocal[i] + sobe + chega, w); var rot = bt.rotation * maoRotLocal[i];
                // t02 16/11 rodada16: braço esticado sem alcançar (avatar ≠ esqueleto do Blender): a clavícula gira o mínimo, até aj.ombroMaxMontar
                float L = (cot.position - ombro.position).magnitude + (p0 - cot.position).magnitude - 0.001f;
                if (clav != null && aj.ombroMaxMontar > 0f && (alvo - ombro.position).magnitude > L)
                {
                    var S = clav.position; var A = ombro.position; var giro = Quaternion.FromToRotation(A - S, alvo - S);
                    float tot = Quaternion.Angle(Quaternion.identity, giro), lo = 0f, hi = tot > 0.01f ? Mathf.Min(1f, aj.ombroMaxMontar / tot) : 0f;
                    for (int it = 0; it < 14; it++)
                    {
                        float m = 0.5f * (lo + hi);
                        if ((alvo - (S + Quaternion.Slerp(Quaternion.identity, giro, m) * (A - S))).magnitude > L) lo = m; else hi = m;
                    }
                    var gc = Quaternion.Slerp(Quaternion.identity, giro, hi); clav.rotation = gc * clav.rotation;
                    CorrecaoOmbroGraus = Mathf.Max(CorrecaoOmbroGraus, Quaternion.Angle(Quaternion.identity, gc));
                }
                IK.DoisOssos(ombro, cot, mao, alvo, cot.position, 1f);
                mao.rotation = Quaternion.Slerp(r0, rot, w);
                CorrecaoMaoMm = Mathf.Max(CorrecaoMaoMm, (mao.position - p0).magnitude * 1000f);
                CorrecaoMaoGraus = Mathf.Max(CorrecaoMaoGraus, Quaternion.Angle(r0, mao.rotation));
            }
        }

        /// <summary>12/11/2026 (t31): manobra em andamento cujo clipe não mexe no guidão (só esses usam o esterço do jogo na entrada).</summary>
        bool SemPecasNoClipe => man != null && (man.nomesPecas == null || man.nomesPecas.Length == 0);

        /// <summary>Inclinação da bike (graus, + = esquerda) no quadro q do montar — chaves do montar_bmx_bike_APROVADA
        /// (smoothstep entre elas): 0→2°, 2→3°, 14→38°, 24→38°, 39→2°.</summary>
        public static float InclinacaoMontar(float q)
        {
            float[] qs = { 0f, 2f, 14f, 24f, 39f }, a = { 2f, 3f, 38f, 38f, 2f };
            if (q <= qs[0]) return a[0];
            for (int i = 1; i < qs.Length; i++)
                if (q <= qs[i]) return Mathf.Lerp(a[i - 1], a[i], Mathf.SmoothStep(0f, 1f, (q - qs[i - 1]) / (qs[i] - qs[i - 1])));
            return a[a.Length - 1];
        }

        /// <summary>Distância (no chão) até a bike livre mais perto ao alcance do E; infinito se nenhuma.</summary>
        public float DistanciaBike()
        {
            if (Ativo || j == null || j.congelado || !j.grounded) return float.PositiveInfinity;
            MaisPerto(out float d);
            return d;
        }

        /// <summary>E: desce se está na bike; monta se há uma bike perto. Devolve true se usou a tecla.</summary>
        public bool AlternarMontar(bool podeMontar)
        {
            // 03/11/2026: E nunca fica sem resposta — andando desce; montando volta a descer; descendo volta a montar
            if (Ativo) { if (fase == Fase.Andando) Descer(); else if (fase == Fase.Montando) InverterParaDescer(); else VoltarAMontar(); return true; }
            if (!podeMontar || j == null || j.congelado || !j.grounded) return false;
            var b = MaisPerto(out _);
            if (b == null) return false;
            Montar(b);
            return true;
        }

        Bicicleta MaisPerto(out float dist)
        {
            Bicicleta melhor = null; dist = float.PositiveInfinity;
            foreach (var b in Bicicleta.Todos)
            {
                if (b.Montada) continue;
                float x = Vector3.Distance(new Vector3(b.transform.position.x, 0f, b.transform.position.z), new Vector3(transform.position.x, 0f, transform.position.z));
                if (x < ALCANCE_MONTAR && x < dist && Mathf.Abs(b.transform.position.y - transform.position.y) < 1.2f) { dist = x; melhor = b; }
            }
            return melhor;
        }

        void Montar(Bicicleta b)
        {
            yaw = Tri.YawDe(b.transform.forward); posBike = b.NoChao(b.transform.position, Tri.Rot(yaw), out _);   // chão real (nunca enterrada)
            // o jogador vai para onde o corpo começa o montar (ao lado esquerdo); antes de marcar montado (o Teleportar desmonta)
            // 03/11/2026: ao lado encostado num muro, o jogador fica onde está (nunca dentro da parede); o corpo vai pela bike
            b.Montar(true);                                                                // tira o colisor da bike antes de conferir o lado
            if (Livre(PosLado())) j.Teleportar(PosLado());
            bike = b;
            b.PecasNoRepouso(); guidaoBike.Capturar(b); guidao = 0f;
            segurando = false; bufPulo = 0f; bufMan = 0f; tPreso = 0f; desencalhando = false; manobraPendente = null; MotivoManobra = null;
            theta = b.Theta; roda = theta * Bicicleta.RELACAO; sprint = 0f; v = 0f; vy = 0f; inclina = 0f; t = 0f; emPe = 0f;
            pulando = false; noAr = false; decolou = false; empina = 0f; vLadoAr = Vector3.zero; hopMeioFio = false; saiPulo = 0f; naRampa = false; rampaVert = false; giroVis = 0f;
            man = null; manobraPedida = null; saiMan = 0f;
            parado = 1f; semPedalar = ESPERA_PARAR;                          // ao terminar de montar já está na pose parada
            fase = Fase.Montando; qMontar = 0f;
            sobeSola = 0f; proxSola = 0; maoTentada = false; maoPronta = false;   // t02 16/11 rodada15: sola e pegada medidas de novo em cada montar
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 0f;
            j.facing = yaw; transform.rotation = Tri.Rot(yaw);
            Colocar();
        }

        /// <summary>E na bike: freia, fica na pose parada e desce (o montar de trás para frente).</summary>
        void Descer() { fase = Fase.Descendo; qMontar = Q_MONTAR; saiParado = 1f; segurando = false; frAnt = 1f; }

        /// <summary>03/11/2026: E no meio do montar: desce dali mesmo (o clipe volta), sem esperar terminar.</summary>
        void InverterParaDescer()
        {
            MoverJogador(posBike); fase = Fase.Descendo; saiParado = 0f; parado = 1f; semPedalar = ESPERA_PARAR;
            v = 0f; inclina = 0f; theta = AlvoTheta(); frAnt = 1f;
        }

        /// <summary>03/11/2026: E de novo (ou W) descendo: volta a montar dali; se o descer nem começou, segue andando.</summary>
        void VoltarAMontar()
        {
            if (qMontar >= Q_MONTAR) { fase = Fase.Andando; return; }
            posBike = transform.position; if (Livre(PosLado())) MoverJogador(PosLado());
            fase = Fase.Montando;
        }

        /// <summary>Desce na hora, sem animação (teleporte): a bike fica estacionada no lugar, o jogador ao lado esquerdo.</summary>
        public void Desmontar() => Soltar(false);

        void Soltar(bool animado)
        {
            if (!Ativo) return;
            var b = bike; bike = null; naRampa = false; rampaVert = false; giroVis = 0f;
            b.Montar(false);
            man = null; saiMan = 0f; b.PecasNoRepouso();
            if (fase != Fase.Montando) posBike = transform.position;          // montando, o jogador ainda está ao lado
            b.Estacionar(posBike, yaw);
            var ladoE = -(Tri.Rot(yaw) * Vector3.right);
            j.FimPoseCena(); j.PesoCena = 1f; j.poseFixa = null; j.congelado = false;
            // animado: o corpo termina no quadro 0 do montar (em pé ao lado esquerdo, um pouco à frente do pedivela)
            var pes = animado ? PosLado() : posBike + ladoE * 0.6f;
            // 03/11/2026: nunca larga o jogador dentro de muro/vaso: tenta a esquerda, a direita, atrás e fica em cima da bike
            if (!Livre(pes))
            {
                var dir = Tri.Rot(yaw) * Vector3.right; var tras = -Tri.Frente(yaw);
                Vector3[] alt = { posBike + dir * 0.6f, posBike + tras * 1.0f + ladoE * 0.4f, posBike + tras * 1.0f, posBike };
                foreach (var a in alt) if (Livre(a)) { pes = a; break; }
            }
            j.Teleportar(pes);
            j.facing = yaw;
        }

        void Update()
        {
            if (!Ativo) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            t += dt; tPar += dt;
            if (fase == Fase.Montando)
            {
                // 03/11/2026: o montar aprovado tocado em aj.tempoMontar (0,30 s); pedais na posição antes do fim
                theta = Mathf.MoveTowards(theta, AlvoTheta(), Mathf.PI * 1.2f / Mathf.Max(0.05f, aj.tempoMontar) * dt);
                // t02 16/11 rodada15: o clipe só anda com a entrada inteira (peso 1; antes q0–q18 iam misturados com o idle: sola 11 mm
                // no chão, perna no quadro) e nenhuma junta passa de aj.velJuntaMontar °/s (antes 150 q/s = 5× o Blender: joelho 69°/quadro)
                if (PesoEntrada >= 0.999f) qMontar = AvancarClipe(qMontar, dt, QpsMontar, 1f);
                if (qMontar >= Q_MONTAR) { qMontar = Q_MONTAR; fase = Fase.Andando; tPar = 0f; theta = AlvoTheta(); MoverJogador(posBike); }   // q45 do montar = q0 do parado
                Colocar();
                return;
            }
            float fr = FrenteTeste ?? frente, ld = LadoTeste ?? lado; bool rp = CorrerTeste ?? correr;
            // 03/11/2026: W apertado de novo durante o descer cancela (volta a montar dali) — nada trava os comandos
            if (fase == Fase.Descendo && fr > 0.1f && frAnt <= 0.1f) VoltarAMontar();
            frAnt = fr;
            if (fase == Fase.Montando) { Colocar(); return; }
            // T32 22/11: rampa de transição (quarter/half-pipe) → anda colado na superfície (AtualizarRampa)
            // i10 29/11/2026 (vídeo "bugs nas rampas", 6–8 s: travadinhas virando no quarter): pousando o bunny hop (ou empinado) EM CIMA
            // da curva da rampa a bike ficava na física de sempre até o fim do amortecer: o CharacterController batia nas facetas de
            // mais de 45° (OnControllerColliderHit normal.y ≤ 0,7 = "parede") e a Batida cortava a velocidade e alinhava o rumo à
            // "parede" a cada quadro. Agora, já no chão de uma rampa de verdade (> ~26°), o pulo termina e a bike cola na rampa.
            bool livreRampa = !pulando && empina <= 0.001f, soIngreme = (pulando && decolou && !noAr) || (!pulando && empina > 0.001f);
            if (naRampa || (fase == Fase.Andando && man == null && (livreRampa || soIngreme) && cc.isGrounded && EntrarRampa(!livreRampa))) { if (pulando) { pulando = false; noAr = false; saiPulo = 1f; hPulo = 0f; vLadoAr = Vector3.zero; } tPuloRampa = (pular || PularTeste) ? 0f : tPuloRampa + dt; pular = false; PularTeste = false; AtualizarRampa(dt, ld); return; }
            float frCru = fr, ldCru = ld;
            bool descendo = fase == Fase.Descendo;
            if (descendo) { fr = 0f; ld = 0f; }
            bool quer = pular || PularTeste; pular = false; PularTeste = false;
            bufPulo = quer && !descendo ? aj.bufferPulo : Mathf.Max(0f, bufPulo - dt);
            bool segura = PuloSegurado();
            Manobra(dt, descendo, ref fr, ref ld);
            if (man != null) bufPulo = 0f;
            bool querPulo = bufPulo > 0f;
            bool podePular = man == null && !pulando && !descendo && v >= aj.velMinPulo - 0.05f && cc.isGrounded && parado < 0.01f && LerPulo() && PoseCalculadaGenies.Quadros(PULO) > 1;
            // meio-fio à frente (degrau de 5 a 25 cm): pula sozinho no instante em que a roda de trás cai depois do degrau
            float degrau = 0f;
            if (!querPulo && podePular && v > PULO_VEL_MIN) { tDegrau += dt; if (tDegrau >= DEGRAU_INTERVALO) { tDegrau = 0f; degrau = DegrauNaHora(); } }
            if ((querPulo || degrau > 0f) && podePular)
            {
                // 03/11/2026: segurando o Espaço ele AGACHA (q7→q11 do clipe aprovado) e espera; soltou → pop e decola
                bufPulo = 0f;
                pulando = true; noAr = false; decolou = false; hPulo = 0f; saiPulo = 0f; tAr = 0f; vLadoAr = Vector3.zero; tPulo = 0f; tSegurou = 0f;
                entrouDoPedal = empina <= 0.001f;
                qPulo = entrouDoPedal ? Q_INICIO_PULO : Q_EMPINA * empina;                    // já empinado: começa do quadro armado
                hopMeioFio = degrau > 0f; alturaHop = hopMeioFio ? Mathf.Max(degrau + DEGRAU_FOLGA, 0.15f) : aj.alturaPuloMin;
                segurando = !hopMeioFio && segura;                                           // toque rápido: pula na hora (carga mínima)
                ladoHop = hopMeioFio ? 0f : ldCru;                                           // A/D no Espaço = pulo lateral
                bike.NoChao(transform.position, Tri.Rot(yaw), out var comCaimento);
                caimentoVoo = comCaimento * Quaternion.Inverse(Tri.Rot(yaw));                 // SÓ o caimento (o yaw entra no Colocar)
                normalSolo = caimentoVoo * Vector3.up;
                float frentePulo = Mathf.Repeat(THETA_PULO - theta, 2f * Mathf.PI);           // pedais na horizontal
                thetaPulo = theta + (2f * Mathf.PI - frentePulo <= VOLTA_PULO ? frentePulo - 2f * Mathf.PI : frentePulo);   // t02 15/11 rodada12: horizontal logo atrás → o pedivela volta (era quase 1 volta para a frente)
                tEntraPulo = Mathf.Max(T_MISTURA_PULO, Mathf.Abs(thetaPulo - theta) / (CADENCIA_MAX * VEL_PED_PULO));   // t02 15/11 rodada12: a mistura dura o caminho do pedivela, mín. 0,25 s (era 0,133 s)
            }
            // empinar/manual: C segurado andando, fora do pulo; sobe em 0,35 s e desce igual
            bool querEmpinar = (EmpinarTeste ?? empinar) && man == null && ManobraBmx.De(WHEELIE) == null && !pulando && !descendo && Mathf.Abs(v) > EMPINA_VEL_MIN && cc.isGrounded && parado < 0.01f && LerPulo();
            if (querEmpinar && empina <= 0.001f) thetaPulo = theta + Mathf.Repeat(THETA_PULO - theta, 2f * Mathf.PI);   // pedais na horizontal
            empina = Mathf.MoveTowards(empina, querEmpinar ? 1f : 0f, dt / EMPINA_TEMPO);
            if (empina > 0.001f) { fr = Mathf.Min(fr, 0f); ld *= 1f - 0.5f * empina; }       // não pedala, vira pela metade
            if (pulando) { fr = 0f; ld *= aj.giroNoAr; }                                       // no pulo não pedala; vira menos
            // velocidade: W pedala sentado (Shift: em pé, mais rápido), S freia e depois dá ré devagar, sem tecla vai parando
            float alvo = descendo ? 0f : fr > 0.1f ? (rp ? velRapida * Mp("rodas") : velNormal * Mp("selim")) : fr < -0.1f ? (v > 0.05f ? 0f : -aj.velRe) : 0f;
            // 12/11/2026 (t03, Eduardo: arrancada, ré e freio "muito devagar"): taxas do AjustesBike — arranca a aj.aceleraArrancada até a velocidade normal e a aj.aceleraAlta acima; S (ou W andando de ré) freia a aj.freia; a ré acelera a aj.aceleraRe até aj.velRe
            float taxa = descendo ? aj.freiaDescer : fr > 0.1f ? (v < -0.05f ? aj.freia : (v < velNormal ? aj.aceleraArrancada : aj.aceleraAlta) * Mp("coroa"))
                : fr < -0.1f ? (v > 0.05f ? aj.freia : aj.aceleraRe) : solta;
            float vAntes = v;
            // P01 V2: gravidade ao longo do chão inclinado TAMBÉM pedalando (antes só com o W solto: a funbox ficava a 4,50 → 4,50 m/s).
            bool rolaChao = !pulando && man == null && !descendo && cc.isGrounded; float syChao = 0f;
            if (rolaChao) { bike.NoChao(transform.position, Tri.Rot(yaw), out var rotChao0); syChao = (rotChao0 * Vector3.forward).y; }
            float taxaEf = taxa;
            if (rolaChao && fr > 0.1f && syChao > 0.02f && v > 0f) taxaEf = Mathf.Min(taxa, (rp ? potenciaPedalEmPe : potenciaPedal) / Mathf.Max(1f, v));   // subindo: limitado pela potência
            if (!(rolaChao && fr > 0.1f && syChao < -0.02f && v > alvo)) v = Mathf.MoveTowards(v, alvo, taxaEf * dt);         // descendo embalado: o pedal não freia
            if (pulando && frCru > -0.1f) v = vAntes;                                        // 03/11/2026: pulando segue para frente (não perde velocidade)
            // P01 23/11: sem pedalar (W solto) a gravidade age ao longo do chão: desce a rampa ganhando velocidade e, se parar na
            // subida, volta de ré. Pedalando (W) o pedal segura a velocidade como antes. Parada em ladeira suave (< 8°) não anda
            // sozinha (o pé no chão segura).
            if (rolaChao)                                                                     // P01 V2: pedalando também (era frCru <= 0.1f)
            {
                float sy = syChao;                                                             // seno da inclinação no rumo
                if (fr > 0.1f || Mathf.Abs(v) > 0.3f || Mathf.Abs(sy) > 0.14f) v += -gravidadeRolar * sy * dt;
            }
            if (man != null && man.id != WHEELIE)
            {
                // 12/11/2026 (t31, "todas as manobras têm que dar pra fazer andando"): track stand e endo freavam até parar
                // (freia·dt → 0 m/s); agora o track stand perde devagar como os outros laços e o endo segue na velocidade da entrada
                if (man.id == "fakie") v = Mathf.MoveTowards(vAntes, -VEL_FAKIE, acelera * dt);
                else if (man.laco) v = Mathf.MoveTowards(vAntes, 0f, solta * 0.5f * dt);   // manual e cia.: vai perdendo devagar
                else v = vAntes;                                                          // de uma vez: a velocidade da entrada
            }
            // 12/11/2026 (t31, Eduardo: "fiz, ele caiu no chão... estou apertando para ir para frente e não para trás, está muito
            // demorado"): saiu da manobra andando de ré (o 180 aterrissa em fakie; o fakie) e W apertado → vai para a frente NA HORA
            // (REVERTE_MANOBRA m/s²: ~0,2 s de ré) até a velocidade que tinha — era a arrancada de 3 m/s² a partir da ré (~3 s).
            if (retomaV > 0f && man == null && !pulando)
            {
                float vAlvo = Mathf.Min(retomaV, alvo);
                if (frCru > 0.1f && !descendo) { v = Mathf.MoveTowards(vAntes, vAlvo, REVERTE_MANOBRA * dt); if (v >= vAlvo - 0.01f) retomaV = 0f; }
                else if (v >= -0.05f) retomaV = 0f;
            }
            // 03/11/2026 — CURVA (Eduardo: "não vira, extremamente devagar"): o guidão segue a tecla em ~0,1 s e o giro é por
            // tabela de °/s (aj.giroParado/giroLento/giroRapido), não mais pela geometria tan(esterço) que dava ~7°/s a 1 m/s.
            // Parado também gira (sai de canto, entra em porta). + lado = direita = yaw menor (yaw do Three).
            float vAbs = Mathf.Abs(v);
            guidao = Mathf.MoveTowards(guidao, Mathf.Clamp(ld, -1f, 1f), aj.respostaGuidao * dt);
            float giroGraus = vAbs < aj.velGiroCheio ? Mathf.Lerp(aj.giroParado, aj.giroLento, vAbs / Mathf.Max(0.01f, aj.velGiroCheio))
                : Mathf.Lerp(aj.giroLento, aj.giroRapido, Mathf.InverseLerp(aj.velGiroCheio, velRapida, vAbs));
            float omega = giroGraus * Mathf.Deg2Rad * Mp("guidao");                                      // rad/s com a tecla toda
            yaw -= guidao * omega * dt * (v < -0.05f ? -1f : 1f);
            float k = Mathf.Clamp01(vAbs / 3f);
            float inclinaAlvo = Mathf.Min(INCLINA_FISICA_MAX, Mathf.Atan(vAbs * omega * Mathf.Abs(guidao) / j.gravidade) * Mathf.Rad2Deg);   // atan(v·ω/g)
            inclina = Mathf.MoveTowards(inclina, -Mathf.Sign(guidao) * inclinaAlvo * k, aj.taxaInclinar * dt);
            // água: olha um pouco à frente; funda demais, a bike para na beira
            if (Mathf.Abs(v) > 0.01f)
            {
                var adiante = transform.position + Tri.Frente(yaw) * (Mathf.Sign(v) * 0.8f + v * dt);
                var nivel = AguaMundo.Nivel(adiante);
                if (nivel.HasValue && nivel.Value - transform.position.y > AGUA_MAX) v = 0f;
            }
            if (!pulando) vy = cc.isGrounded ? -1f : vy - j.gravidade * dt;
            // bunny hop: agacha (segurando), solta → pop até o q16; no q16 a bike DECOLA pela fórmula do BMX Streets (troca de
            // velocidade: normal do solo × para cima, 50/50) e voa por gravidade real; o clipe anda até o pico e segura até pousar
            float subida = 0f, vyMedia = vy;                                              // vyMedia: velocidade média no quadro (trapézio)
            if (pulando)
            {
                tPulo += dt;
                if (!noAr && !decolou)
                {
                    if (segurando) { tSegurou += dt; if (!segura) segurando = false; }
                    if (!hopMeioFio) ladoHop = ldCru;                                          // o lado do pulo lateral vale até decolar
                    if (qPulo < Q_AGACHA) qPulo = Mathf.Min(Q_AGACHA, qPulo + Mathf.Min(aj.qpsAgachar, QPS_CLIPE) * dt);   // t02 13/11 rodada10: agachar no ritmo do clipe aprovado (era 60 q/s)
                    else if (!segurando) qPulo += Mathf.Min(aj.qpsPop, QPS_CLIPE) * dt;   // t02 13/11 rodada9: pop no ritmo do clipe aprovado (75 q/s = 2,5× dava 32–36°/quadro no cotovelo)                              // segurando: fica agachado esperando
                    vy = -1f; vyMedia = vy;                                                    // armando: colado no chão
                    if (qPulo >= Q_DECOLA)
                    {
                        if (!hopMeioFio) alturaHop = Mathf.Lerp(aj.alturaPuloMin, aj.alturaPuloMax, Mathf.Clamp01(tSegurou / Mathf.Max(0.01f, aj.tempoCargaMax)));
                        float forca = Mathf.Sqrt(2f * j.gravidade * alturaHop);                        // em chão plano, o pico
                        if (Vector3.Angle(normalSolo, Vector3.up) > VERT_ANGULO) forca *= VERT_REDUTOR;   // quarter pipe: _vertJumpForceReducer
                        var vJ = normalSolo * (forca * HOP_REL) + Vector3.up * (forca * (1f - HOP_REL));
                        var ladoDir = Vector3.Cross(normalSolo, Tri.Frente(yaw)).normalized;             // sideHopDir (direita)
                        vLadoAr = ladoDir * (ladoHop * LADO_HOP_VEL);
                        vy = vJ.y; v += Vector3.Dot(vJ, Tri.Frente(yaw)); noAr = true; decolou = true; tAr = -dt;   // a gravidade entra já neste quadro (abaixo)
                        tVoo = Mathf.Max(0.1f, 2f * vy / j.gravidade);                                        // tempo de voo em chão plano
                    }
                }
                if (noAr)
                {
                    float vy0 = vy; vy -= j.gravidade * dt; tAr += dt; vyMedia = 0.5f * (vy0 + vy);   // trapézio: sem o excesso de ~30% a 20 fps
                    // o clipe do voo (q16→q31) acompanha o tempo real do voo; voo mais longo (rampa) segura antes do pouso
                    qPulo = Mathf.Min(Mathf.Lerp(Q_DECOLA, Q_POUSO, Mathf.Clamp01(tAr / tVoo)), Q_POUSO - 0.5f);   // t02 13/11 rodada9: segura em q30,5 (era q30, voltando de q31)
                    caimentoVoo = Quaternion.Slerp(caimentoVoo, Quaternion.identity, dt / 0.3f);
                }
            }
            saiPulo = Mathf.MoveTowards(saiPulo, 0f, dt * 30f / MISTURA_PULO);
            if (!pulando) vyMedia = vy;
            bateu = false;
            var p0 = transform.position;
            var deslH = Tri.Frente(yaw) * v * dt + (noAr ? vLadoAr * dt : Vector3.zero);
            // P01 V2: a roda da frente é sólida — só a cápsula do ciclista colidia e a roda (~0,55 m à frente) entrava no ledge/corrimão
            bool frenteBateu = false; var deslOrig = deslH;
            if (bike != null && deslH.sqrMagnitude > 1e-8f && !naRampa)
            {
                var cF = bike.transform.position + bike.transform.forward * bike.ZFrente + bike.transform.up * Bicicleta.RAIO_RODA; float dist = deslH.magnitude;
                int nh = Physics.SphereCastNonAlloc(cF, Bicicleta.RAIO_RODA * 0.8f, deslH / dist, hitsFrente, dist + 0.01f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                float menor = float.MaxValue; RaycastHit hf = default;
                for (int i = 0; i < nh; i++) { var h = hitsFrente[i]; if (h.collider == null || h.distance <= 0f || h.normal.y >= 0.6f || h.collider.GetComponentInParent<Bicicleta>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue; if (h.distance < menor) { menor = h.distance; hf = h; } }
                if (menor < dist) { deslH = deslH / dist * Mathf.Max(0f, menor - 0.005f); frenteBateu = true; bateu = true; bateuNormal = hf.normal; bateuPonto = hf.point; }
            }
            var flags = cc.Move(deslH + Vector3.up * (vyMedia * dt + subida));
            if (frenteBateu) flags |= CollisionFlags.Sides;
            bool tocou = false;   // t02 13/11 rodada9: no quadro do toque o clipe NÃO anda (antes: q30→q32 num quadro, cotovelo −58°, quadril −10 cm)
            if (pulando && noAr && cc.isGrounded && vy <= 0f) { noAr = false; vy = -1f; qPulo = Mathf.Max(qPulo, Q_POUSO - 0.5f); vLadoAr = Vector3.zero; tocou = true; }   // pousou: amortece (colado no chão)
            if (pulando && !noAr && decolou && !tocou && qPulo >= Q_POUSO - 0.5f)
            {
                qPulo += (qPulo < Q_POUSO + 2f ? QPS_CLIPE : aj.qpsPouso) * dt;   // t02 13/11 rodada9: q30,5→q33 (o grosso do amortecer) no ritmo do clipe aprovado                                                     // 03/11/2026: amortece em ~0,17 s (era 0,33 s)
                if (qPulo >= dadosPulo.quadros - 1) { pulando = false; saiPulo = 1f; hPulo = 0f; }
            }
            // 03/11/2026: batida lateral — era "v *= 0,3" em QUALQUER toque: a velocidade caía 70% num quadro e a QuedaBicicleta
            // derrubava em todo vaso/mureta. Agora: degrau baixo sobe, parede de raspão desliza, e só de frente, rápido, contra
            // coisa alta é batida de verdade.
            if ((flags & CollisionFlags.Sides) != 0 && bateu) Batida(p0, frenteBateu ? deslOrig : deslH);
            else encostado = Mathf.Max(0f, encostado - dt);
            // 03/11/2026: preso (querendo andar e sem sair do lugar) → desencalha para um lugar livre perto
            var movido = transform.position - p0; movido.y = 0f;
            bool querAndar = Mathf.Abs(frCru) > 0.1f && !descendo && man == null && !pulando;
            tPreso = querAndar && movido.magnitude < 0.15f * dt ? tPreso + dt : 0f;
            if (tPreso >= aj.tempoPreso && !desencalhando) { tPreso = 0f; Desencalhar(); }
            if (desencalhando)
            {
                var np = Vector3.MoveTowards(transform.position, alvoDes, 3.5f * dt); MoverJogador(np); v = 0f; tAbsorveu = Time.time; tPreso = 0f;
                if ((np - alvoDes).sqrMagnitude < 1e-6f) desencalhando = false;
            }
            // rodas pela velocidade; pedivela com a roda até a cadência máxima (no sprint as pernas não viram borrão)
            roda += v / Bicicleta.RAIO_RODA * dt;
            float giro = v / Bicicleta.RAIO_RODA / Bicicleta.RELACAO;
            // trava os pedais na horizontal; no pulo chega lá no tempo da mistura de entrada (pé no pedal o tempo todo)
            if (pulando || empina > 0.001f) theta = Mathf.MoveTowards(theta, thetaPulo, (pulando ? CADENCIA_MAX * VEL_PED_PULO : CADENCIA_MAX * 1.5f) * dt);   /* t02 15/11 rodada12: 0,75 × cadência máx. no pulo */   // t02 13/11 rodada11: no pulo o pedivela vai à horizontal na cadência máx. do pedalar (era 41 rad/s = 39°/quadro: joelho 29°/q)
            else theta += Mathf.Sign(giro) * Mathf.Min(Mathf.Abs(giro), CADENCIA_MAX) * dt;
            emPe = Mathf.MoveTowards(emPe, Mathf.InverseLerp(EM_PE_DE, EM_PE_ATE, Mathf.Abs(v)), dt / 0.4f);
            sprint = Mathf.MoveTowards(sprint, Mathf.InverseLerp(SPRINT_DE, SPRINT_ATE, v), dt / 0.4f);
            // parado: sem W e quase sem velocidade por 0,25 s → pose parada (pedais na vertical); com W → pedala.
            // 03/11/2026: descendo (ou Espaço apertado parado) a troca é de aj.trocaDescer (0,1 s), sem a espera.
            bool quieto = Mathf.Abs(v) < 0.05f && fr <= 0.1f && bufPulo <= 0f;
            semPedalar = quieto ? semPedalar + dt : 0f;
            float alvoParado = descendo ? 1f : bufPulo > 0f ? 0f : semPedalar >= ESPERA_PARAR ? 1f : 0f;
            parado = Mathf.MoveTowards(parado, alvoParado, dt / (descendo || bufPulo > 0f ? Mathf.Max(0.02f, aj.trocaDescer) : TROCA));
            if (parado > 0f && (quieto || descendo)) theta = Mathf.MoveTowards(theta, AlvoTheta(), Mathf.PI * (descendo ? 10f : 1.5f) * dt);
            if (man != null) { theta = man.Theta(qMan); parado = 0f; semPedalar = 0f; }   // o pedivela é o do clipe
            // descer: parou (freio forte), pose parada; o montar de trás para frente em aj.tempoDescer (0,25 s)
            if (descendo && Mathf.Abs(v) < aj.velDescerMax && !pulando && man == null && cc.isGrounded && parado >= 1f)
            {
                v = 0f; theta = AlvoTheta(); inclina = 0f;
                qMontar = AvancarClipe(qMontar, dt, QpsDescer, -1f) /* t02 16/11 rodada15: mesmo limite de junta do montar */; saiParado = Mathf.MoveTowards(saiParado, 0f, dt / Mathf.Max(0.02f, aj.tempoDescer * 0.6f));   // a respiração do parado some junto
                if (qMontar <= 0f) { Soltar(true); return; }
            }
            Colocar();
        }

        /// <summary>
        /// 03/11/2026 — batida lateral no CharacterController. (1) Degrau/vaso/mureta até aj.degrauSubirMax (0,25 m) com espaço
        /// livre em cima: SOBE no mesmo quadro (não para, não cai). (2) Parede: a velocidade contra ela (v·cos) acima de
        /// aj.velQuedaFrontal = batida de verdade (marca <see cref="UltimoImpactoReal"/>; a QuedaBicicleta derruba). (3) Senão
        /// raspa: perde só a parte de frente (aj.retemFrontal) e a bike se alinha com a parede (aj.alinharParede).
        /// </summary>
        void Batida(Vector3 p0, Vector3 deslH)
        {
            var n = bateuNormal; n.y = 0f; if (n.sqrMagnitude < 1e-4f) return; n.Normalize();
            var dirMov = deslH; dirMov.y = 0f; float desl = dirMov.magnitude; if (desl < 1e-5f) return; dirMov /= desl;
            float cosI = Mathf.Clamp01(Vector3.Dot(dirMov, -n));
            if (cosI < 0.05f) return;
            // altura do topo logo depois do ponto da batida (dentro de parede alta o raio acha o chão → altura ~0 → não é degrau)
            float altura = 0f;
            if (Bicicleta.ChaoY(new Vector3(bateuPonto.x, p0.y, bateuPonto.z) - n * 0.08f, out float yTopo)) altura = yTopo - p0.y;
            if (altura > 0.02f && altura <= aj.degrauSubirMax + 0.01f)
            {
                var acima = p0 + Vector3.up * (altura + 0.03f);
                if (Livre(acima) && Livre(acima + dirMov * desl))
                {
                    MoverJogador(acima);
                    cc.Move(dirMov * desl);                                                // o resto do passo, já em cima
                    tAbsorveu = Time.time;
                    return;
                }
            }
            if (Time.time - UltimoImpactoReal > 0.3f) tAbsorveu = Time.time;   // 13/11 (t19): o contato logo depois da batida real não a desfaz
            encostado = ENCOSTADO_TEMPO;
            // 12/11/2026 (t19, Eduardo: "só de encostar ele não podia diminuir a velocidade ... tem que jogar do lado e ele
            // continuar, não cair por tudo e nem travar"): era v *= Lerp(1; 0,35; cos) A CADA QUADRO de contato — raspando a 20°
            // perdia 22% por quadro e parava em ~0,3 s. Agora: de frente = mais de aj.anguloFrontal (60°) com a parede.
            // Só de frente E rápido é batida de verdade; de frente devagar some só a componente contra a parede; de raspão a
            // velocidade fica toda e a bike vira para o rumo da parede (desliza).
            bool antiga = BatidaAntigaTeste;                                           // só teste: a regra de antes, p/ medir antes/depois
            bool deFrente = antiga || cosI >= Mathf.Sin(aj.anguloFrontal * Mathf.Deg2Rad);
            if (deFrente && Mathf.Abs(v) * cosI >= aj.velQuedaFrontal) { UltimoImpactoReal = Time.time; tAbsorveu = -9f; v *= 1f - cosI; return; }
            if (antiga) v *= Mathf.Lerp(1f, aj.retemFrontal, cosI);
            else if (deFrente) v *= Mathf.Sqrt(Mathf.Max(0f, 1f - cosI * cosI));
            if (v > 0.1f && !pulando)
            {
                var tang = dirMov + n * cosI; tang.y = 0f;
                if (tang.sqrMagnitude > 1e-4f)
                {
                    float alvo = Tri.YawDe(tang.normalized);
                    yaw = Mathf.MoveTowardsAngle(yaw * Mathf.Rad2Deg, alvo * Mathf.Rad2Deg, aj.alinharParede * (antiga ? cosI : 1f) * Mathf.Min(Time.deltaTime, 0.1f)) * Mathf.Deg2Rad;
                }
            }
        }

        /// <summary>03/11/2026: preso aj.tempoPreso querendo andar: vai para o lugar livre mais perto (atrás, lados; ≤ 1 m), com
        /// chão embaixo e sem degrau alto — nunca para dentro de nada (cápsula conferida com <see cref="Livre"/>).</summary>
        void Desencalhar()
        {
            var p = transform.position; var f = Tri.Frente(yaw); var r = Tri.Rot(yaw) * Vector3.right;
            float s = (FrenteTeste ?? frente) < -0.1f ? -1f : 1f;                              // de ré: tenta pela frente
            Vector3[] cand = { -f * 0.5f * s, r * 0.5f, -r * 0.5f, (-f * s + r) * 0.45f, (-f * s - r) * 0.45f, -f * 1f * s, r * 1f, -r * 1f };
            foreach (var d in cand)
            {
                var q = p + d;
                if (!Bicicleta.ChaoY(q, out float y) || y - p.y > aj.degrauSubirMax + 0.05f || y - p.y < -0.6f) continue;
                q.y = y + 0.02f;
                if (!Livre(q)) continue;
                alvoDes = q; desencalhando = true; v = 0f; tAbsorveu = Time.time;   // vai em ~0,15 s (3,5 m/s: não parece batida)
                return;
            }
        }

        /// <summary>Começa, anda e termina a manobra BMX deste quadro (pode zerar as teclas: no ar não pedala nem vira).</summary>
        void Manobra(float dt, bool descendo, ref float fr, ref float ld)
        {
            // 03/11/2026 (Eduardo: "apertei J, era para fazer a manobra, não tinha nada"): o pedido não se perde mais no quadro em
            // que não dava (no ar, agachado, devagar) — vale por aj.bufferManobra; o motivo fica em MotivoManobra para o HUD.
            if (manobraPedida != null) { manobraPendente = manobraPedida; bufMan = aj.bufferManobra; manobraPedida = null; }
            else if ((bufMan -= dt) <= 0f) { bufMan = 0f; if (manobraPendente != null) MotivoManobra = null; manobraPendente = null; }
            string pedida = manobraPendente;
            string seg = ManobraSeguradaTeste ?? manobraSegurada ?? ((EmpinarTeste ?? empinar) && ManobraBmx.De(WHEELIE) != null ? WHEELIE : null);
            saiMan = Mathf.MoveTowards(saiMan, 0f, dt * 30f / MISTURA_MAN);
            if (man == null)
            {
                string id = pedida ?? seg;
                var c = ManobraBmx.De(id);
                if (c == null) return;
                if (descendo) { MotivoManobra = "descendo da bike"; return; }
                if (pulando || !cc.isGrounded) { MotivoManobra = "no ar: sai ao pousar"; return; }
                if (empina > 0.001f) { MotivoManobra = "empinando"; return; }
                if (c.laco && seg != id) return;                                                // laço só segurando
                if (!SEM_VELOCIDADE.Contains(id) && Mathf.Abs(v) <= aj.velMinManobra) { MotivoManobra = "pedale um pouco (W)"; return; }
                if (id == pedida) { manobraPendente = null; bufMan = 0f; }
                MotivoManobra = null;
                man = c; qMan = 0f; tMan = 0f; thetaMan = theta; saiPulo = 0f; saiMan = 0f;
            }
            tMan += dt; qMan += man.fps * dt;
            bool fim = man.laco ? seg != man.id || (!SEM_VELOCIDADE.Contains(man.id) && Mathf.Abs(v) < 0.8f) : qMan >= man.quadros - 1;
            if (fim) { TerminarManobra(); return; }
            if (man.id == WHEELIE) ld *= 0.5f;                 // empina pedalando: W vale, vira pela metade
            else if (man.laco) { fr = 0f; ld *= 0.5f; }
            // 12/11/2026 (t31, Eduardo: "tem que dar pra guiar mesmo fazendo a manobra... não pode ser como uma cena que corta o
            // controle"): a de uma vez não pedala (segue na velocidade da entrada) mas VIRA, como no pulo (aj.giroNoAr) — era ld = 0
            else { fr = 0f; ld *= aj.giroNoAr; }
        }

        /// <summary>Fim da manobra: o pedivela segue do quadro final; nas de 180° a bike fica virada e segue de ré (fakie).</summary>
        void TerminarManobra()
        {
            float qFim = man.Q(qMan);
            theta = man.Theta(qFim);
            var frente0 = Tri.Frente(yaw);
            var frente1 = Tri.Rot(yaw) * (man.Rot(qFim) * Vector3.forward); frente1.y = 0f;
            bool virou = frente1.sqrMagnitude > 0.01f && Vector3.Angle(frente0, frente1) > 30f;
            if (virou) { yaw = Tri.YawDe(frente1.normalized); if (Vector3.Dot(frente0, frente1) < 0f) v = -v; }   // mesma direção no mundo
            retomaV = v < -0.05f ? -v : 0f;                     // 12/11 (t31): de ré na saída → W volta para a frente na hora
            poseSaiMan = man.pose; qSaiMan = qFim; posSaiBike = man.Pos(qFim); rotSaiBike = man.Rot(qFim);
            saiMan = virou ? 0f : 1f;                           // virada: o referencial mudou, a mistura giraria o corpo
            man = null; bike.PecasNoRepouso();
        }

        /// <summary>Em pé ao lado esquerdo da bike: onde o corpo está no quadro 0 do montar.</summary>
        Vector3 PosLado() => posBike - (Tri.Rot(yaw) * Vector3.right) * LADO_MONTAR.x + Tri.Frente(yaw) * LADO_MONTAR.y;

        /// <summary>Move o jogador sem passar pelo Teleportar (que desmonta).</summary>
        void MoverJogador(Vector3 p) { bool on = cc.enabled; cc.enabled = false; transform.position = p; cc.enabled = on; }

        static bool LerPulo()
        {
            if (!dadosLidos) { dadosLidos = true; var ta = Resources.Load<TextAsset>("bmx_bunnyhop_bike"); if (ta != null) dadosPulo = JsonUtility.FromJson<DadosPulo>(ta.text); }
            return dadosPulo != null && dadosPulo.quadros > 1;
        }
        static float Interp(float[] v, float q) { if (v == null || v.Length == 0) return 0f; q = Mathf.Clamp(q, 0f, v.Length - 1); int a = Mathf.FloorToInt(q), b = Mathf.Min(a + 1, v.Length - 1); return Mathf.Lerp(v[a], v[b], q - a); }
        float AlturaPulo(float q) => Interp(dadosPulo.altura_tras, q);
        float PitchPulo(float q) => Interp(dadosPulo.pitch_graus, q);

        /// <summary>
        /// Procura um degrau (meio-fio) à frente e devolve a altura dele se ESTE é o instante de começar o bunny hop: a roda de trás
        /// decola 16 quadros (0,53 s) depois e tem de cair além do degrau; a frente já vai erguida pelo clipe. Varre o chão a cada
        /// 0,25 m até onde a roda de trás pousaria; rampa (subida gradual) não conta. 0 = nada a pular agora.
        /// </summary>
        float DegrauNaHora()
        {
            var f = Tri.Frente(yaw); var p0 = transform.position;
            if (!Bicicleta.ChaoY(p0, out float yAqui)) return 0f;
            if (RampaSuperficie.RampaAFrente(p0, f, Mathf.Max(2.5f, Mathf.Abs(v) * 1.2f + 2f), 0.97f)) return 0f;                // T32 23/11: rampa à frente não é meio-fio (pulava no pé do quarter e passava por cima)
            // 03/11/2026: tempos do pulo novo (agachar q7→q11 + pop q11→q16, sem segurar)
            float tAgachar = (Q_AGACHA - Q_INICIO_PULO) / Mathf.Max(1f, Mathf.Min(aj.qpsAgachar, QPS_CLIPE));
            float tArmar = tAgachar + (Q_DECOLA - Q_AGACHA) / Mathf.Max(1f, Mathf.Min(aj.qpsPop, QPS_CLIPE)), vyMax = Mathf.Sqrt(2f * j.gravidade * (DEGRAU_MAX + DEGRAU_FOLGA)), tVooMax = 2f * vyMax / j.gravidade;
            float xTrasDecola = v * tArmar + bike.ZTras;                                      // onde a roda de trás estará ao decolar
            float xFrenteErguida = v * (tAgachar + 1f / Mathf.Max(1f, Mathf.Min(aj.qpsPop, QPS_CLIPE))) + bike.ZFrente;   // a frente sobe a partir do q12                             // a partir daqui a frente já vai no ar
            float xLimite = xTrasDecola + 0.7f * v * tVooMax;                                 // a roda de trás pousa antes daqui
            float yAnt = yAqui;
            for (float x = 0.25f; x <= xLimite + 0.25f; x += 0.25f)
            {
                if (!Bicicleta.ChaoY(p0 + f * x, out float y)) return 0f;
                float d = y - yAnt;
                // P01 23/11: no meio do passo de 0,25 m uma rampa está a meia altura; um degrau está embaixo ou em cima. Rampa de
                // 11–14° (abaixo do limite de 0,97 do RampaAFrente) subia 5–6 cm por passo e virava "meio-fio" (pulo à toa).
                if (d >= DEGRAU_MIN && d <= DEGRAU_MAX && Bicicleta.ChaoY(p0 + f * (x - 0.125f), out float yMeio) && Mathf.Abs(yMeio - 0.5f * (yAnt + y)) < 0.25f * d) { yAnt = y; continue; }
                if (d >= DEGRAU_MIN && d <= DEGRAU_MAX)                                       // subiu de uma vez: degrau entre x-0,25 e x
                {
                    if (x < xFrenteErguida) return 0f;                                        // tarde demais para este pulo (o degrau do CC resolve)
                    return x <= xLimite ? y - yAqui : 0f;                                     // dentro da janela: pula agora
                }
                if (Mathf.Abs(d) > DEGRAU_MAX || d < -DEGRAU_MIN) return 0f;                   // parede/descida: não é meio-fio
                yAnt = y;
            }
            return 0f;
        }

        // ================================================================ RAMPA DE TRANSIÇÃO (T32, 22/11/2026)
        // Eduardo: "não dá pra andar direito na rampa da pista nem de skate e nem de bike ... subir a rampa e descer na mesma rampa".
        // Causa: a bike andava com o CharacterController em pé e velocidade da tecla (sem gravidade ao longo da rampa): na curva a
        // cápsula parava como numa parede (slopeLimit 50°) e o chão era lido na vertical. Agora, com o chão a mais de ~26°, a bike
        // anda COLADA na superfície (RampaSuperficie): as duas rodas assentadas na malha, gravidade ao longo da rampa (perde
        // velocidade subindo, não pedala na curva), parou no alto → meia-volta em GIRO_RAMPA s e desce de frente pela mesma rampa;
        // passou do lábio → sobe reto girando 180° no ar e volta para a rampa. Abaixo de ~18° volta à física de sempre.
        const float GIRO_RAMPA = 0.3f, ATRITO_RAMPA = 0.008f;
        bool naRampa, rampaVert; Vector3 rP, rN = Vector3.up, rT = Vector3.forward, lipP, lipN, lipT, lipRaiz, rampaOrigem; Quaternion rampaRot = Quaternion.identity;
        float rVy, rH, giroVis, giroVisVel, thetaRampa;
        /// <summary>P01 23/11: tempo (s) desde o último Espaço na rampa; até RAMPA_PULO_BUFFER antes do lábio a bike sai com o embalo.</summary>
        float tPuloRampa = 99f, rVh, tSaiuVert = -9f; const float RAMPA_PULO_BUFFER = 0.4f;
        static readonly RaycastHit[] hitsFrente = new RaycastHit[8];   // P01 V2: roda da frente sólida
        /// <summary>i10 29/11/2026: depois de perder a superfície pela beirada (Passo = 2) a bike sai no ar neste quadro e só volta a
        /// colar numa rampa depois disto (s). Antes ficava parada na borda: entrava e saía da rampa a cada quadro sem andar.</summary>
        const float SAIU_RAMPA_ESPERA = 0.25f;
        /// <summary>i10: folga (m) além da roda de trás para pousar no deck saindo do lábio; tempo (s) em que a roda de trás ainda
        /// apoia no deck depois de descer pela borda do bowl.</summary>
        const float DECK_FOLGA = 0.05f, BORDA_APOIO_TEMPO = 0.6f;
        float tSaiuRampa = -9f, tBorda = -9f;
        /// <summary>i10: lábio inclinado (quarter de 70°, não vert de 90°) com o deck ao alcance do voo: a bike voa de verdade (sobe E
        /// avança pela parte horizontal da velocidade) e pousa no deck, em vez de subir reto e voltar.</summary>
        bool rampaDeck; float deckY, xDeck, tDeck, tDeckVoo; Vector3 deckDir = Vector3.forward;

        /// <summary>
        /// i10 29/11/2026 (vídeo 9–15 s e 25 s: "presa na quina", "deitado na quina"): no lábio, o voo balístico de verdade (g do jogo)
        /// leva a origem a d = vh · t até voltar à altura do deck (t = (vy + √(vy² − 2gΔ))/g). Se a roda de trás passa da quina
        /// (d ≥ −ZTras + R + DECK_FOLGA) e a origem e a roda de trás pousam no deck (plano, na altura do lábio, espaço livre), a bike
        /// vai para o deck; senão é o vert de antes (sobe reto e volta para a rampa).
        /// </summary>
        bool DeckAoAlcance()
        {
            deckDir = lipT; deckDir.y = 0f;
            if (deckDir.sqrMagnitude < 1e-4f || rVh < 0.3f || rVy <= 0f) return false;              // lábio em pé (vert de verdade): sobe reto
            deckDir.Normalize();
            if (!RampaSuperficie.ChaoVertical(lipP + deckDir * 0.3f + Vector3.up * 0.1f, out var pd, out var nd) || nd.y < 0.95f || Mathf.Abs(pd.y - lipP.y) > 0.25f) return false;
            deckY = pd.y;
            float g = j.gravidade, dy = Mathf.Max(0f, deckY - lipRaiz.y), disc = rVy * rVy - 2f * g * dy;
            if (disc < 0f) return false;                                                         // não chega à altura do deck
            tDeckVoo = (rVy + Mathf.Sqrt(disc)) / g;
            float d = rVh * tDeckVoo;
            if (d < -bike.ZTras + Bicicleta.RAIO_RODA + DECK_FOLGA) return false;                // a roda de trás não passa da quina
            foreach (float x in new[] { d + bike.ZTras, d })                                     // roda de trás e origem no deck
            {
                var q = lipRaiz + deckDir * x; q.y = deckY + 0.1f;
                if (!RampaSuperficie.ChaoVertical(q, out var pq, out var nq) || nq.y < 0.95f || Mathf.Abs(pq.y - deckY) > 0.05f) return false;
            }
            var pouso = lipRaiz + deckDir * d; pouso.y = deckY + 0.02f;
            if (!Livre(pouso)) return false;
            tDeck = 0f; xDeck = 0f;
            return true;
        }

        /// <summary>P01 23/11: no vert acima do lábio, com o Espaço: se as rodas já passaram do chão à frente (deck/borda do bowl),
        /// sai do vert para a física de sempre indo para lá (parte horizontal da velocidade do lábio, mín. 1,5 m/s).</summary>
        bool SairDoVert()
        {
            var fS = lipT; fS.y = 0f; if (fS.sqrMagnitude < 1e-4f) return false; fS.Normalize();
            var p = lipRaiz + Vector3.up * rH;
            for (int k = 0; k <= 2; k++)
                if (Bicicleta.ChaoY(p + fS * (bike.ZFrente * k), out float yC) && yC > p.y - 0.02f) return false;      // ainda abaixo da borda
            naRampa = false; rampaVert = false; tPuloRampa = 99f; giroVis = 0f; yaw = Tri.YawDe(fS); tSaiuVert = Time.time;
            v = Mathf.Max(1.5f, rVh); vy = rVy; MoverJogador(p); Colocar();
            return true;
        }
        /// <summary>T32: andando colado numa rampa de transição (ou no ar reto acima do lábio dela).</summary>
        public bool NaRampa => naRampa;
        /// <summary>T32: no ar reto acima do lábio da rampa (vert).</summary>
        public bool NoVert => naRampa && rampaVert;
        /// <summary>T32: velocidade da bike (m/s, ao longo do rumo).</summary>
        public float Velocidade => v;

        /// <summary>i10 29/11: <paramref name="soIngreme"/> = só entra se o chão embaixo já é rampa de verdade (pouso do bunny hop, empinado).</summary>
        bool EntrarRampa(bool soIngreme = false)
        {
            if (Time.time - tSaiuVert < 0.6f) return false;                                     // P01 V2: acabou de sair do vert para o deck
            if (Time.time - tSaiuRampa < SAIU_RAMPA_ESPERA) return false;                        // i10 29/11: acabou de perder a superfície (sai no ar, sem travar)
            if (!RampaSuperficie.ChaoVertical(transform.position, out var p0, out var n0)) return false;
            if (soIngreme && n0.y >= RampaSuperficie.ENTRA_NY) return false;
            // P01 23/11: no plano só entra com a borda de uma rampa de verdade logo à frente (entrada do bowl: desce colado nela)
            if (n0.y >= RampaSuperficie.ENTRA_PE_NY && !RampaSuperficie.RampaAFrente(p0, Tri.Frente(yaw) * Mathf.Sign(v), 0.35f + Mathf.Abs(v) * Mathf.Max(Time.deltaTime, 0.1f), RampaSuperficie.ENTRA_NY)) return false;
            if (n0.y >= RampaSuperficie.ENTRA_NY && !RampaSuperficie.RampaAFrente(p0, Tri.Frente(yaw) * Mathf.Sign(v), 1.5f, RampaSuperficie.ENTRA_NY)) return false;   // pé da rampa
            if (!RampaSuperficie.Sondar(p0, n0, out var p, out var n)) return false;
            giroVis = 0f;
            if (v < 0f) { yaw += Mathf.PI; v = -v; giroVis = 180f; giroVisVel = 180f / GIRO_RAMPA; }   // entrou de ré: meia-volta
            var t = Vector3.ProjectOnPlane(Tri.Frente(yaw), n); if (t.sqrMagnitude < 1e-4f) return false;
            rP = p; rN = n; rT = t.normalized; naRampa = true; rampaVert = false; vy = -1f; parado = 0f; semPedalar = 0f; tPreso = 0f;
            thetaRampa = theta + Mathf.Repeat(THETA_PULO - theta, 2f * Mathf.PI);           // pedais na horizontal (desce sem pedalar)
            return true;
        }

        void AtualizarRampa(float dt, float ld)
        {
            float g = j.gravidade;
            guidao = Mathf.MoveTowards(guidao, Mathf.Clamp(ld, -1f, 1f), aj.respostaGuidao * dt);
            inclina = Mathf.MoveTowards(inclina, 0f, aj.taxaInclinar * dt);
            empina = Mathf.MoveTowards(empina, 0f, dt / EMPINA_TEMPO);                        // i10: entrou empinado na rampa: o manual desce na rampa
            if (rampaVert)
            {
                float vy0 = rVy; rVy -= g * dt; rH += 0.5f * (vy0 + rVy) * dt;
                if (rampaDeck)
                {   // i10 29/11: voo do lábio até o deck — sobe E avança (parte horizontal da velocidade), endireita na 1ª metade do voo
                    // (a frente segue o rumo do lábio, sem a meia-volta do vert) e pousa no deck na física de sempre
                    tDeck += dt; xDeck += rVh * dt;
                    var pos = lipRaiz + Vector3.up * rH + deckDir * xDeck;
                    if (rVy < 0f && pos.y <= deckY + 0.005f)
                    {
                        pos.y = deckY + 0.005f;
                        naRampa = false; rampaVert = false; rampaDeck = false; rH = 0f; giroVis = 0f; yaw = Tri.YawDe(deckDir);
                        v = rVh; vy = -1f; MoverJogador(pos); Colocar(); return;
                    }
                    float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tDeck / Mathf.Max(0.05f, 0.5f * tDeckVoo)));
                    var upD = Vector3.Slerp(lipN, Vector3.up, w).normalized;
                    var fwD = Vector3.ProjectOnPlane(lipT, upD); if (fwD.sqrMagnitude < 1e-6f) fwD = Vector3.ProjectOnPlane(deckDir, upD);
                    rampaRot = Quaternion.LookRotation(fwD.normalized, upD);
                    rampaOrigem = RampaSuperficie.TirarRodasDaMalha(pos, rampaRot, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA);
                    MoverJogador(rampaOrigem); RodasRampa(dt); Colocar(); return;
                }
                giroVis = Mathf.MoveTowards(giroVis, 0f, giroVisVel * dt);
                if (rH > 0f || rVy >= 0f)
                {
                    if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f && SairDoVert()) return;              // P01 23/11: Espaço no vert = sai para o deck
                    rampaOrigem = lipRaiz + Vector3.up * rH;
                    rampaRot = RampaSuperficie.RotVert(-lipT, lipN, giroVis, rH);                   // endireita conforme sobe e gira 180° no alto
                    rampaOrigem = RampaSuperficie.TirarRodasDaMalha(rampaOrigem, rampaRot, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA);   // P01 V6: rodas fora da malha no vert
                    MoverJogador(rampaOrigem); RodasRampa(dt); Colocar(); return;
                }
                rampaVert = false; rH = 0f; giroVis = 0f; v = -rVy / Mathf.Max(0.3f, lipT.y); rP = lipP; rN = lipN; rT = -lipT;   // voltou ao lábio, já de frente para baixo
            }
            float giroGuidao = guidao * aj.giroLento * Mathf.Deg2Rad * Mp("guidao");          // A/D curva na rampa (+ = direita)
            int r = RampaSuperficie.Passo(ref rP, ref rN, ref rT, ref v, gravidadeRolar, ATRITO_RAMPA * g / Mathf.Max(0.1f, gravidadeRolar), 0f, giroGuidao, dt, out bool inverteu, true);   // P01: gravidade real ao longo da rampa (i10: quina/borda do bowl)
            if (RampaSuperficie.UltimoPassoBorda) tBorda = Time.time;                         // i10: desceu pela borda do bowl (roda de trás ainda no deck)
            if (inverteu) { giroVis = 180f; giroVisVel = 180f / GIRO_RAMPA; }                 // parou no alto: meia-volta e desce de frente
            // (P01 23/11: a saída com o Espaço é pelo vert, em SairDoVert)
            if (r == 1)
            {   // passou do lábio: sobe reto, gira 180° no ar (no tempo do voo) e volta para a rampa
                lipP = rP; lipN = rN; lipT = rT; lipRaiz = transform.position; rVy = v * rT.y; rH = 0f; rampaVert = true;
                rVh = v * Mathf.Sqrt(Mathf.Max(0f, 1f - rT.y * rT.y));                       // P01: a parte horizontal, para a saída com o Espaço
                if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f) rVy += 1.5f;                     // P01: Espaço no lábio = pop do bunny hop
                giroVis = 180f; giroVisVel = 180f / Mathf.Max(0.3f, 2f * rVy / g);
                rampaRot = Quaternion.LookRotation(lipT, lipN);
                rampaOrigem = RampaSuperficie.TirarRodasDaMalha(transform.position, rampaRot, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA); MoverJogador(rampaOrigem); lipRaiz = rampaOrigem;   // P01 V6
                rampaDeck = DeckAoAlcance();                                                  // i10 29/11: lábio inclinado com o deck ao alcance = passa por cima da quina
                if (rampaDeck) { giroVis = 0f; yaw = Tri.YawDe(deckDir); }
                RodasRampa(dt); Colocar(); return;
            }
            if (r == 2)
            {   // perdeu a superfície pela beirada (lado da rampa): segue no ar de sempre (CharacterController)
                naRampa = false; giroVis = 0f; var h = rT; h.y = 0f;
                if (h.sqrMagnitude > 0.01f) yaw = Tri.YawDe(h.normalized);
                vy = v * rT.y; v *= h.magnitude;
                // i10 29/11/2026: sai no ar JÁ neste quadro e não volta a colar na rampa por SAIU_RAMPA_ESPERA. Antes não andava neste
                // quadro e o EntrarRampa do quadro seguinte punha de volta na rampa (Passo = 2 de novo): a bike ficava parada na
                // borda/quina sem sair ("não deixa ir").
                tSaiuRampa = Time.time;
                cc.Move(Tri.Frente(yaw) * (v * dt) + Vector3.up * (vy * dt));
                Colocar(); return;
            }
            giroVis = Mathf.MoveTowards(giroVis, 0f, giroVisVel * dt);
            var hz = rT; hz.y = 0f; if (hz.sqrMagnitude > 0.01f) yaw = Tri.YawDe(hz.normalized);
            var tVis = Quaternion.AngleAxis(giroVis, rN) * rT;                                  // meia-volta visível
            RampaSuperficie.Assentar(rP, tVis, rN, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA, out rampaOrigem, out rampaRot, -1f, Time.time - tBorda < BORDA_APOIO_TEMPO);   // i10: na borda do bowl a roda de trás apoia no deck
            rampaOrigem = RampaSuperficie.TirarRodasDaMalha(rampaOrigem, rampaRot, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA);   // P01 V6: roda da frente no lábio
            MoverJogador(rampaOrigem);
            RodasRampa(dt);
            if (rN.y >= RampaSuperficie.SAI_NY && giroVis <= 0.5f && !RampaSuperficie.RampaAFrente(transform.position, rT, 0.3f + v * Mathf.Max(dt, 0.1f), RampaSuperficie.ENTRA_PE_NY)) { naRampa = false; vy = -1f; }   // de volta ao chão: física de sempre (P01: com a borda do bowl logo à frente segue colado)
            Colocar();
        }

        /// <summary>T32: rodas pela velocidade, pedais vão à horizontal e ficam (desce a rampa sem pedalar).</summary>
        void RodasRampa(float dt)
        {
            if (!rampaVert) roda += v / Bicicleta.RAIO_RODA * dt;
            theta = Mathf.MoveTowards(theta, thetaRampa, CADENCIA_MAX * dt);
            parado = 0f; semPedalar = 0f; saiPulo = Mathf.MoveTowards(saiPulo, 0f, dt * 30f / MISTURA_PULO);
            emPe = Mathf.MoveTowards(emPe, Mathf.InverseLerp(EM_PE_DE, EM_PE_ATE, Mathf.Abs(v)), dt / 0.4f);
            sprint = Mathf.MoveTowards(sprint, 0f, dt / 0.4f);
        }

        /// <summary>03/11/2026: guidão visível = posição do guidão × ângulo pela velocidade (aj.guidaoVisualMax → Min).</summary>
        void AplicarGuidao() { float ang = Mathf.Lerp(aj.guidaoVisualMax, aj.guidaoVisualMin, Mathf.Clamp01(Mathf.Abs(v) / Mathf.Max(0.1f, velRapida))); guidaoBike.Aplicar(Mathf.MoveTowards(guidaoBike.Angulo, guidao * ang, ang * aj.respostaGuidao * (saiPulo > 0.001f ? 0.5f : 1f) * Mathf.Min(Time.deltaTime, 0.1f))); }   // t02 13/11 rodada8: velocidade do guidão = a do chão NESTA velocidade (ang × respostaGuidao; era 200°/s fixo) e metade na saída do pulo (saiPulo): sem estalo do cotovelo ao pousar

        /// <summary>θ do parado mais perto (sem dar volta no pedivela).</summary>
        float AlvoTheta() => THETA_PARADO + Mathf.Round((theta - THETA_PARADO) / (2f * Mathf.PI)) * 2f * Mathf.PI;

        void Colocar()
        {
            var rotCorpo = Tri.Rot(yaw);
            j.facing = yaw; transform.rotation = rotCorpo;
            j.PesoCena = PesoEntrada;   // 03/11/2026: entra junto com o montar rápido (t02 16/11 rodada15: PesoEntrada, o clipe espera no q0 até 1)
            bool montando = fase == Fase.Montando || (fase == Fase.Descendo && qMontar < Q_MONTAR);
            if (montando)
            {
                if (fase == Fase.Descendo) posBike = transform.position;
                // montar/descer também no chão de verdade embaixo das rodas (bike e corpo no mesmo referencial)
                var chaoM = bike.NoChao(posBike, rotCorpo, out var caiM);
                chaoParY = chaoM.y; pesoPar = j.PesoCena; quadroPar = Time.frameCount;   // t02 16/11 rodada15: SolaNoChao também no clipe do montar
                bike.transform.SetPositionAndRotation(chaoM, caiM * Quaternion.AngleAxis(InclinacaoMontar(qMontar), Vector3.forward));
                bike.Girar(theta, roda);
                guidaoBike.Aplicar(0f);                                                          // montar/descer: guidão reto
                if (fase == Fase.Descendo && saiParado > 0.001f)
                    j.PoseCenaTransicao(MONTAR, qMontar, chaoM, caiM, PARADO, Mathf.Repeat(tPar * 30f, 60f), saiParado);
                else j.PoseCena(MONTAR, qMontar, chaoM, caiM);
                return;
            }
            float p = Mathf.SmoothStep(0f, 1f, parado);
            // chão de verdade embaixo das duas rodas: altura e caimento da rampa (a bike afundava no caminho do parque)
            Vector3 noChao; Quaternion rotCaimento;                                            // T32 22/11: na rampa, as rodas assentadas na malha
            if (naRampa) { noChao = rampaOrigem; rotCaimento = rampaRot; } else noChao = bike.NoChao(transform.position, rotCorpo, out rotCaimento);
            if (!naRampa && !pulando)
            {   // P01 23/11: roda nunca dentro da malha (na quina do topo/pé da funbox o chão lido na vertical do eixo deixava a roda
                // 12–15 mm dentro): sobe a bike o que a roda mais funda entrou, até 8 cm
                var fB = rotCaimento * Vector3.forward; var uB = rotCaimento * Vector3.up; float piorB = 0f;
                foreach (float zB in new[] { bike.ZTras, bike.ZFrente }) piorB = Mathf.Min(piorB, RampaSuperficie.FolgaRoda(noChao + uB * Bicicleta.RAIO_RODA + fB * zB, fB, uB, Bicicleta.RAIO_RODA));
                if (piorB < -0.0005f && piorB > -0.08f) noChao += uB * (-piorB + 0.0005f);
            }
            chaoParY = noChao.y; pesoPar = man == null && !pulando && empina <= 0.001f ? p : 0f; quadroPar = Time.frameCount;   // t02 13/11 rodada9: sola no chão de verdade na pose parada (SolaNoChao)
            if (man != null)
            {
                // manobra BMX: bike e corpo no referencial do clipe, no chão de verdade embaixo das rodas
                float qM = man.Q(qMan);
                var refPos = noChao - (rotCaimento * Vector3.forward) * man.Avanco(qM);
                float ent = Mathf.Clamp01(tMan * 30f / MISTURA_MAN), se = Mathf.SmoothStep(0f, 1f, ent);
                // entrada: a bike sai da pose do pedalar (no chão, reta) para a do clipe junto com o corpo (o empinar começa a 21°)
                bike.transform.SetPositionAndRotation(Vector3.Lerp(noChao, refPos + rotCaimento * man.Pos(qM), se), Quaternion.Slerp(rotCaimento, rotCaimento * man.Rot(qM), se));
                float thM = man.Theta(qM);
                if (ent < 1f) thM = Mathf.LerpAngle(thetaMan * Mathf.Rad2Deg, thM * Mathf.Rad2Deg, ent) * Mathf.Deg2Rad;
                bike.Girar(thM, roda);
                // 12/11/2026 (t31): o guidão esterçado da entrada volta a reto junto com a entrada do clipe (as mãos do clipe são
                // do guidão reto; antes o guidão ficava parado no ângulo da curva e as mãos fora das manoplas)
                if (SemPecasNoClipe) guidaoBike.Aplicar(guidao * Mathf.Lerp(aj.guidaoVisualMax, aj.guidaoVisualMin, Mathf.Clamp01(Mathf.Abs(v) / Mathf.Max(0.1f, velRapida))) * (1f - se));
                man.Pecas(qM, bike);
                string pedM = sprint > 0.5f ? SPRINT : emPe > 0.5f ? RAPIDO : DEVAGAR;
                float qPedM = Mathf.Repeat(thetaMan / (2f * Mathf.PI) * 36f, 36f);
                if (ent < 1f) j.PoseCenaTransicao(man.pose, qM, refPos, rotCaimento, pedM, qPedM, 1f - ent);
                else j.PoseCena(man.pose, qM, refPos, rotCaimento);
                return;
            }
            if (!pulando && empina > 0.001f)
            {
                // empinar (manual): a frente sobe pivotando no contato da roda de trás, com o quadro armado do bunny hop aprovado
                float qE = Q_EMPINA * Mathf.SmoothStep(0f, 1f, empina);
                // 12/11/2026 (t02): a inclinação da curva vale para a bike E o corpo (como no pedalar), não só para a bike
                var baseE = rotCaimento * Quaternion.AngleAxis(inclina, Vector3.forward);
                var contatoE = noChao + baseE * (Vector3.forward * bike.ZTras);
                var rotE = baseE * Quaternion.AngleAxis(-PitchPulo(qE), Vector3.right);
                bike.transform.SetPositionAndRotation(contatoE + rotE * (Vector3.forward * -bike.ZTras), rotE);
                bike.Girar(theta, roda); AplicarGuidao();
                string pedE = sprint > 0.5f ? SPRINT : emPe > 0.5f ? RAPIDO : DEVAGAR;
                float qPedE = Mathf.Repeat(theta / (2f * Mathf.PI) * 36f, 36f);
                if (qE < MISTURA_PULO) j.PoseCenaTransicao(PULO, qE, noChao, baseE, pedE, qPedE, 1f - qE / MISTURA_PULO);
                else j.PoseCena(PULO, qE, noChao, baseE);
                return;
            }
            if (pulando)
            {
                // bike gira em volta do contato da roda de trás e sobe o que o clipe manda; o corpo faz o arco aprovado
                float qP = Mathf.Clamp(qPulo, 0f, dadosPulo.quadros - 1);
                if (noAr) { noChao = transform.position - Vector3.up * AlturaPulo(qP); rotCaimento = caimentoVoo * rotCorpo; }
                else if (decolou && qP < Q_POUSO) noChao -= Vector3.up * Mathf.Min(AlturaPulo(qP), Interp(dadosPulo.altura_frente, qP));   // t02 13/11 rodada9: toque em q30,5 — corpo e bike juntos, a roda mais baixa no chão   // caimentoVoo é SÓ o caimento (14/10: tinha o yaw dentro e girava 2×)
                // 12/11/2026 (t02, Eduardo: "aperto para pular e dou o aperto para o lado, a bike vai para o lado, mas o carinha não
                // mexe"): a inclinação da curva (até 40°) entrava SÓ na bike e o corpo ficava reto, com pés e mãos soltos. Agora bike e
                // corpo inclinam juntos, como um bloco, em volta do chão embaixo (igual ao pedalar: rotPedal).
                var basePulo = rotCaimento * Quaternion.AngleAxis(inclina, Vector3.forward);
                var contato = noChao + basePulo * (Vector3.forward * bike.ZTras);
                var rotPulo = basePulo * Quaternion.AngleAxis(-PitchPulo(qP), Vector3.right);
                bike.transform.SetPositionAndRotation(contato + rotPulo * (Vector3.forward * -bike.ZTras) + basePulo * (Vector3.up * AlturaPulo(qP)), rotPulo);
                bike.Girar(theta, roda); guidaoBike.Aplicar(Mathf.MoveTowards(guidaoBike.Angulo, 0f, aj.guidaoVisualMax / 0.15f * Mathf.Min(Time.deltaTime, 0.1f)));   // t02 13/11: guidão reto no pulo (mãos do clipe são do guidão reto; esterçado o braço não alcança a manopla)
                string ped = sprint > 0.5f ? SPRINT : emPe > 0.5f ? RAPIDO : DEVAGAR;
                float qPed = Mathf.Repeat(theta / (2f * Mathf.PI) * 36f, 36f);
                // 03/11/2026: o clipe começa no q7 (q0–q7 iguais): a mistura com o pedalar é por tempo (aj.tempoEntradaPulo)
                float entP = entrouDoPedal ? Mathf.Clamp01(tPulo / Mathf.Max(aj.tempoEntradaPulo, tEntraPulo))   /* t02 13/11 rodada10: mistura pedalar→pulo = o agachar inteiro (0,133 s; era 0,08 s) */ : 1f;
                if (entP < 1f) j.PoseCenaTransicao(PULO, qP, noChao, basePulo, ped, qPed, 1f - entP, bike.transform.position, bike.transform.rotation);   // t02 15/11 rodada13: o pedalar da mistura vai com a bike (arfagem do pulo); no chão as mãos dele ficavam 100 mm fora da manopla
                else j.PoseCena(PULO, qP, noChao, basePulo);
                return;
            }
            float s = Mathf.SmoothStep(0f, 1f, sprint) * (1f - p);
            float balanco = BALANCO * Mathf.Sin(theta) * s;                                                    // sprint: bike balança sob o corpo
            var rotBike = rotCaimento * Quaternion.AngleAxis(inclina + INCLINA_PARADA * p + balanco, Vector3.forward);   // + = inclina p/ esquerda
            bike.transform.SetPositionAndRotation(noChao, rotBike);
            bike.Girar(theta, roda); AplicarGuidao();
            var rotPedal = rotCaimento * Quaternion.AngleAxis(inclina, Vector3.forward);
            float q = Mathf.Repeat(theta / (2f * Mathf.PI) * 36f, 36f);
            float qPar = Mathf.Repeat(tPar * 30f, 60f);
            float e = Mathf.SmoothStep(0f, 1f, emPe);
            if (saiMan > 0.001f && !string.IsNullOrEmpty(poseSaiMan))
            {
                // saída da manobra: a bike e o corpo voltam ao pedalar (ou ao parado) em poucos quadros
                float sm = Mathf.SmoothStep(0f, 1f, saiMan);
                bike.transform.SetPositionAndRotation(Vector3.Lerp(noChao, noChao + rotCaimento * posSaiBike, sm), Quaternion.Slerp(rotBike, rotCaimento * rotSaiBike, sm));
                bike.Girar(theta, roda); AplicarGuidao();
                if (p > 0.5f) j.PoseCenaTransicao(PARADO, qPar, noChao, rotCaimento, poseSaiMan, qSaiMan, saiMan);
                else j.PoseCenaTransicao(e >= 0.5f ? RAPIDO : DEVAGAR, q, noChao, rotPedal, poseSaiMan, qSaiMan, saiMan);
                return;
            }
            if (p >= 0.999f) { j.PoseCena(PARADO, qPar, noChao, rotCaimento); return; }
            if (p > 0.001f) { j.PoseCenaTransicao(PARADO, qPar, noChao, rotCaimento, DEVAGAR, q, 1f - p); return; }
            if (s > 0.001f)        // sprint (já em pé): mistura com o em pé no mesmo quadro do pedivela
            {
                if (s >= 0.999f) j.PoseCena(SPRINT, q, noChao, rotPedal);
                else j.PoseCenaTransicao(SPRINT, q, noChao, rotPedal, RAPIDO, q, 1f - s);
                return;
            }
            string clipe = e >= 0.999f ? RAPIDO : DEVAGAR;
            if (saiPulo > 0.001f) { j.PoseCenaTransicao(clipe, q, noChao, rotPedal, PULO, dadosPulo.quadros - 1, saiPulo); return; }   // saída do pulo
            if (e <= 0.001f) j.PoseCena(DEVAGAR, q, noChao, rotPedal);
            else if (e >= 0.999f) j.PoseCena(RAPIDO, q, noChao, rotPedal);
            else j.PoseCenaTransicao(RAPIDO, q, noChao, rotPedal, DEVAGAR, q, 1f - e);
        }
    }
}
