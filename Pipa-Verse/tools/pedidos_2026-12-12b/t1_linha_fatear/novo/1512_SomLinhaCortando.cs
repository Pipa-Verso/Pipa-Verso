using UnityEngine;

namespace PipaVerse.Audio
{
    /// <summary>
    /// 11/11/2026 (tarefa 4): o "tec" da linha arrebentando, no MESMO passo do corte (<see cref="CombateLinha"/>), no ponto do
    /// cruzamento. Clipe: Resources/Sons/linha_cortando.wav = HIT_SHORT_04.wav do pacote grátis "Shapeforms Audio Free Sound
    /// Effects" (Asset Store, já no projeto). Números em <see cref="AjustesCorteLinha"/>. Não é MonoBehaviour: as fontes são
    /// criadas na primeira vez, em Play.
    /// </summary>
    public static class SomLinhaCortando
    {
        const int FONTES = 4;
        static AudioSource[] fontes;
        static int proxima;
        static AudioClip clip;
        static bool procurouClip;

        /// <summary>Quantos cortes pediram o som nesta sessão (também fora do Play: o teste em modo de edição conta por aqui).</summary>
        public static int Pedidos { get; private set; }
        /// <summary>Quantas vezes o som saiu de fato (Play, ouvinte perto, fora do intervalo mínimo).</summary>
        public static int Toques { get; private set; }
        /// <summary>Onde foi o último pedido (ponto do cruzamento) e se a pipa do jogador estava no corte.</summary>
        public static Vector3 UltimoPonto { get; private set; }
        public static bool UltimoComJogador { get; private set; }
        static float ultimoToque = -999f;

        /// <summary>Toca o estalo em <paramref name="ponto"/>; <paramref name="comJogador"/> = a pipa do jogador cortou ou foi cortada.</summary>
        public static void Tocar(Vector3 ponto, bool comJogador, AjustesCorteLinha aj = null)
        {
            Pedidos++;
            UltimoPonto = ponto; UltimoComJogador = comJogador;
            if (!Application.isPlaying) return;
            aj ??= AjustesCorteLinha.Atual;
            if (!comJogador && Time.time - ultimoToque < aj.somIntervaloMin) return;
            var ouvinte = Object.FindAnyObjectByType<AudioListener>();
            var ouvido = ouvinte != null ? ouvinte.transform.position : (Camera.main != null ? Camera.main.transform.position : ponto);
            if (!comJogador && (ponto - ouvido).sqrMagnitude > aj.somDistMax * aj.somDistMax) return;
            if (!procurouClip) { procurouClip = true; clip = Resources.Load<AudioClip>(aj.somArquivo); if (clip == null) Debug.LogWarning("[SomLinhaCortando] clipe não achado: Resources/" + aj.somArquivo); }
            if (clip == null) return;
            if (fontes == null || fontes[0] == null)
            {
                var go = new GameObject("SomLinhaCortando");
                Object.DontDestroyOnLoad(go);
                fontes = new AudioSource[FONTES];
                for (int i = 0; i < FONTES; i++)
                {
                    var f = new GameObject("fonte" + i).AddComponent<AudioSource>();
                    f.transform.SetParent(go.transform, false);
                    f.playOnAwake = false; f.loop = false; f.dopplerLevel = 0f;
                    f.rolloffMode = AudioRolloffMode.Logarithmic;
                    fontes[i] = f;
                }
            }
            var s = fontes[proxima]; proxima = (proxima + 1) % FONTES;
            s.transform.position = ponto;
            s.minDistance = aj.somDistMin; s.maxDistance = aj.somDistMax;
            s.spatialBlend = Mathf.Clamp01(comJogador ? aj.somEspacialJogador : aj.somEspacialNpc);
            s.pitch = Random.Range(aj.somTomMin, Mathf.Max(aj.somTomMin, aj.somTomMax));
            s.clip = clip; s.volume = Mathf.Clamp01(aj.somVolume);
            s.Play();
            ultimoToque = Time.time;
            Toques++;
        }
    }
}
