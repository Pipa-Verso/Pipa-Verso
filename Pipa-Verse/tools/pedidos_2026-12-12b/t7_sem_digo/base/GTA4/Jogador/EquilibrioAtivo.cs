using System;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // JOG-03 — Equilíbrio ativo quando empurrado ("tropeça mas não cai"). Origem: GTA IV common\data\taskParams.txt (NMBalance).
    // Aqui só a LÓGICA (passos de recuperação na raiz, quando abrir os braços, quando desistir e cair, para onde virar);
    // a pose é de quem anima (clipes aprovados). Sem ragdoll solto.
    [Serializable]
    public class PerfilEquilibrio
    {
        public string nome = "padrao";
        [Tooltip("balanceStiffness (rigidez braços/pescoço): 9.0 / fraco 8.7.")] public float rigidez = 9f;
        [Tooltip("balanceHeadLookTimeout (rigidez da coluna): 10.0 / fraco 9.2.")] public float rigidezColuna = 10f;
        [Tooltip("balanceBodyTurnTimeout (amortecimento da coluna): 1.0 / fraco 0.9.")] public float amortecimentoColuna = 1f;
        [Tooltip("balanceAngVelMultiplier x y z: 4 1 4 / fraco 3.3 0.6 3.3.")] public Vector3 multVelAngular = new Vector3(4f, 1f, 4f);
        [Tooltip("balanceAngVelThreshold: 1.2 3.0 1.2.")] public Vector3 limiarVelAngular = new Vector3(1.2f, 3f, 1.2f);
        [Tooltip("balanceSomersaultAngle (rad): desiste e cai acima disto. 1.0 (~57°) / fraco 0.5 (~29°).")] public float anguloQueda = 1f;
        [Tooltip("Limiar do ângulo de queda (0.25).")] public float limiarAnguloQueda = 0.25f;
        [Tooltip("balanceStepClampScale (tamanho máx. do passo): 1.0 / fraco 0.4.")] public float escalaPasso = 1f;
        [Tooltip("balanceArmsOutOnPushTimeout (s) — abre os braços. 999 = 'bêbado' (passo aleatório).")] public float bracosAbertos = 1.1f;
        [Tooltip("balanceElbowAngleOnContact (rad): 1.9.")] public float anguloCotovelo = 1.9f;
        [Header("Para onde o corpo gira (probabilidades)")]
        public float pDesligar = 0.10f, pVelocidade = 0.30f, pCostas = 0.15f, pEsquerda = 0.125f, pDireita = 0.125f, pAlvo = 0.20f;

        public static PerfilEquilibrio Padrao() => new PerfilEquilibrio();
        public static PerfilEquilibrio Fraco() => new PerfilEquilibrio
        {
            nome = "fraco", rigidez = 8.7f, rigidezColuna = 9.2f, amortecimentoColuna = 0.9f, multVelAngular = new Vector3(3.3f, 0.6f, 3.3f),
            anguloQueda = 0.5f, escalaPasso = 0.4f
        };
        // AGGRESSIVE muda só o giro: 0.70 "virar para o alvo" (o resto dividido na mesma proporção)
        public static PerfilEquilibrio Agressivo() { var p = new PerfilEquilibrio { nome = "agressivo", pAlvo = 0.70f }; float k = 0.30f / 0.80f; p.pDesligar *= k; p.pVelocidade *= k; p.pCostas *= k; p.pEsquerda *= k; p.pDireita *= k; return p; }
        public static PerfilEquilibrio Bebado() => new PerfilEquilibrio { nome = "bebado", bracosAbertos = 999f };
    }

    public enum GiroEquilibrio { Nenhum, ParaVelocidade, DeCostas, Esquerda, Direita, ParaAlvo }

    public class EquilibrioAtivo : MonoBehaviour
    {
        public enum TipoPerfil { Padrao, Fraco, Agressivo, Bebado, Personalizado }
        public TipoPerfil tipo = TipoPerfil.Padrao;
        public PerfilEquilibrio personalizado = new PerfilEquilibrio();
        [Header("Conversão para o Pipa")]
        [Tooltip("Massa do corpo (kg).")] public float massa = 70f;
        [Tooltip("Inclinação (rad) por m/s de empurrão: 1 m/s ≈ 0,3 rad.")] public float radPorVelocidade = 0.3f;
        [Tooltip("Tamanho do passo de recuperação (m) com escalaPasso = 1.")] public float passoBase = 0.35f;
        [Tooltip("Duração de cada passo (s).")] public float duracaoPasso = 0.32f;
        [Tooltip("Máximo de passos (o estudo sugere 1–3).")] public int passosMax = 3;

        public PerfilEquilibrio Perfil => tipo switch
        {
            TipoPerfil.Fraco => PerfilEquilibrio.Fraco(), TipoPerfil.Agressivo => PerfilEquilibrio.Agressivo(),
            TipoPerfil.Bebado => PerfilEquilibrio.Bebado(), TipoPerfil.Personalizado => personalizado, _ => PerfilEquilibrio.Padrao()
        };

        // estado lido pela animação
        public bool Tropecando => passosRestantes > 0;
        public bool BracosAbertos => Time.time < bracosAte;
        public float Inclinacao { get; private set; }          // rad
        public GiroEquilibrio Giro { get; private set; }
        public Vector3 DirecaoTropeco { get; private set; }
        public event Action<Vector3> AoCair;                    // quem escuta troca para a queda (clipe aprovado)
        public event Action<int> AoPasso;                       // índice do passo (para som/pegada)

        int passosRestantes, passoIdx; float tPasso, tamPasso, bracosAte;
        CharacterController cc; PerfilEquilibrio perf;

        void Awake() { cc = GetComponent<CharacterController>(); }

        /// <summary>Empurrão (impulso N·s, direção do empurrão). Devolve true se caiu.</summary>
        public bool Empurrar(Vector3 impulso, Transform agressor = null)
        {
            perf = Perfil;
            var dir = impulso; dir.y = 0f; float mag = dir.magnitude;
            if (mag < 1e-3f) return false;
            dir /= mag;
            float dv = mag / Mathf.Max(1f, massa);
            Inclinacao = dv * radPorVelocidade * (9f / Mathf.Max(1f, perf.rigidez));     // corpo mais rígido inclina menos
            DirecaoTropeco = dir;
            if (Inclinacao > perf.anguloQueda)
            {
                passosRestantes = 0;
                AoCair?.Invoke(dir);
                EventosUrbanos.Anunciar(TipoEvento.Empurrado, transform.position, agressor != null ? agressor.gameObject : null, gameObject);
                return true;
            }
            int n = Mathf.Clamp(Mathf.CeilToInt(Inclinacao / 0.3f), 1, passosMax);
            bool bebado = perf.bracosAbertos >= 999f;
            tamPasso = passoBase * perf.escalaPasso * (bebado ? UnityEngine.Random.Range(0.4f, 1.4f) : 1f);
            passosRestantes = n; passoIdx = 0; tPasso = 0f;
            bracosAte = Time.time + (bebado ? 1.1f : perf.bracosAbertos);
            Giro = SortearGiro(perf);
            EventosUrbanos.Anunciar(TipoEvento.Empurrado, transform.position, agressor != null ? agressor.gameObject : null, gameObject);
            return false;
        }

        static GiroEquilibrio SortearGiro(PerfilEquilibrio p)
        {
            float r = UnityEngine.Random.value * (p.pDesligar + p.pVelocidade + p.pCostas + p.pEsquerda + p.pDireita + p.pAlvo);
            if ((r -= p.pDesligar) < 0f) return GiroEquilibrio.Nenhum;
            if ((r -= p.pVelocidade) < 0f) return GiroEquilibrio.ParaVelocidade;
            if ((r -= p.pCostas) < 0f) return GiroEquilibrio.DeCostas;
            if ((r -= p.pEsquerda) < 0f) return GiroEquilibrio.Esquerda;
            if ((r -= p.pDireita) < 0f) return GiroEquilibrio.Direita;
            return GiroEquilibrio.ParaAlvo;
        }

        void Update()
        {
            if (passosRestantes <= 0) { Inclinacao = Mathf.MoveTowards(Inclinacao, 0f, Time.deltaTime * 2f); return; }
            float dt = Time.deltaTime;
            tPasso += dt;
            // cada passo leva a raiz tamPasso na direção do empurrão, com velocidade em sino
            float v = tamPasso / duracaoPasso * Mathf.Sin(Mathf.Clamp01(tPasso / duracaoPasso) * Mathf.PI) * Mathf.PI * 0.5f;
            var d = DirecaoTropeco * v * dt;
            if (cc != null && cc.enabled) cc.Move(d + Vector3.down * 0.05f); else transform.position += d;
            if (tPasso >= duracaoPasso)
            {
                AoPasso?.Invoke(passoIdx++);
                tPasso = 0f; passosRestantes--;
                tamPasso *= 0.6f;                                   // cada passo menor que o anterior (recuperando)
                Inclinacao *= 0.5f;
            }
        }
    }
}
