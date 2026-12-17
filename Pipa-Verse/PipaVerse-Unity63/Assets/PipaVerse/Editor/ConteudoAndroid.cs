using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using UnityMeshSimplifier;
using PipaVerse.EditorTools.Cidade;
using PipaVerse.Mundo;

namespace PipaVerse.EditorTools
{
    // Somente na cópia física criada por tools/android/conteudo.py.
    public sealed class ConteudoAndroid
    {
        const string Pasta = "../pacote";
        const string Malhas = GeradorCidade.Gerado + "/Android";
        const string Texturas = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/";
        static readonly string[] Iniciais = { "Assets/PipaVerse/Cenas/Abertura.unity", "Assets/PipaVerse/Cenas/Quarto.unity" };

        [Serializable] class Config { public string revisao = "", perfil = "", entrada = "", fonte = ""; }
        [Serializable] class Entrada
        {
            public string revisao = "", perfil = "";
            public Arquivo[] arquivos = Array.Empty<Arquivo>();
        }
        [Serializable] class Arquivo { public string arquivo, sha256; public long bytes; }
        [Serializable] class Cena
        {
            public string endereco, caminho, sha256;
            public int nivel = -1, colisores;
            public Bounds caixa;
            public Vector2Int[] celulas;
            public string[] dependencias;
            public long bytesEstimados;
        }
        [Serializable] class Visual
        {
            public string endereco, id, nome, original, derivado;
            public int antes, depois, camada;
            public Bounds caixa;
            public Matrix4x4 mundo;
        }
        [Serializable] class Manifesto
        {
            public int schema = 1, limite;
            public float medio, longe, celula;
            public string plataforma = "Android", editor = Application.unityVersion, formato, arquiteturas;
            public Config config;
            public List<Cena> cenas = new List<Cena>();
            public List<Arquivo> saidas = new List<Arquivo>();
            public List<Arquivo> derivados = new List<Arquivo>();
            public List<string> texturas = new List<string>();
        }

        readonly Manifesto m = new Manifesto();
        readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        StreamWriter log;

        static void Exigir(bool ok, string erro)
        {
            if (!ok) throw new BuildFailedException("Android: " + erro);
        }

        static string Hash(string path)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        static Arquivo Medir(string path, string nome) =>
            new Arquivo { arquivo = nome, bytes = new FileInfo(path).Length, sha256 = Hash(path) };

        public static void Build() => new ConteudoAndroid().Executar();

