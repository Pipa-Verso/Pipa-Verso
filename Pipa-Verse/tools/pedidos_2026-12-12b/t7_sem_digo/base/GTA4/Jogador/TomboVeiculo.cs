using System;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // JOG-06 — Cair da BMX/skate em movimento (tombo e rolamento). Origem: GTA IV taskParams.txt NMJumpRollFromRoadVehicle:
    // multiplicador da velocidade 4.0 (força do NaturalMotion), velocidade máxima 40, impulso inicial para cima 3.0,
    // rigidez para aparar 12.0, COMEÇA A ROLAR APÓS 1 000 ms, rigidez do rolamento 10.0, força de rolar 0.6, assimetria 0.2,
    // empurrão das pernas 0.8, braços para frear −0.2, decaimento 3.0 s, redução de giro no eixo vertical 0.9 (90 %).
    // Regra contra o bug "pula e some": herda a velocidade com teto, corta 90 % do giro vertical, segura o corpo no chão
    // (raycast) e rejeita NaN/teleporte. A pose do tombo/rolamento é de clipe aprovado; aqui só a trajetória da raiz.
    public class TomboVeiculo : MonoBehaviour
    {
        public enum Fase { Nenhuma, Voando, Rolando, Parado }

        [Tooltip("Fração da velocidade do veículo herdada (1 = toda). O 4.0 do GTA é ganho de força do NM, não m/s.")] public float heranca = 1f;
        [Tooltip("Velocidade máxima (NM 40).")] public float velocidadeMax = 40f;
        [Tooltip("Impulso inicial para cima (NM 3.0, m/s).")] public float impulsoCima = 3f;
        [Tooltip("Rola depois de (NM 1000 ms).")] public float rolarApos = 1f;
        [Tooltip("Decaimento até parar (NM 3.0 s).")] public float decaimento = 3f;
        [Tooltip("Redução do giro vertical (NM 0.9 = corta 90 %).")] [Range(0, 1)] public float reducaoGiroVertical = 0.9f;
        [Tooltip("Força de rolar (NM 0.6) — fração da velocidade mantida ao começar a rolar.")] public float forcaRolar = 0.6f;
        [Tooltip("Assimetria (NM 0.2) — desvio lateral do rolamento.")] public float assimetria = 0.2f;
        [Tooltip("Gravidade usada (m/s²).")] public float gravidade = 22f;   // Jogador.cs usa 22

        public Fase Atual { get; private set; }
        public float T { get; private set; }
        /// <summary>Guinada (graus/s) depois do corte de 90 % — para o clipe girar o corpo, se precisar.</summary>
        public float GiroVertical { get; private set; }
        public Vector3 Velocidade => vel;
        public event Action<Fase> AoMudarFase;

        Vector3 vel; CharacterController cc; Vector3 ultimaBoa;

        void Awake() { cc = GetComponent<CharacterController>(); }

        /// <summary>Começa o tombo. velocidadeVeiculo em m/s (mundo); giroVeiculo = angularVelocity do veículo (rad/s).</summary>
        public void Iniciar(Vector3 velocidadeVeiculo, Vector3 giroVeiculo)
        {
            if (!Valido(velocidadeVeiculo)) velocidadeVeiculo = Vector3.zero;
            vel = Vector3.ClampMagnitude(velocidadeVeiculo * heranca, velocidadeMax);
            vel.y = Mathf.Max(vel.y, 0f) + impulsoCima;
            GiroVertical = giroVeiculo.y * Mathf.Rad2Deg * (1f - reducaoGiroVertical);   // tira o "pião"
            T = 0f; ultimaBoa = transform.position;
            Mudar(Fase.Voando);
        }

        static bool Valido(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.sqrMagnitude));

        void Update()
        {
            if (Atual == Fase.Nenhuma || Atual == Fase.Parado) return;
            float dt = Time.deltaTime; T += dt;
            bool noChao = cc != null ? cc.isGrounded : Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, 0.3f);
            if (Atual == Fase.Voando && (T >= rolarApos || (noChao && T > 0.15f)))
            {
                var h = new Vector3(vel.x, 0f, vel.z) * forcaRolar;
                var lado = Vector3.Cross(Vector3.up, h.normalized) * (h.magnitude * assimetria * (UnityEngine.Random.value < 0.5f ? -1f : 1f));
                vel = h + lado * 0.2f; T = 0f;
                Mudar(Fase.Rolando);
            }
            if (Atual == Fase.Rolando)
            {
                var h = new Vector3(vel.x, 0f, vel.z);
                h = Vector3.MoveTowards(h, Vector3.zero, h.magnitude / Mathf.Max(0.05f, decaimento - T + dt) * dt);
                vel = new Vector3(h.x, vel.y, h.z);
                GiroVertical = Mathf.MoveTowards(GiroVertical, 0f, Mathf.Abs(GiroVertical) * dt / Mathf.Max(0.05f, decaimento));
                if (T >= decaimento || h.sqrMagnitude < 0.01f) { vel = Vector3.zero; Mudar(Fase.Parado); return; }
            }
            vel.y = noChao && vel.y < 0f ? -1f : vel.y - gravidade * dt;
            var passo = vel * dt;
            if (!Valido(passo) || passo.magnitude > 5f) { transform.position = ultimaBoa; vel = Vector3.zero; Mudar(Fase.Parado); return; }   // nunca some
            if (cc != null && cc.enabled) cc.Move(passo); else transform.position += passo;
            if (Mathf.Abs(GiroVertical) > 0.01f) transform.Rotate(0f, GiroVertical * dt, 0f, Space.World);
            ultimaBoa = transform.position;
        }

        /// <summary>Volta ao controle normal (depois do clipe de levantar).</summary>
        public void Encerrar() => Mudar(Fase.Nenhuma);

        void Mudar(Fase f) { if (f == Atual) return; Atual = f; AoMudarFase?.Invoke(f); }
    }
}
