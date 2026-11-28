using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// LEI do Eduardo (20/10/2026): "tem que otimizar antes de compilar". O build de 17 GB estourou os 8 GB de vídeo e travou já no
    /// menu, porque as texturas dos .glb entram sem compressão. Antes de todo build (BuildWindows.Gerar), esta conferência mede as
    /// texturas da cena e RECUSA o build se:
    ///  - algum renderer ainda usa material de dentro de um .glb (texturas sem compressão: passar o .glb por tools/ue/rs/otimiza_glb.cs);
    ///  - alguma textura grande (≥ 512 px) está sem compressão;
    ///  - o total estimado de texturas na placa passa de ORCAMENTO_MB.
    /// </summary>
    public static class OtimizacaoAntesDoBuild
    {
        /// <summary>Orçamento de texturas da cidade na placa de vídeo (alvo: placa de 2 GB, sobrando para malhas e telas).</summary>
        public const int ORCAMENTO_MB = 1200;

        static float BitsPorPixel(TextureFormat f)
        {
            switch (f)
            {
                case TextureFormat.DXT1: case TextureFormat.BC4: case TextureFormat.DXT1Crunched: return 4;
                case TextureFormat.DXT5: case TextureFormat.BC5: case TextureFormat.BC7: case TextureFormat.BC6H: case TextureFormat.DXT5Crunched: return 8;
                case TextureFormat.R8: case TextureFormat.Alpha8: return 8;
                case TextureFormat.R16: case TextureFormat.RG16: return 16;
                case TextureFormat.RGBAHalf: return 64;
                case TextureFormat.RGBAFloat: return 128;
                default: return 32;
            }
        }

        /// <summary>Comprimida, ou textura de DADOS de um canal (mapa de distância do lago R16, máscaras R8): pequena e precisa ser exata.</summary>
        static bool Comprimida(TextureFormat f) => BitsPorPixel(f) <= 8 || f == TextureFormat.R16 || f == TextureFormat.RHalf;

        /// <summary>Mede a cena aberta. Devolve a lista de problemas (vazia = pode compilar) e o total estimado em MB.</summary>
        public static List<string> Conferir(out long totalMB)
        {
            var problemas = new List<string>();
            var glbs = new HashSet<string>();
            var texs = new HashSet<Texture>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    var pm = AssetDatabase.GetAssetPath(m);
                    if (pm.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase)) glbs.Add(pm);
                    foreach (var n in m.GetTexturePropertyNames()) { var t = m.GetTexture(n); if (t != null) texs.Add(t); }
                }
            long bytes = 0; var semComp = new List<string>();
            foreach (var t in texs)
            {
                if (!(t is Texture2D t2)) continue;
                float bpp = BitsPorPixel(t2.format);
                long b = 0; for (int i = 0; i < t2.mipmapCount; i++) b += (long)(System.Math.Max(1, t2.width >> i) * (long)System.Math.Max(1, t2.height >> i) * bpp / 8f);
                bytes += b;
                if (!Comprimida(t2.format) && Mathf.Max(t2.width, t2.height) >= 512) semComp.Add($"{t2.name} {t2.width}px {t2.format} ({AssetDatabase.GetAssetPath(t2)})");
            }
            totalMB = bytes / 1048576;
            if (glbs.Count > 0) problemas.Add($"{glbs.Count} .glb com material sem compressão na cena (rodar tools/ue/rs/otimiza_glb.cs): " + string.Join(", ", glbs.Take(10).Select(System.IO.Path.GetFileName)));
            if (semComp.Count > 0) problemas.Add($"{semComp.Count} texturas grandes sem compressão: " + string.Join("; ", semComp.Take(10)));
            // .glb carregados por Resources.Load (20/10/2026, poses da loja): entram INTEIROS no build, com as texturas do glTFast sem
            // compressão, e não aparecem na cena. Converter com tools/ue/rs/otimiza_glb_resources.cs (prefab + texturas comprimidas).
            var glbRes = new List<string>();
            foreach (var p in AssetDatabase.GetAllAssetPaths())
            {
                if (!p.StartsWith("Assets/") || !p.Contains("/Resources/") || !p.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase)) continue;
                var grandes = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Texture2D>().Where(t => !Comprimida(t.format) && Mathf.Max(t.width, t.height) >= 512).ToList();
                if (grandes.Count > 0) glbRes.Add($"{System.IO.Path.GetFileName(p)} ({grandes.Count} tex)");
            }
            if (glbRes.Count > 0) problemas.Add($"{glbRes.Count} .glb em Resources com textura sem compressão (rodar tools/ue/rs/otimiza_glb_resources.cs): " + string.Join(", ", glbRes.Take(15)));
            if (totalMB > ORCAMENTO_MB) problemas.Add($"texturas da cena somam {totalMB} MB na placa (orçamento {ORCAMENTO_MB} MB)");
            return problemas;
        }

        [MenuItem("Pipa Verse/Windows/Conferir otimização (antes do build)")]
        public static void ConferirMenu()
        {
            var p = Conferir(out long mb);
            Debug.Log(p.Count == 0 ? $"Otimização OK: texturas {mb} MB (orçamento {ORCAMENTO_MB} MB)" : "Otimização FALHOU:\n" + string.Join("\n", p));
        }

        /// <summary>Chamado no começo do BuildWindows.Gerar: sem otimização, sem build.</summary>
        public static void ExigirOuFalhar()
        {
            var p = Conferir(out long mb);
            if (p.Count > 0) throw new BuildFailedException("Build recusado (LEI: otimizar antes de compilar):\n" + string.Join("\n", p));
            Debug.Log($"Otimização conferida: texturas {mb} MB (orçamento {ORCAMENTO_MB} MB)");
        }
    }
}
