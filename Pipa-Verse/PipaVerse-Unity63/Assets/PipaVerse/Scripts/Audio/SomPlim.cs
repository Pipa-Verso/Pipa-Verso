using UnityEngine;

namespace PipaVerse.Audio
{
    /// <summary>
    /// 29/10/2026 (item 9, Eduardo: "ao cortar toca um som tipo plim"): o "plim" do corte de linha, SINTETIZADO por código (nenhum
    /// arquivo, nada pago). Sino de vidro curto: fundamental em 1760 Hz (Lá 6) com os parciais de barra livre (2,756× e 5,404×), ataque
    /// de 2 ms e decaimento exponencial (os agudos morrem antes), 0,7 s. Toca em 2D quando o corte é do jogador; em 3D (até 90 m)
    /// quando é entre a molecada perto dele. A mesma fórmula gera o .wav de conferência (tools/agentes_29-10/item09_corte_aparar/plim.py).
    /// </summary>
    public static class SomPlim
    {
        public const int TAXA = 44100;
        public const float DURACAO = 0.7f, F0 = 1760f;
        static AudioClip clip;
        static AudioSource fonte;

        /// <summary>Quantas vezes tocou nesta sessão e quando (Time.time) — para o teste no Play conferir.</summary>
        public static int Toques { get; private set; }
        public static float UltimoToque { get; private set; } = -1f;

        /// <summary>O clipe do "plim" (gerado na primeira vez).</summary>
        public static AudioClip Clip
        {
            get
            {
                if (clip != null) return clip;
                var a = Amostras();
                clip = AudioClip.Create("plim_corte", a.Length, 1, TAXA, false);
                clip.SetData(a, 0);
                return clip;
            }
        }

        /// <summary>As amostras (mono, −1..1, pico 0,8).</summary>
        public static float[] Amostras()
        {
            int n = Mathf.RoundToInt(DURACAO * TAXA);
            var s = new float[n];
            // parciais: (múltiplo da fundamental, amplitude, constante de tempo do decaimento em s)
            float[] mult = { 1f, 2.756f, 5.404f, 2f };
            float[] amp = { 1f, 0.42f, 0.16f, 0.12f };
            float[] tau = { 0.17f, 0.075f, 0.035f, 0.11f };
            float pico = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)TAXA;
                float ataque = Mathf.Clamp01(t / 0.002f);
                // fim suave nos últimos 40 ms (sem estalo)
                float fim = Mathf.Clamp01((DURACAO - t) / 0.04f);
                float v = 0f;
                for (int k = 0; k < mult.Length; k++)
                    v += amp[k] * Mathf.Exp(-t / tau[k]) * Mathf.Sin(2f * Mathf.PI * F0 * mult[k] * t);
                v *= ataque * fim;
                s[i] = v;
                pico = Mathf.Max(pico, Mathf.Abs(v));
            }
            if (pico > 1e-6f) for (int i = 0; i < n; i++) s[i] *= 0.8f / pico;
            return s;
        }

        /// <summary>Toca o "plim": sem <paramref name="onde"/> = no ouvido (2D); com posição = no mundo, ouvido até 90 m.</summary>
        public static void Tocar(Vector3? onde = null, float volume = 0.6f)
        {
            if (!Application.isPlaying) return;
            if (fonte == null)
            {
                var go = new GameObject("SomPlim");
                Object.DontDestroyOnLoad(go);
                fonte = go.AddComponent<AudioSource>();
                fonte.playOnAwake = false;
                fonte.dopplerLevel = 0f;
                fonte.rolloffMode = AudioRolloffMode.Logarithmic;
                fonte.minDistance = 8f;
                fonte.maxDistance = 90f;
            }
            if (onde.HasValue) { fonte.transform.position = onde.Value; fonte.spatialBlend = 1f; }
            else fonte.spatialBlend = 0f;
            fonte.pitch = Random.Range(0.98f, 1.03f);
            fonte.PlayOneShot(Clip, volume);
            Toques++;
            UltimoToque = Time.time;
        }
    }
}
