using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Céu, sol e pós-processamento iguais aos do jogo Three.js: o céu físico
    /// foi fotografado em HDR (Texturas/ambiente/ceu.exr) e vira skybox; o
    /// tone mapping ACES com exposição 0,72 replica o renderer original.
    /// </summary>
    public static class ConfigurarAmbiente
    {
        const string Raiz = "Assets/PipaVerse";
        const string Ceu = Raiz + "/Texturas/ambiente/ceu_referencia.png"; // céu da imagem de referência (Poly Haven CC0, graduado)
        const string MatCeu = Raiz + "/Materiais/Ceu.mat";
        const string Perfil = Raiz + "/Config/PosProcessamento.asset";

        [MenuItem("Pipa Verse/Configurar ceu e luz")]
        public static void Configurar()
        {
            // ---------------------------------------------------------- céu
            var imp = AssetImporter.GetAtPath(Ceu) as TextureImporter;
            bool hdr = Ceu.EndsWith(".exr");
            if (imp != null && (imp.textureShape != TextureImporterShape.Texture2D || imp.sRGBTexture == hdr || imp.mipmapEnabled == false || imp.maxTextureSize < 4096))
            {
                imp.textureShape = TextureImporterShape.Texture2D;
                imp.sRGBTexture = !hdr;
                imp.maxTextureSize = 4096;
                imp.mipmapEnabled = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Ceu);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatCeu);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Skybox/Panoramic"));
                AssetDatabase.CreateAsset(mat, MatCeu);
            }
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Exposure", 1f);
            // a foto foi tirada com lon=0 em −Z (norte do Three.js); X espelhado na Unity
            mat.SetFloat("_Rotation", 0f);
            EditorUtility.SetDirty(mat);
            RenderSettings.skybox = mat;
            // no Three.js nenhum material usava o céu como reflexo (só o vidro,
            // fraco): sem reflexo ambiente, senão o chão vira um espelho azul
            // reflexo do céu ligado; cada material decide se usa (paredes e chão não)
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1f;

            // Luz ambiente igual à HemisphereLight do Three.js (céu #8fc3ff, chão
            // #c98a52, 1,35). No Three a irradiância é dividida por π no BRDF;
            // na Unity a cor ambiente multiplica o albedo direto: fator 1,35/π.
            const float k = 1.35f / Mathf.PI;
            var ceu = new Color(0.561f, 0.765f, 1f);
            var chao = new Color(0.788f, 0.541f, 0.322f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ceu * k;
            RenderSettings.ambientEquatorColor = Color.Lerp(ceu, chao, 0.5f) * k;
            RenderSettings.ambientGroundColor = chao * k;

            // ---------------------------------------------------------- sol
            var sol = Object.FindFirstObjectByType<Light>();
            if (sol != null)
            {
                sol.color = new Color(1f, 0.788f, 0.541f); // #ffc98a
                // DirectionalLight 5,2 do Three.js: lá o Lambert divide por π
                sol.intensity = 5.2f / Mathf.PI;
                sol.shadows = LightShadows.Soft;
                sol.shadowStrength = 1f;
                // bias da sombra: vem do pipeline (QualidadeVisual / Jogo.Qualidade)
                RenderSettings.sun = sol;
            }

            // ---------------------------------------------------------- pós
            var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Perfil);
            if (perfil == null)
            {
                perfil = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(perfil, Perfil);
            }
            if (!perfil.TryGet<Tonemapping>(out var tm)) tm = perfil.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            if (!perfil.TryGet<ColorAdjustments>(out var ca)) ca = perfil.Add<ColorAdjustments>(true);
            // exposição 0,72 do Three.js; o ACES do Three multiplica ainda por 1/0,6
            ca.postExposure.Override(Mathf.Log(0.72f / 0.6f, 2f));
            // identidade visual (imagem de referência, 26/09/2026): cores vivas e quentes
            // de fim de tarde; o ACES tira saturação, então compensamos aqui
            ca.saturation.Override(22f);
            ca.contrast.Override(10f);
            if (!perfil.TryGet<WhiteBalance>(out var wb)) wb = perfil.Add<WhiteBalance>(true);
            wb.temperature.Override(8f);
            EditorUtility.SetDirty(perfil);

            var vol = GameObject.Find("PosProcessamento");
            if (vol == null) vol = new GameObject("PosProcessamento");
            var v = vol.GetComponent<Volume>() ?? vol.AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = perfil;

            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                var dados = cam.GetUniversalAdditionalCameraData();
                dados.renderPostProcessing = true;
                dados.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Céu, sol e pós-processamento configurados");
        }
    }
}
