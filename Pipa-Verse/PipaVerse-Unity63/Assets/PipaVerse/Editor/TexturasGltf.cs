using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Os modelos ficam em .gltf com as texturas em arquivos separados: a
    /// Unity comprime essas texturas (o GLB embutia tudo sem compressão e o
    /// download Web passava de 180 MB). Aqui cada textura recebe o tipo certo
    /// lendo o próprio .gltf: normal → Normal Map, metal/rugosidade e oclusão
    /// → dado linear, cor → sRGB; tamanho máximo e compressão para a Web.
    /// </summary>
    public static class TexturasGltf
    {
        [MenuItem("Pipa Verse/Configurar texturas dos modelos")]
        public static void Configurar()
        {
            int n = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in AssetDatabase.FindAssets("glob:\"*.gltf\"", new[] { "Assets/PipaVerse" }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.EndsWith(".gltf")) continue;
                    n += ConfigurarArquivo(path);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();
            Debug.Log($"Texturas dos modelos configuradas: {n}");
        }

        static int ConfigurarArquivo(string gltfPath)
        {
            var dir = Path.GetDirectoryName(gltfPath).Replace('\\', '/');
            var j = JObject.Parse(File.ReadAllText(gltfPath));
            var images = j["images"] as JArray;
            var textures = j["textures"] as JArray;
            if (images == null || textures == null) return 0;
            var tipo = new Dictionary<int, string>(); // índice da imagem → "normal" | "linear" | "cor"
            void Marcar(JToken texInfo, string t)
            {
                if (texInfo == null) return;
                int ti = (int)texInfo["index"];
                var src = textures[ti]?["source"];
                if (src == null) return;
                int ii = (int)src;
                // normal tem prioridade; linear vence cor
                if (tipo.TryGetValue(ii, out var atual) && (atual == "normal" || (atual == "linear" && t == "cor"))) return;
                tipo[ii] = t;
            }
            foreach (JObject m in (JArray)j["materials"] ?? new JArray())
            {
                var pbr = m["pbrMetallicRoughness"];
                Marcar(pbr?["baseColorTexture"], "cor");
                Marcar(pbr?["metallicRoughnessTexture"], "linear");
                Marcar(m["normalTexture"], "normal");
                Marcar(m["occlusionTexture"], "linear");
                Marcar(m["emissiveTexture"], "cor");
            }
            int n = 0;
            for (int i = 0; i < images.Count; i++)
            {
                var uri = (string)images[i]["uri"];
                if (string.IsNullOrEmpty(uri)) continue;
                var texPath = dir + "/" + uri;
                var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (imp == null) continue;
                tipo.TryGetValue(i, out var t);
                bool mudou = false;
                var tt = t == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (imp.textureType != tt) { imp.textureType = tt; mudou = true; }
                bool srgb = t != "normal" && t != "linear";
                if (imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; mudou = true; }
                if (imp.textureShape != TextureImporterShape.Texture2D) { imp.textureShape = TextureImporterShape.Texture2D; mudou = true; }
                if (imp.isReadable) { imp.isReadable = false; mudou = true; }
                if (mudou) { imp.SaveAndReimport(); n++; }
            }
            return n;
        }
    }
}
