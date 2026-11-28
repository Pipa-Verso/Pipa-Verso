using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// 12/10/2026 (desempenho): as 3 texturas do digo_novo.glb entravam sem compressão (2× 4096² + 2048² RGB24 = 336 MB de vídeo).
    /// O glTFast não comprime: cada textura vira um PNG em Personagens/digo_novo/Comprimido (2048, BC7, mip streaming), cada material
    /// do .glb ganha uma cópia "_compr" com as texturas novas e os renderers da cena trocam o material. O .glb fica intocado
    /// (desfazer = religar os materiais antigos). Mesmo método do tools/ue/rs/glb_comprimir.cs (Chevette/Ônibus/Estátua, 07/10).
    /// </summary>
    public static class ComprimirDigoNovo
    {
        const string GLB = "Assets/PipaVerse/Personagens/digo_novo/digo_novo.glb", PASTA = "Assets/PipaVerse/Personagens/digo_novo/Comprimido";
        const int MAX = 2048;

        public static void Rodar()
        {
            if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Personagens/digo_novo", "Comprimido");
            var subs = AssetDatabase.LoadAllAssetsAtPath(GLB);
            var nova = new Dictionary<Texture, Texture2D>(); int i = 0;
            foreach (var t in subs.OfType<Texture2D>())
            {
                bool srgb = t.isDataSRGB; int w = Mathf.Min(MAX, t.width), h = Mathf.Max(1, Mathf.RoundToInt(t.height * (w / (float)t.width)));
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
                Graphics.Blit(t, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
                var cp = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb); cp.ReadPixels(new Rect(0, 0, w, h), 0, 0); cp.Apply();
                RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
                var arq = $"{PASTA}/digo_novo_{i++:00}_{t.name}.png";
                System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(arq), cp.EncodeToPNG()); Object.DestroyImmediate(cp);
                AssetDatabase.ImportAsset(arq);
                var ti = (TextureImporter)AssetImporter.GetAtPath(arq);
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = srgb; ti.mipmapEnabled = true; ti.streamingMipmaps = true;
                ti.maxTextureSize = MAX; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.anisoLevel = 4;
                ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.wrapMode = t.wrapMode; ti.filterMode = FilterMode.Trilinear;
                ti.SaveAndReimport();
                nova[t] = AssetDatabase.LoadAssetAtPath<Texture2D>(arq);
            }
            var troca = new Dictionary<Material, Material>();
            foreach (var m in subs.OfType<Material>())
            {
                var c = new Material(m) { name = m.name + "_compr" };
                foreach (var p in c.GetTexturePropertyNames()) { var tx = c.GetTexture(p); if (tx != null && nova.TryGetValue(tx, out var n)) c.SetTexture(p, n); }
                var arq = $"{PASTA}/{c.name}.mat"; if (AssetDatabase.LoadAssetAtPath<Material>(arq)) AssetDatabase.DeleteAsset(arq);
                AssetDatabase.CreateAsset(c, arq); troca[m] = c;
            }
            var cena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity");
            int nr = 0;
            foreach (var raiz in cena.GetRootGameObjects())
                foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.sharedMaterials; bool mudou = false;
                    for (int k = 0; k < ms.Length; k++) if (ms[k] && troca.TryGetValue(ms[k], out var n)) { ms[k] = n; mudou = true; }
                    if (mudou) { r.sharedMaterials = ms; nr++; }
                }
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
            Debug.Log($"Digo novo comprimido: {nova.Count} texturas → {MAX} BC7, {troca.Count} materiais, {nr} renderers trocados na cena");
        }
    }
}
