using UnityEngine;

namespace PipaVerse.Audio
{
    /// <summary>
    /// 07/12/2026 (Eduardo, reformulação do combate de pipa, item 17): sons do carretel e da puxada, gerados na hora (sem arquivo,
    /// nada pago): o "fiu" da linha correndo na mão a cada puxão, o chiado do carretel girando ao recolher (cliques da linha
    /// enrolando, mais rápidos e agudos com a velocidade) e o "toc" do carretel batendo no chão. Não é MonoBehaviour: as fontes são
    /// criadas na primeira vez, em Play. Números em <see cref="AjustesCorteLinha"/> (somCarretel*).
    /// </summary>
    public static class SomCarretel
    {
        const int TAXA = 44100;
        static AudioClip clipPuxao, clipGiro, clipToque;
        static AudioSource fontePuxao, fonteGiro, fonteToque;
        static uint semente = 12345u;
        /// <summary>Puxões e toques no chão que tocaram nesta sessão (teste).</summary>
        public static int Puxoes { get; private set; }
        public static int Toques { get; private set; }
        /// <summary>Volume do giro agora (0 = parado; teste).</summary>
        public static float VolumeGiro => fonteGiro != null && fonteGiro.isPlaying ? fonteGiro.volume : 0f;

        static float Ruido() { semente = semente * 1664525u + 1013904223u; return (semente >> 8) / 8388608f - 1f; }

        static void Preparar()
        {
            if (fontePuxao != null) return;
            var go = new GameObject("SomCarretel");
            Object.DontDestroyOnLoad(go);
            fontePuxao = Fonte(go, "puxao"); fonteGiro = Fonte(go, "giro"); fonteToque = Fonte(go, "toque");
            fonteGiro.loop = true;
            // fiu: ruído filtrado (passa-banda que sobe de ~900 para ~2600 Hz) com envelope rápido, 0,14 s
            int n = (int)(TAXA * 0.14f); var d = new float[n]; float lp = 0f, bp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, f = Mathf.Lerp(900f, 2600f, t);
                float a = 2f * Mathf.Sin(Mathf.PI * f / TAXA);
                float x = Ruido(); lp += a * bp; float hp = x - lp - 0.6f * bp; bp += a * hp;
                d[i] = bp * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 6f)) * Mathf.Exp(-t * 3.5f) * 0.5f;
            }
            clipPuxao = AudioClip.Create("carretel_puxao", n, 1, TAXA, false); clipPuxao.SetData(d, 0);
            // giro: 1 s em laço com 24 cliques curtos (a linha passando na borda) sobre um chiado baixo
            n = TAXA; d = new float[n]; lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = Ruido(); lp += 0.08f * (x - lp);
                float fase = (i * 24f / n) % 1f;
                float clique = fase < 0.06f ? Mathf.Sin(fase / 0.06f * Mathf.PI) * Ruido() : 0f;
                d[i] = lp * 0.25f + clique * 0.35f;
            }
            clipGiro = AudioClip.Create("carretel_giro", n, 1, TAXA, false); clipGiro.SetData(d, 0);
            // toc: seno grave com queda rápida + ataque de ruído, 0,12 s
            n = (int)(TAXA * 0.12f); d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)TAXA;
                d[i] = (Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.7f + Ruido() * Mathf.Exp(-t * 120f) * 0.4f) * Mathf.Exp(-t * 38f);
            }
            clipToque = AudioClip.Create("carretel_toque", n, 1, TAXA, false); clipToque.SetData(d, 0);
        }

        static AudioSource Fonte(GameObject pai, string nome)
        {
            var f = new GameObject(nome).AddComponent<AudioSource>();
            f.transform.SetParent(pai.transform, false);
            f.playOnAwake = false; f.dopplerLevel = 0f; f.spatialBlend = 0.6f;
            f.rolloffMode = AudioRolloffMode.Logarithmic; f.minDistance = 1.5f; f.maxDistance = 30f;
            return f;
        }

        /// <summary>Um puxão da linha com a mão (em <paramref name="onde"/>, a mão).</summary>
        public static void Puxao(Vector3 onde)
        {
            if (!Application.isPlaying) return;
            Preparar();
            var aj = AjustesCorteLinha.Atual;
            fontePuxao.transform.position = onde;
            fontePuxao.pitch = (Puxoes & 1) == 0 ? 0.96f : 1.06f;   // mão direita/esquerda
            fontePuxao.PlayOneShot(clipPuxao, Mathf.Clamp01(aj.somCarretelPuxao));
            Puxoes++;
        }

        /// <summary>A cada quadro: o carretel girando a <paramref name="voltasPorSeg"/> (0 = parado) em <paramref name="onde"/>.</summary>
        public static void Giro(float voltasPorSeg, Vector3 onde)
        {
            if (!Application.isPlaying) return;
            if (voltasPorSeg <= 0.05f && (fonteGiro == null || !fonteGiro.isPlaying)) return;
            Preparar();
            var aj = AjustesCorteLinha.Atual;
            fonteGiro.transform.position = onde;
            float alvo = voltasPorSeg > 0.05f ? Mathf.Clamp01(aj.somCarretelGiro) : 0f;
            fonteGiro.volume = Mathf.MoveTowards(fonteGiro.volume, alvo, Time.deltaTime * 4f);
            fonteGiro.pitch = Mathf.Clamp(0.55f + 0.45f * voltasPorSeg, 0.5f, 2f);
            if (fonteGiro.volume > 0.001f && !fonteGiro.isPlaying) { fonteGiro.clip = clipGiro; fonteGiro.Play(); }
            else if (fonteGiro.volume <= 0.001f && fonteGiro.isPlaying) fonteGiro.Stop();
        }

        /// <summary>O carretel bateu no chão.</summary>
        public static void Toque(Vector3 onde, float forca)
        {
            if (!Application.isPlaying) return;
            Preparar();
            fonteToque.transform.position = onde;
            fonteToque.PlayOneShot(clipToque, Mathf.Clamp01(AjustesCorteLinha.Atual.somCarretelToque * Mathf.Clamp01(forca)));
            Toques++;
        }
    }
}