        void Executar()
        {
            Exigir(Application.isBatchMode && EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android &&
                new DirectoryInfo(Application.dataPath).Parent.Name == "PVAndroid" && File.Exists("android.json") &&
                !Directory.Exists(GeradorCidade.Gerado) && !Directory.Exists(Pasta), "use uma cópia Android nova");
            var c = m.config = JsonUtility.FromJson<Config>(File.ReadAllText("android.json"));
            Exigir((c.perfil == "leve" || c.perfil == "equilibrado") && c.revisao.Length == 40 &&
                c.entrada == Hash("../entradas.json") && Hash(GeradorCidade.Fonte) == c.fonte, "entrada divergente");
            Exigir(File.ReadLines("ProjectSettings/ProjectVersion.txt").First().Trim() == "m_EditorVersion: " + m.editor,
                "versão de editor divergente");
            var entrada = JsonUtility.FromJson<Entrada>(File.ReadAllText("../entradas.json"));
            Exigir(entrada.revisao == c.revisao && entrada.perfil == c.perfil && entrada.arquivos.Length > 0,
                "revisão ou perfil divergente");
            // A primeira importação pode atualizar metadados e configurações do editor.
            foreach (var item in entrada.arquivos)
                if (item.arquivo.StartsWith("Assets/", StringComparison.Ordinal) && !item.arquivo.EndsWith(".meta") &&
                    !item.arquivo.StartsWith("Assets/AddressableAssetsData/", StringComparison.Ordinal))
                    Exigir(File.Exists(item.arquivo) && Hash(item.arquivo) == item.sha256, "entrada modificada " + item.arquivo);
            bool leve = c.perfil == "leve";
            m.limite = leve ? 512 : 1024;
            m.medio = leve ? .55f : .8f;
            m.longe = leve ? .45f : .7f;
            ConfigurarPlayer();
            m.arquiteturas = PlayerSettings.Android.targetArchitectures.ToString();
            Directory.CreateDirectory(Pasta);
            File.WriteAllLines(Pasta + "/pacotes.txt", UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()
                .Select(p => p.name + " " + p.version).OrderBy(x => x, StringComparer.Ordinal));
            File.Copy("android.json", Pasta + "/android.json");
            File.Copy("../entradas.json", Pasta + "/entradas.json");
            File.Copy("Assets/PipaVerse/Editor/ConteudoAndroid.cs", Pasta + "/ConteudoAndroid.cs");
            EditorBuildSettings.scenes = Iniciais.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            PrepararAvatar();
            SepararMiniaturas();
            using (log = new StreamWriter(Pasta + "/inventario.jsonl"))
            {
                var fonte = EditorSceneManager.OpenScene(GeradorCidade.Fonte);
                var interacoes = DadosSetoresCidade.Coleta.De(fonte).pacote;
                File.WriteAllText(Pasta + "/interacoes-fonte.json", JsonUtility.ToJson(interacoes));
                Inventario(fonte, "fonte", -1);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                GeradorCidade.SoEntradasDeCena = true;
                var resultado = GeradorCidade.Gerar(null, true);
                Exigir(!resultado.Contains("ERRO") && GeradorCidade.EmDia(out _), resultado);
                AjustarTexturas(leve ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6);
                AssetDatabase.CreateFolder(GeradorCidade.Gerado, "Android");
                foreach (var path in Iniciais) Registrar(EditorSceneManager.OpenScene(path));
                Setores(interacoes);
            }
            Exigir(m.cenas.Any(s => s.dependencias.Any(p => p.StartsWith(Malhas + "/", StringComparison.Ordinal))), "sem redução de malhas");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GeradorCidade.SoEntradasDeCena = false;
            CidadeSetoresCenas.RegistrarDeNovo();
            Empacotar();
        }

