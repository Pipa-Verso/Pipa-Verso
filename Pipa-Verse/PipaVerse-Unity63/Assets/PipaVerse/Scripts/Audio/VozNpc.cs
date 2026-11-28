using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Audio
{
    /// <summary>
    /// Voz falada dos moradores (15/10/2026): as 1028 falas das fichas geradas no ElevenLabs (tools/elevenlabs, vozes padrão;
    /// Eduardo aprovou a amostra). Resources/VozNpcs/vozes.json liga cada texto de cada ficha ao seu áudio (Resources/VozNpcs/NN_categoria_i)
    /// e diz o tipo de voz (homem, mulher, menino, menina, idoso, idosa) e o tom — criança = voz jovem afinada mais aguda.
    /// </summary>
    public static class VozNpc
    {
        [System.Serializable] class Fala { public string t, a; }
        [System.Serializable] class Npc { public string slug, tipo; public float tom = 1f; public Fala[] falas; }
        [System.Serializable] class Arquivo { public Npc[] npcs; }

        static Dictionary<string, Npc> porSlug;
        static readonly Dictionary<string, Dictionary<string, string>> textos = new Dictionary<string, Dictionary<string, string>>();

        static Npc Achar(string slug)
        {
            if (porSlug == null)
            {
                porSlug = new Dictionary<string, Npc>();
                var ta = Resources.Load<TextAsset>("VozNpcs/vozes");
                if (ta != null)
                    foreach (var n in JsonUtility.FromJson<Arquivo>(ta.text).npcs)
                    {
                        porSlug[n.slug] = n;
                        var d = new Dictionary<string, string>();
                        foreach (var f in n.falas) d[f.t] = f.a;
                        textos[n.slug] = d;
                    }
            }
            return slug != null && porSlug.TryGetValue(slug, out var x) ? x : null;
        }

        /// <summary>homem, mulher, menino, menina, idoso ou idosa (null se o morador não tem voz gravada).</summary>
        public static string Tipo(string slug) => Achar(slug)?.tipo;

        /// <summary>Voz de mulher (mulher, menina, idosa)? null quando não se sabe.</summary>
        public static bool? Feminina(string slug)
        {
            var t = Tipo(slug);
            if (t == null) return null;
            return t == "mulher" || t == "menina" || t == "idosa";
        }

        /// <summary>Toca a fala gravada deste texto na boca do morador. Devolve a duração (0 se não há áudio).</summary>
        public static float Tocar(string slug, string texto, Transform dono)
        {
            var n = Achar(slug);
            if (n == null || dono == null || string.IsNullOrEmpty(texto) || !textos[slug].TryGetValue(texto, out var arq)) return 0f;
            var clip = Resources.Load<AudioClip>("VozNpcs/" + arq);
            if (clip == null) return 0f;
            // 18/11/2026 (T11): no máximo 2 moradores falando juntos (perto do jogador sempre fala); barrado = só o balão
            float duracao = clip.length / Mathf.Max(0.1f, n.tom);
            if (!MixSom.PodeGente(dono.position + Vector3.up * 1.6f, duracao)) return 0f;
            var aj = AjustesSom.Atual;
            var boca = dono.Find("VozNpc");
            AudioSource s;
            if (boca == null)
            {
                var go = new GameObject("VozNpc");
                go.transform.SetParent(dono, false);
                go.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                MixSom.Rolloff(s, aj.vozNpcMin, aj.vozNpcMax);   // T11: era Logarithmic 2,5–30 m (a −22 dB em qualquer distância) e volume .9
                MixSom.Por(s, MixSom.Grupo.Vozes);
                s.dopplerLevel = 0f;
            }
            else s = boca.GetComponent<AudioSource>();
            s.Stop();
            s.clip = clip;
            s.pitch = n.tom;
            s.volume = aj.vozNpc * (n.tom > 1.1f ? aj.vozCrianca : 1f);
            s.Play();
            return duracao;
        }
    }
}
