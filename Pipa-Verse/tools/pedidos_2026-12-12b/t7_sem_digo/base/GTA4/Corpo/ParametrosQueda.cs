using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // EXE-18: parâmetros do ragdoll ativo com os NOMES das mensagens NM do GTA IV (0x00dbf800–0x00dc0a80).
    // 15/10: os VALORES agora vêm do common\data\taskParams.txt do próprio GTA IV (só lido como texto, nada executado):
    // NMBalance, NMShot_Standing (+ MELEE / MELEE_BASEBALL), NMShot_IsMoving, NMBrace (+ WEAK), NMHFall, NMFlinch (+ MELEE /
    // MELEE_PASIVE) e NMJumpRollFromRoadVehicle. O que não está no taskParams (catchFall, rollDownStairs) continua com os padrões
    // públicos do NaturalMotion. Rigidez na escala NM: 0–16 (12 ≈ corpo firme).
    // Os TEMPOS da queda na rua (até o chão, cambalear, deitado, levantar) vêm das fichas medidas dos clipes do IV
    // (referencia\gta4_anim: luta.json, jogador_ar.json, reacoes_npc.json) — ver PTemposGta.
    // Formato das variações = taskParams.txt do IV (leitor FUN_00c657c0): "Tarefa Variante { param valor … }", '*' = todas.

    // Bloco de parâmetros NM. 15/10: cópia por MemberwiseClone (os blocos só têm campos de valor: float/int/bool/Faixa/Vector3),
    // sem JSON nem reflexão no evento — o JSON + reflexão de 9 blocos a cada golpe/atropelamento dava pico de CPU e lixo (GC).
    [Serializable] public abstract class BlocoNM
    {
        public BlocoNM Copia() => (BlocoNM)MemberwiseClone();
    }

    [Serializable] public class PConfigureBalance : BlocoNM
    {
        public float stepHeight = 0.1f;            // m — altura do arco do pé no passo de recuperação
        public float legStiffness = 12f;           // braceLegStiffness 12 (WEAK 11)
        public bool taperKneeStrength = true;
        public float balanceAbortThreshold = 0.6f; // m de centro de massa fora da base → desiste e cai (IsMoving: 1,0)
        public float stepClampScale = 1f;          // balanceStepClampScale 1,0 (WEAK 0,4)
        public int maxSteps = 6;                   // shotMaxSteps 6 (MELEE 100, IsMoving 3)
        public float passoMax = 0.55f;             // m — comprimento do passo com stepClampScale 1 (Pipa: adulto 1,75 m)
        public float duracaoPasso = 0.27f;         // s — medido no shoved_f do IV: toques do pé a cada 7–11 quadros (0,23–0,37 s)
    }

    [Serializable] public class PBodyBalance : BlocoNM
    {
        public float balanceStiffness = 9f;         // rigidez de braços e pescoço (MELEE 0 = soltos; WEAK 8,7)
        public float spineStiffness = 10f;          // balanceHeadLookTimeout ("NB. SPINE STIFFNESS") — WEAK 9,2
        public float somersaultAngle = 1f;          // rad — passou disso de inclinação: cai (WEAK 0,5)
        public float somersaultAngleThreshold = 0.25f;
        public float sideSomersaultAngle = 1f;
        public bool armsOutOnPush = true;
        public float armsOutOnPushTimeout = 1.1f;   // s com os braços abertos (999 = "bêbado": passo aleatório)
        public bool armsOutStraightenElbows = false;// taskParams: 0,0
        public float armsOutMinLean2 = -9.9f;
        public float bodyTurnTimeout = 1f;          // "NB. SPINE DAMPING"; também o tempo de giro do corpo (s)
        public Vector3 angVelMultiplier = new Vector3(4f, 1f, 4f);
        public Vector3 angVelThreshold = new Vector3(1.2f, 3f, 1.2f);
        public float elbowAngleOnContact = 1.9f;    // rad (preso pelo limite anatômico do cotovelo)
        public float bendElbowsTime = 0.3f, bendElbowsGait = 0.7f;
        public float headLookAtVelProb = -1f, turnOffProb = 0.1f, turn2VelProb = 0.3f, turnAwayProb = 0.15f;
        public float turnLeftProb = 0.125f, turnRightProb = 0.125f, turn2TargetProb = 0.2f;
    }

    [Serializable] public class PShot : BlocoNM
    {
        public float bodyStiffness = 13.5f;         // shotBodyStiffness (MELEE_BASEBALL 12,5)
        public float loosenessAmount = 1f;          // shotLooseness
        public float leanAmount = 0.3f;             // shotLeanAmount (MELEE 0)
        public float uprightStiffness = 3f;         // shotUprightStiffness
        public bool reachForWound = true;
        public Faixa timeBeforeReachForWound = new Faixa(0.1f, 0.2f);
        public Faixa timeBeforeCollapseWoundLeg = new Faixa(1.0f, 1.0f);
        public bool fling = true;
        public bool chickenArms = false;
        public bool stableHandsAndNeck = false;     // shotStablizeHandsAndNeck
        public Faixa spinePainTime = new Faixa(0.5f, 1.5f);           // MELEE 0
        public Faixa spinePainMultiplier = new Faixa(1f, 2f);         // MELEE 0
        public Faixa spinePainTwistMultiplier = new Faixa(0.5f, 1.5f);// MELEE 0
        public bool useCatchFallOnFall = true;
        public Faixa headLookAtWoundTimer = new Faixa(0.10f, 0.75f);
        public Faixa headLookAtShooterTimer = new Faixa(0.75f, 1.5f);
        public float relaxPeriodInjured = 1.5f;     // shotRelaxPeriod_Injured (s deitado relaxando)
        public float relaxPeriodFatallyInjured = 0.5f;
        public bool addShockSpin = true;            // MELEE false
        public bool alwaysAddShockSpin = false;     // MELEE_BASEBALL true
        public bool randomizeShockSpinDirection = false;
        public Faixa shockSpin = new Faixa(40f, 80f);                 // graus/s (MELEE_BASEBALL 90–220)
        public float shockSpinLiftForceMult = -1f, shockSpinDecayMult = 4f, shockSpinScalePerComponent = 0.5f;
        public Faixa tempoSolto = new Faixa(0f, 0f); // Pipa (LUT-23): golpe forte → cabeça e braços quase sem rigidez por 0,3–0,5 s
        public float impulsoReferencia = 60f;       // N·s que equivale a "bulletVel" padrão
    }

    // NMShot_IsMoving (vítima andando a mais de 1 m/s — FUN_00c600f0)
    [Serializable] public class PShotIsMoving : BlocoNM
    {
        public float bodyStiffness = 12f, bodyDamping = 0.9f, elbow = 1.5f, shoulder = 1.5f;
        public int maxSteps = 3;
        public float abortThreshold = 1.0f, leanAmount = 0.4f;
    }

    [Serializable] public class PCatchFall : BlocoNM
    {
        public float legsStiffness = 6f, armsStiffness = 15f, torsoStiffness = 9f;
        public float backwardsMinArmOffset = -0.25f;   // m — braços para trás quando cai de costas
        public float forwardMaxArmOffset = 0.35f;      // m — braços à frente quando cai de frente
        public float zAxisSpinReduction = 0f;
        public float tempoProteger = 1.2f;            // s com as mãos indo ao chão antes de relaxar (não é nome NM)
    }

    // NMHFall (taskParams.txt)
    [Serializable] public class PHighFall : BlocoNM
    {
        public float bodyStiffness = 12f;              // hfBodyStiffness
        public float bodyDamping = 1f;                 // hfBodyDamping
        public float pdStrengthJogador = 1f, pdStrengthNpc = 0.2f;   // pdStrengthPlayer / pdStrengthAI (o NPC fica mole no ar)
        public float cutOffVelocity = 40f;             // hfCutOffVelocity (m/s, teto de velocidade de queda)
        public float catchFallTime = 0.3f;             // hfCatchFallTime: s antes do chão em que larga o "pedalar" e apara
        public float armsUp = 0.1f;                    // hfArmsUp
        public float legRadius = 0.3f, legAngSpeed = 3.5f;   // Pedal: raio 0,30 m a 3,5 rad/s (≈0,56 volta/s)
        public float armPeriod = 1.75f, armAmplitude = 0.5f; // ArmsWindmillAdaptive
        public float aimAngle = 0.2f, legSideDistance = 0.25f, fowardIKOffset = 0.15f;
        public bool fowardRoll = false, orientateBodyToFallDirection = true;
        // Pipa: a partir de que altura de queda vira ragdoll. Jogador: abaixo disso o Jogador.cs já rola no pouso (Rolamento, >3 m)
        public float alturaQuedaAltaJogador = 5f, alturaQuedaAltaNpc = 2.5f;
        public float velocidadeMinima = 3f;            // m/s de queda para começar a vigiar
    }

    [Serializable] public class PRollDownStairs : BlocoNM
    {
        public bool useArmToSlowDown = true, spinWhenInAir = true, tryToAvoidHeadbuttingGround = true, asymmetricalLegs = false;
        public float legPush = 0.2f, armReachLength = 0.4f;
        public float stiffnessDecayTime = 1.5f, stiffnessDecayTarget = 4f;
        public float inclinacaoMinima = 20f;           // graus do chão sob o quadril para considerar escadaria/morro
    }

    // NMBrace (taskParams.txt) — vai ser atropelado: se apoia no capô
    [Serializable] public class PBrace : BlocoNM
    {
        public float stayUprightStiffness = 3f;        // WEAK 1,3
        public float braceDistance = 0.65f;            // m
        public float braceReachAbsorbtionTime = 0.15f; // s
        public float braceTargetPredictionTime = 0.45f;// s (prevê onde o carro estará)
        public float braceGrabStrength = 40f;          // WEAK 20
        public float braceGrabDistance = 2f, braceGrabReachAngle = 1.5f;   // WEAK 1,1 rad
        public Faixa braceGrabHoldTimer = new Faixa(0.5f, 1.75f);          // WEAK 0,3–1,05
        public float braceLegStiffness = 12f;          // WEAK 11
        public float balanceStepClampScale = 1f;       // WEAK 0,4
    }

    // NMJumpRollFromRoadVehicle (taskParams.txt) — cair/pular de veículo andando (aqui: BMX/skate)
    [Serializable] public class PJumpRoll : BlocoNM
    {
        public float velocityMultiplier = 4f;          // ganho de força do NM (não é m/s)
        public float velocityMaxMag = 40f;             // m/s
        public float initialUpwardsLift = 3f;          // m/s para cima
        public float catchFallBodyStiffness = 12f;
        public float timeTillRollUp = 1f;              // s (1000 ms)
        public float rollUpStiffness = 10f, rollUpDamping = 1f, rollUpForceMag = 0.6f, rollUpAsymmetry = 0.2f;
        public float rollUpArmsToSlow = -0.2f, rollUpLegPush = 0.8f, rollUpArmReachLength = 0.2f, rollUpArmReachAmount = 1f;
        public float rollUpDecayTime = 3f, rollUpDecayTarget = 8f, rollUpAsymmetricalLegs = 0.8f;
        public float zAxisSpinReduction = 0.9f;        // corta 90 % do giro em volta do eixo vertical (sem "pião")
    }

    // NMFlinch (taskParams.txt) — encolher com golpe fraco / esbarrão
    [Serializable] public class PFlinch : BlocoNM
    {
        public float bodyStiffness = 12f, damping = 1f;
        public float leanAwayAmount = 0.2f;            // MELEE 0,3
        public float backBendAmount = -0.55f;          // MELEE −0,3; MELEE_PASIVE −0,45
        public float handDistanceVertical = 0.15f, handDistanceLeftRight = 0.05f, handDistanceFrontBack = 0.15f;
        public Faixa flinchMaxSteps = new Faixa(3f, 8f);  // MELEE_PASIVE 2–5
        public bool leanAwayFromPos = false;
        public Faixa leanMaxTime = new Faixa(1.0f, 2.0f); // s (MELEE 1,0–1,5; MELEE_PASIVE 0,2–0,9)
        public float noiseScale = 0.1f;
        public float turnTowards = 1f;                 // MELEE_PASIVE −1: vira o rosto para longe
    }

    // Atropelamento (Pipa, derivado da física do atropelamento + NMBrace). Velocidades do carro relativas ao pedestre.
    [Serializable] public class PAtropelamento
    {
        public float vEsbarrao = 1.5f;      // m/s: abaixo disso só cambaleia (NMBalance)
        public float vDerrubar = 5f;        // m/s (18 km/h): derruba para a frente (pernas varridas)
        public float vCapo = 8.3f;          // m/s (30 km/h): de frente, o corpo dobra sobre o capô e é lançado
        public float anguloFrontal = 40f;   // graus entre a frente do carro e o pedestre para contar como "de frente"
        // fração da velocidade do carro passada a cada parte no instante do contato (o para-choque pega as canelas;
        // em cima fica para trás → o corpo gira sobre o capô, como no atropelamento real)
        public float fatorPernas = 1.0f, fatorQuadril = 0.75f, fatorLombar = 0.55f, fatorPeito = 0.4f, fatorCabecaBracos = 0.3f;
        public float subidaCapo = 0.15f;    // × v para cima no quadril (o capô levanta o corpo)
        public float alturaCapoFracao = 0.5f, comprimentoCapoFracao = 0.42f, inclinacaoParabrisa = 30f;  // geometria pela caixa do carro
        public float alturaMaxCapo = 1.25f; // m acima do chão: acima disso não há capô (ônibus/van): impacto de frente chapada
        public float tempoCapo = 2f;        // s com o capô/para-brisa sólidos para o corpo
        public float reducaoGiroVertical = 0.6f;
    }

    // Tempos medidos nos clipes do GTA IV (referencia\gta4_anim; 30 q/s). Usados para conferir e limitar a física.
    [Serializable] public class PTemposGta
    {
        public Faixa tempoAteChaoNocaute = new Faixa(0.5f, 0.7f);  // ko_back/front/left/right: pelve 1,0 → 0,13–0,23 m em 0,50–0,70 s
        public float desabarNocaute = 1.83f;                       // ko_collapse: desaba em 2 fases (1,03 → 1,83 s)
        public Faixa cambalearEmpurrao = new Faixa(0.8f, 0.87f);   // shoved_b/l/r: 1–3 passos
        public float cambalearEmpurraoFrente = 1.97f;              // shoved_f: 7 toques de pé, recua 1,37 m
        public float recuperarEquilibrio = 0.533f;                 // ragdoll_trans recover_balance
        public float tropecoDuracao = 0.97f;                       // amb@tripup trip_up: ação 0,50–1,47 s, não cai
        public Faixa tempoDeitado = new Faixa(1.5f, 2.2f);         // shotRelaxPeriod_Injured 1,5 s · inj_back_idle 1,83 s
        public float misturaParaLevantar = 0.4f;                   // LUT-22: pose do ragdoll → 1º quadro do levantar em 0,3–0,5 s
        public float virarDeLado = 0.8f;                           // inj_lside/rside_to_default: a virada leva 0,6–0,87 s
        public float levantarProvisorio = 1.07f;                   // get_up_fast: pelve 0,26 → 0,99 m em 0,00–1,067 s
        public float aterrissagemDura = 1.03f;                     // fall_collapse (jogador_ar): pouso pesado
    }

    // Desempenho: só quem está perto vira físico; teto de corpos físicos ao mesmo tempo (o jogador sempre entra).
    [Serializable] public class PDesempenho
    {
        public float distanciaFisica = 30f;     // m da câmera
        public int maxSimultaneos = 6;          // NPCs com física ligada ao mesmo tempo
        public float distanciaLevantarLonge = 45f;  // caído e a câmera foi para longe: levanta na hora (libera a vaga)
        // 15/10 (atropelamento travando): o esqueleto físico é PRÉ-MONTADO (cinemático, dormindo) — jogador ao carregar, NPC ao
        // entrar a menos de distanciaFisica — no máximo 1 montagem por quadro; nunca no quadro do impacto.
        public int maxPreMontados = 24;             // NPCs com esqueleto físico guardado ao mesmo tempo
        public float distanciaDesmontar = 60f;      // NPC dormindo além disto: o esqueleto físico é desfeito (libera memória)
        public int solverIteracoes = 12, solverIteracoesVelocidade = 4;   // só nos corpos rígidos do corpo ativo
        public float msMaxPorCorpo = 1f;            // orçamento de CPU por corpo por quadro (o teste medido confere)
    }

    // Impulsos padrão por evento (quando o evento chega sem força, EXE-17). N·s.
    [Serializable] public class PGatilhos
    {
        public Faixa impulsoGolpe = new Faixa(35f, 60f);
        public Faixa impulsoEmpurrao = new Faixa(80f, 120f);   // 70 kg → 1,1–1,7 m/s (shoved_*: 1,5–1,65 m/s medidos)
        public Faixa impulsoExplosao = new Faixa(500f, 900f);  // magOfForce
        public float raioExplosao = 8f;
        public float limiarEncolher = 45f;                     // abaixo: só flinch (jab/direto = MELEE)
        public float limiarDerrubar = 140f;                    // acima: cai (MELEE_KNOCK_DOWN); entre os dois: cambaleia
        public float velocidadeIsMoving = 1f;                  // m/s — FUN_00c600f0: vítima andando usa NMShot_IsMoving
        public float esbarraoVelocidadeMin = 3.5f;             // m/s: jogador correndo esbarra → o NPC dá o passo para o lado (21/10 T06: NÃO cai)
        public float bikeDesaceleracao = 0.35f;                // BMX: velocidade cai abaixo desta fração em ≤ 0,12 s → bateu
        public float bikeVelocidadeMin = 5f;                   // m/s
        public bool tropecoNpc = true, tropecoJogador = false; // tropeço automático no meio-fio (o GTA IV não faz com o jogador)
        public float tropecoChance = 0.08f, tropecoVelocidadeMin = 3.5f;
        public Vector2 tropecoDegrau = new Vector2(0.08f, 0.30f); // m — altura do degrau/meio-fio que prende o pé
    }

    [Serializable] public class AjusteTarefa
    {
        public TarefaNM tarefa;
        public string variante = "*";   // nome da VarianteNM ou "*"
        [TextArea] public string valores;  // "param valor param valor" (Faixa: "param min max"; Vector3: "param x y z")
    }

    [CreateAssetMenu(menuName = "Pipa Verse/GTA4/Parâmetros de Queda (euphoria)", fileName = "ParametrosQueda")]
    public class ParametrosQueda : ScriptableObject
    {
        public PConfigureBalance configureBalance = new PConfigureBalance();
        public PBodyBalance bodyBalance = new PBodyBalance();
        public PShot shot = new PShot();
        public PShotIsMoving shotIsMoving = new PShotIsMoving();
        public PCatchFall catchFall = new PCatchFall();
        public PHighFall highFall = new PHighFall();
        public PRollDownStairs rollDownStairs = new PRollDownStairs();
        public PBrace brace = new PBrace();
        public PJumpRoll jumpRoll = new PJumpRoll();
        public PFlinch flinch = new PFlinch();
        public PAtropelamento atropelamento = new PAtropelamento();
        public PTemposGta tempos = new PTemposGta();
        public PDesempenho desempenho = new PDesempenho();
        public PGatilhos gatilhos = new PGatilhos();

        [Header("Músculos (escala Unity)")]
        public float massaTotal = 70f;          // kg do adulto de 1,75 m
        public float molaPorKg = 140f;          // N·m/rad por kg com rigidez 10
        public float amortecimento = 0.06f;     // fração da mola
        public float suporteQuadril = 40f;      // (m/s²)/m por unidade de uprightStiffness — "mão invisível" no quadril (DBMPelvisControl).
                                                // uprightStiffness 3 (NMShot/NMBrace) → 120: empurrão de 1,5 m/s desloca o quadril ~14 cm → pede passo
        public float tempoMisturaVolta = 0.5f;  // s — BlendFromNM

        [Header("Variações por tarefa (formato taskParams.txt do GTA IV)")]
        public List<AjusteTarefa> ajustes = new List<AjusteTarefa>
        {
            // NMShot_Standing MELEE / MELEE_BASEBALL (taskParams.txt)
            new AjusteTarefa { tarefa = TarefaNM.Tiro, variante = "MELEE", valores = "leanAmount 0 maxSteps 100 spinePainTime 0 0 spinePainMultiplier 0 0 spinePainTwistMultiplier 0 0 addShockSpin 0" },
            new AjusteTarefa { tarefa = TarefaNM.Tiro, variante = "MELEE_BASEBALL", valores = "bodyStiffness 12.5 leanAmount 0 maxSteps 100 spinePainTime 0 0 spinePainMultiplier 0 0 spinePainTwistMultiplier 0 0 addShockSpin 0 alwaysAddShockSpin 1 shockSpin 90 220 shockSpinLiftForceMult 1 shockSpinDecayMult 2 shockSpinScalePerComponent 0.7" },
            // golpe forte (Pipa, LUT-23): igual ao MELEE + cabeça/braços soltos 0,3–0,5 s
            new AjusteTarefa { tarefa = TarefaNM.Tiro, variante = "MELEE_KNOCK_DOWN", valores = "leanAmount 0 maxSteps 100 spinePainTime 0 0 spinePainMultiplier 0 0 spinePainTwistMultiplier 0 0 addShockSpin 0 loosenessAmount 1 tempoSolto 0.3 0.5" },
            // NMBalance MELEE / WEAK / AGGRESSIVE (taskParams.txt)
            new AjusteTarefa { tarefa = TarefaNM.Equilibrio, variante = "MELEE", valores = "balanceStiffness 0" },
            new AjusteTarefa { tarefa = TarefaNM.Equilibrio, variante = "WEAK", valores = "balanceStiffness 8.7 spineStiffness 9.2 somersaultAngle 0.5 sideSomersaultAngle 0.5 armsOutMinLean2 -2.8 bodyTurnTimeout 0.9 angVelMultiplier 3.3 0.6 3.3 headLookAtVelProb 0.9 turnOffProb 0.1 turn2VelProb 0.5 turnAwayProb 0.2 turnLeftProb 0.05 turnRightProb 0.05 turn2TargetProb 0.1 stepClampScale 0.4" },
            new AjusteTarefa { tarefa = TarefaNM.Equilibrio, variante = "AGGRESSIVE", valores = "headLookAtVelProb 0.1 turnOffProb 0.1 turn2VelProb 0.1 turnAwayProb 0.05 turnLeftProb 0.05 turnRightProb 0.05 turn2TargetProb 0.7" },
            // NMBrace WEAK (taskParams.txt)
            new AjusteTarefa { tarefa = TarefaNM.Apoiar, variante = "WEAK", valores = "stayUprightStiffness 1.3 braceGrabStrength 20 braceGrabReachAngle 1.1 braceGrabHoldTimer 0.3 1.05 braceLegStiffness 11 balanceStepClampScale 0.4 stepClampScale 0.4" },
            // NMFlinch MELEE / MELEE_PASIVE (taskParams.txt)
            new AjusteTarefa { tarefa = TarefaNM.Encolher, variante = "MELEE", valores = "bodyStiffness 12 leanAwayAmount 0.3 backBendAmount -0.3 leanAwayFromPos 0 leanMaxTime 1.0 1.5" },
            new AjusteTarefa { tarefa = TarefaNM.Encolher, variante = "MELEE_PASIVE", valores = "bodyStiffness 11 leanAwayAmount 0.2 backBendAmount -0.45 flinchMaxSteps 2 5 leanAwayFromPos 1 leanMaxTime 0.2 0.9 noiseScale 0.3 turnTowards -1" },
        };

        static ParametrosQueda padrao;
        public static ParametrosQueda Padrao { get { if (padrao == null) { padrao = CreateInstance<ParametrosQueda>(); padrao.name = "ParametrosQueda_padrao"; } return padrao; } }

        // Bloco com as variações aplicadas: para cada tarefa (a "casa" do bloco e a tarefa atual), '*' primeiro e depois a variante.
        // Cópia: pode ser alterada à vontade. Nome que o bloco não tem é ignorado aqui (vale para outro bloco); nome que nenhum
        // bloco tem gera o aviso do IV em ValidarAjustes.
        // 15/10: o bloco resolvido (padrão + ajustes) é montado UMA vez por (tipo, variante, tarefas) e guardado; cada chamada devolve
        // só uma cópia rasa (MemberwiseClone). Mudou o asset no Inspector (OnValidate) → o cache é refeito.
        readonly Dictionary<(Type, VarianteNM, TarefaNM, TarefaNM), BlocoNM> cacheResolvido = new Dictionary<(Type, VarianteNM, TarefaNM, TarefaNM), BlocoNM>();
        void OnValidate() { cacheResolvido.Clear(); validado = false; }

        public T Resolver<T>(T bloco, VarianteNM variante, TarefaNM tarefa1, TarefaNM tarefa2) where T : BlocoNM
        {
            var chave = (typeof(T), variante, tarefa1, tarefa2);
            if (!cacheResolvido.TryGetValue(chave, out var modelo))
            {
                var copia = (T)bloco.Copia();
                if (ajustes != null)
                {
                    string v = variante.ToString();
                    for (int k = 0; k < 2; k++)
                    {
                        var t = k == 0 ? tarefa1 : tarefa2;
                        if (k == 1 && tarefa2 == tarefa1) break;
                        foreach (var a in ajustes) if (a != null && a.tarefa == t && a.variante == "*") Aplicar(copia, a.valores);
                        foreach (var a in ajustes) if (a != null && a.tarefa == t && a.variante == v) Aplicar(copia, a.valores);
                    }
                }
                modelo = copia; cacheResolvido[chave] = modelo;
            }
            return (T)modelo.Copia();
        }

        bool validado;
        // Aviso igual ao do IV ("task parameter '%s' ignored!") para nome que não existe em nenhum bloco.
        public void ValidarAjustes()
        {
            if (validado || ajustes == null) return; validado = true;
            var tipos = new Type[] { typeof(PConfigureBalance), typeof(PBodyBalance), typeof(PShot), typeof(PShotIsMoving), typeof(PCatchFall), typeof(PHighFall),
                                typeof(PRollDownStairs), typeof(PBrace), typeof(PJumpRoll), typeof(PFlinch) };
            foreach (var a in ajustes)
            {
                if (a == null || string.IsNullOrWhiteSpace(a.valores)) continue;
                foreach (var tk in Tokens(a.valores))
                {
                    if (float.TryParse(tk, NumberStyles.Float, CultureInfo.InvariantCulture, out _)) continue;
                    bool achou = false; foreach (var t in tipos) if (t.GetField(tk, BindingFlags.Public | BindingFlags.Instance) != null) { achou = true; break; }
                    if (!achou) Debug.LogWarning($"ParametrosQueda: task parameter '{tk}' ignored! ({a.tarefa} {a.variante})");
                }
            }
        }

        static string[] Tokens(string texto) => texto.Replace("{", " ").Replace("}", " ").Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

        // Lê "nome valor [valor2 [valor3]]" como o leitor do taskParams.txt.
        public static void Aplicar(object alvo, string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return;
            var tk = Tokens(texto);
            var tipo = alvo.GetType();
            float Ler(int k) => k < tk.Length && float.TryParse(tk[k], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ? x : 0f;
            for (int i = 0; i < tk.Length; i++)
            {
                if (float.TryParse(tk[i], NumberStyles.Float, CultureInfo.InvariantCulture, out _)) continue;
                var f = tipo.GetField(tk[i], BindingFlags.Public | BindingFlags.Instance);
                int n = 1;
                if (f == null) { while (i + n < tk.Length && float.TryParse(tk[i + n], NumberStyles.Float, CultureInfo.InvariantCulture, out _)) n++; i += n - 1; continue; }
                if (f.FieldType == typeof(float)) f.SetValue(alvo, Ler(i + 1));
                else if (f.FieldType == typeof(int)) f.SetValue(alvo, Mathf.RoundToInt(Ler(i + 1)));
                else if (f.FieldType == typeof(bool)) f.SetValue(alvo, Ler(i + 1) != 0f);
                else if (f.FieldType == typeof(Faixa)) { f.SetValue(alvo, new Faixa(Ler(i + 1), Ler(i + 2))); n = 2; }
                else if (f.FieldType == typeof(Vector3)) { f.SetValue(alvo, new Vector3(Ler(i + 1), Ler(i + 2), Ler(i + 3))); n = 3; }
                i += n;
            }
        }
    }
}