        static void ConfigurarPlayer()
        {
            var alvo = NamedBuildTarget.Android;
            var defs = PlayerSettings.GetScriptingDefineSymbols(alvo).Split(';');
            Exigir(defs.Contains("GENIES_SDK") && defs.Contains("PV_OTIMIZADO"), "símbolos de avatar e cidade ausentes");
            PlayerSettings.SetScriptingBackend(alvo, ScriptingImplementation.IL2CPP);
            // 17/12/2026: + X86_64 — no emulador (PC x86) o ARM64 roda traduzido e o tradutor não conhece instruções dos jobs do
            // Unity (SIGILL 0xd50320bf no Background Job). Celular ARM continua usando o ARM64.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            PlayerSettings.Android.bundleVersionCode = Math.Max(7,PlayerSettings.Android.bundleVersionCode);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel28;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] {
                UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetManagedStrippingLevel(alvo, ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCompilerConfiguration(alvo, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.Android, false);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.splitApplicationBinary = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        }

        // Texturas serializadas não passam pelo TextureImporter. Preservar GUID, cores e normais na cópia.
        void SepararMiniaturas()
        {
            const string raiz = "Assets/PipaVerse/Resources";
            const string pasta = "MiniaturasAndroid";
            AssetDatabase.CreateFolder(raiz,pasta);
            var caminhos = new Dictionary<Texture2D,string>();
            foreach (string prefixo in new[]{"","Baixo/"})
            {
                string arquivo = raiz + "/AvatarProprio/" + prefixo + "Catalogo.asset";
                var cat = AssetDatabase.LoadAssetAtPath<PipaVerse.AvatarProprio.CatalogoAvatar>(arquivo);
                Exigir(cat != null,arquivo);
                foreach (var e in cat.entradas)
                {
                    if (e?.icone == null) continue;
                    if (!caminhos.TryGetValue(e.icone,out string chave))
                    {
                        string origem = AssetDatabase.GetAssetPath(e.icone);
                        chave = pasta + "/" + AssetDatabase.AssetPathToGUID(origem);
                        string destino = raiz + "/" + chave + Path.GetExtension(origem);
                        Exigir(AssetDatabase.LoadMainAssetAtPath(origem)==e.icone && AssetDatabase.CopyAsset(origem,destino),origem);
                        if (AssetImporter.GetAtPath(destino) is TextureImporter icone)
                        {
                            var mobile = icone.GetPlatformTextureSettings("Android");
                            mobile.overridden = true;
                            mobile.maxTextureSize = 128;
                            mobile.format = TextureImporterFormat.ASTC_6x6;
                            icone.SetPlatformTextureSettings(mobile);
                            icone.isReadable = false;
                            icone.SaveAndReimport();
                        }
                        Exigir(AssetDatabase.LoadAssetAtPath<Texture2D>(destino),destino);
                        m.derivados.Add(Medir(destino,destino));
                        caminhos.Add(e.icone,chave);
                    }
                    e.miniaturaAndroid = chave;
                    e.icone = null;
                }
                EditorUtility.SetDirty(cat);
                AssetDatabase.SaveAssetIfDirty(cat);
                m.derivados.Add(Medir(arquivo,arquivo));
            }
            Exigir(caminhos.Count > 0,"miniaturas ausentes");
            Debug.Log("[Android] Miniaturas sob demanda: " + caminhos.Count);
        }

        void PrepararAvatar()
        {
            var arquivos = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/AvatarProprio" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".asset"))
                .Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();
            int total = 0;
            foreach (string path in arquivos)
            {
                var original = AssetDatabase.LoadMainAssetAtPath(path) as Texture2D;
                if (!original || Mathf.Max(original.width,original.height) <= 4) continue;
                bool normal = original.format == TextureFormat.BC5 || path.IndexOf("normal",StringComparison.OrdinalIgnoreCase)>=0;
                bool linear = !UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(original.graphicsFormat);
                float fator = Mathf.Min(1f,512f/Mathf.Max(original.width,original.height));
                int w = Mathf.Max(4,Mathf.RoundToInt(original.width*fator));
                int h = Mathf.Max(4,Mathf.RoundToInt(original.height*fator));
                var formato = normal ? TextureFormat.ASTC_4x4 : TextureFormat.ASTC_6x6;
                var anterior = RenderTexture.active;
                var rt = RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,
                    linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                Texture2D nova = null;
                try
                {
                    Graphics.Blit(original,rt);
                    RenderTexture.active = rt;
                    nova = new Texture2D(w,h,TextureFormat.RGBA32,true,linear) {
                        name=original.name, filterMode=original.filterMode, wrapMode=original.wrapMode,
                        anisoLevel=original.anisoLevel };
                    nova.ReadPixels(new Rect(0,0,w,h),0,0);
                    nova.Apply(true,false);
                    EditorUtility.CompressTexture(nova,formato,TextureCompressionQuality.Normal);
                    Exigir(nova.format == formato, path);
                    EditorUtility.CopySerialized(nova,original);
                    EditorUtility.SetDirty(original);
                    AssetDatabase.SaveAssetIfDirty(original);
                    m.derivados.Add(Medir(path,path));
                    m.texturas.Add($"{path} {w}x{h} {formato}");
                }
                finally
                {
                    RenderTexture.active = anterior;
                    RenderTexture.ReleaseTemporary(rt);
                    if (nova) UnityEngine.Object.DestroyImmediate(nova);
                }
                if (++total % 50 == 0) EditorUtility.UnloadUnusedAssetsImmediate();
            }
            Exigir(total > 0,"avatar sem texturas");
        }

        void AjustarTexturas(TextureImporterFormat formato)
        {
            m.formato = formato.ToString();
            // Apenas albedos de superfícies conhecidas, sem máscaras, pele, UI ou dados de CPU.
            foreach (string baseNome in new[] { "asfalto", "calcada_rua", "concreto_skate", "grama_canteiro",
                "passeio_concreto", "piso_intertravado", "telha", "terra", "degrau_cor" })
            foreach (string prefixo in new[] { "", "u_" })
            {
                string path = Texturas + prefixo + baseNome + ".png";
                if (!(AssetImporter.GetAtPath(path) is TextureImporter t) || !t.sRGBTexture || t.isReadable ||
                    t.textureType != TextureImporterType.Default || t.textureShape != TextureImporterShape.Texture2D) continue;
                Aplicar(path, t, m.limite);
            }
            Exigir(m.texturas.Any(x=>x.StartsWith(Texturas,StringComparison.Ordinal)), "sem texturas elegíveis");
            // A escala dos ladrilhos é usada pelo shader. Preservar todos os pixels do atlas.
            string atlas = CidadeSetores.Pasta + "/atlas_setores.png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(atlas);
            Aplicar(atlas, imp, imp.maxTextureSize);

            void Aplicar(string path, TextureImporter t, int limite)
            {
                var a = t.GetPlatformTextureSettings("Android");
                a.maxTextureSize = Math.Min(limite, a.overridden ? a.maxTextureSize : t.maxTextureSize);
                a.overridden = true;
                a.format = formato;
                a.crunchedCompression = false;
                t.SetPlatformTextureSettings(a);
                t.SaveAndReimport();
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Exigir(tex && tex.format.ToString() == m.formato && Math.Max(tex.width, tex.height) <= a.maxTextureSize, path);
                m.texturas.Add($"{path} {tex.width}x{tex.height} {tex.format}");
                m.derivados.Add(Medir(path + ".meta", path + ".meta"));
            }
        }

        static T[] Todos<T>(Scene s) where T : Component =>
            s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

        // Nomes repetidos são comuns. Parear pela posição e consumir cada ocorrência uma vez.
        static void ValidarInteracoes(PacoteDadosSetores fonte, PacoteDadosSetores saida)
        {
            var lugares = saida.lugares.ToLookup(l => l.nome);
            foreach (var grupo in fonte.lugares.GroupBy(l => l.nome))
            {
                var candidatos = lugares[grupo.Key].ToList();
                foreach (var l in grupo)
                {
                    int i = candidatos.FindIndex(x => x.temCaixa == l.temCaixa &&
                        (!l.temCaixa || Vector3.Distance(l.caixa.center, x.caixa.center) <= .01f));
                    Exigir(i >= 0, "lugar ausente ou deslocado " + l.nome);
                    candidatos.RemoveAt(i);
                }
            }
            var marcos = saida.marcos.ToLookup(x => x.nome);
            foreach (var grupo in fonte.marcos.Where(x => DadosSetoresCidade.PrefixosMarco.Any(p =>
                x.nome.StartsWith(p, StringComparison.Ordinal))).GroupBy(x => x.nome))
            {
                var presentes = marcos[grupo.Key].ToList();
                foreach (var item in grupo)
                {
                    int i = presentes.FindIndex(x => Vector3.Distance(item.p, x.p) <= .01f &&
                        Quaternion.Angle(item.rot, x.rot) <= .1f);
                    Exigir(i >= 0, "marco ausente ou deslocado " + item.nome);
                    presentes.RemoveAt(i);
                }
            }
        }

        void Setores(PacoteDadosSetores fonte)
        {
            var nucleo = EditorSceneManager.OpenScene(GeradorCidade.Nucleo);
            var idx = Todos<IndiceCenasSetores>(nucleo).Single();
            int n = idx.enderecos.Length;
            m.celula = idx.celula;
            Exigir(idx.celula == 50 && idx.caixas.Length == n && idx.chaves.Length == n && idx.niveis.Length == n &&
                idx.colisores.Length == n && idx.enderecos.Distinct().Count() == n &&
                Enumerable.Range(0, 3).All(i => idx.niveis.Contains(i)), "índice incompleto");
            var celulas = Todos<SetorCidade>(nucleo).Where(x => x.PorAneis).ToDictionary(x => x.chave);
            var dados = Todos<DadosSetoresCidade>(nucleo).Single().dados;
            ValidarInteracoes(fonte, dados);
            var enderecos = new HashSet<string>(idx.enderecos);
            foreach (string chave in dados.marcos.Select(x => x.setor).Concat(dados.lugares.Select(x => x.setor))
                .Concat(dados.lampadas.Select(x => x.setor)).Concat(dados.setorPiso))
                Exigir(string.IsNullOrEmpty(chave) || enderecos.Contains(chave), "referência de interação " + chave);
            File.WriteAllText(Pasta + "/interacoes.json", JsonUtility.ToJson(dados));
            var pendentes = new HashSet<(Vector2Int, int)>();
            foreach (var cel in celulas.Values)
                for (int j = 0; j < 3; j++)
                    if (!string.IsNullOrEmpty(cel.cenas[j])) pendentes.Add((cel.chave, j));

            for (int i = 0; i < n; i++)
            {
                string nome = idx.enderecos[i];
                int nivel = idx.niveis[i];
                var s = EditorSceneManager.OpenScene($"{CidadeSetoresCenas.PastaCenas}/{nome}.unity", OpenSceneMode.Additive);
                var setor = Todos<SetorConteudo>(s).Single();
                Exigir(setor.endereco == nome && setor.nivel == nivel && setor.chaves.Contains(idx.chaves[i]) &&
                    setor.inicio.Length == setor.chaves.Length + 1 && setor.inicio[0] == 0 &&
                    setor.inicio.Last() == setor.renderers.Length && setor.renderers.All(r => r && r.gameObject.scene == s), nome);
                var caixa = idx.caixas[i];
                for (int j = 0; j < setor.chaves.Length; j++)
                {
                    var k = setor.chaves[j];
                    Exigir(pendentes.Remove((k, nivel)) && celulas[k].cenas[nivel] == nome &&
                        setor.inicio[j] <= setor.inicio[j + 1], nome + " " + k);
                    for (int r = setor.inicio[j]; r < setor.inicio[j + 1]; r++)
                    {
                        var b = setor.renderers[r].bounds;
                        caixa.Encapsulate(b);
                        celulas[k].caixa.Encapsulate(b);
                    }
                    EditorUtility.SetDirty(celulas[k]);
                }
                foreach (var col in Todos<Collider>(s)) if (col.enabled && col.gameObject.activeInHierarchy) caixa.Encapsulate(col.bounds);
                Exigir(float.IsFinite(caixa.size.sqrMagnitude) && caixa.size.sqrMagnitude > 0 &&
                    float.IsFinite(caixa.center.sqrMagnitude), nome);
                idx.caixas[i] = caixa;
                Registrar(s, nivel, caixa, setor.chaves);
                EditorSceneManager.CloseScene(s, true);
            }
            Exigir(pendentes.Count == 0, "células sem cena");
            EditorSceneManager.MarkSceneDirty(nucleo);
            Exigir(EditorSceneManager.SaveScene(nucleo), nucleo.path);
            Registrar(nucleo);
        }

        void Registrar(Scene s, int nivel = -1, Bounds caixa = default, Vector2Int[] chaves = null)
        {
            string nome = s.name;
            if (Inventario(s, nome, nivel))
            {
                EditorSceneManager.MarkSceneDirty(s);
                Exigir(EditorSceneManager.SaveScene(s), s.path);
            }
            var deps = AssetDatabase.GetDependencies(s.path, true).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Exigir(!deps.Contains(GeradorCidade.Fonte) && !deps.Any(p => p != s.path && p.EndsWith(".unity")), s.path);
            m.cenas.Add(new Cena { endereco = nome, caminho = s.path, nivel = nivel, caixa = caixa, celulas = chaves,
                colisores = Todos<Collider>(s).Length, sha256 = Hash(s.path), dependencias = deps,
                bytesEstimados = deps.Where(File.Exists).Sum(p => new FileInfo(p).Length) });
        }

        static int Triangulos(Mesh mesh) => mesh == null ? 0 :
            Enumerable.Range(0, mesh.subMeshCount).Sum(i => (int)mesh.GetIndexCount(i) / 3);

        bool Inventario(Scene s, string nome, int nivel)
        {
            bool mudou = false;
            foreach (var mb in Todos<MonoBehaviour>(s)) Exigir(mb, "script ausente em " + s.path);
            var renderers = Todos<Renderer>(s);
            var ids = new GlobalObjectId[renderers.Length];
            GlobalObjectId.GetGlobalObjectIdsSlow(renderers, ids);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                foreach (var mat in r.sharedMaterials)
                    if (mat) Exigir(mat.shader && mat.shader.name != "Hidden/InternalErrorShader" &&
                        mat.shader.isSupported && !ShaderUtil.ShaderHasError(mat.shader), mat.name);
                var mf = r is MeshRenderer ? r.GetComponent<MeshFilter>() : null;
                Mesh antes = mf ? mf.sharedMesh : (r as SkinnedMeshRenderer)?.sharedMesh;
                var visual = new Visual { endereco = nome, nome = r.name, camada = r.gameObject.layer,
                    id = ids[i].ToString(), mundo = r.localToWorldMatrix,
                    caixa = r.bounds, antes = Triangulos(antes), original = antes ? AssetDatabase.GetAssetPath(antes) : "" };
                Mesh depois = antes;
                if (nivel > 0 && mf && antes && visual.antes >= 128)
                {
                    depois = Simplificar(antes, nivel, visual.antes);
                    if (depois != antes)
                    {
                        mf.sharedMesh = depois;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(mf);
                        EditorUtility.SetDirty(mf);
                        mudou = true;
                    }
                }
                visual.derivado = depois ? AssetDatabase.GetAssetPath(depois) : "";
                visual.depois = Triangulos(depois);
                log.WriteLine(JsonUtility.ToJson(visual));
            }
            return mudou;
        }

