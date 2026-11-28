using System.Linq;
using UnityEngine;
using UnityEngine.Video;

namespace PipaVerse
{
    /// <summary>
    /// Vídeos das cutscenes. No Windows vêm de Resources/Cutscenes (VideoClip). Na Web (26/10/2026) o navegador só toca vídeo
    /// por endereço: a versão Web leva os .mp4 para StreamingAssets/Cutscenes e grava a lista em Resources/CutscenesWeb
    /// (tools/web/sincronizar.py) — o vídeo é baixado só quando toca, fora dos dados do jogo.
    /// </summary>
    public static class CutsceneVideo
    {
#if (UNITY_WEBGL || PV_OTIMIZADO) && !UNITY_EDITOR
        static string[] lista;

        /// <summary>O vídeo existe na versão Web?</summary>
        public static bool Existe(string nome)
        {
            if (lista == null)
            {
                var t = Resources.Load<TextAsset>("CutscenesWeb");
                lista = t != null ? t.text.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray() : new string[0];
            }
            return System.Array.IndexOf(lista, nome) >= 0;
        }

        /// <summary>Na Web não há VideoClip (o vídeo vem por endereço).</summary>
        public static VideoClip Clipe(string nome) => null;

        /// <summary>Liga o player ao vídeo pelo endereço em StreamingAssets.</summary>
        public static void Fonte(VideoPlayer vp, string nome)
        {
            vp.source = VideoSource.Url;
            vp.url = Application.streamingAssetsPath + "/Cutscenes/" + nome + ".mp4";
        }
#else
        /// <summary>O vídeo existe em Resources/Cutscenes?</summary>
        public static bool Existe(string nome) => Clipe(nome) != null;

        /// <summary>O VideoClip de Resources/Cutscenes (null se não existir).</summary>
        public static VideoClip Clipe(string nome) => Resources.Load<VideoClip>("Cutscenes/" + nome);

        /// <summary>Liga o player ao VideoClip.</summary>
        public static void Fonte(VideoPlayer vp, string nome)
        {
            vp.source = VideoSource.VideoClip;
            vp.clip = Clipe(nome);
        }
#endif

        /// <summary>Largura do vídeo (sem o clipe, na Web: 1280, os vídeos são 16:9).</summary>
        public static int Largura(VideoClip c) => c != null ? (int)c.width : 1280;

        /// <summary>Altura do vídeo (sem o clipe, na Web: 720).</summary>
        public static int Altura(VideoClip c) => c != null ? (int)c.height : 720;
    }
}
