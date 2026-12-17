using System;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // JOG-04 — Queda de altura (agitar braços e pernas no ar). Origem: GTA IV taskParams.txt NMHFall: rigidez 12.0,
    // amortecimento 1.0, velocidade de corte 40 m/s, "aparar a queda" 0.3 s antes, braços para cima 0.1, pedalada com raio da
    // perna 0.30 m a 3.5 rad/s, abertura lateral das pernas 0.25 m, braços girando com período 1.75 s e amplitude 0.5,
    // força do controle 1.0 no jogador × 0.2 nos NPCs.
    // Este componente só DETECTA e expõe a fase + os parâmetros; o ciclo "pedalar no ar" e o "aparar" são animados à mão no
    // Blender (LEI). Enquanto o clipe não existir, nada muda no corpo.
    public class QuedaAltura : MonoBehaviour
    {
        public enum Fase { NoChao, Saltando, Agitando, Aparando }

        [Header("Detecção")]
        [Tooltip("Altura mínima até o chão para começar a agitar (m).")] public float alturaMinima = 3f;
        [Tooltip("Velocidade de queda mínima (m/s).")] public float velocidadeMinima = 4f;
        [Tooltip("Tempo antes do impacto para trocar para 'aparar' (NMHFall 0.3 s).")] public float tempoAparar = 0.3f;
        [Tooltip("Velocidade de corte (NMHFall 40 m/s).")] public float velocidadeCorte = 40f;
        [Header("Ciclo no ar (NMHFall) — para o clipe/IK")]
        public float raioPerna = 0.30f;
        public float velAngularPerna = 3.5f;        // rad/s ≈ 0,56 volta/s
        public float aberturaPernas = 0.25f;
        public float periodoBracos = 1.75f;
        public float amplitudeBracos = 0.5f;
        public float bracosParaCima = 0.1f;
        public float rigidez = 12f, amortecimento = 1f;
        [Tooltip("Força do controle: 1.0 jogador, 0.2 NPC.")] public float forcaControle = 1f;
        [Header("Clipes (vazios até o Eduardo aprovar no Blender)")]
        public string clipeAgitar = "";
        public string clipeAparar = "";
        [Tooltip("Camadas do chão.")] public LayerMask chao = ~0;

        public Fase Atual { get; private set; }
        /// <summary>Fase do ciclo de pernas (rad) e de braços (0–1) para quem anima.</summary>
        public float FasePernas { get; private set; }
        public float FaseBracos { get; private set; }
        public float TempoAteImpacto { get; private set; } = float.PositiveInfinity;
        public float VelocidadeQueda { get; private set; }
        public event Action<Fase> AoMudarFase;
        public event Action<float> AoPousar;                // velocidade de impacto (m/s)

        Vector3 posAnt; bool temAnt; PipaVerse.Jogador j; CharacterController cc;

        void Awake() { j = GetComponent<PipaVerse.Jogador>(); cc = GetComponent<CharacterController>(); }

        bool NoChao => j != null ? j.grounded : cc != null && cc.isGrounded;

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            var p = transform.position;
            if (!temAnt) { posAnt = p; temAnt = true; return; }
            float vy = (p.y - posAnt.y) / dt; posAnt = p;
            VelocidadeQueda = Mathf.Min(velocidadeCorte, Mathf.Max(0f, -vy));

            if (NoChao)
            {
                if (Atual == Fase.Agitando || Atual == Fase.Aparando) AoPousar?.Invoke(VelocidadeQueda);
                Mudar(Fase.NoChao); TempoAteImpacto = float.PositiveInfinity; return;
            }

            // altura até o chão e tempo até bater: h = v·t + g·t²/2
            float h = Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 200f, chao, QueryTriggerInteraction.Ignore) ? hit.distance - 0.5f : 200f;
            float g = -Physics.gravity.y, v = VelocidadeQueda;
            TempoAteImpacto = (-v + Mathf.Sqrt(v * v + 2f * g * Mathf.Max(0f, h))) / Mathf.Max(0.01f, g);

            if (Atual == Fase.NoChao) Mudar(Fase.Saltando);
            if (Atual == Fase.Saltando && h > alturaMinima && v > velocidadeMinima) Mudar(Fase.Agitando);
            if (Atual == Fase.Agitando && TempoAteImpacto <= tempoAparar) Mudar(Fase.Aparando);

            if (Atual == Fase.Agitando)
            {
                FasePernas = Mathf.Repeat(FasePernas + velAngularPerna * dt, Mathf.PI * 2f);
                FaseBracos = Mathf.Repeat(FaseBracos + dt / periodoBracos, 1f);
            }
        }

        void Mudar(Fase f) { if (f == Atual) return; Atual = f; AoMudarFase?.Invoke(f); }

        /// <summary>Ponto do pé no círculo da pedalada (local do quadril), para IK: lado −1 esquerdo, +1 direito.</summary>
        public Vector3 AlvoPe(int lado)
        {
            float a = FasePernas + (lado > 0 ? Mathf.PI : 0f);
            return new Vector3(aberturaPernas * lado, Mathf.Sin(a) * raioPerna, Mathf.Cos(a) * raioPerna);
        }
    }
}
