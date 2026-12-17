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

        float tempo;

        public void Update(float dt) => tempo += dt;

        public Vector3 Amostra(Vector3 pos)
        {
            float t = tempo;
            // x do Three.js = −x da Unity (só muda a fase da rajada)
            float px = -pos.x;
            float heightFactor = 0.7f + 0.3f * Mathf.Min(1f, Mathf.Max(0f, pos.y) / 20f);
            float r = rajadas;
            float gust = 1f + r * (0.6f * Mathf.Sin(t * 0.7f + px * 0.02f) + 0.4f * Mathf.Sin(t * 1.9f + pos.z * 0.03f));
            float angle = direcao * Mathf.Deg2Rad + r * 0.5f * Mathf.Sin(t * 0.37f + pos.y * 0.05f);
            float s = velocidade * heightFactor * gust;
            // Three: (sin a, 0, −cos a) → Unity espelha X
            var v = new Vector3(-Mathf.Sin(angle) * s, 0f, -Mathf.Cos(angle) * s);
            v.y = r * velocidade * 0.15f * Mathf.Sin(t * 1.3f + px * 0.05f);
            return v;
        }

        /// <summary>Direção horizontal base (sem rajadas), normalizada.</summary>
        public Vector3 DirecaoBase()
        {
            float a = direcao * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Sin(a), 0f, -Mathf.Cos(a));
        }

        // ------------------------------------------------------------ 01/12/2026 (bug 12): vento miúdo e tremor das caudas
        // Eduardo (vídeo): as rabiolas das pipas do céu ficavam penduradas retas, duras, sem reagir ao vento. A Amostra acima só muda
        // em 30–300 m e 3–17 s: ao longo de uma rabiola de 6 m o vento era o mesmo e a cauda (arrasto forte) assentava numa linha
        // parada — vista de quem empina (contra o vento, a cauda indo para longe) virava um risco vertical embaixo da pipa. Duas coisas
        // do ar de verdade que faltavam, usadas pelas caudas (Rabiola, CaudaFisica, RabiolaFitas):
        //  1) Turbulencia: vento miúdo, ±TurbulenciaFracao do vento, em manchas de ~7 m, mudando ~1 vez por segundo;
        //  2) Tremor: a fita/rabiola na esteira bate de um lado para o outro numa onda que corre da pipa para a ponta (ω rad/s,
        //     κ rad/m: ~6 m de onda a ~7 m/s, perto da velocidade de onda da própria cauda esticada, senão só a ponta mexe), mais
        //     forte para a ponta (√(s/L)) e com mais vento — o "rabo de cobra" da rabiola de verdade.
        //  Simulação fora do jogo (a mesma corrente da Rabiola, 22 pontos × 0,3 m, arrasto 6, vento 6,5 m/s): sem o tremor ela assenta 14°
        //  abaixo do horizonte e não mexe nada de lado (0,00 m); com ele, meio ±0,2 m e ponta ±0,9 m (vento 3: ±0,13/±0,5; vento 9:
        //  ±0,2/±1,1), igual a 1/60 e 1/30 s por passo. Caudas de modelo (arrasto 5, vento 6,5): fita de 0,5 m ±0,13, cauda de 1,4 m
        //  ±0,38, de 2,75 m ±0,8 m na ponta.
        /// <summary>Turbulência miúda: fração (±) do vento local.</summary>
        public static float TurbulenciaFracao = 0.2f;
        /// <summary>Escala das manchas da turbulência (1/m) e quão rápido ela muda (1/s).</summary>
        const float TURB_ESPACO = 0.15f, TURB_TEMPO = 0.9f;
        /// <summary>Tremor da cauda: força lateral (m/s² por m/s de vento relativo, na ponta de uma cauda de TREMOR_L_REF m ou mais),
        /// fração vertical, frequência (rad/s) e número de onda (rad/m).</summary>
        public static float TremorK = 5f, TremorVertical = 0.35f, TremorOmega = 7f, TremorKappa = 1f;
        /// <summary>Cauda mais curta que isto (m) treme proporcionalmente menos (fita curta bate curto), até TREMOR_MIN.</summary>
        const float TREMOR_L_REF = 3f, TREMOR_MIN = 0.2f;

        /// <summary>
        /// Vento miúdo (m/s) a somar ao <paramref name="w"/> = <see cref="Amostra"/>(<paramref name="pos"/>): até ±TurbulenciaFracao do
        /// vento horizontal em cada eixo (metade na vertical), em manchas de ~7 m que mudam ~1 vez por segundo (ruído de Perlin).
        /// </summary>
        public Vector3 Turbulencia(Vector3 pos, Vector3 w)
        {
            float s = TurbulenciaFracao * 2f * Mathf.Sqrt(w.x * w.x + w.z * w.z);   // ruído −0,5..0,5 × 2 = −1..1
            if (s <= 1e-4f) return Vector3.zero;
            float t = Mathf.Repeat(tempo * TURB_TEMPO, 4096f);   // o ruído perde precisão com números grandes
            float x = Mathf.Repeat(pos.x * TURB_ESPACO, 4096f), y = pos.y * TURB_ESPACO, z = Mathf.Repeat(pos.z * TURB_ESPACO, 4096f);
            float a = Mathf.PerlinNoise(x + t, z - t * 0.7f) - 0.5f;
            float b = Mathf.PerlinNoise(z + 31.7f + t * 1.2f, y + t * 0.8f) - 0.5f;
            float c = Mathf.PerlinNoise(y + 57.3f - t * 0.9f, x + 13.1f + t) - 0.5f;
            return new Vector3(a, c * 0.5f, b) * s;
        }

        /// <summary>
        /// Aceleração (m/s²) de tremor do ponto a <paramref name="s"/> m da pipa numa cauda de <paramref name="L"/> m, com o ar passando
        /// por ele a <paramref name="rel"/> (vento − velocidade do ponto), no tempo <paramref name="t"/> (s) e com a fase própria da
        /// cauda <paramref name="fase"/> (rad). Lateral = horizontal perpendicular ao ar relativo, cruz(rel, cima) = (−rel.z, 0, rel.x),
        /// que já tem o tamanho do vento relativo horizontal: a força cresce com o vento e vai de zero na raiz até inteira na ponta.
        /// </summary>
        public static Vector3 Tremor(Vector3 rel, float s, float L, float t, float fase)
        {
            if (L <= 1e-3f || s <= 0f) return Vector3.zero;
            float env = Mathf.Sqrt(Mathf.Min(1f, s / L)) * Mathf.Clamp(L / TREMOR_L_REF, TREMOR_MIN, 1f) * TremorK;
            float lat = Mathf.Sin(TremorOmega * t - TremorKappa * s + fase) * env;
            float ver = Mathf.Sin(TremorOmega * 0.83f * t - TremorKappa * 0.7f * s + fase * 1.37f + 1.3f) * env * TremorVertical
                        * Mathf.Sqrt(rel.x * rel.x + rel.z * rel.z);
            return new Vector3(-rel.z * lat, ver, rel.x * lat);
        }

        /// <summary>Fase própria de uma cauda nova (rad): ângulo de ouro por cauda criada (sem Random: vale em qualquer construtor).</summary>
        public static float FaseNovaCauda() { faseContador++; return Mathf.Repeat(faseContador * 2.3999632f, Mathf.PI * 2f); }
        static int faseContador;
    }
}
