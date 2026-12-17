using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Voz gravada do Digo (Resources/VozDigo): saudação (alterna entre as duas a
    /// cada início de jogo) e falas soltas quando o jogador está perto dele na praça.
    /// O som sai da cabeça do Digo (3D).
    /// 12/12/2026 (Eduardo: "não é pra ter tutorial nem missão nenhuma com ele"): as falas do tutorial e das missões
    /// (falas/<código>, chamando_tutorial) e os gritos do relô (corte_de_pipa, pipa_cortada) foram APAGADOS com elas.
    /// </summary>
    public class VozDigo : MonoBehaviour
    {
        const string ChaveSaudacao = "voz_digo_saudacao";
        /// <summary>Distância (m) do jogador ao Digo para as falas soltas.</summary>
        public float distanciaPerto = 8f;
        /// <summary>Intervalo (s) entre falas soltas, contado do fim da anterior.</summary>
        public Vector2 intervaloAleatorias = new Vector2(9f, 18f);

        AudioSource fonte;
        AudioClip[] saudacoes, aleatorias;
        int prioridadeAtual, ultimaAleatoria = -1;
        float esperaAleatoria = 4f, checarOuvinte;

        public static VozDigo Em(GameObject digo)
        {
            if (digo == null) return null;
            var v = digo.GetComponent<VozDigo>();
            return v != null ? v : digo.AddComponent<VozDigo>();
        }

        void Awake()
        {
            saudacoes = new[] { Carregar("saudacao_1"), Carregar("saudacao_2") };
            aleatorias = new[] { Carregar("aleatoria_1"), Carregar("aleatoria_2"), Carregar("aleatoria_3"), Carregar("aleatoria_4") };

            var boca = new GameObject("VozDigo");
            boca.transform.SetParent(transform, false);
            boca.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            fonte = boca.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 1f;
            fonte.rolloffMode = AudioRolloffMode.Logarithmic;
            fonte.minDistance = 4f;
            fonte.maxDistance = 50f;
            fonte.dopplerLevel = 0f;
            GarantirOuvinte();
        }

        static AudioClip Carregar(string nome)
        {
            var c = Resources.Load<AudioClip>("VozDigo/" + nome);
            if (c == null) Debug.LogWarning($"[VozDigo] áudio não encontrado: Resources/VozDigo/{nome}");
            return c;
        }

        /// <summary>A cena não tem AudioListener: põe um na câmera principal.</summary>
        static void GarantirOuvinte()
        {
            if (Object.FindAnyObjectByType<AudioListener>() != null) return;
            var cam = Camera.main;
            if (cam != null) cam.gameObject.AddComponent<AudioListener>();
        }

        /// <summary>Toca uma fala; não corta outra de prioridade maior que ainda está tocando.</summary>
        bool Tocar(AudioClip clip, int prioridade)
        {
            if (clip == null || fonte == null) return false;
            if (fonte.isPlaying && prioridade < prioridadeAtual) return false;
            fonte.Stop();
            fonte.clip = clip;
            fonte.Play();
            prioridadeAtual = prioridade;
            esperaAleatoria = Random.Range(intervaloAleatorias.x, intervaloAleatorias.y);
            return true;
        }

        public bool Falando => fonte != null && fonte.isPlaying;

        /// <summary>Texto de cada saudação gravada (mesma ordem de saudacao_1, saudacao_2). O Digo nunca diz "E aí, Pipeiro".</summary>
        public static readonly string[] TextoSaudacao = { "E aí, cagonete!", "E aí, ô cara de linguiça!" };

        /// <summary>Uma das duas saudações, alternando a cada início de jogo. Devolve qual tocou (índice de TextoSaudacao).</summary>
        public int Saudacao()
        {
            int i = PlayerPrefs.GetInt(ChaveSaudacao, Random.Range(0, saudacoes.Length)) % saudacoes.Length;
            PlayerPrefs.SetInt(ChaveSaudacao, (i + 1) % saudacoes.Length);
            PlayerPrefs.Save();
            Tocar(saudacoes[i], 3);
            return i;
        }

        /// <summary>10/12/2026: textos EXATOS dos áudios gravados, para o balão (o texto do balão é o que ele fala; JogoDigoPraca.cs).
        /// Falas soltas: só a 2 e a 4 têm o texto confirmado no áudio (a 1 e a 3 têm palavra que não se entende) — null = sem balão.</summary>
        public static readonly string[] TextoAleatorias = { null, "Vai, ô, manda a linha!", null, "Ô, deixa eu mandar mais linha, ô cagonete." };
        static int ultimaConfirmada = -1;
        /// <summary>Uma das falas soltas de texto confirmado (alterna entre elas).</summary>
        public static int FalaSoltaConfirmada()
        {
            ultimaConfirmada = ultimaConfirmada == 1 ? 3 : 1;
            return ultimaConfirmada;
        }
        /// <summary>Toca a fala solta pedida (índice de TextoAleatorias). false = sem áudio.</summary>
        public bool FalaSolta(int i) => aleatorias != null && i >= 0 && i < aleatorias.Length && Tocar(aleatorias[i], 3);

        /// <summary>Falas soltas: chamar a cada quadro com "pode" = jogador perto do Digo na praça, sem diálogo aberto.</summary>
        public void AtualizarAleatorias(float dt, bool pode)
        {
            checarOuvinte -= dt;
            if (checarOuvinte <= 0f) { checarOuvinte = 3f; GarantirOuvinte(); }
            if (!pode || Falando) return;
            esperaAleatoria -= dt;
            if (esperaAleatoria > 0f) return;
            int i = Random.Range(0, aleatorias.Length);
            if (aleatorias.Length > 1 && i == ultimaAleatoria) i = (i + 1 + Random.Range(0, aleatorias.Length - 1)) % aleatorias.Length;
            if (Tocar(aleatorias[i], 1)) ultimaAleatoria = i;
        }
    }
}
