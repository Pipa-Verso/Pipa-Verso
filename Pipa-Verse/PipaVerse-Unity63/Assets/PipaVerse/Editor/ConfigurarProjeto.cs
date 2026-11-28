using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Ajustes do projeto (camadas, passo fixo, Web) e a montagem final da
    /// cena: o objeto "Jogo" com as referências aos objetos dos moradores,
    /// à amarelinha e aos ícones do mapa.
    /// </summary>
    public static class ConfigurarProjeto
    {
        const string Raiz = "Assets/PipaVerse";

        [MenuItem("Pipa Verse/Configurar projeto")]
        public static void Configurar()
        {
            // camadas
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            layers.GetArrayElementAtIndex(Tri.CamadaMoradores).stringValue = "Moradores";
            layers.GetArrayElementAtIndex(Tri.CamadaJogador).stringValue = "Jogador";
            layers.GetArrayElementAtIndex(Tri.CamadaPipa).stringValue = "Pipa";
            layers.GetArrayElementAtIndex(Tri.CamadaPanorama).stringValue = "Panorama";
            layers.GetArrayElementAtIndex(Tri.CamadaSoCamera).stringValue = "SoCamera";
            tm.ApplyModifiedProperties();
            // moradores não colidem entre si nem com o jogador pela física (o controlador cuida)
            Physics.IgnoreLayerCollision(Tri.CamadaMoradores, Tri.CamadaMoradores, true);
            for (int l = 0; l < 32; l++) Physics.IgnoreLayerCollision(Tri.CamadaSoCamera, l, true);
            PlayerSettings.bakeCollisionMeshes = true; // cozinha as malhas de colisão no build, não no carregamento

            Time.fixedDeltaTime = 1f / 60f;
            PlayerSettings.companyName = "Pipa Verse";
            PlayerSettings.productName = "Pipa Verse";
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.memorySize = 512;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "PROJECT:PipaVerse";
            // Newtonsoft/reflexão: remoção de código mínima (a agressiva quebra o JSON no navegador)
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.Minimal);
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Raiz + "/Cenas/ReeloCity.unity", true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Projeto configurado (camadas, Web, física)");
        }

        [MenuItem("Pipa Verse/Configurar cena (Jogo)")]
        public static void ConfigurarCena()
        {
            var go = GameObject.Find("Jogo");
            if (go == null) go = new GameObject("Jogo");
            var jogo = go.GetComponent<Jogo>() ?? go.AddComponent<Jogo>();
            jogo.manifesto = AssetDatabase.LoadAssetAtPath<TextAsset>(Raiz + "/Mundo/reelo_city.json");
            jogo.prefabVassoura = AssetDatabase.LoadAssetAtPath<GameObject>(Raiz + "/Objetos/vassoura/vassoura.gltf");
            jogo.prefabLata = AssetDatabase.LoadAssetAtPath<GameObject>(Raiz + "/Objetos/lata/lata.gltf");
            jogo.prefabCelular = AssetDatabase.LoadAssetAtPath<GameObject>(Raiz + "/Objetos/celular/celular.gltf");
            jogo.prefabCadeira = AssetDatabase.LoadAssetAtPath<GameObject>(Raiz + "/Objetos/cadeira/cadeira.gltf");
            jogo.amarelinha = AssetDatabase.LoadAssetAtPath<Texture2D>(Raiz + "/Texturas/amarelinha.png");
            var icones = new System.Collections.Generic.List<Texture2D>();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Raiz + "/Texturas/icones" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.Sprite)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
                icones.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            }
            jogo.icones = icones.ToArray();
            {
                var imp = AssetImporter.GetAtPath(Raiz + "/Texturas/amarelinha.png") as TextureImporter;
                if (imp != null && imp.alphaIsTransparency == false) { imp.alphaIsTransparency = true; imp.SaveAndReimport(); }
            }

            // câmera principal do jogo
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("CamVerificacao");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            }
            cam.gameObject.name = "CameraPrincipal";
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1200f;
            cam.cullingMask = -1;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            // o jogador e o Digo usam o meta JSON (velocidades naturais, raiz)
            var meta = AssetDatabase.LoadAssetAtPath<TextAsset>(Raiz + "/Personagens/digo2/digo2.json");
            var metaDigo = AssetDatabase.LoadAssetAtPath<TextAsset>(Raiz + "/Personagens/digo_novo/digo_novo.json");   // Digo novo (11/10)
            foreach (var p in Object.FindObjectsByType<Personagem>(FindObjectsSortMode.None))
            {
                var nome = p.name;
                if (nome == "Digo") p.metaJson = metaDigo != null ? metaDigo : meta;
                else if (nome == "Jogador") p.metaJson = meta;
                else
                {
                    var info = p.GetComponent<MoradorInfo>();
                    var inst = p.GetComponentInChildren<Animator>();
                    // o meta do morador tem o mesmo nome do GLB
                    var prefab = PrefabUtility.GetCorrespondingObjectFromSource(inst != null ? inst.gameObject : p.gameObject);
                    if (prefab != null)
                    {
                        var glb = AssetDatabase.GetAssetPath(prefab);
                        var json = AssetDatabase.LoadAssetAtPath<TextAsset>(Path.ChangeExtension(glb, ".json"));
                        if (json != null) p.metaJson = json;
                    }
                }
                EditorUtility.SetDirty(p);
            }
            EditorSceneManager.MarkSceneDirty(go.scene);
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Cena configurada: objeto Jogo pronto");
        }
    }
}