        Mesh Simplificar(Mesh fonte, int nivel, int tris)
        {
            if (!fonte.isReadable || fonte.blendShapeCount > 0 || fonte.bindposeCount > 0 ||
                Enumerable.Range(0, fonte.subMeshCount).Any(i => fonte.GetTopology(i) != MeshTopology.Triangles) ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(fonte, out string guid, out long local)) return fonte;
            string path = $"{Malhas}/{nivel}_{guid}_{local}.asset";
            if (cache.TryGetValue(path, out var anterior)) return anterior ? anterior : fonte;
            var sim = new MeshSimplifier(fonte);
            var opts = sim.SimplificationOptions;
            opts.PreserveBorderEdges = opts.PreserveUVSeamEdges = opts.PreserveUVFoldoverEdges = true;
            sim.SimplificationOptions = opts;
            sim.SimplifyMesh(nivel == 1 ? m.medio : m.longe);
            var nova = sim.ToMesh();
            nova.RecalculateBounds();
            var b = fonte.bounds;
            b.Expand(.01f);
            if (nova.subMeshCount != fonte.subMeshCount || Triangulos(nova) >= tris ||
                !b.Contains(nova.bounds.min) || !b.Contains(nova.bounds.max) ||
                Enumerable.Range(0, nova.subMeshCount).Any(i => nova.GetIndexCount(i) == 0))
            {
                UnityEngine.Object.DestroyImmediate(nova);
                cache[path] = null;
                return fonte;
            }
            nova.bounds = fonte.bounds;
            nova.name = fonte.name;
            nova.Optimize();
            AssetDatabase.CreateAsset(nova, path);
            m.derivados.Add(Medir(path, path));
            cache[path] = nova;
            return nova;
        }

