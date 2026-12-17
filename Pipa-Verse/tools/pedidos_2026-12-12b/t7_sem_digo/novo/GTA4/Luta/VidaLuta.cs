using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Vida, estamina e atributos de luta de uma pessoa.
    /// LUT-07: vida 100 (escala do IV: ~100 pontos úteis entre 200 e 100). LUT-20: multAtaque/multDefesa/coragem.
    /// LUT-21: abaixo de 30% fica "grogue" (Dazed: vida 0–150 de 200 no backup). LUT-22: vida ≤ 0 = nocaute.
    /// Estamina é do Pipa Verse (o IV não tem): golpe gasta, bloqueio gasta, sem estamina bate mais devagar e não bloqueia.
    /// </summary>
    public class VidaLuta : MonoBehaviour
    {
        [Header("LUT-07 vida")]
        [SerializeField] float vidaMax = 100f;
        [SerializeField] float vida = 100f;
        [SerializeField] float recuperaPorS = 1f;          // fora de briga (s sem apanhar > 10)
        [Header("LUT-20 atributos (pedpersonality.dat)")]
        [Range(0.3f, 1.2f)] public float multAtaque = 1f;  // Attack 0,3–1,2 (idoso 0,3–0,4)
        [Range(0.4f, 3f)] public float multDefesa = 1f;    // Defend 0,4–3,0 (multiplica o dano RECEBIDO — inferido)
        [Range(1f, 5f)] public float coragem = 3f;         // Bravery 1–5
        [Range(1f, 5f)] public float agilidade = 3f;       // Agility 1–5
        [Header("LUT-21 / LUT-13 limites")]
        [SerializeField] float limiteGrogue = 0.30f;       // < 30% = atordoado
        [SerializeField] float limiteMachucado = 0.70f;    // perdeu ≥30% = contra KO (regra dos 170)
        [Header("Estamina (Pipa Verse)")]
        [SerializeField] float estaminaMax = 100f;
        [SerializeField] float estamina = 100f;
        [SerializeField] float regeneraPorS = 20f;
        [SerializeField] float esperaRegenera = 0.8f;
        [SerializeField] float tempoNoChao = 6f;           // nocaute: s deitado antes de poder levantar (precisa de animação)

        float ultimoGasto = -99f, ultimoDano = -99f, nocauteEm = -99f;
        bool nocaute;

        public float Vida => vida; public float VidaMax => vidaMax; public float Vida01 => vidaMax > 0 ? vida / vidaMax : 0f;
        public float Estamina01 => estaminaMax > 0 ? estamina / estaminaMax : 0f;
        public bool Atordoado => !nocaute && Vida01 < limiteGrogue;
        public bool Machucado => Vida01 < limiteMachucado;
        public bool Nocauteado => nocaute;
        public bool SemEstamina => estamina < 5f;
        public float UltimoDano => ultimoDano;

        public event System.Action<float, GameObject> AoLevarDano;   // dano, quem bateu
        public event System.Action AoFicarGrogue;
        public event System.Action<GameObject> AoNocaute;
        public event System.Action AoLevantar;

        /// <summary>LUT-20: dano final = dano do golpe × multAtaque(atacante) × multDefesa(vítima). Devolve o dano aplicado.</summary>
        public static float DanoFinal(float danoGolpe, VidaLuta atacante, VidaLuta vitima)
            => danoGolpe * (atacante != null ? atacante.multAtaque : 1f) * (vitima != null ? vitima.multDefesa : 1f);

        public float LevarDano(float dano, GameObject deQuem)
        {
            if (nocaute || dano <= 0f) return 0f;
            bool eraGrogue = Atordoado;
            vida = Mathf.Max(0f, vida - dano); ultimoDano = Time.time;
            AoLevarDano?.Invoke(dano, deQuem);
            if (vida <= 0f) { Nocautear(deQuem); return dano; }
            if (!eraGrogue && Atordoado) AoFicarGrogue?.Invoke();
            return dano;
        }

        public void Nocautear(GameObject deQuem)
        {
            if (nocaute) return;
            nocaute = true; nocauteEm = Time.time;
            AoNocaute?.Invoke(deQuem);
        }

        public bool GastarEstamina(float quanto)
        {
            if (quanto <= 0f) return true;
            ultimoGasto = Time.time;
            bool tinha = estamina >= quanto * 0.5f;
            estamina = Mathf.Max(0f, estamina - quanto);
            return tinha;
        }

        /// <summary>Velocidade das animações pelo cansaço/atordoamento (LUT-21: grogue 30% mais lento).</summary>
        public float MultVelocidade => (Atordoado ? 0.7f : 1f) * (SemEstamina ? 0.8f : 1f);

        public void Curar(float quanto) { if (!nocaute) vida = Mathf.Min(vidaMax, vida + quanto); }

        public void Reviver(float fracao = 0.3f)
        {
            nocaute = false; vida = Mathf.Max(vida, vidaMax * fracao); estamina = estaminaMax * 0.5f;
            AoLevantar?.Invoke();
        }

        /// <summary>Pode levantar do nocaute (o getup precisa de animação; ReacaoNpc já tem reacao_levantar para NPC).</summary>
        public bool PodeLevantar => nocaute && Time.time - nocauteEm > tempoNoChao;

        void Update()
        {
            float dt = Time.deltaTime;
            if (Time.time - ultimoGasto > esperaRegenera) estamina = Mathf.Min(estaminaMax, estamina + regeneraPorS * dt);
            if (!nocaute && Time.time - ultimoDano > 10f) vida = Mathf.Min(vidaMax, vida + recuperaPorS * dt);
        }

        /// <summary>LUT-20: atributos a partir da ficha do VidaNpc (cor = coragem 0–1, ene = energia 0–1, pav = pavio 0–1).</summary>
        public void DaFicha(float cor, float ene, float pav)
        {
            coragem = Mathf.Lerp(1f, 5f, Mathf.Clamp01(cor));
            multAtaque = Mathf.Lerp(0.4f, 1.2f, Mathf.Clamp01(0.5f * ene + 0.5f * pav));
            multDefesa = Mathf.Lerp(2.5f, 0.8f, Mathf.Clamp01(ene));   // pouca energia (idoso) se machuca muito
            agilidade = Mathf.Lerp(1f, 5f, Mathf.Clamp01(ene));
        }
    }
}
