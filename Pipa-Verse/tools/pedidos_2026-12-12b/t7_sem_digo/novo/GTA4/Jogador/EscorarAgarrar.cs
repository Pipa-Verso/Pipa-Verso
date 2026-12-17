using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // JOG-05 — Escorar-se e agarrar antes do impacto. Origem: GTA IV taskParams.txt NMBrace: distância para escorar 0.65 m,
    // absorção do braço 0.15 s, PREVISÃO DO ALVO 0.45 s, rigidez da perna 12.0 (fraco 11.0), segura 0.5–1.75 s
    // (fraco 0.3–1.05 s), alcance para agarrar 2.0 m. GrabHelper: força 600, distância 4.4, ângulo de alcance 2.8 rad
    // (um lado 1.4 rad ≈ 80°).
    public class EscorarAgarrar : MonoBehaviour
    {
        [Header("NMBrace")]
        public float distanciaEscorar = 0.65f;
        public float absorcaoBraco = 0.15f;
        [Tooltip("Previsão: reage se o impacto vai acontecer em menos disto (s).")] public float previsao = 0.45f;
        public float rigidezPerna = 12f;
        public Vector2 segurar = new Vector2(0.5f, 1.75f);
        public float alcanceAgarrar = 2f;
        public bool fraco = false;   // idoso/criança: rigidez 11, segura 0.3–1.05
        [Header("Detecção")]
        [Tooltip("Raio de busca de veículos (m).")] public float raioBusca = 12f;
        [Tooltip("Camadas dos veículos (carros, bikes).")] public LayerMask veiculos = ~0;
        [Tooltip("Velocidade mínima do veículo (m/s).")] public float velocidadeMinima = 1.5f;
        [Tooltip("Passo para trás ao escorar (m).")] public float passoTras = 0.3f;

        public bool Escorando => Time.time < escorarAte;
        /// <summary>Ponto onde as mãos vão (capô) — alvo de IK das mãos, só enquanto Escorando.</summary>
        public Vector3 PontoMaos { get; private set; }
        public event Action<Rigidbody> AoEscorar;

        float escorarAte, proximaBusca; readonly Collider[] buf = new Collider[16];
        CharacterController cc; float passoRestante; Vector3 dirPasso;

        void Awake() { cc = GetComponent<CharacterController>(); }

        void Update()
        {
            if (passoRestante > 0f)
            {
                float d = Mathf.Min(passoRestante, Time.deltaTime * passoTras / 0.3f);
                passoRestante -= d;
                if (cc != null && cc.enabled) cc.Move(dirPasso * d + Vector3.down * 0.05f); else transform.position += dirPasso * d;
            }
            if (Escorando || Time.time < proximaBusca) return;
            proximaBusca = Time.time + 0.1f;
            int n = Physics.OverlapSphereNonAlloc(transform.position, raioBusca, buf, veiculos, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = buf[i].attachedRigidbody;
                if (rb == null || rb.isKinematic || rb.transform.IsChildOf(transform)) continue;
                var v = rb.linearVelocity; if (v.sqrMagnitude < velocidadeMinima * velocidadeMinima) continue;
                if (TempoImpacto(buf[i], v, out float t, out Vector3 ponto) && t <= previsao)
                {
                    var seg = fraco ? new Vector2(0.3f, 1.05f) : segurar;
                    escorarAte = Time.time + absorcaoBraco + UnityEngine.Random.Range(seg.x, seg.y);
                    PontoMaos = ponto;
                    dirPasso = v; dirPasso.y = 0f; dirPasso.Normalize(); passoRestante = passoTras;
                    AoEscorar?.Invoke(rb);
                    EventosUrbanos.Anunciar(TipoEvento.QuaseAtropelado, transform.position, rb.gameObject, gameObject);
                    return;
                }
            }
        }

        // aproximação mais próxima entre o pedestre (parado) e o ponto mais perto do veículo andando em linha reta
        bool TempoImpacto(Collider c, Vector3 vel, out float t, out Vector3 ponto)
        {
            var p = transform.position + Vector3.up * 1f;
            ponto = PipaVerse.Tri.PontoMaisPerto(c, p);
            var rel = p - ponto; float vv = vel.sqrMagnitude;
            t = Vector3.Dot(rel, vel) / vv;
            if (t < 0f) return false;                                     // já passou / se afastando
            var futuro = ponto + vel * t;
            float erro = Vector3.Distance(futuro, p);
            return erro <= distanciaEscorar + 0.35f && Vector3.Distance(ponto, p) <= alcanceAgarrar + vel.magnitude * previsao;
        }

        /// <summary>
        /// JOG-05 (b) — Escolhe o próximo apoio da mão na escalada: o mais perto dentro de ±anguloLado (GrabHelper 1.4 rad)
        /// em volta da direção desejada e até 'alcance' (GrabHelper 4.4; padrão do Pipa 2.0 = alcance de agarrar do NMBrace).
        /// </summary>
        public static int EscolherApoio(Vector3 ombro, Vector3 direcaoDesejada, IList<Vector3> apoios, float anguloLado = 1.4f, float alcance = 2f)
        {
            int melhor = -1; float md = float.MaxValue; float cosMax = Mathf.Cos(anguloLado);
            var dd = direcaoDesejada.normalized;
            for (int i = 0; i < apoios.Count; i++)
            {
                var d = apoios[i] - ombro; float dist = d.magnitude;
                if (dist > alcance || dist < 0.05f) continue;
                if (Vector3.Dot(d / dist, dd) < cosMax) continue;
                if (dist < md) { md = dist; melhor = i; }
            }
            return melhor;
        }
    }
}
