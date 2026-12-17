using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Chuva — ETAPA 2 (relâmpago e trovão). Só na tempestade (ClimaHorario.Atual = Tempestade): de tempos em tempos um raio
    /// a uma distância sorteada (250 m a 3,2 km). O clarão vem na hora — 2 ou 3 pulsos em ~0,4 s, mais forte quanto mais perto —
    /// e o trovão chega depois de distância ÷ 343 m/s, mais alto e mais seco perto, baixo e abafado longe (SonsCidade.Trovao).
    /// O clarão vai para ClimaHorario.Clarao (exposição, céu, ambiente), que aplica por cima sem estragar a base do ciclo.
    /// </summary>
    [DefaultExecutionOrder(835)]
    public class RelampagoClima : MonoBehaviour
    {
        const float SOM = 343f;
        float proximo = -1f;
        float tRaio = -1f, forca; int pulsos; float[] inicio = new float[3], dur = new float[3], amp = new float[3];

        static ConfigChuva Cfg => ChuvaClima.Config != null ? ChuvaClima.Config : ConfigChuva.Carregar();

        /// <summary>Raio agora (teste): distância em metros (negativo = sorteia).</summary>
        public static void Disparar(float distancia = -1f)
        {
            var r = FindFirstObjectByType<RelampagoClima>();
            if (r != null) r.Raio(distancia);
        }

        void Update()
        {
            var cfg = Cfg;
            bool tempestade = ClimaHorario.Atual == TipoClima.Tempestade && ClimaHorario.Chuva > 0.5f;
            if (!tempestade) proximo = -1f;
            else
            {
                if (proximo < 0f) proximo = Time.time + Random.Range(cfg.intervaloRelampago.x * 0.4f, cfg.intervaloRelampago.y * 0.6f);
                if (Time.time >= proximo) { Raio(-1f); proximo = Time.time + Random.Range(cfg.intervaloRelampago.x, cfg.intervaloRelampago.y); }
            }
            // clarão: soma dos pulsos (subida rápida, queda exponencial)
            float c = 0f;
            if (tRaio >= 0f)
            {
                float t = Time.time - tRaio;
                for (int i = 0; i < pulsos; i++)
                {
                    float u = t - inicio[i];
                    if (u < 0f || u > dur[i] * 4f) continue;
                    c = Mathf.Max(c, amp[i] * (u < 0.02f ? u / 0.02f : Mathf.Exp(-(u - 0.02f) / dur[i])));
                }
                if (t > 1.5f) tRaio = -1f;
            }
            ClimaHorario.Clarao = c * forca * cfg.clarao;
        }

        void Raio(float distancia)
        {
            var cfg = Cfg;
            float d = distancia > 0f ? distancia : Mathf.Lerp(cfg.distanciaRaio.x, cfg.distanciaRaio.y, Random.value * Random.value);   // mais longe que perto
            float perto = Mathf.InverseLerp(cfg.distanciaRaio.y, cfg.distanciaRaio.x, d);
            forca = Mathf.Lerp(0.25f, 1f, perto);
            tRaio = Time.time;
            pulsos = Random.value < 0.6f ? 2 : 3;
            float t0 = 0f;
            for (int i = 0; i < pulsos; i++)
            {
                inicio[i] = t0; dur[i] = Random.Range(0.04f, 0.09f); amp[i] = i == 0 ? 1f : Random.Range(0.45f, 0.9f);
                t0 += Random.Range(0.07f, 0.16f);
            }
            PipaVerse.Audio.SonsCidade.Trovao(d / SOM, perto);
            Debug.Log($"[Chuva] relâmpago a {d:0} m (trovão em {d / SOM:0.0} s)");
        }
    }
}
