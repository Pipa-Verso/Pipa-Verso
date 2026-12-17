using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Rodas dos veículos (05/10/2026, animação aprovada pelo Eduardo no Blender: tools/carros/animar.py).
    /// Mesma conta da prévia, feita ao vivo a partir do movimento real do veículo — vale para qualquer rota e velocidade:
    ///  • giro: cada roda gira a distância que o SEU centro andou no sentido em que ela aponta, dividida pelo raio dela
    ///    (na curva a roda de fora gira mais que a de dentro; em ré gira para trás);
    ///  • esterço: Ackermann a partir da curvatura do trajeto (guinada / distância), com entre-eixos e bitola medidos
    ///    das próprias rodas — a roda de dentro vira mais.
    /// Não move o veículo: quem move é o TrafegoCidade (ou qualquer outro script).
    /// </summary>
    public class VeiculoRodas : MonoBehaviour
    {
        [System.Serializable]
        public class Roda
        {
            public Transform roda;           // gira no próprio eixo (eixo lateral do veículo)
            public Transform pivo;           // só nas dianteiras: esterço em torno da vertical
            public float raio = 0.3f;
            [HideInInspector] public Quaternion baseRoda, basePivo;
            [HideInInspector] public Vector3 eixoGiroLocal, eixoEstercoLocal, ultimaPos;
            [HideInInspector] public float giro, esterco;
            [HideInInspector] public bool esquerda;
        }

        public Roda[] rodas;
        [Tooltip("Esterço máximo (graus) — volante no batente")] public float estercoMax = 35f;
        [Tooltip("Suavização do esterço (s)")] public float suavizarEsterco = 0.15f;

        float entreEixos, bitola, delta;      // delta = esterço do eixo (rad, + = direita)
        float rumoAnt; Vector3 posAnt; bool iniciado;

        void Start() { Iniciar(); }

        public void Iniciar()
        {
            if (rodas == null || rodas.Length == 0) return;
            float zD = 0, zT = 0; int nD = 0, nT = 0; float xmin = float.MaxValue, xmax = float.MinValue;
            foreach (var r in rodas)
            {
                if (r.roda == null) continue;
                r.baseRoda = r.roda.localRotation;
                r.eixoGiroLocal = Quaternion.Inverse(r.roda.rotation) * transform.right;   // eixo lateral, no espaço da roda
                if (r.pivo != null) { r.basePivo = r.pivo.localRotation; r.eixoEstercoLocal = Quaternion.Inverse(r.pivo.rotation) * transform.up; }
                var l = transform.InverseTransformPoint(r.roda.position);
                r.esquerda = l.x < 0f; r.ultimaPos = r.roda.position; r.giro = 0f;
                if (r.pivo != null) { zD += l.z; nD++; xmin = Mathf.Min(xmin, l.x); xmax = Mathf.Max(xmax, l.x); } else { zT += l.z; nT++; }
            }
            entreEixos = (nD > 0 && nT > 0) ? Mathf.Abs(zD / nD - zT / nT) : 2.5f;
            bitola = nD > 1 ? xmax - xmin : 1.4f;
            posAnt = transform.position; rumoAnt = transform.eulerAngles.y; iniciado = true;
        }

        void LateUpdate()
        {
            if (!iniciado) Iniciar();
            if (!iniciado) return;
            // curvatura do trajeto: guinada (rad) / distância andada no plano
            var d = transform.position - posAnt; d.y = 0f;
            float s = Vector3.Dot(d, transform.forward);
            float guinada = Mathf.DeltaAngle(rumoAnt, transform.eulerAngles.y) * Mathf.Deg2Rad;
            posAnt = transform.position; rumoAnt = transform.eulerAngles.y;
            float alvo = delta;
            if (Mathf.Abs(s) > 0.002f) alvo = Mathf.Atan(entreEixos * guinada / s);       // bicicleta: tan(δ) = L·κ
            else if (d.sqrMagnitude < 1e-8f) alvo = delta;                                // parado: mantém o volante
            alvo = Mathf.Clamp(alvo, -estercoMax * Mathf.Deg2Rad, estercoMax * Mathf.Deg2Rad);
            delta = Mathf.Lerp(delta, alvo, 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, suavizarEsterco)));
            // 12/10 (desempenho): a mais de 120 m da câmera as rodas são pontinhos; não gira/esterça (o trajeto acima continua medido)
            if ((transform.position - TrafegoCidade.Olho).sqrMagnitude > 120f * 120f && TrafegoCidade.Olho != Vector3.zero) return;

            foreach (var r in rodas)
            {
                if (r.roda == null) continue;
                if (r.pivo != null)
                {
                    // Ackermann: raio da curva no eixo traseiro R = L / tan δ; roda de dentro usa R - B/2, de fora R + B/2
                    float dl = delta;
                    if (Mathf.Abs(delta) > 1e-4f)
                    {
                        float R = entreEixos / Mathf.Tan(Mathf.Abs(delta));
                        bool dentro = (delta > 0f) != r.esquerda;                          // curva à direita: a direita é a de dentro
                        dl = Mathf.Sign(delta) * Mathf.Atan(entreEixos / (dentro ? R - bitola / 2f : R + bitola / 2f));
                    }
                    r.pivo.localRotation = r.basePivo * Quaternion.AngleAxis(dl * Mathf.Rad2Deg, r.eixoEstercoLocal);
                    r.esterco = dl;
                }
                // giro: distância do centro da roda no sentido para onde ela aponta / raio
                var p = r.roda.position; var dr = p - r.ultimaPos; r.ultimaPos = p;
                var frente = Quaternion.AngleAxis(r.esterco * Mathf.Rad2Deg, transform.up) * transform.forward;
                float andou = Vector3.Dot(dr, frente);
                if (dr.sqrMagnitude > 25f) andou = 0f;                                     // teleporte (reaparecer): não gira
                r.giro += andou / Mathf.Max(0.05f, r.raio) * Mathf.Rad2Deg;
                r.giro = Mathf.Repeat(r.giro, 360f);
                r.roda.localRotation = r.baseRoda * Quaternion.AngleAxis(r.giro, r.eixoGiroLocal);
            }
        }
    }
}