        void Empacotar()
        {
            var aa = AddressableAssetSettingsDefaultObject.Settings;
            var entradas = aa.groups.Where(g => g).SelectMany(g => g.entries).ToLookup(e => e.address);
            foreach (var cena in m.cenas.Where(x => !Iniciais.Contains(x.caminho)))
                Exigir(entradas[cena.endereco].Single().AssetPath == cena.caminho, cena.endereco);
            Exigir(m.cenas.Count - 3 == aa.FindGroup("SetoresCidade").entries.Count, "setores inesperados");
            aa.BuildRemoteCatalog = false;
            aa.OverridePlayerVersion = m.config.entrada.Substring(0, 16) + "-" + m.config.perfil;
            aa.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;
            // 17/12/2026: os bundles saíam sem compressão (1987 MB crus no APK). LZ4 = carga por partes sem descompactar tudo.
            foreach (var g in aa.groups.Where(g => g))
            {
                var s = g.GetSchema<UnityEditor.AddressableAssets.Settings.GroupSchemas.BundledAssetGroupSchema>();
                if (s == null) continue;
                s.Compression = UnityEditor.AddressableAssets.Settings.GroupSchemas.BundledAssetGroupSchema.BundleCompressionMode.LZ4;
                EditorUtility.SetDirty(s);
            }
            EditorUtility.SetDirty(aa);
            AssetDatabase.SaveAssets();
            ProjectConfigData.GenerateBuildLayout = true;
            AddressableAssetSettings.BuildPlayerContent(out var conteudo);
            Exigir(conteudo != null && string.IsNullOrEmpty(conteudo.Error), conteudo?.Error ?? "Addressables");
            // 17/12/2026: com a Library reaproveitada ficam layouts de builds anteriores; vale o desta build (o mais novo).
            File.Copy(Directory.GetFiles(Addressables.BuildReportPath, "buildlayout_*.json").OrderByDescending(File.GetLastWriteTimeUtc).First(), Pasta + "/layout.json");
            var raiz = Addressables.BuildPath.TrimEnd('/', '\\');
            foreach (var arq in Directory.GetFiles(raiz, "*", SearchOption.AllDirectories))
            {
                var destino = Pasta + "/aa/" + arq.Substring(raiz.Length + 1);
                Directory.CreateDirectory(Path.GetDirectoryName(destino));
                File.Copy(arq, destino);
            }
            Exigir(Directory.GetFiles(Pasta + "/aa", "catalog*").Length > 0 &&
                Directory.GetFiles(Pasta + "/aa", "*.bundle", SearchOption.AllDirectories).Length > 0, "catálogo local incompleto");
            // 17/12/2026: com a Library reaproveitada, o projeto Gradle guardava os bundles das builds anteriores (1987 MB velhos +
            // 1332 MB novos → "Archive's size exceeds the limit of 4GByte"). O BuildPlayer copia o aa desta build de novo.
            const string gradleAa = "Library/Bee/Android/Prj/IL2CPP/Gradle/unityLibrary/src/main/assets/aa";
            if (Directory.Exists(gradleAa)) Directory.Delete(gradleAa, true);
            Exigir(!Directory.Exists(gradleAa), "aa velho no Gradle");
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = Iniciais, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android,
                locationPathName = Pasta + "/PipaVerse.apk", options = BuildOptions.None });
            Exigir(report.summary.result == BuildResult.Succeeded && File.Exists(Pasta + "/PipaVerse.apk"), "APK");
            Exigir(Hash(GeradorCidade.Fonte) == m.config.fonte && m.cenas.All(s => Hash(s.caminho) == s.sha256),
                "cenas alteradas durante a geração");
            foreach (var path in Directory.GetFiles(Pasta, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
                m.saidas.Add(Medir(path, path.Substring(Pasta.Length + 1).Replace('\\', '/')));
            File.WriteAllText(Pasta + "/manifesto.json", JsonUtility.ToJson(m, true));
        }
    }
}
