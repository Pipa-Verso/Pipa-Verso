using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Empuxo de Arquimedes por pontos: o volume do corpo é dividido numa grade de células (2×2×2 por padrão);
    /// cada célula recebe ρ·g·V_célula·(fração submersa) para cima no seu centro, e arrasto proporcional à
    /// velocidade relativa do ponto. Assim uma caixa de madeira (600 kg/m³) afunda 60 % e balança, uma bola leve
    /// fica quase toda fora e uma pedra (2600 kg/m³) vai ao fundo. Ao atravessar a superfície gera respingo e ondas.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Flutuador : MonoBehaviour
    {
        [Tooltip("Volume do corpo (m³); ≤ 0 = calcula pelo colisor")] public float volume = -1f;
        [Tooltip("Células por eixo")] [Range(1, 4)] public int divisoes = 2;
        [Tooltip("Multiplica o arrasto do lago")] public float arrastoExtra = 1f;
        [Tooltip("Arrasto de giro dentro da água")] public float arrastoAngular = 1.5f;

        Rigidbody rb;
        Vector3[] pontos;            // centros das células (espaço local)
        float alturaCelula, volCelula;
        bool estavaNaAgua;
        float proxOnda;
        public float FracaoSubmersa { get; private set; }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            var col = GetComponent<Collider>();
            Bounds b = col is BoxCollider bx ? new Bounds(bx.center, bx.size)
                     : col is SphereCollider sp ? new Bounds(sp.center, Vector3.one * sp.radius * 2f)
                     : col is CapsuleCollider cp ? new Bounds(cp.center, new Vector3(cp.radius * 2, cp.height, cp.radius * 2))
                     : GetComponent<MeshFilter>() ? GetComponent<MeshFilter>().sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            var esc = transform.lossyScale;
            if (volume <= 0f)
            {
                float vb = b.size.x * b.size.y * b.size.z * Mathf.Abs(esc.x * esc.y * esc.z);
                volume = col is BoxCollider ? vb : col is SphereCollider ? vb * Mathf.PI / 6f : col is CapsuleCollider ? vb * 0.7f : vb * 0.6f;
            }
            int n = divisoes;
            pontos = new Vector3[n * n * n];
            int k = 0;
            for (int x = 0; x < n; x++) for (int y = 0; y < n; y++) for (int z = 0; z < n; z++)
                pontos[k++] = b.min + Vector3.Scale(b.size, new Vector3((x + 0.5f) / n, (y + 0.5f) / n, (z + 0.5f) / n));
            alturaCelula = b.size.y * Mathf.Abs(esc.y) / n;
            volCelula = volume / pontos.Length;
        }

        void FixedUpdate()
        {
            float g = -Physics.gravity.y;
            float sub = 0f; AguaLago agua = null; Vector3 pontoSup = transform.position;
            for (int i = 0; i < pontos.Length; i++)
            {
                Vector3 p = transform.TransformPoint(pontos[i]);
                var a = AguaLago.Em(p);
                if (a == null) continue;
                float sup = a.AlturaEm(p);
                // fração da célula abaixo da superfície (célula vertical centrada em p)
                float f = Mathf.Clamp01((sup - p.y) / alturaCelula + 0.5f);
                if (f <= 0f) continue;
                agua = a; pontoSup = p;
                sub += f;
                rb.AddForceAtPosition(Vector3.up * (a.densidade * g * volCelula * f), p, ForceMode.Force);
                Vector3 v = rb.GetPointVelocity(p);
                rb.AddForceAtPosition(-v * (a.arrasto * arrastoExtra * f * rb.mass / pontos.Length), p, ForceMode.Force);
            }
            FracaoSubmersa = sub / pontos.Length;
            bool naAgua = FracaoSubmersa > 0.02f;
            if (naAgua) rb.AddTorque(-rb.angularVelocity * (arrastoAngular * FracaoSubmersa * rb.mass), ForceMode.Force);

            if (agua != null)
            {
                float vy = rb.linearVelocity.y, vh = new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude;
                float raio = Mathf.Pow(volume, 1f / 3f) * 0.6f + 0.1f;
                if (naAgua && !estavaNaAgua && vy < -0.4f)
                {   // entrada: energia do impacto vira ondas e respingo
                    float e = Mathf.Clamp(-vy * Mathf.Sqrt(rb.mass) * 0.004f, 0.01f, 0.12f);
                    var pp = new Vector3(transform.position.x, agua.AlturaEm(transform.position), transform.position.z);
                    agua.Perturbar(pp, raio, e);
                    Respingo.Em(pp, Mathf.Clamp01(-vy / 6f) * Mathf.Clamp(rb.mass / 40f, 0.3f, 2f));
                }
                else if (naAgua && FracaoSubmersa < 0.98f && (vh > 0.25f || Mathf.Abs(vy) > 0.2f) && Time.time > proxOnda)
                {   // esteira e balanço: ondas pequenas enquanto se move cortando a superfície
                    agua.Perturbar(transform.position, raio, Mathf.Clamp((vh + Mathf.Abs(vy)) * 0.006f, 0.001f, 0.02f));
                    proxOnda = Time.time + 0.08f;
                }
            }
            estavaNaAgua = naAgua;
        }
    }
}
