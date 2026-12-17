using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Qualidade de imagem: sombras nítidas (4096, 4 cascatas, suaves),
    /// antisserrilhado (MSAA 4× + SMAA na câmera), filtragem anisotrópica e
    /// texturas sem compressão "crunch" (que mancha as fotos e os personagens).
    /// </summary>
    public static class QualidadeVisual
    {
        const string Raiz = "Assets/PipaVerse";

        /// <summary>
        /// SSAO no renderer: escurece o contato dos pés com o chão, cantos e o vão debaixo
        /// dos carros (sem isso o personagem parece solto da calçada). Meia resolução e
        /// poucas amostras (GPU integrada); o Jogo liga só nas qualidades média e alta.
        /// </summary>
        static void OclusaoAmbiente()
        {
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Raiz + "/Config/PipaVerse_Renderer.asset");
            if (rd == null) { Debug.LogWarning("Renderer do URP não achado"); return; }
            var ssao = rd.rendererFeatures.Find(f => f is ScreenSpaceAmbientOcclusion);
            if (ssao == null)
            {
                ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = "SSAO";
                AssetDatabase.AddObjectToAsset(ssao, rd);
                rd.rendererFeatures.Add(ssao);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out string _, out long id);
                var sor = new SerializedObject(rd);
                var mapa = sor.FindProperty("m_RendererFeatureMap");
                mapa.InsertArrayElementAtIndex(mapa.arraySize);
                mapa.GetArrayElementAtIndex(mapa.arraySize - 1).longValue = id;
                sor.ApplyModifiedProperties();
            }
            var so = new SerializedObject(ssao);
            void S(string n, System.Action<SerializedProperty> f) { var p = so.FindProperty("m_Settings." + n); if (p != null) f(p); else Debug.LogWarning("SSAO sem campo " + n); }
            S("Downsample", p => p.boolValue = true);
            S("AfterOpaque", p => p.boolValue = false);
            S("Intensity", p => p.floatValue = 0.7f);
            S("DirectLightingStrength", p => p.floatValue = 0.2f);
            S("Radius", p => p.floatValue = 0.3f);
            S("Falloff", p => p.floatValue = 60f);
            so.ApplyModifiedProperties();
            // sempre ativo no asset: se ficasse desligado, o build descartava os recursos do SSAO
            // ("Couldn't find the required resources…" a cada quadro). Quem desliga é a troca de renderer.
            ssao.SetActive(true);
            EditorUtility.SetDirty(ssao);
            EditorUtility.SetDirty(rd);

            // segundo renderer, igual mas sem SSAO (qualidade baixa usa este)
            const string semAO = Raiz + "/Config/PipaVerse_Renderer_SemAO.asset";
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(semAO) == null)
            {
                AssetDatabase.CopyAsset(Raiz + "/Config/PipaVerse_Renderer.asset", semAO);
                AssetDatabase.ImportAsset(semAO);
            }
            var rd2 = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(semAO);
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(semAO))
                if (sub is ScriptableRendererFeature f2) Object.DestroyImmediate(f2, true);
            rd2.rendererFeatures.Clear();
            var so2 = new SerializedObject(rd2);
            so2.FindProperty("m_RendererFeatureMap").ClearArray();
            so2.ApplyModifiedProperties();
            EditorUtility.SetDirty(rd2);

            // lista de renderers do pipeline: 0 = com SSAO (padrão), 1 = sem
            var urpSo = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Raiz + "/Config/PipaVerse_URP.asset"));
            var lista = urpSo.FindProperty("m_RendererDataList");
            lista.arraySize = 2;
            lista.GetArrayElementAtIndex(0).objectReferenceValue = rd;
            lista.GetArrayElementAtIndex(1).objectReferenceValue = rd2;
            urpSo.FindProperty("m_DefaultRendererIndex").intValue = 0;
            urpSo.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Pipa Verse/Qualidade visual")]
        public static void Aplicar()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Raiz + "/Config/PipaVerse_URP.asset");
            var so = new SerializedObject(urp);
            void Set(string n, System.Action<SerializedProperty> f) { var p = so.FindProperty(n); if (p != null) f(p); else Debug.LogWarning("URP sem campo " + n); }
            // mesmos valores do nível alto em Jogo.Qualidade (que manda em runtime)
            Set("m_MainLightShadowmapResolution", p => p.intValue = 4096);
            Set("m_ShadowCascadeCount", p => p.intValue = 4);
            Set("m_ShadowDistance", p => p.floatValue = 90f);
            Set("m_Cascade4Split", p => p.vector3Value = new Vector3(12f / 90f, 30f / 90f, 55f / 90f));
            Set("m_CascadeBorder", p => p.floatValue = 0.15f);
            Set("m_ShadowDepthBias", p => p.floatValue = 0.25f);
            Set("m_ShadowNormalBias", p => p.floatValue = 0.3f);
            Set("m_SoftShadowsSupported", p => p.boolValue = false);   // i06 (29/11/2026): sem sombra no jogo
            Set("m_SoftShadowQuality", p => p.intValue = 3); // alta
            Set("m_MSAA", p => p.intValue = 4);
            Set("m_SupportsHDR", p => p.boolValue = true);
            Set("m_RenderScale", p => p.floatValue = 1f);
            Set("m_MainLightShadowsSupported", p => p.boolValue = false);   // i06 (29/11/2026): sem sombra no jogo
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(urp);

            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.skinWeights = SkinWeights.FourBones;
            QualitySettings.lodBias = 2f;

            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                var d = cam.GetUniversalAdditionalCameraData();
                d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                d.antialiasingQuality = AntialiasingQuality.High;
                d.renderPostProcessing = true;
                cam.allowMSAA = true;
            }
            // (o bias do sol vem do pipeline: sem UniversalAdditionalLightData próprio, o URP
            // ignora shadowBias/shadowNormalBias/shadowResolution da luz)
            var sol = RenderSettings.sun;
            if (sol != null) sol.shadows = LightShadows.None;   // i06 (29/11/2026)
            OclusaoAmbiente();

            // texturas: sem crunch; fotos do cenário e personagens principais em 2048
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Raiz }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Capturas/")) continue;
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool icone = path.Contains("/icones/");
                bool grande = path.Contains("/Texturas/") || path.Contains("/digo2/") || path.Contains("/digo_novo/") || path.Contains("/Jogaveis/") || path.Contains("/Mundo/") || path.EndsWith(".exr");
                int max = icone ? 128 : grande ? 2048 : 1024;
                // rugosidade é de baixa frequência: 1024 basta; peças pequenas dos carros com muitas texturas: 512
                if (path.Contains("_rugosidade")) max = 1024;
                if (path.Contains("/Cenario/chevette/") || path.Contains("/Cenario/caminhao/")) max = 512;
                bool mudou = false;
                if (imp.crunchedCompression) { imp.crunchedCompression = false; mudou = true; }
                if (imp.maxTextureSize != max) { imp.maxTextureSize = max; mudou = true; }
                // personagens (rostos, estampas): BC7; fotos do cenário: DXT (metade do download, mesma aparência)
                bool personagem = path.Contains("/Personagens/");
                var comp = personagem ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
                if (!icone && imp.textureCompression != comp) { imp.textureCompression = comp; mudou = true; }
                if (!icone && imp.anisoLevel < 8) { imp.anisoLevel = 8; mudou = true; }
                if (!icone && !imp.mipmapEnabled) { imp.mipmapEnabled = true; mudou = true; }
                if (!icone && imp.filterMode != FilterMode.Trilinear) { imp.filterMode = FilterMode.Trilinear; mudou = true; }
                if (mudou) { imp.SaveAndReimport(); n++; }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Qualidade visual aplicada ({n} texturas reimportadas)");
        }
    }
}
