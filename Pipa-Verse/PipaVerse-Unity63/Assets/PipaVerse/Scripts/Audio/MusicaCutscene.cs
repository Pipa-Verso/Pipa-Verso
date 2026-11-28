using UnityEngine;

namespace PipaVerse.Audio
{
    /// <summary>
    /// Música de cutscene (18/11/2026, Eduardo: "coloque uma música free copywrite divertida aqui em vez de ser os barulhos do
    /// jogo"). Enquanto a cutscene toca, os sons do jogo (cidade, passarinhos, passos, carros, NPCs…) ficam quase mudos e a
    /// música entra com fade; o som do próprio vídeo e as falas continuam por cima (<see cref="Proteger"/>). Ao acabar, a
    /// música sai com fade e os sons do jogo voltam ao volume de antes.
    ///
    /// Como abaixa o jogo sem mixer: o volume global do ouvinte (<see cref="AudioListener.volume"/>) desce para
    /// <see cref="NivelJogo"/> do que era, e só as fontes da cutscene ignoram esse volume (<see cref="AudioSource.ignoreListenerVolume"/>).
    /// Nenhum script de som do jogo precisa mudar. Se o objeto for destruído no meio (troca de cena), o volume volta sozinho.
    /// Música em Resources/Musica (OGG Vorbis, Streaming: não fica inteira na memória — PC de 4 GB). Origem e licença no
    /// relatório production/pedidos-2026-11-18b/t9_musica_cutscene/RELATORIO.md.
    /// </summary>
    public class MusicaCutscene : MonoBehaviour
    {
        /// <summary>Música padrão das cutscenes: "Bossa Nova" (8bit Bossa) de Joth, OpenGameArt, CC0 (domínio público).</summary>
        public const string MUSICA_PADRAO = "Musica/Cutscene_BossaNova";

        /// <summary>Quanto sobra dos sons do jogo durante a cutscene (0,03 ≈ −30 dB: quase mudos).</summary>
        public const float NivelJogo = 0.03f;

        static MusicaCutscene atual;

        AudioSource fonte;
        GameObject dono; bool temDono;
        float volumeAlvo, volumeOuvinteAntes = 1f, fadeEntrada = 1.5f, fadeSaida = 1.2f, k;
        bool saindo;

        /// <summary>Há música de cutscene tocando agora?</summary>
        public static bool Tocando => atual != null && !atual.saindo;

        /// <summary>Começa a música da cutscene e abaixa os sons do jogo (fade de <paramref name="fadeEntrada"/> s).</summary>
        /// <param name="recurso">Caminho em Resources (sem extensão).</param>
        /// <param name="volume">Volume da música (0–1), por cima do qual o som do vídeo e as falas continuam.</param>
        /// <param name="dono">Objeto da cutscene: se ele for destruído sem chamar <see cref="Parar"/>, a música sai sozinha.</param>
        public static MusicaCutscene Iniciar(string recurso = MUSICA_PADRAO, float volume = 0.45f, float fadeEntrada = 1.5f, GameObject dono = null)
        {
            if (atual != null) { atual.saindo = false; atual.volumeAlvo = volume; atual.dono = dono; atual.temDono = dono != null; return atual; }
            var go = new GameObject("MusicaCutscene");
            DontDestroyOnLoad(go);
            var m = go.AddComponent<MusicaCutscene>();
            m.volumeAlvo = volume;
            m.fadeEntrada = Mathf.Max(0.05f, fadeEntrada);
            m.volumeOuvinteAntes = AudioListener.volume > 0.001f ? AudioListener.volume : 1f;
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; s.volume = 0f; s.priority = 0;
            Proteger(s);
            s.clip = Resources.Load<AudioClip>(recurso);
            if (s.clip == null) Debug.LogWarning($"[MusicaCutscene] música não encontrada em Resources/{recurso}");
            else s.Play();
            m.fonte = s;
            m.dono = dono; m.temDono = dono != null;
            atual = m;
            return m;
        }

        /// <summary>Tira a música com fade de <paramref name="fadeSaida"/> s e devolve os sons do jogo ao volume de antes.</summary>
        public static void Parar(float fadeSaida = 1.2f)
        {
            if (atual == null) return;
            atual.saindo = true;
            atual.fadeSaida = Mathf.Max(0.05f, fadeSaida);
        }

        /// <summary>Fonte da cutscene (som do vídeo, falas) que deve continuar audível com o jogo abaixado.</summary>
        public static void Proteger(AudioSource s)
        {
            if (s == null) return;
            s.ignoreListenerVolume = true;
            s.ignoreListenerPause = true;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;   // cutscene pode tocar com o tempo do jogo parado
            if (temDono && dono == null && !saindo) saindo = true;   // a cutscene sumiu sem avisar: nunca deixar o jogo abafado
            k = saindo ? Mathf.MoveTowards(k, 0f, dt / fadeSaida) : Mathf.MoveTowards(k, 1f, dt / fadeEntrada);
            float suave = k * k * (3f - 2f * k);
            if (fonte != null) fonte.volume = volumeAlvo * suave;
            AudioListener.volume = volumeOuvinteAntes * Mathf.Lerp(1f, NivelJogo, suave);
            if (saindo && k <= 0f) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (atual != this) return;
            atual = null;
            AudioListener.volume = volumeOuvinteAntes;   // nunca deixa o jogo mudo
        }
    }
}
