using UnityEngine;

namespace PipaVerse
{
    /// <summary>Vento global: direção base, aumento com a altura e rajadas suaves (Wind.ts).</summary>
    public class Vento
    {
        /// <summary>m/s a 20 m de altura</summary>
        public float velocidade = 7f;
        /// <summary>graus; 0 = soprando para o norte (−Z), 90 = para o leste</summary>
        public float direcao = 20f;
        /// <summary>0 = constante, 0,6 = bem instável</summary>
        public float rajadas = 0.25f;
        /// <summary>19/10/2026 (chuva, etapa 5): multiplica a velocidade (chuva, tempestade e trancos). 1 = sem chuva. Quem escreve é o Jogo (JogoPipaChuva).</summary>
        public float multChuva = 1f;
        /// <summary>19/10/2026 (chuva, etapa 5): somado às rajadas (vento mais instável na chuva). 0 = sem chuva.</summary>
        public float rajadasChuva = 0f;

        float tempo;

        public void Update(float dt) => tempo += dt;

        public Vector3 Amostra(Vector3 pos)
        {
            float t = tempo;
            // x do Three.js = −x da Unity (só muda a fase da rajada)
            float px = -pos.x;
            float heightFactor = 0.7f + 0.3f * Mathf.Min(1f, Mathf.Max(0f, pos.y) / 20f);
            float r = rajadas + rajadasChuva;   // chuva: mais rajado (etapa 5)
            float gust = 1f + r * (0.6f * Mathf.Sin(t * 0.7f + px * 0.02f) + 0.4f * Mathf.Sin(t * 1.9f + pos.z * 0.03f));
            float angle = direcao * Mathf.Deg2Rad + r * 0.5f * Mathf.Sin(t * 0.37f + pos.y * 0.05f);
            float s = velocidade * multChuva * heightFactor * gust;
            // Three: (sin a, 0, −cos a) → Unity espelha X
            var v = new Vector3(-Mathf.Sin(angle) * s, 0f, -Mathf.Cos(angle) * s);
            v.y = r * velocidade * multChuva * 0.15f * Mathf.Sin(t * 1.3f + px * 0.05f);
            return v;
        }

        /// <summary>Direção horizontal base (sem rajadas), normalizada.</summary>
        public Vector3 DirecaoBase()
        {
            float a = direcao * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Sin(a), 0f, -Mathf.Cos(a));
        }
    }
}
