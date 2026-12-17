using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>Classes do VEI-02 (médias calculadas sobre o handling.dat do GTA IV).</summary>
    public enum ClasseVeiculo { Popular, Muscle, Esportivo, SuvPicape, Van, CaminhaoOnibus, Moto, Bicicleta }

    /// <summary>
    /// Ficha de dirigibilidade de um veículo — as 36 colunas do handling.dat do GTA IV com nomes em português (VEI-01),
    /// mais as flags úteis (VEI-12), o bloco de moto "!" (VEI-15), a flutuação (VEI-17) e o grupo de embarque (VEI-21).
    /// A MESMA ficha é lida pelo trânsito cinemático (DinamicaTrafego) e pelo carro dirigível (CarroDirigivel),
    /// para um ônibus parecer ônibus nos dois modos. Eixos já convertidos para o Unity (GTA x,y,z → Unity x,z,y).
    /// Valores padrão = Popular do VEI-02 (média de 25 carros do GTA IV).
    /// </summary>
    [CreateAssetMenu(menuName = "Pipa Verse/GTA4/Ficha de Veículo", fileName = "Ficha_")]
    public class FichaVeiculo : ScriptableObject
    {
        [Header("Identificação")]
        public string nome = "Popular";
        public ClasseVeiculo classe = ClasseVeiculo.Popular;

        [Header("VEI-01 colunas B–D: massa, arrasto, flutuação")]
        [Tooltip("fMass (kg). VEI-03: usar a massa real brasileira")] public float massa = 1770f;
        [Tooltip("fDragMult: 3 ônibus … 13 lambreta")] public float arrasto = 4.8f;
        [Tooltip("nPercentSubmerged: % submerso em que o empuxo iguala o peso (>100 afunda). Carro 85, van 80, barco 45–50")]
        public float percentSubmerso = 85f;

        [Header("VEI-01 E/F/G + VEI-08: centro de massa (Unity: x lado, y altura, z frente)")]
        [Tooltip("Deslocamento do CM em relação ao centro do colisor (m). GTA z → Unity y")] public Vector3 centroMassa = new Vector3(0f, -0.09f, 0f);

        [Header("VEI-01 T*: motor e transmissão (VEI-04)")]
        [Tooltip("DriveBias: 1 = dianteira, 0 = traseira, 0,5 = 4x4")] [Range(0, 1)] public float tracaoDianteira = 0.22f;
        [Tooltip("DriveGears")] public int marchas = 5;
        [Tooltip("DriveForce (fração do peso): a ≈ Tf·g")] public float forcaMotor = 0.15f;
        [Tooltip("DriveInertia: 0,3 caminhão, 1,0 carro")] public float inerciaMotor = 1.0f;
        [Tooltip("fV: velocidade máxima (km/h)")] public float vMaxKmh = 134f;

        [Header("VEI-01 Tb/Tbb/Thb/Ts: freio e direção (VEI-07)")]
        [Tooltip("BrakeForce: popular 0,22, esportivo 0,33, caminhão 0,17, moto 0,71")] public float freio = 0.22f;
        [Tooltip("BrakeBias: fração na frente (carro 0,65; caminhão 0,5–0,58; moto 0,7)")] [Range(0, 1)] public float freioFrente = 0.65f;
        [Tooltip("HandBrake")] public float freioMao = 0.7f;
        [Tooltip("SteeringLock (°): 35 carro, 40 caminhão/ônibus")] public float esterco = 35f;

        [Header("VEI-01 Wc/Ws/Wh: pneu (VEI-06, VEI-16)")]
        [Tooltip("TractionCurveMax: μ de pico")] public float muPico = 1.19f;
        [Tooltip("TractionCurveMin: μ derrapando")] public float muDerrapando = 0.91f;
        [Tooltip("TractionCurveLateral: ângulo de deriva do pico lateral (°)")] public float anguloPicoLateral = 14.3f;
        [Tooltip("TractionSpringDeltaMax (m): mola do pneu antes de escorregar (VEI-16)")] public float molaPneu = 0.13f;
        [Tooltip("TractionBias: fração da aderência na frente (0,46–0,49 = sai de frente, estável)")] [Range(0, 1)] public float tracaoFrente = 0.48f;

        [Header("VEI-01 S*: suspensão (VEI-05)")]
        [Tooltip("SuspensionForce: 1/(Sf·N) = fração do curso que segura o peso parado")] public float molaRigidez = 1.51f;
        [Tooltip("SuspensionCompDamp")] public float amortCompressao = 0.9f;
        [Tooltip("SuspensionReboundDamp")] public float amortRetorno = 1.0f;
        [Tooltip("SuspensionUpperLimit (m)")] public float cursoCima = 0.12f;
        [Tooltip("SuspensionLowerLimit (m, negativo)")] public float cursoBaixo = -0.18f;
        [Tooltip("SuspensionRaise (m): +0,02 carro velho/rebaixado")] public float suspensaoLevanta = 0f;
        [Tooltip("SuspensionBias: fração da rigidez na frente")] [Range(0, 1)] public float suspensaoFrente = 0.5f;

        [Header("VEI-01 D*: dano (VEI-11)")]
        [Tooltip("CollisionDamageMult")] public float danoColisao = 1.0f;
        [Tooltip("WeaponDamageMult (carro-forte 0,3)")] public float danoArma = 1.0f;
        [Tooltip("DeformationDamageMult (Blista 0,5; PMP600 1,0)")] public float danoDeformacao = 0.8f;
        [Tooltip("EngineDamageMult: o motor sofre 1,5× o dano da colisão")] public float danoMotor = 1.5f;

        [Header("VEI-01 M*: banco, valor, grupo de animação")]
        [Tooltip("SeatOffsetDist (m)")] public float recuoBanco = 0.1f;
        [Tooltip("MonetaryValue ($)")] public int valor = 15000;
        [Tooltip("AnimGroup: 0 carro, 1 baixo, 2 caminhão, 13 van, 16 ônibus (VEI-21)")] public int grupoAnimacao = 0;

        [Header("VEI-12: flags de modelo/dirigibilidade")]
        [Tooltip("Eixo rígido (Kombi, caminhão): as duas rodas do eixo inclinam juntas")] public bool eixoRigido;
        [Tooltip("IS_BIG: IA evita conversões apertadas (avoidturns)")] public bool grande;
        [Tooltip("ABS: sem ABS a roda trava e o carro desliza reto")] public bool abs = true;
        [Tooltip("STEER_REARWHEELS (empilhadeira)")] public bool estercaTraseira;
        [Tooltip("OFFROAD_ABILITY: sobe terra sem perder tanta força")] public bool foraDeEstrada;
        [Tooltip("SMOOTH_COMPRESN (esportivos)")] public bool compressaoSuave;

        [Header("VEI-15: bloco '!' de moto/bicicleta")]
        [Tooltip("MaxLean (°): Faggio 30, PCJ 40, Sanchez 45; BMX ≈ 40")] public float inclinacaoMax = 40f;
        [Tooltip("FullAnimLean (°): o corpo acompanha até aqui, depois só a bike")] public float inclinacaoAnimTotal = 38f;
        [Tooltip("WheelieAng (°)")] public float anguloEmpinar = 35f;
        [Tooltip("StoppieAng (°)")] public float anguloStoppie = -40f;
        [Tooltip("LeanFwdForce")] public float forcaInclinarFrente = 5f;
        [Tooltip("LeanBackForce")] public float forcaInclinarTras = 5f;
        [Tooltip("InAirSteer: esterço no ar (invertido e fraco)")] public float estercoNoAr = 0.3f;
        [Tooltip("WheelieStabMult")] public float estabEmpinar = 1f;
        [Tooltip("StoppieStabMult")] public float estabStoppie = 1f;

        [Header("VEI-17: barco (bloco '%')")]
        [Tooltip("AqPlaneForce: lancha 1,4–2,2; iate 0,02")] public float forcaPlaneio = 0f;
        [Tooltip("MoveResXY")] public float resistenciaAgua = 0.01f;
        [Tooltip("TurnResY")] public float resistenciaGiroAgua = 0.4f;

        // ------------------------------------------------------------------ conversões (VEI-04..08)
        public const float G = 9.8f;                                 // EXE-14: o IV usa 9,8 (0x00f3c340)
        public float VMax => vMaxKmh / 3.6f;                         // m/s
        public float Curso => Mathf.Max(0.05f, cursoCima - cursoBaixo);

        /// <summary>VEI-04: aceleração disponível a v (m/s): Tf·g·(1 − v/vMax), cai a zero na final.</summary>
        public float Aceleracao(float v) => forcaMotor * G * Mathf.Clamp01(1f - Mathf.Abs(v) / Mathf.Max(1f, VMax));

        /// <summary>VEI-04: velocidade de troca para a marcha i (1..marchas-1): vMax·i/Tg.</summary>
        public float VelocidadeTroca(int i) => VMax * i / Mathf.Max(1, marchas);

        /// <summary>VEI-04: marcha atual (1..marchas) para a velocidade v.</summary>
        public int Marcha(float v) => Mathf.Clamp(1 + Mathf.FloorToInt(Mathf.Abs(v) / Mathf.Max(0.1f, VMax) * marchas), 1, Mathf.Max(1, marchas));

        /// <summary>VEI-07: desaceleração de freio do trânsito = 6,5·(Tb/0,22), limitada a μ·g.</summary>
        public float DesacelFreio => Mathf.Min(6.5f * freio / 0.22f, muPico * G);

        /// <summary>VEI-07: lateral-alvo do NPC = 2,5·(μ/1,19) (2,5 m/s² é o atual do TrafegoCidade).</summary>
        public float LateralAlvo(float lateralBase = 2.5f) => lateralBase * muPico / 1.19f;

        /// <summary>VEI-07: raio mínimo de curva R = L / tan(Ts).</summary>
        public float RaioMinimo(float entreEixos) => entreEixos / Mathf.Tan(Mathf.Max(5f, esterco) * Mathf.Deg2Rad);

        /// <summary>VEI-05: rigidez por roda k = Sf·m·g/curso, com viés frente/trás 2·Sb e 2·(1−Sb).</summary>
        public float Mola(int nRodas, bool frente)
        {
            // por roda; conferido no ônibus: 1,0·7500·9,8/0,45 = 163.300 N/m → 1,49 Hz com m/4 (tabela do VEI-05)
            float k = molaRigidez * massa * G / Curso;
            return k * (frente ? 2f * suspensaoFrente : 2f * (1f - suspensaoFrente));
        }

        /// <summary>VEI-05: frequência natural (Hz) da massa suspensa por roda.</summary>
        public float Frequencia(int nRodas) => Mathf.Sqrt(Mola(nRodas, true) / (massa / Mathf.Max(1, nRodas))) / (2f * Mathf.PI);

        /// <summary>VEI-05: ζ ≈ 0,25·Scd (popular ≈ 0,23, esportivo ≈ 0,34) — mapeamento sugerido no relatório.</summary>
        public float Zeta => Mathf.Clamp(0.25f * amortCompressao, 0.08f, 1f);

        /// <summary>VEI-05: damper = 2·ζ·√(k·m/N).</summary>
        public float Amortecedor(int nRodas, bool frente) => 2f * Zeta * Mathf.Sqrt(Mola(nRodas, frente) * massa / Mathf.Max(1, nRodas));

        /// <summary>VEI-05: targetPosition ≈ 1 − 1/(Sf·N) (fração do curso em que a mola segura o peso parado).</summary>
        public float PosicaoAlvo(int nRodas) => Mathf.Clamp01(1f - 1f / Mathf.Max(1.01f, molaRigidez * nRodas));

        /// <summary>VEI-06: curva lateral do WheelCollider (pico tan(Wclat), assíntota 2,25× o pico).</summary>
        public WheelFrictionCurve AtritoLateral(float aderencia)
        {
            float ext = Mathf.Tan(anguloPicoLateral * Mathf.Deg2Rad);
            return new WheelFrictionCurve { extremumSlip = ext, extremumValue = muPico, asymptoteSlip = ext * 2.25f, asymptoteValue = muDerrapando, stiffness = aderencia };
        }

        /// <summary>VEI-06: curva longitudinal (mesmo par de μ, extremumSlip 0,35).</summary>
        public WheelFrictionCurve AtritoLongitudinal(float aderencia)
            => new WheelFrictionCurve { extremumSlip = 0.35f, extremumValue = muPico, asymptoteSlip = 0.8f, asymptoteValue = muDerrapando, stiffness = aderencia };

        /// <summary>VEI-08: rigidez de rolagem aproximada (N·m/rad) = k·bitola²/2 por eixo, 2 eixos.</summary>
        public float RigidezRolagem(float bitola) => (Mola(4, true) + Mola(4, false)) * bitola * bitola / 2f;

        /// <summary>VEI-08: rolagem φ ≈ m·aLat·h / kRolagem (rad).</summary>
        public float Rolagem(float aLat, float alturaCM, float bitola) => massa * aLat * alturaCM / Mathf.Max(1f, RigidezRolagem(bitola));

        /// <summary>VEI-16: rigidez da "mola do pneu" parado k = μ·m·g/(N·Ws+).</summary>
        public float MolaPneuParado(int nRodas) => muPico * massa * G / (Mathf.Max(1, nRodas) * Mathf.Max(0.01f, molaPneu));

        /// <summary>VEI-01 fDragMult → arrasto do ar (N) ≈ ½·ρ·CdA·v² com CdA = arrasto·0,1 m² (escala a calibrar; ônibus 3 → 0,3).</summary>
        public float ArrastoAr(float v) => 0.5f * 1.2f * arrasto * 0.1f * v * v;

        public void CopiarDe(FichaVeiculo o) { JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(o), this); }
    }
}
