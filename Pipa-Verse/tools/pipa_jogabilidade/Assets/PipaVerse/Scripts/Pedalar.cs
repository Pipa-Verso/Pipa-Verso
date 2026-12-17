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
    public class Pedalar : MonoBehaviour
    {
        const string DEVAGAR = "pose_pedalar_sentado_bmx", RAPIDO = "pose_pedalar_bmx", SPRINT = "pose_pedalar_bmx_sprint", PARADO = "pose_parado_bmx", MONTAR = "pose_montar_bmx", PULO = "pose_bmx_bunnyhop";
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
        const float Q_POR_S_MONTAR = 56f;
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
        string manobraPedida, poseSaiMan; ManobraBmx.Clipe man; float qMan, tMan, thetaMan, saiMan, qSaiMan;
        Vector3 posSaiBike; Quaternion rotSaiBike = Quaternion.identity;
        const string WHEELIE = "wheelie_andando";
        /// <summary>Quadros de mistura com o pedalar na entrada e na saída; ré do fakie (m/s).</summary>
        const float MISTURA_MAN = 6f, VEL_FAKIE = 2f;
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
        bool pulando, noAr, decolou; float qPulo, hPulo, saiPulo, thetaPulo, tAr, tVoo; Vector3 normalSolo = Vector3.up; Quaternion caimentoVoo = Quaternion.identity;
        float ladoHop, alturaHop = ALTURA_HOP, empina, tDegrau, encostado; Vector3 vLadoAr; bool hopMeioFio;
        /// <summary>Empinando (0..1) e subindo meio-fio com o pulo automático (para testes e HUD).</summary>
        public float Empinando => empina; public bool PuloMeioFio => pulando && hopMeioFio;
        /// <summary>No ar do bunny hop (para testes e HUD).</summary>
        public bool Pulando => pulando;
        public bool Ativo => bike != null;
        /// <summary>Montando ou descendo (as teclas não valem).</summary>
        public bool Animando => Ativo && fase != Fase.Andando;

        void Awake() { j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); }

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
            if (Ativo) { if (fase == Fase.Andando) Descer(); return true; }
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
            j.Teleportar(PosLado());
            bike = b; bike.Montar(true);
            theta = b.Theta; roda = theta * Bicicleta.RELACAO; sprint = 0f; v = 0f; vy = 0f; inclina = 0f; t = 0f; emPe = 0f;
            pulando = false; noAr = false; decolou = false; empina = 0f; vLadoAr = Vector3.zero; hopMeioFio = false; saiPulo = 0f;
            man = null; manobraPedida = null; saiMan = 0f;
            parado = 1f; semPedalar = ESPERA_PARAR;                          // ao terminar de montar já está na pose parada
            fase = Fase.Montando; qMontar = 0f;
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 0f;
            j.facing = yaw; transform.rotation = Tri.Rot(yaw);
            Colocar();
        }

        /// <summary>E na bike: freia, fica na pose parada e desce (o montar de trás para frente).</summary>
        void Descer() { fase = Fase.Descendo; qMontar = Q_MONTAR; saiParado = 1f; }

        /// <summary>Desce na hora, sem animação (teleporte): a bike fica estacionada no lugar, o jogador ao lado esquerdo.</summary>
        public void Desmontar() => Soltar(false);

        void Soltar(bool animado)
        {
            if (!Ativo) return;
            var b = bike; bike = null;
            b.Montar(false);
            man = null; saiMan = 0f; b.PecasNoRepouso();
            if (fase != Fase.Montando) posBike = transform.position;          // montando, o jogador ainda está ao lado
            b.Estacionar(posBike, yaw);
            var ladoE = -(Tri.Rot(yaw) * Vector3.right);
            j.FimPoseCena(); j.PesoCena = 1f; j.poseFixa = null; j.congelado = false;
            // animado: o corpo termina no quadro 0 do montar (em pé ao lado esquerdo, um pouco à frente do pedivela)
            var pes = animado ? PosLado() : posBike + ladoE * 0.6f;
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
                theta = Mathf.MoveTowards(theta, AlvoTheta(), Mathf.PI * 3f * dt);   // pedais na posição antes do fim do montar (0,8 s)
                qMontar += Q_POR_S_MONTAR * dt;
                if (qMontar >= Q_MONTAR) { qMontar = Q_MONTAR; fase = Fase.Andando; tPar = 0f; MoverJogador(posBike); }   // q45 do montar = q0 do parado
                Colocar();
                return;
            }
            float fr = FrenteTeste ?? frente, ld = LadoTeste ?? lado; bool rp = CorrerTeste ?? correr;
            bool descendo = fase == Fase.Descendo;
            if (descendo) { fr = 0f; ld = 0f; }
            bool quer = pular || PularTeste; pular = false; PularTeste = false;
            Manobra(dt, descendo, ref fr, ref ld);
            if (man != null) quer = false;
            bool podePular = man == null && !pulando && !descendo && v > PULO_VEL_MIN && cc.isGrounded && parado < 0.01f && LerPulo() && PoseCalculadaGenies.Quadros(PULO) > 1;
            // meio-fio à frente (degrau de 5 a 25 cm): pula sozinho no instante em que a roda de trás cai depois do degrau
            float degrau = 0f;
            if (!quer && podePular && v > 0f) { tDegrau += dt; if (tDegrau >= DEGRAU_INTERVALO) { tDegrau = 0f; degrau = DegrauNaHora(); } }
            if ((quer || degrau > 0f) && podePular)
            {
                pulando = true; noAr = false; decolou = false; hPulo = 0f; saiPulo = 0f; tAr = 0f; vLadoAr = Vector3.zero;
                qPulo = Q_EMPINA * empina;                                                   // já empinado: começa do quadro armado
                hopMeioFio = degrau > 0f; alturaHop = hopMeioFio ? Mathf.Max(degrau + DEGRAU_FOLGA, 0.15f) : ALTURA_HOP;
                ladoHop = hopMeioFio ? 0f : ld;                                              // A/D no Espaço = pulo lateral
                bike.NoChao(transform.position, Tri.Rot(yaw), out var comCaimento);
                caimentoVoo = comCaimento * Quaternion.Inverse(Tri.Rot(yaw));                 // SÓ o caimento (o yaw entra no Colocar)
                normalSolo = caimentoVoo * Vector3.up;
                thetaPulo = theta + Mathf.Repeat(THETA_PULO - theta, 2f * Mathf.PI);          // pedais na horizontal, sem voltar o pedivela
            }
            // empinar/manual: C segurado andando, fora do pulo; sobe em 0,35 s e desce igual
            bool querEmpinar = (EmpinarTeste ?? empinar) && man == null && ManobraBmx.De(WHEELIE) == null && !pulando && !descendo && Mathf.Abs(v) > EMPINA_VEL_MIN && cc.isGrounded && parado < 0.01f && LerPulo();
            if (querEmpinar && empina <= 0.001f) thetaPulo = theta + Mathf.Repeat(THETA_PULO - theta, 2f * Mathf.PI);   // pedais na horizontal
            empina = Mathf.MoveTowards(empina, querEmpinar ? 1f : 0f, dt / EMPINA_TEMPO);
            if (empina > 0.001f) { fr = Mathf.Min(fr, 0f); ld *= 1f - 0.5f * empina; }       // não pedala, vira pela metade
            if (pulando) { fr = 0f; ld *= 0.3f; }                                             // no ar não pedala nem vira
            // velocidade: W pedala sentado (Shift: em pé, mais rápido), S freia e depois dá ré devagar, sem tecla vai parando
            float alvo = descendo ? 0f : fr > 0.1f ? (rp ? velRapida * Mp("rodas") : velNormal * Mp("selim")) : fr < -0.1f ? (v > 0.05f ? 0f : -velRe) : 0f;
            float taxa = descendo ? freia : fr > 0.1f ? acelera * Mp("coroa") : fr < -0.1f ? freia : solta;
            float vAntes = v;
            v = Mathf.MoveTowards(v, alvo, taxa * dt);
            if (man != null && man.id != WHEELIE)
            {
                if (man.id == "track_stand" || man.id == "endo") v = Mathf.MoveTowards(vAntes, 0f, freia * dt);
                else if (man.id == "fakie") v = Mathf.MoveTowards(vAntes, -VEL_FAKIE, acelera * dt);
                else if (man.laco) v = Mathf.MoveTowards(vAntes, 0f, solta * 0.5f * dt);   // manual e cia.: vai perdendo devagar
                else v = vAntes;                                                          // de uma vez: a velocidade da entrada
            }
            // curva: só andando; + lado = direita = yaw menor (yaw do Three)
            float k = Mathf.Clamp01(Mathf.Abs(v) / 3f);
            // guidão restrito pela velocidade (wheelbarRestrictCurve do BMX Streets) → taxa de guinada pela geometria da bike
            float kmh = Mathf.Abs(v) * 3.6f;
            float esterco = (kmh <= 50f ? Mathf.Lerp(20f, 5f, kmh / 50f) : Mathf.Lerp(5f, 1f, Mathf.Clamp01((kmh - 50f) / 50f))) * Mp("guidao");
            float omega = Mathf.Max(Mathf.Abs(v), 1.2f) / L_EIXOS * Mathf.Tan(esterco * Mathf.Deg2Rad);   // rad/s
            yaw -= ld * omega * k * dt * (v < 0f ? -1f : 1f);
            if (encostado > 0f && !pulando && Mathf.Abs(v) < 1f) yaw -= ld * GIRO_ENCOSTADO * (1f - k) * dt;   // bateu: gira no lugar para sair
            float inclinaAlvo = Mathf.Min(INCLINA_FISICA_MAX, Mathf.Atan(Mathf.Abs(v) * omega / j.gravidade) * Mathf.Rad2Deg);   // atan(v·ω/g)
            inclina = Mathf.MoveTowards(inclina, -ld * inclinaAlvo * k, 30f * dt);
            // água: olha um pouco à frente; funda demais, a bike para na beira
            if (Mathf.Abs(v) > 0.01f)
            {
                var adiante = transform.position + Tri.Frente(yaw) * (Mathf.Sign(v) * 0.8f + v * dt);
                var nivel = AguaMundo.Nivel(adiante);
                if (nivel.HasValue && nivel.Value - transform.position.y > AGUA_MAX) v = 0f;
            }
            if (!pulando) vy = cc.isGrounded ? -1f : vy - j.gravidade * dt;
            // bunny hop: até o q16 o corpo arma no chão; no q16 a bike DECOLA pela fórmula do BMX Streets (troca de velocidade:
            // normal do solo × para cima, 50/50) e voa por gravidade real; o clipe anda até o pico e segura lá até pousar
            float subida = 0f, vyMedia = vy;                                              // vyMedia: velocidade média no quadro (trapézio)
            if (pulando)
            {
                if (!noAr && !decolou)
                {
                    qPulo += 30f * dt; vy = -1f; vyMedia = vy;                                   // armando: colado no chão
                    if (qPulo >= Q_DECOLA)
                    {
                        float forca = Mathf.Sqrt(2f * j.gravidade * alturaHop);                        // em chão plano, o pico do clipe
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
                    qPulo = Mathf.Lerp(Q_DECOLA, Q_POUSO, Mathf.Clamp01(tAr / tVoo)); if (tAr > tVoo) qPulo = Q_POUSO - 1f;
                    caimentoVoo = Quaternion.Slerp(caimentoVoo, Quaternion.identity, dt / 0.3f);
                }
            }
            saiPulo = Mathf.MoveTowards(saiPulo, 0f, dt * 30f / MISTURA_PULO);
            if (!pulando) vyMedia = vy;
            var flags = cc.Move(Tri.Frente(yaw) * v * dt + Vector3.up * (vyMedia * dt + subida) + (noAr ? vLadoAr * dt : Vector3.zero));
            if (pulando && noAr && cc.isGrounded && vy <= 0f) { noAr = false; vy = -1f; qPulo = Mathf.Max(qPulo, Q_POUSO); vLadoAr = Vector3.zero; }   // pousou: amortece (colado no chão)
            if (pulando && !noAr && decolou && qPulo >= Q_POUSO)
            {
                qPulo += 30f * dt;
                if (qPulo >= dadosPulo.quadros - 1) { pulando = false; saiPulo = 1f; hPulo = 0f; }
            }
            if ((flags & CollisionFlags.Sides) != 0) { v *= 0.3f; encostado = ENCOSTADO_TEMPO; } else encostado = Mathf.Max(0f, encostado - dt);
            // rodas pela velocidade; pedivela com a roda até a cadência máxima (no sprint as pernas não viram borrão)
            roda += v / Bicicleta.RAIO_RODA * dt;
            float giro = v / Bicicleta.RAIO_RODA / Bicicleta.RELACAO;
            if (pulando || empina > 0.001f) theta = Mathf.MoveTowards(theta, thetaPulo, CADENCIA_MAX * 1.5f * dt);   // trava os pedais na horizontal
            else theta += Mathf.Sign(giro) * Mathf.Min(Mathf.Abs(giro), CADENCIA_MAX) * dt;
            emPe = Mathf.MoveTowards(emPe, Mathf.InverseLerp(EM_PE_DE, EM_PE_ATE, Mathf.Abs(v)), dt / 0.4f);
            sprint = Mathf.MoveTowards(sprint, Mathf.InverseLerp(SPRINT_DE, SPRINT_ATE, v), dt / 0.4f);
            // parado: sem W e quase sem velocidade por 0,25 s → pose parada (pedais na vertical); com W → pedala
            bool quieto = Mathf.Abs(v) < 0.05f && fr <= 0.1f;
            semPedalar = quieto ? semPedalar + dt : 0f;
            parado = Mathf.MoveTowards(parado, semPedalar >= ESPERA_PARAR ? 1f : 0f, dt / TROCA);
            if (parado > 0f && quieto) theta = Mathf.MoveTowards(theta, AlvoTheta(), Mathf.PI * 1.5f * dt);
            if (man != null) { theta = man.Theta(qMan); parado = 0f; semPedalar = 0f; }   // o pedivela é o do clipe
            // descer: só depois de parado de vez (pose parada inteira, pedais na vertical, sem inclinar de curva)
            if (descendo && parado >= 1f && Mathf.Abs(theta - AlvoTheta()) < 0.001f && Mathf.Abs(inclina) < 0.01f)
            {
                qMontar -= 30f * dt; saiParado = Mathf.MoveTowards(saiParado, 0f, dt / 0.25f);   // a respiração do parado some em 0,25 s
                if (qMontar <= 0f) { Soltar(true); return; }
            }
            Colocar();
        }

        /// <summary>Começa, anda e termina a manobra BMX deste quadro (pode zerar as teclas: no ar não pedala nem vira).</summary>
        void Manobra(float dt, bool descendo, ref float fr, ref float ld)
        {
            string pedida = manobraPedida; manobraPedida = null;
            string seg = ManobraSeguradaTeste ?? manobraSegurada ?? ((EmpinarTeste ?? empinar) && ManobraBmx.De(WHEELIE) != null ? WHEELIE : null);
            saiMan = Mathf.MoveTowards(saiMan, 0f, dt * 30f / MISTURA_MAN);
            if (man == null)
            {
                string id = pedida ?? seg;
                var c = ManobraBmx.De(id);
                if (c == null || descendo || pulando || empina > 0.001f || !cc.isGrounded) return;
                if (c.laco && seg != id) return;                                                // laço só segurando
                if (!SEM_VELOCIDADE.Contains(id) && Mathf.Abs(v) <= PULO_VEL_MIN) return;
                man = c; qMan = 0f; tMan = 0f; thetaMan = theta; saiPulo = 0f; saiMan = 0f;
            }
            tMan += dt; qMan += man.fps * dt;
            bool fim = man.laco ? seg != man.id || (!SEM_VELOCIDADE.Contains(man.id) && Mathf.Abs(v) < 0.8f) : qMan >= man.quadros - 1;
            if (fim) { TerminarManobra(); return; }
            if (man.id == WHEELIE) ld *= 0.5f;                 // empina pedalando: W vale, vira pela metade
            else if (man.laco) { fr = 0f; ld *= 0.5f; }
            else { fr = 0f; ld = 0f; }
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
            float tArmar = Q_DECOLA / 30f, vyMax = Mathf.Sqrt(2f * j.gravidade * (DEGRAU_MAX + DEGRAU_FOLGA)), tVooMax = 2f * vyMax / j.gravidade;
            float xTrasDecola = v * tArmar + bike.ZTras;                                      // onde a roda de trás estará ao decolar
            float xFrenteErguida = v * (8f / 30f) + bike.ZFrente;                             // a partir daqui a frente já vai no ar
            float xLimite = xTrasDecola + 0.7f * v * tVooMax;                                 // a roda de trás pousa antes daqui
            float yAnt = yAqui;
            for (float x = 0.25f; x <= xLimite + 0.25f; x += 0.25f)
            {
                if (!Bicicleta.ChaoY(p0 + f * x, out float y)) return 0f;
                float d = y - yAnt;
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

        /// <summary>θ do parado mais perto (sem dar volta no pedivela).</summary>
        float AlvoTheta() => THETA_PARADO + Mathf.Round((theta - THETA_PARADO) / (2f * Mathf.PI)) * 2f * Mathf.PI;

        void Colocar()
        {
            var rotCorpo = Tri.Rot(yaw);
            j.facing = yaw; transform.rotation = rotCorpo;
            j.PesoCena = Mathf.Clamp01(t / 0.25f);
            bool montando = fase == Fase.Montando || (fase == Fase.Descendo && qMontar < Q_MONTAR);
            if (montando)
            {
                if (fase == Fase.Descendo) posBike = transform.position;
                // montar/descer também no chão de verdade embaixo das rodas (bike e corpo no mesmo referencial)
                var chaoM = bike.NoChao(posBike, rotCorpo, out var caiM);
                bike.transform.SetPositionAndRotation(chaoM, caiM * Quaternion.AngleAxis(InclinacaoMontar(qMontar), Vector3.forward));
                bike.Girar(theta, roda);
                if (fase == Fase.Descendo && saiParado > 0.001f)
                    j.PoseCenaTransicao(MONTAR, qMontar, chaoM, caiM, PARADO, Mathf.Repeat(tPar * 30f, 60f), saiParado);
                else j.PoseCena(MONTAR, qMontar, chaoM, caiM);
                return;
            }
            float p = Mathf.SmoothStep(0f, 1f, parado);
            // chão de verdade embaixo das duas rodas: altura e caimento da rampa (a bike afundava no caminho do parque)
            var noChao = bike.NoChao(transform.position, rotCorpo, out var rotCaimento);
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
                var contatoE = noChao + rotCaimento * (Vector3.forward * bike.ZTras);
                var rotE = rotCaimento * Quaternion.AngleAxis(-PitchPulo(qE), Vector3.right) * Quaternion.AngleAxis(inclina, Vector3.forward);
                bike.transform.SetPositionAndRotation(contatoE + rotE * (Vector3.forward * -bike.ZTras), rotE);
                bike.Girar(theta, roda);
                string pedE = sprint > 0.5f ? SPRINT : emPe > 0.5f ? RAPIDO : DEVAGAR;
                float qPedE = Mathf.Repeat(theta / (2f * Mathf.PI) * 36f, 36f);
                if (qE < MISTURA_PULO) j.PoseCenaTransicao(PULO, qE, noChao, rotCaimento, pedE, qPedE, 1f - qE / MISTURA_PULO);
                else j.PoseCena(PULO, qE, noChao, rotCaimento);
                return;
            }
            if (pulando)
            {
                // bike gira em volta do contato da roda de trás e sobe o que o clipe manda; o corpo faz o arco aprovado
                float qP = Mathf.Clamp(qPulo, 0f, dadosPulo.quadros - 1);
                if (noAr) { noChao = transform.position - Vector3.up * AlturaPulo(qP); rotCaimento = caimentoVoo * rotCorpo; }   // caimentoVoo é SÓ o caimento (14/10: tinha o yaw dentro e girava 2×)
                var contato = noChao + rotCaimento * (Vector3.forward * bike.ZTras);
                var rotPulo = rotCaimento * Quaternion.AngleAxis(-PitchPulo(qP), Vector3.right) * Quaternion.AngleAxis(inclina, Vector3.forward);
                bike.transform.SetPositionAndRotation(contato + rotPulo * (Vector3.forward * -bike.ZTras) + Vector3.up * AlturaPulo(qP), rotPulo);
                bike.Girar(theta, roda);
                string ped = sprint > 0.5f ? SPRINT : emPe > 0.5f ? RAPIDO : DEVAGAR;
                float qPed = Mathf.Repeat(theta / (2f * Mathf.PI) * 36f, 36f);
                if (qP < MISTURA_PULO) j.PoseCenaTransicao(PULO, qP, noChao, rotCaimento, ped, qPed, 1f - qP / MISTURA_PULO);
                else j.PoseCena(PULO, qP, noChao, rotCaimento);
                return;
            }
            float s = Mathf.SmoothStep(0f, 1f, sprint) * (1f - p);
            float balanco = BALANCO * Mathf.Sin(theta) * s;                                                    // sprint: bike balança sob o corpo
            var rotBike = rotCaimento * Quaternion.AngleAxis(inclina + INCLINA_PARADA * p + balanco, Vector3.forward);   // + = inclina p/ esquerda
            bike.transform.SetPositionAndRotation(noChao, rotBike);
            bike.Girar(theta, roda);
            var rotPedal = rotCaimento * Quaternion.AngleAxis(inclina, Vector3.forward);
            float q = Mathf.Repeat(theta / (2f * Mathf.PI) * 36f, 36f);
            float qPar = Mathf.Repeat(tPar * 30f, 60f);
            float e = Mathf.SmoothStep(0f, 1f, emPe);
            if (saiMan > 0.001f && !string.IsNullOrEmpty(poseSaiMan))
            {
                // saída da manobra: a bike e o corpo voltam ao pedalar (ou ao parado) em poucos quadros
                float sm = Mathf.SmoothStep(0f, 1f, saiMan);
                bike.transform.SetPositionAndRotation(Vector3.Lerp(noChao, noChao + rotCaimento * posSaiBike, sm), Quaternion.Slerp(rotBike, rotCaimento * rotSaiBike, sm));
                bike.Girar(theta, roda);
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
