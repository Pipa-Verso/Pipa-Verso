using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 03/11/2026 (Eduardo, vídeos Bike_animação / Animação_bike_2 / Bike_lenta / Bike_travando: "agonia de jogar"):
    /// todos os números de controle da BMX num lugar só, para afinar sem mexer no código. Os padrões abaixo valem se não
    /// houver o arquivo opcional Resources/Bike/ajustes_bike.json (mesmos nomes de campo; só os campos presentes mudam).
    /// Lido pelo <see cref="Pedalar"/> e pelo <see cref="BikeEmpurrar"/>. As poses continuam as aprovadas no Blender
    /// (bike_genies*.blend); aqui só mudam velocidade de reprodução, taxas e limiares.
    /// </summary>
    [System.Serializable]
    public class AjustesBike
    {
        // ---------------------------------------------------------------- curva / guidão
        /// <summary>03/11/2026: giro da bike (°/s) parada ou quase parada — gira no lugar para sair de canto e entrar em porta.</summary>
        public float giroParado = 110f;
        /// <summary>03/11/2026: giro (°/s) em velocidade baixa (até <see cref="velGiroCheio"/>); era ~7°/s a 1 m/s.</summary>
        public float giroLento = 150f;
        /// <summary>03/11/2026: giro (°/s) na velocidade máxima (Shift); era ~80°/s.</summary>
        public float giroRapido = 95f;
        /// <summary>03/11/2026: velocidade (m/s) em que o giro deixa de ser o "parado" e passa a ser o "lento".</summary>
        public float velGiroCheio = 1.2f;
        /// <summary>03/11/2026: resposta do guidão à tecla (unidades/s): 10 = do centro ao fim em 0,1 s.</summary>
        public float respostaGuidao = 10f;
        /// <summary>03/11/2026: no ar, fração do giro que vale (era 0,3).</summary>
        public float giroNoAr = 0.6f;
        /// <summary>03/11/2026: ângulo VISÍVEL do guidão (°) com a tecla toda, parado/devagar. Fica ≤ 20° para o punho seguir a
        /// manopla dentro da Lei do Eduardo (desvio do punho ±30°).</summary>
        public float guidaoVisualMax = 20f;
        /// <summary>03/11/2026: ângulo visível do guidão (°) com a tecla toda na velocidade máxima.</summary>
        public float guidaoVisualMin = 8f;
        /// <summary>03/11/2026: quão rápido a bike inclina na curva (°/s); era 30.</summary>
        public float taxaInclinar = 120f;
        // ---------------------------------------------------------------- arrancada / ré / freio
        /// <summary>12/11/2026 (t03, Eduardo: "a arrancada da bike está muito devagar"): aceleração (m/s²) de 0 até a velocidade
        /// normal (W, 4,5 m/s) — 0,75 s (era 3 m/s² = 1,5 s). Multiplicada pela coroa comprada.</summary>
        public float aceleraArrancada = 6f;
        /// <summary>12/11/2026 (t03): aceleração (m/s²) acima da normal, com Shift até 11 m/s — 0→11 em 2,2 s (era 3,7 s).</summary>
        public float aceleraAlta = 4.5f;
        /// <summary>12/11/2026 (t03, "quando eu vou dar a ré, muito devagar"): velocidade máxima da ré (m/s), entre andar (2,0) e
        /// trotar (3,4) a pé (era 1,5).</summary>
        public float velRe = 3.0f;
        /// <summary>12/11/2026 (t03): aceleração da ré (m/s²): 0→3 m/s em 0,5 s.</summary>
        public float aceleraRe = 6f;
        /// <summary>12/11/2026 (t03, "pra frear a bike também tá demorando demais"): freio no S (ou W andando de ré) em m/s²:
        /// 4,5 m/s para em 0,45 s e 11 m/s em 1,1 s (era 6 = 0,75 s / 1,8 s). ~0,45 g da gravidade do jogo (22 m/s²): não capota.</summary>
        public float freia = 10f;

        // ---------------------------------------------------------------- montar / descer
        /// <summary>03/11/2026: duração do montar (s), os 45 quadros aprovados tocados mais rápido (era 0,80 s).</summary>
        public float tempoMontar = 0.30f;
        /// <summary>03/11/2026: duração do descer (s), o montar de trás para frente (era 1,5 s + esperar parar de vez).</summary>
        public float tempoDescer = 0.25f;
        /// <summary>t02 16/11 rodada15: velocidade máxima de junta no montar/descer (°/s; 1080 = 18° por quadro a 60 q/s, 10 % abaixo do limite de estalo da prova (20°), perto do máximo
        /// humano). Onde o clipe aprovado mexe rápido (perna D por cima do tubo: 43–65° por quadro do Blender) ele anda mais devagar que
        /// tempoMontar/tempoDescer; o resto continua no tempo deles. 0 = sem limite (antes da rodada15).</summary>
        public float velJuntaMontar = 1080f;
        /// <summary>t02 16/11 rodada16: entrada do montar (idle → pose, s, smoothstep); 0,12 s linear dava cotovelo 28°/quadro.</summary>
        public float tempoEntradaMontar = 0.25f;
        /// <summary>t02 16/11 rodada16: pegada da manopla (m) para fora da ponta interna (a mão passava 1,3–4,1 mm no guidão) e da superfície.</summary>
        public float pegadaFora = 0.006f, pegadaRaio = 0.0015f;
        /// <summary>t02 16/11 rodada16: giro máximo da clavícula (°) quando o braço esticado não alcança a manopla no montar.</summary>
        public float ombroMaxMontar = 12f;
        /// <summary>03/11/2026: troca pedalar → pose parada antes do descer (s); era 0,25 s de espera + 0,35 s de troca.</summary>
        public float trocaDescer = 0.10f;
        /// <summary>03/11/2026: freio ao apertar E andando (m/s²): para a bike em poucos décimos antes de descer.</summary>
        public float freiaDescer = 25f;
        /// <summary>03/11/2026: abaixo desta velocidade (m/s) o descer começa.</summary>
        public float velDescerMax = 0.4f;
        /// <summary>03/11/2026: pegar/soltar o guidão para empurrar (s); era 0,5 s.</summary>
        public float tempoPegarEmpurrar = 0.25f;

        // ---------------------------------------------------------------- pulo (bunny hop): segura agacha, solta pula
        /// <summary>03/11/2026: quadros/s do clipe aprovado ao agachar (q7 → q11, o quadril mais baixo).</summary>
        public float qpsAgachar = 60f;
        /// <summary>03/11/2026: quadros/s do "pop" depois de soltar o Espaço (q11 → q16, decola).</summary>
        public float qpsPop = 75f;
        /// <summary>03/11/2026: quadros/s do amortecer depois de pousar (q31 → q41); era 30.</summary>
        public float qpsPouso = 60f;
        /// <summary>03/11/2026: tempo segurando (s) para a carga cheia.</summary>
        public float tempoCargaMax = 0.45f;
        /// <summary>03/11/2026: altura do pulo (m) num toque rápido e com a carga cheia (o clipe aprovado pica a 0,305 m).</summary>
        public float alturaPuloMin = 0.20f, alturaPuloMax = 0.38f;
        /// <summary>03/11/2026: velocidade mínima (m/s) para pular — 0 = pula parado (encostado num muro, para sair).</summary>
        public float velMinPulo = 0f;
        /// <summary>03/11/2026: Espaço apertado sem poder pular (ainda na pose parada): vale por este tempo (s).</summary>
        public float bufferPulo = 0.25f;
        /// <summary>03/11/2026: mistura pedalar → clipe do pulo (s); o pedivela chega na horizontal neste tempo (pé no pedal).</summary>
        public float tempoEntradaPulo = 0.08f;

        // ---------------------------------------------------------------- manobras
        /// <summary>03/11/2026: Q/E/R/T apertado sem poder fazer a manobra (no ar, devagar): vale por este tempo (s).</summary>
        public float bufferManobra = 0.45f;
        /// <summary>03/11/2026: velocidade mínima (m/s) das manobras de uma vez (era 1,5).</summary>
        public float velMinManobra = 0.6f;

        // ---------------------------------------------------------------- batidas, meio-fio, preso
        /// <summary>03/11/2026: degrau/mureta/vaso até esta altura (m) a bike SOBE (não cai, não para).</summary>
        public float degrauSubirMax = 0.25f;
        /// <summary>03/11/2026: só é batida de verdade (pode derrubar) se a velocidade CONTRA a parede (m/s, componente normal)
        /// passar disto e o obstáculo for mais alto que <see cref="degrauSubirMax"/>.</summary>
        public float velQuedaFrontal = 7f;   // 26/11/2026 (T08): era 5,5. 7 m/s = 25 km/h contra o obstáculo; W anda a 4,5 e o Shift vai a 11
        /// <summary>12/11/2026 (t19): ângulo com a parede (°) acima do qual o toque é "de frente". Abaixo dele é raspão: a bike
        /// desliza ao longo da parede sem perder velocidade e nunca cai.</summary>
        public float anguloFrontal = 60f;
        /// <summary>03/11/2026: raspando de lado, fração da velocidade que fica numa batida 100% de frente (lateral fica 1).</summary>
        public float retemFrontal = 0.35f;
        /// <summary>03/11/2026: raspando de lado, a bike se alinha com a parede (°/s).</summary>
        public float alinharParede = 220f;
        /// <summary>03/11/2026: querendo andar e sem sair do lugar (&lt; 0,15 m/s) por este tempo (s) → desencalha.</summary>
        public float tempoPreso = 0.6f;

        static AjustesBike padrao;
        /// <summary>Os ajustes (lidos uma vez; o JSON opcional sobrescreve só os campos que tiver).</summary>
        public static AjustesBike Carregar()
        {
            if (padrao != null) return padrao;
            padrao = new AjustesBike();
            var ta = Resources.Load<TextAsset>("Bike/ajustes_bike");
            if (ta != null) { try { JsonUtility.FromJsonOverwrite(ta.text, padrao); } catch (System.Exception e) { Debug.LogWarning("ajustes_bike.json: " + e.Message); } }
            return padrao;
        }
    }
}
