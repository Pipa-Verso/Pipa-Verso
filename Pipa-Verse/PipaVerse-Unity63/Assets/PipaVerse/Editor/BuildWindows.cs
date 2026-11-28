using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// Build nativo para Windows (decisão de 25/09/2026: o Genies Avatar SDK não
    /// roda em WebGL). Alvo: PCs fracos com vídeo integrado Intel/AMD de 2018
    /// em diante. 04/11/2026: Direct3D 11 primeiro e Vulkan de reserva. Medido no PC do Eduardo com a placa quase cheia
    /// (-pc-fraco): no Vulkan o jogo CONGELOU ao entrar na cidade (384 "Suboptimal memory type ... low memory": sem memória
    /// de vídeo ele põe texturas na RAM), no D3D11 entrou e ficou a 50 fps, 0 avisos. O avatar (catálogo próprio, não mais a
    /// nuvem Genies que pedia Vulkan) sai igual nos dois — foto em production/qa/evidence/desempenho-2026-11-04.
    /// </summary>
    public static class BuildWindows
    {
        const string Pasta = "Build/Windows";

        [MenuItem("Pipa Verse/Windows/Configurar alvo Windows")]
        public static void Configurar()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Vulkan });

            var alvo = NamedBuildTarget.Standalone;
            PlayerSettings.SetApiCompatibilityLevel(alvo, ApiCompatibilityLevel.NET_Unity_4_8);
            // 29/10/2026: IL2CPP (código C# vira C++ nativo, scripts mais rápidos na CPU) quando o módulo está instalado;
            // sem o módulo, Mono como antes. Stripping mínimo + Assets/PipaVerse/link.xml: a reflexão dos scripts continua achando tudo
            bool il2cpp = Il2CppInstalado();
            PlayerSettings.SetScriptingBackend(alvo, il2cpp ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);
            if (il2cpp)
            {
                PlayerSettings.SetIl2CppCompilerConfiguration(alvo, Il2CppCompilerConfiguration.Release);
                PlayerSettings.SetIl2CppCodeGeneration(alvo, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSpeed);
            }
            PlayerSettings.SetManagedStrippingLevel(alvo, ManagedStrippingLevel.Minimal);
            // 13/10/2026: GENIES_SDK = sistema de avatar do jogo (agora o catálogo próprio, sempre ligado); GENIES_PACOTE = o pacote
            // da Genies está no projeto (só as ferramentas de extração usam)
            DefinirSimbolo(alvo, "GENIES_SDK", true);
            DefinirSimbolo(alvo, "GENIES_PACOTE", GeniesInstalado());

            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.enableFrameTimingStats = true;   // tempo de CPU/GPU por quadro no desempenho.txt (DiagnosticoDesempenho)
            // 12/10: graphics jobs (Split) testado e PIOROU (CPU 21 → 28 ms no Ryzen 5 5500): fica no padrão da Unity
            Debug.Log($"Windows: alvo {EditorUserBuildSettings.activeBuildTarget}, APIs {string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64))}, GENIES_PACOTE={GeniesInstalado()}, backend {PlayerSettings.GetScriptingBackend(alvo)}");
        }

        /// <summary>O módulo "Windows Build Support (IL2CPP)" do Unity Hub está instalado neste editor?</summary>
        public static bool Il2CppInstalado() =>
            Directory.Exists(Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/windowsstandalonesupport/Variations/win64_player_nondevelopment_il2cpp"));

        /// <summary>O pacote do Genies está no projeto (Packages/com.genies.avatar-sdk.client)?</summary>
        public static bool GeniesInstalado() =>
            UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.genies.avatar-sdk.client/package.json") != null
            || Directory.Exists("Packages/com.genies.avatar-sdk.client");

        static void DefinirSimbolo(NamedBuildTarget alvo, string simbolo, bool ligado)
        {
            PlayerSettings.GetScriptingDefineSymbols(alvo, out var atuais);
            var lista = atuais.ToList();
            if (ligado && !lista.Contains(simbolo)) lista.Add(simbolo);
            if (!ligado) lista.Remove(simbolo);
            PlayerSettings.SetScriptingDefineSymbols(alvo, lista.ToArray());
        }

        /// <summary>
        /// O lote estático junta a grama numa malha sem CPU. Sem esse flag, o player
        /// ainda lê o asset (m_IsReadable) e a revisão achata o tufo da calçada.
        /// </summary>
        static void GramaSemBatch()
        {
            var cena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity");
            int n = 0;
            foreach (var raiz in cena.GetRootGameObjects())
            {
                if (raiz.name != "ChaoIrregular") continue;
                foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    bool grama = false;
                    for (var p = t; p != null; p = p.parent)
                    {
                        if (p.name.StartsWith("grama")) { grama = true; break; }
                        if (p.name == "ChaoIrregular") break;
                    }
                    if (!grama) continue;
                    var flags = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                    if ((flags & StaticEditorFlags.BatchingStatic) == 0) continue;
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags & ~StaticEditorFlags.BatchingStatic);
                    n++;
                }
            }
            n += TirarBatch(cena, "Vasos");
            if (n > 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
            }
            Debug.Log("Sem batch estático: " + n);
        }

        /// <summary>O lote estático congela a malha. Giro e escala em runtime não aparecem.</summary>
        static int TirarBatch(UnityEngine.SceneManagement.Scene cena, string nomeRaiz)
        {
            int n = 0;
            foreach (var raiz in cena.GetRootGameObjects())
            {
                if (raiz.name != nomeRaiz) continue;
                foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    var flags = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                    if ((flags & StaticEditorFlags.BatchingStatic) == 0) continue;
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags & ~StaticEditorFlags.BatchingStatic);
                    n++;
                }
            }
            return n;
        }

        /// <summary>
        /// 17/10/2026: em placa de 2 GB o jogo carrega as texturas do cenário pela metade (Mundo.PcFraco, globalTextureMipmapLimit 1).
        /// As de interface (logo, fundo do menu, ícones, HUD, foto do prólogo, ícones da criação e todo Sprite) ignoram esse limite:
        /// não podem perder resolução (logo pixelada no build de 12/10).
        /// </summary>
        [MenuItem("Pipa Verse/Windows/Interface sem limite de mip")]
        public static void InterfaceSemLimiteDeMip()
        {
            string[] pastas = { "TelaInicial", "Icones", "icones", "IconesMapa", "Hud", "Prologo", "AvatarProprio/IconesLocais", "Cutscenes" };
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse" }))
            {
                var caminho = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(caminho) is TextureImporter imp)) continue;
                bool ui = imp.textureType == TextureImporterType.Sprite || imp.textureType == TextureImporterType.GUI;
                foreach (var pa in pastas) if (caminho.StartsWith("Assets/PipaVerse/Resources/" + pa + "/")) ui = true;
                if (!ui || imp.ignoreMipmapLimit) continue;
                imp.ignoreMipmapLimit = true;
                imp.SaveAndReimport();
                n++;
            }
            Debug.Log("Interface sem limite de mip: " + n + " texturas");
        }

        static void ConteudoAddressables()
        {
            var cfg = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (cfg == null) { Debug.LogError("Addressables: não criou as configurações"); return; }
            UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.BuildPlayerContent(out var res);
            if (res != null && !string.IsNullOrEmpty(res.Error)) Debug.LogError("Addressables: " + res.Error);
            else Debug.Log("Addressables: conteúdo gerado (" + (res != null ? res.OutputPath : "?") + ")");
        }

        const string ABERTURA = "Assets/PipaVerse/Cenas/Abertura.unity", CIDADE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        /// <summary>06/11/2026 (agente PP): o quarto do Prólogo é cena própria da build (abre rápido, sem a cidade nem os bundles dela).</summary>
        const string QUARTO = "Assets/PipaVerse/Cenas/Quarto.unity";

        /// <summary>
        /// Sem a logo da Unity (12/10): o jogo abre na cena Abertura (logo do Pipa Verse no preto + barra do carregamento
        /// da cidade, <see cref="PipaVerse.Demo.TelaAbertura"/>) e ela carrega a ReeloCity.
        /// </summary>
        /// <summary>06/11/2026 (agente QQ): a ReeloCity vai pelo Addressables (pipeline da cópia, WebSetoresCenas) — fora das cenas do build.</summary>
        public static bool CidadeEnderecavel;

        static void CenaAbertura()
        {
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = Color.black;
            if (!File.Exists(ABERTURA))
            {
                var cena = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
                new GameObject("Abertura").AddComponent<PipaVerse.Demo.TelaAbertura>();
                RenderSettings.skybox = null; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.black;
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena, ABERTURA);
            }
            var lista = File.Exists(QUARTO)
                ? new[] { new EditorBuildSettingsScene(ABERTURA, true), new EditorBuildSettingsScene(QUARTO, true), new EditorBuildSettingsScene(CIDADE, true) }
                : new[] { new EditorBuildSettingsScene(ABERTURA, true), new EditorBuildSettingsScene(CIDADE, true) };
            // 06/11/2026 (agente QQ): a lista NUNCA pode ter a cidade nem por um instante na cópia otimizada — o Addressables apaga a
            // entrada de uma cena que entra na lista ("can thus no longer be addressable") e o catálogo sai sem a ReeloCity
            EditorBuildSettings.scenes = CidadeEnderecavel ? lista.Where(c => c.path != CIDADE).ToArray() : lista;
            // 06/11/2026 (agente QQ, streaming): na cópia otimizada a cidade é cena Addressables (WebSetoresCenas) e sai das cenas do build
            if (CidadeEnderecavel) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(c => c.path != CIDADE).ToArray();
            Debug.Log("Abertura: splash da Unity desligado, cenas " + string.Join(", ", EditorBuildSettings.scenes.Select(s => s.path)));
        }

        /// <summary>Cópia de análise (12/10): build de desenvolvimento em Build/WindowsDev, para gravar o perfil de CPU (-profiler-log-file).</summary>
        public static void GerarDev() { dev = true; try { Gerar(); } finally { dev = false; } }
        static bool dev;

        [MenuItem("Pipa Verse/Windows/Gerar build Windows")]
        public static void Gerar()
        {
            // 29/10/2026, LEI do Eduardo: o pacote Genies NUNCA entra no build (o avatar é nosso, feito por engenharia reversa)
            if (GeniesInstalado()) throw new BuildFailedException("Pacote Genies no projeto (Packages/com.genies.avatar-sdk.client): build proibido. Compilar pela cópia PipaVerse-Web (sincronizar.py), que vai sem o pacote.");
            Configurar();
            PipaVerse.Editor.PrepararAnimacoesGenies.Gerar();
            ConteudoAddressables();
            CenaAbertura();
            GramaSemBatch();
            OtimizacaoAntesDoBuild.ExigirOuFalhar();   // 20/10/2026, LEI: sem otimização (texturas comprimidas, orçamento de vídeo), sem build
            InterfaceSemLimiteDeMip();
            var cenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (cenas.Length == 0) cenas = new[] { "Assets/PipaVerse/Cenas/ReeloCity.unity" };
            var pasta = dev ? Pasta + "Dev" : Pasta;
            Directory.CreateDirectory(pasta);
            var rel = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = cenas,
                locationPathName = Path.Combine(pasta, "PipaVerse.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = dev ? BuildOptions.Development : BuildOptions.None,
            });
            var s = rel.summary;
            Debug.Log($"Build Windows: {s.result} · {s.totalSize / (1024f * 1024f):F0} MB · {s.totalTime.TotalMinutes:F1} min · erros {s.totalErrors}");
            if (s.result != BuildResult.Succeeded)
            {
                foreach (var st in rel.steps)
                    foreach (var m in st.messages)
                        if (m.type == LogType.Error || m.type == LogType.Exception) Debug.LogError(m.content);
                throw new BuildFailedException("Build Windows falhou: " + s.result);
            }
            CopiarCacheGenies(pasta);
        }

        /// <summary>
        /// 13/10/2026: o Genies lê corpos e roupas da pasta "cache" ao lado do .exe. Parte desses arquivos o servidor do Genies não
        /// entrega mais (403), então sem a pasta os NPCs ficam invisíveis em outro PC. O build leva o cache do projeto junto.
        /// </summary>
        static void CopiarCacheGenies(string pasta)
        {
            var origem = Path.GetFullPath("cache");
            if (!Directory.Exists(origem)) { Debug.LogWarning("Cache do Genies não encontrado em " + origem); return; }
            int n = 0;
            foreach (var arq in Directory.GetFiles(origem, "*", SearchOption.AllDirectories))
            {
                var destino = Path.Combine(pasta, "cache", arq.Substring(origem.Length + 1));
                if (File.Exists(destino)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(destino));
                File.Copy(arq, destino);
                n++;
            }
            Debug.Log($"Cache do Genies copiado para o build: {n} arquivos novos");
        }
    }
}
