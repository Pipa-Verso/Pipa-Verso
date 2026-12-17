using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Personagem (CharacterController) dentro do lago: anda mais devagar conforme a água sobe na perna
    /// (arrasto ∝ área molhada), deixa esteira de ondas proporcional à velocidade, espirra ao entrar e ao pular na
    /// água. Funciona com o Jogador (ajusta andar/correr e devolve os valores ao sair) e com qualquer outro
    /// personagem (expõe <see cref="FatorVelocidade"/> para o script de movimento usar).
    /// </summary>
    public class InteracaoAgua : MonoBehaviour
    {
        [Tooltip("Altura do personagem (m)")] public float altura = 1.84f;
        [Tooltip("Velocidade relativa com a água na cintura")] [Range(0.1f, 1f)] public float fatorNaCintura = 0.45f;
        [Tooltip("Raio da esteira (m)")] public float raioEsteira = 0.45f;

        /// <summary>Multiplicador de velocidade atual (1 = fora da água).</summary>
        public float FatorVelocidade { get; private set; } = 1f;
        /// <summary>Lâmina de água sobre os pés (m); 0 fora da água.</summary>
        public float Profundidade { get; private set; }
        public bool NaAgua => Profundidade > 0.03f;

        Jogador jogador;
        float andarBase, correrBase;
        Vector3 posAnt;
        float vyAnt, proxEsteira;
        bool estavaNaAgua;

        void Awake()
        {
            jogador = GetComponent<Jogador>();
            if (jogador != null) { andarBase = jogador.andar; correrBase = jogador.correr; }
            posAnt = transform.position;
        }

        void OnDisable() { Restaurar(); }

        void Restaurar()
        {
            if (jogador != null) { jogador.andar = andarBase; jogador.correr = correrBase; }
            FatorVelocidade = 1f;
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 pes = transform.position;
            Vector3 vel = (pes - posAnt) / dt; posAnt = pes;
            var agua = AguaLago.Em(pes);
            Profundidade = agua != null ? Mathf.Max(0f, agua.AlturaEm(pes) - pes.y) : 0f;

            if (!NaAgua)
            {
                if (estavaNaAgua) Restaurar();
                estavaNaAgua = false; vyAnt = vel.y; return;
            }
            // arrasto da água cresce com a área molhada: até a cintura (≈ 0,55·altura) cai para fatorNaCintura
            float t = Mathf.Clamp01(Profundidade / (0.55f * altura));
            FatorVelocidade = Mathf.Lerp(1f, fatorNaCintura, Mathf.Sqrt(t));
            if (jogador != null) { jogador.andar = andarBase * FatorVelocidade; jogador.correr = correrBase * FatorVelocidade; }

            float sup = agua.AlturaEm(pes);
            var ponto = new Vector3(pes.x, sup, pes.z);
            float vh = new Vector2(vel.x, vel.z).magnitude;
            if (!estavaNaAgua || vyAnt < -2.5f && vel.y > -0.5f)
            {   // entrou na água (ou caiu de um pulo): respingo pela velocidade de queda
                float queda = Mathf.Max(-vyAnt, vh * 0.5f, 0.5f);
                agua.Perturbar(ponto, 0.6f, Mathf.Clamp(queda * 0.025f, 0.02f, 0.15f));
                Respingo.Em(ponto, Mathf.Clamp01(queda / 5f) + 0.2f);
            }
            else if (vh > 0.2f && Time.time > proxEsteira)
            {   // esteira: perna empurra a água para os lados
                agua.Perturbar(ponto - new Vector3(vel.x, 0, vel.z) * 0.05f, raioEsteira, Mathf.Clamp(vh * 0.007f * Mathf.Sqrt(t + 0.1f), 0.002f, 0.03f));
                if (vh > 3f) Respingo.Em(ponto, 0.15f);
                proxEsteira = Time.time + 0.07f;
            }
            estavaNaAgua = true; vyAnt = vel.y;
        }
    }
}
