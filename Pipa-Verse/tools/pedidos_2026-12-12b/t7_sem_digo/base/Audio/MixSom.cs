using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace PipaVerse.Audio
{
    /// <summary>
    /// 18/11/2026 (T11, Eduardo: "tá muito poluído os barulhos da cidade… tudo o que for ruído pode baixar bastante o volume"):
    /// a mesa de som do jogo. Três peças:
    ///  • <b>grupos</b> do AudioMixer <c>Resources/Audio/MixerPipaVerse</c> (Ambiente, Animais, Vozes, Efeitos, Dialogo, UI, Musica,
    ///    Veiculos) — <see cref="Por"/> liga uma fonte ao grupo; sem o mixer a fonte toca direto (nada quebra);
    ///  • <b>rolloff realista</b> (<see cref="Rolloff"/>): cai 6 dB a cada dobro da distância a partir de <c>min</c> e SOME em <c>max</c>.
    ///    O Logarithmic do Unity para de atenuar em maxDistance (voz a 2,5–30 m ficava a −22 dB em QUALQUER distância: a cidade inteira
    ///    falando ao mesmo tempo);
    ///  • <b>limite de gente</b> (<see cref="PodeGente"/>): no máximo N vozes/gritos/tosses de morador ao mesmo tempo, com intervalo
    ///    mínimo entre um e outro; quem está colado no jogador (conversa) sempre fala.
    /// Os números ficam em <c>Resources/ajustes_som.json</c> (<see cref="AjustesSom"/>).
    /// </summary>
    public static class MixSom
    {
        /// <summary>Grupos do mixer. Musica (T9, cutscenes) e Veiculos (T13, carros) já existem para quem precisar.</summary>
        public enum Grupo { Ambiente, Animais, Vozes, Efeitos, Dialogo, UI, Musica, Veiculos }

        static AudioMixer mixer; static bool procurouMixer;
        static readonly Dictionary<Grupo, AudioMixerGroup> grupos = new Dictionary<Grupo, AudioMixerGroup>();

        /// <summary>O mixer do jogo (null se o asset não existe).</summary>
        public static AudioMixer Mixer
        {
            get
            {
                if (!procurouMixer) { procurouMixer = true; mixer = Resources.Load<AudioMixer>("Audio/MixerPipaVerse"); }
                return mixer;
            }
        }

        /// <summary>O grupo do mixer (null sem mixer).</summary>
        public static AudioMixerGroup GrupoDe(Grupo g)
        {
            if (grupos.TryGetValue(g, out var x) && x != null) return x;
            var m = Mixer; if (m == null) return null;
            var achados = m.FindMatchingGroups("Master/" + g);
            x = achados != null && achados.Length > 0 ? achados[0] : null;
            grupos[g] = x;
            return x;
        }

        /// <summary>Liga a fonte ao grupo do mixer.</summary>
        public static void Por(AudioSource s, Grupo g) { if (s != null) s.outputAudioMixerGroup = GrupoDe(g); }

        // ------------------------------------------------------------------ rolloff
        static readonly Dictionary<int, AnimationCurve> curvas = new Dictionary<int, AnimationCurve>();

        /// <summary>Volume relativo a <paramref name="d"/> metros: 1 até <paramref name="min"/>, depois min/d (−6 dB por dobro) e um
        /// desvanecer suave nos últimos 40% até ZERO em <paramref name="max"/>.</summary>
        public static float Ganho(float d, float min, float max)
        {
            if (d >= max) return 0f;
            float g = d <= min ? 1f : min / d;
            float x = d / max;
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, x));
            return g * fade;
        }

        /// <summary>Rolloff realista (some em <paramref name="max"/>). Curva guardada por razão min/max (sem lixo por chamada).</summary>
        public static void Rolloff(AudioSource s, float min, float max)
        {
            if (s == null) return;
            max = Mathf.Max(max, min + 0.5f);
            int chave = Mathf.RoundToInt(min / max * 1000f);
            if (!curvas.TryGetValue(chave, out var c))
            {
                var k = new List<Keyframe>();
                float r = min / max;
                k.Add(new Keyframe(0f, 1f));
                if (r > 0.001f) k.Add(new Keyframe(r, 1f));
                const int N = 28;
                for (int i = 1; i <= N; i++)
                {
                    float x = Mathf.Lerp(r, 1f, Mathf.Pow(i / (float)N, 1.6f));   // mais pontos perto (onde a curva dobra)
                    if (x <= r + 1e-4f) continue;
                    k.Add(new Keyframe(x, Ganho(x * max, min, max)));
                }
                c = new AnimationCurve(k.ToArray());
                for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
                curvas[chave] = c;
            }
            s.minDistance = min; s.maxDistance = max;
            s.rolloffMode = AudioRolloffMode.Custom;
            s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, c);
        }

        // ------------------------------------------------------------------ gente (vozes, gritos, tosses)
        static readonly List<(float fim, Vector3 onde)> gente = new List<(float, Vector3)>();
        static float ultimaGente = -99f;

        /// <summary>Quantas vozes de gente foram barradas nesta sessão (para o teste no Play).</summary>
        public static int Barradas { get; private set; }
        /// <summary>Quantas tocaram.</summary>
        public static int Liberadas { get; private set; }

        static Vector3 Ouvido()
        {
            var l = Object.FindAnyObjectByType<AudioListener>();
            if (l != null) return l.transform.position;
            return Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        }

        /// <summary>
        /// Pode soltar uma voz de gente (morador falando, grito, gemido, susto, tosse) em <paramref name="onde"/> por
        /// <paramref name="duracao"/> s? Se sim, já conta. Colado no jogador (≤ <c>pertoSempre</c> m) sempre pode — é conversa.
        /// </summary>
        public static bool PodeGente(Vector3 onde, float duracao)
        {
            var a = AjustesSom.Atual;
            float agora = Time.time;
            gente.RemoveAll(x => x.fim <= agora);
            float d = (onde - Ouvido()).magnitude;
            bool perto = d <= a.gentePertoSempre;
            if (!perto)
            {
                if (d > a.genteDistMax) { Barradas++; return false; }
                if (gente.Count >= a.genteMaxJuntas || agora - ultimaGente < a.genteIntervaloMin) { Barradas++; return false; }
            }
            gente.Add((agora + Mathf.Max(0.2f, duracao), onde));
            ultimaGente = agora;
            Liberadas++;
            return true;
        }
    }

    /// <summary>Números da mixagem (Resources/ajustes_som.json; sem o arquivo valem estes). Volumes 0–1 do AudioSource.</summary>
    [System.Serializable]
    public class AjustesSom
    {
        [Header("Ambiente 2D (laços)")]
        public float ambienteDia = 0.2f;
        public float passaros = 0.07f;
        public float ambienteNoite = 0.3f;
        public float grilos = 0.12f;
        [Header("Crianças brincando (3D, 4 praças)")]
        public float criancas = 0.2f;
        public float criancasMin = 6f, criancasMax = 40f;
        [Header("Gente (vozes dos moradores, gritos, gemidos)")]
        public float vozNpc = 0.7f;
        public float vozNpcMin = 2.5f, vozNpcMax = 22f;
        [Tooltip("Criança (tom > 1,1) fala um pouco mais baixo: voz aguda corta mais.")]
        public float vozCrianca = 0.8f;
        public int genteMaxJuntas = 2;
        public float genteIntervaloMin = 0.7f;
        public float gentePertoSempre = 5f;
        public float genteDistMax = 24f;
        public float morador = 0.22f, moradorIntervaloMin = 20f, moradorIntervaloMax = 45f, moradorRaio = 14f;
        public float golpeGritoChance = 0.35f, golpeGrito = 0.4f, apanhar = 0.45f, susto = 0.25f;
        [Header("Bichos")]
        public float cao = 0.3f, caoMax = 35f, caoIntervaloMin = 18f, caoIntervaloMax = 40f;
        public float gato = 0.5f;   // sem o Normalize o miado já caiu ~16 dB
        public float galinha = 0.3f, galinhaIntervaloMin = 10f, galinhaIntervaloMax = 22f;
        [Header("Outros")]
        public float sairDaAgua = 0.35f;
        [Tooltip("Teto da saída (dBFS) do limitador no ouvinte.")]
        public float tetoSaidaDb = -1.5f;

        static AjustesSom atual;
        public static AjustesSom Atual
        {
            get
            {
                if (atual != null) return atual;
                atual = new AjustesSom();
                var ta = Resources.Load<TextAsset>("ajustes_som");
                if (ta != null) { try { JsonUtility.FromJsonOverwrite(ta.text, atual); } catch (System.Exception e) { Debug.LogWarning("[AjustesSom] " + e.Message); } }
                return atual;
            }
        }
    }
}
