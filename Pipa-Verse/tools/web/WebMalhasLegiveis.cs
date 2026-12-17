#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>
    /// 04/11/2026 (agente G, "malhas-legiveis"): desliga o Read/Write (m_IsReadable) das malhas da BUILD que nenhum script lê na
    /// CPU em runtime. Só na cópia PipaVerse-Web; o projeto principal não muda. Malha não legível sobe para a GPU e a cópia da CPU
    /// é solta (na cidade eram ~1,9 GB de cópias, medido pelo MemoriaRelatorio do agente F).
    ///
    /// Continua legível (exceção) toda malha que algum script lê ou altera em runtime — cada regra traz o arquivo:linha:
    ///   1. Pele/forma: malha com ossos (bindposes) ou blend shapes, ou usada por SkinnedMeshRenderer (BakeMesh, FormaCorpo, RoupasGenies…).
    ///   2. Pastas de personagem, roupa, acessório, pipa, skate, bike, veículo, objetos na mão, Resources (carregado e lido por script).
    ///   3. Tudo que é carregado/instanciado em runtime: dependências de Resources, de entradas Addressables que não são cena e de
    ///      prefabs/ScriptableObjects referenciados por campos de scripts nas cenas (props dos moradores, catálogo, carros, acessórios).
    ///   4. Objetos da cena lidos pelo NOME/componente: água (AguaMundo), quadra de basquete, engradado da oficina, carros parados,
    ///      skate, objetos de rua que tombam/quebram (TabelaObjetosRua → FraturaProcedural/ObjetoDeRua/ObjetoQuebravel), sistemas de
    ///      partícula com malha, Cloth.
    /// O resto (chão, calçadas, ruas, casas, LODs, cirurgia — com MeshCollider já montado na cena: o Unity pré-cozinha a colisão na
    /// build, PlayerSettings.bakeCollisionMeshes = 1, também no Addressables/SBP) perde o Read/Write.
    /// Rodar DEPOIS de WebCirurgia/WebCorte/WebLod/setores (eles copiam o m_IsReadable da fonte ao criar) e ANTES de BuildWindows.Gerar.
    /// Relatório: tools/web/relatorio_malhas_legiveis.txt; lista para reverter: tools/web/malhas_legiveis_desligadas.txt.
    /// </summary>
    public static class WebMalhasLegiveis
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string ArqRel = "relatorio_malhas_legiveis.txt", ArqLista = "malhas_legiveis_desligadas.txt";

        /// <summary>Pastas (caminho do asset, ou da FONTE quando é malha gerada em WebGerado/Lod|Cirurgia) que ficam legíveis.</summary>
        static readonly (string trecho, string motivo)[] Pastas =
        {
            ("/AvatarProprio/", "avatar: AvatarMontado.cs:199-593, FormaCorpo.cs:243-300, CabeloSobChapeu.cs:82-235, TingirRoupas.cs:347-357"),
            ("/Personagens/", "personagens: BakeMesh/ossos — AvatarJogador.cs:250, PesNoChao.cs:159, Pegada.cs:38, Telefonando.cs:61"),
            ("Assets/Genies/", "Genies: RoupasGenies.cs:73 (FormaCorpo.Malha), RoupaArtForge.cs:37-67, SemPenetracao.cs:100-104, AderecosNpc.cs:87-99"),
            ("/Acessorios/", "acessórios: Vestuario.cs:82-631 (vértices/Instantiate da malha)"),
            ("Objetos dos npcs", "acessórios: Vestuario.cs:82-631"),
            ("/Otimizado/", "objetos na mão/loja: JogoCenasLoja.cs:937-969, PegadaNaMao.cs:247, VitrinePrevia.cs:523-599"),
            ("/Lojas/", "loja: JogoCenasLoja.cs:906-969, VitrinePrevia.cs:442-450"),
            ("/PipasModelos/", "pipas: PipaRealista.cs:362-439, SimboloPipa.cs:272, JogoTrabalhoPipa.cs:369-419"),
            ("/PipaRealista", "pipas: PipaRealista.cs:112,362-439, JogoTrabalhoPipa.cs:436"),
            ("/Resources/", "Resources (carregado e lido por script em runtime)"),
            ("/Veiculos/", "veículos: DanoVeiculo.cs:141-171, AtropelamentoTrafego.cs:220-222, TrafegoCidade.cs:709-713"),
            ("Vehicle_Essentials", "veículos: DanoVeiculo.cs:141-171, AtropelamentoTrafego.cs:220-222"),
            ("SimpleBikeControl", "bike: Skate.cs/Planador.cs (malha montada) e DesencaixeCorpo"),
            ("SkateBoard", "skate: JogoSkate.cs:118-142, Skate.cs:745-837,1075-1076, VitrinePrevia.cs:596-599"),
            ("Animals!", "animais (pele): BakeMesh/ossos"),
            ("/Animais/", "animais (pele): BakeMesh/ossos"),
        };

        /// <summary>Objetos da cena lidos pelo nome (o nome do objeto começa com / é igual a).</summary>
        static readonly (string nome, bool exato, string motivo)[] Nomes =
        {
            ("Lago_agua", true, "AguaMundo.cs:13,25 (vértices/triângulos da superfície da água)"),
            ("Riacho_agua", true, "AguaMundo.cs:13,25"),
            ("Quadra_piso_tabelas", true, "QuadraBasquete.cs:50,64-75 (Instantiate + vertices da quadra)"),
            ("crate_1", false, "JogoTrabalhoPipa.cs:481-495 (engradado da oficina vira colisor novo em runtime)"),
            ("carro_", false, "TrafegoCidade.cs:700-713 (MeshCollider convexo criado em runtime nos carros parados)"),
            ("Skating_Board", false, "JogoSkate.cs:118-142, VitrinePrevia.cs:593-599 (divide o shape)"),
            ("sacola", false, "JogoCenasLoja.cs:937-938 (laços da rabiola)"),
            // 01/12/2026 (bug 5 meio-fio sem lateral + toldos com espessura): corrigidos em runtime, leem vértices/triângulos
            ("Calcadas", false, "CorrecaoCalcadas.cs (vira paredes e cria a saia do meio-fio em runtime)"),
            ("Canteiros_centrais", false, "CorrecaoCalcadas.cs"),
            ("Ilhas_rotatorias", false, "CorrecaoCalcadas.cs"),
            ("Quadras_novas_lotes", false, "CorrecaoCalcadas.cs"),
            ("Pracas_novas", false, "CorrecaoCalcadas.cs"),
            ("Parques_trilhas", false, "CorrecaoCalcadas.cs"),
            ("Parques_novos", false, "CorrecaoCalcadas.cs"),
            ("Lotes_predios_removidos", false, "CorrecaoCalcadas.cs"),
            ("Toldo_", false, "CorrecaoToldos.cs (engrossa a lona, abas e bainha em runtime)"),
            ("Toldos", false, "CorrecaoToldos.cs"),
        };

        /// <summary>01/12/2026: a malha (pelo nome do objeto ou da malha) é lida em runtime por CorrecaoCalcadas/CorrecaoToldos e
        /// precisa continuar com Read/Write — usado também pelo recorte de pisos (WebSetoresCenas.RecortarPisos).</summary>
        public static bool LidaPelaCorrecaoMalhas(string nomeObjeto, string nomeMalha)
        {
            foreach (var p in PipaVerse.Mundo.CorrecaoCalcadas.Prefixos)
                if (nomeObjeto != null && nomeObjeto.StartsWith(p, System.StringComparison.Ordinal)) return true;
            if (nomeObjeto != null && (nomeObjeto.StartsWith("Toldo_", System.StringComparison.Ordinal) || nomeObjeto.StartsWith("Toldos", System.StringComparison.Ordinal))) return true;
            return nomeMalha != null && (nomeMalha.StartsWith("Toldo_lona", System.StringComparison.Ordinal) || nomeMalha.StartsWith("Toldos", System.StringComparison.Ordinal));
        }

        /// <summary>03/12/2026 (item 01, "fios que ainda podem virar pontinho de longe"): prefixos do material dos fios — a mesma regra do
        /// FiosLod.EhFio (FiosLod.cs: <c>m.name.StartsWith("Cabo_") || m.name.StartsWith("CF_Fio")</c>). O FiosLod engrossa a malha do
        /// fio em runtime (lê vertices/normals; só se <c>m.isReadable</c>); sem Read/Write o fio não engrossa e vira pontinho de longe.</summary>
        public static readonly string[] PrefixosFio = { "Cabo_", "CF_Fio" };

        /// <summary>03/12/2026 (item 01): o renderizador é de fio (algum material começa com <see cref="PrefixosFio"/>) e a malha dele
        /// precisa continuar com Read/Write. Regra por material: cobre fios novos sem lista. Usado também pelo WebSetoresCenas.
        /// Ex.: <c>if (WebMalhasLegiveis.EhRendererDeFio(mr)) ...</c></summary>
        public static bool EhRendererDeFio(Renderer r)
        {
            if (r == null) return false;
            foreach (var m in r.sharedMaterials)
                if (m != null) foreach (var p in PrefixosFio) if (m.name.StartsWith(p, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Componentes (nome do tipo) cujo objeto e filhos têm a malha lida em runtime.</summary>
        static readonly (string tipo, string motivo)[] Componentes =
        {
            ("DanoVeiculo", "DanoVeiculo.cs:141-171 (amassa a malha)"),
            ("AtropelamentoTrafego", "AtropelamentoTrafego.cs:220-222"),
            ("Motorista", "veículo do trânsito: DanoVeiculo/AtropelamentoTrafego"),
            ("CarroDirigivel", "veículo: DanoVeiculo.cs:141"),
            ("Skate", "Skate.cs:1075-1076"),
            ("Planador", "Planador.cs:394-445"),
            ("ObjetoDeRua", "ObjetoDeRua.cs:264-278"),
            ("ObjetoQuebravel", "ObjetoQuebravel.cs:162, FraturaProcedural.cs:94-102"),
        };

        // -------------------------------------------------------------------------------------------------------------------

        [MenuItem("Pipa Verse/Web/4c Malhas legíveis: desligar Read/Write")]
        public static void Aplicar() => Rodar(true);

        [MenuItem("Pipa Verse/Web/4c Malhas legíveis: só medir")]
        public static void Medir() => Rodar(false);

        /// <summary>Volta a ligar o Read/Write das malhas da última aplicação (lista em malhas_legiveis_desligadas.txt).</summary>
        [MenuItem("Pipa Verse/Web/4c Malhas legíveis: reverter")]
        public static void Reverter()
        {
            if (!File.Exists(Rel + ArqLista)) { Debug.LogWarning("[Web] sem lista de malhas desligadas"); return; }
            int n = 0;
            // 05/11 (agente M): em lotes, salvando e soltando a memória entre eles (antes carregava tudo de uma vez)
            var caminhos = File.ReadAllLines(Rel + ArqLista).Where(l => l.StartsWith("Assets/")).Distinct().ToList();
            for (int i = 0; i < caminhos.Count; i += LotePastas)
            {
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var p in caminhos.Skip(i).Take(LotePastas))
                        if (AssetImporter.GetAtPath(p) is ModelImporter mi) { if (!mi.isReadable) { mi.isReadable = true; mi.SaveAndReimport(); n++; } }
                        else foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>()) if (Marcar(m, true)) n++;
                }
                finally { AssetDatabase.StopAssetEditing(); }
                AssetDatabase.SaveAssets();
                Liberar();
            }
            Debug.Log($"[Web] malhas legíveis revertidas: {n}");
        }

        // -------------------------------------------------------------------------------------------------------------------

        /// <summary>Tamanho da cópia da CPU que some quando a malha deixa de ser legível (vértices + índices).</summary>
        static long Cpu(Mesh m)
        {
            long b = 0;
            try
            {
                for (int s = 0; s < m.vertexBufferCount; s++) b += (long)m.GetVertexBufferStride(s) * m.vertexCount;
                long idx = 0; for (int s = 0; s < m.subMeshCount; s++) idx += m.GetIndexCount(s);
                b += idx * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
            }
            catch { }
            return b;
        }

        static bool Marcar(Mesh m, bool legivel)
        {
            using (var so = new SerializedObject(m))
            {
                var pr = so.FindProperty("m_IsReadable");
                if (pr == null || pr.boolValue == legivel) return false;
                pr.boolValue = legivel; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(m); return true;
            }
        }

        /// <summary>Malha gerada pelo pipeline (WebGerado/Lod|Cirurgia/Malhas: nome começa com o GUID da fonte): caminho da fonte.</summary>
        static string Origem(string p)
        {
            if (!p.StartsWith("Assets/WebGerado/")) return p;
            var nome = Path.GetFileName(p);
            if (nome.Length < 33 || nome[32] != '_') return p;
            var g = nome.Substring(0, 32);
            if (!g.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return p;
            var o = AssetDatabase.GUIDToAssetPath(g);
            return string.IsNullOrEmpty(o) ? p : o;
        }

        static readonly HashSet<string> Primitivos = new HashSet<string> { "float", "int", "double", "bool", "string", "char", "UInt8", "SInt8", "UInt16", "SInt16", "UInt32", "SInt32", "UInt64", "SInt64", "Vector2", "Vector3", "Vector4", "Vector2f", "Vector3f", "Vector4f", "Quaternion", "Quaternionf", "Color", "ColorRGBA", "Matrix4x4", "Matrix4x4f", "Rect", "Rectf", "Bounds", "AnimationCurve", "Gradient", "LayerMask", "Keyframe", "byte", "long", "short" };

        /// <summary>Prefabs/ScriptableObjects (assets) referenciados por campos de scripts: são instanciados/lidos em runtime.</summary>
        static void Referencias(MonoBehaviour mb, HashSet<string> raizes)
        {
            if (mb == null) return;
            using (var so = new SerializedObject(mb))
            {
                var it = so.GetIterator(); bool entrar = true;
                while (it.Next(entrar))
                {
                    entrar = it.propertyType == SerializedPropertyType.Generic && !(it.isArray && Primitivos.Contains(it.arrayElementType));
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.name == "m_Script") continue;
                    var o = it.objectReferenceValue;
                    if (o == null || !(o is GameObject || o is Component || (o is ScriptableObject && !(o is MonoScript)))) continue;
                    if (!EditorUtility.IsPersistent(o)) continue;
                    var p = AssetDatabase.GetAssetPath(o);
                    if (!string.IsNullOrEmpty(p) && !p.EndsWith(".unity")) raizes.Add(p);
                }
            }
        }

        // ---------- 05/11/2026 (agente M, "pico de RAM"): nada de referência a Mesh/GameObject guardada em lista longa.
        // A versão anterior guardava as Mesh em Dictionary/HashSet/List (fica, naCena, desligar, glb, listaFica) e carregava
        // TODAS as malhas de TODAS as dependências da build (LoadAllAssetsAtPath) com a cidade aberta: referência C# é raiz para o
        // UnloadUnusedAssets, então nada era solto (build de 05/11: 3,86 GB -> 11,27 GB só nesta etapa, ~19,3 GB no processo).
        // Agora: identidade da malha = "guid:localId" (string), a cidade é fechada antes da etapa 4 e as malhas são lidas em lotes
        // de LotePastas arquivos (ou LoteBytes de malha), soltando tudo entre os lotes. O RESULTADO (quais malhas desligam, quais
        // ficam e por quê) é o mesmo: as mesmas regras, na mesma ordem, sobre os mesmos objetos.

        /// <summary>Arquivos lidos por lote antes de soltar a memória (etapas 4 e 5).</summary>
        const int LotePastas = 48;
        /// <summary>Bytes de malha (cópia da CPU) lidos por lote antes de soltar a memória.</summary>
        const long LoteBytes = 384L * 1024 * 1024;
        /// <summary>Lista para o WebGlbNaoLegivel (build): malhas de .glb/.gltf que só não desligam porque o glTFast não tem Read/Write.</summary>
        public const string ArqGlb = "malhas_glb_candidatas.txt";

        /// <summary>Identidade estável da malha em arquivo ("guid:localId"); null para malha embutida na cena/sem arquivo.
        /// Ex.: <c>var k = WebMalhasLegiveis.Chave(mf.sharedMesh);</c></summary>
        public static string Chave(Object o)
        {
            if (o == null) return null;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string guid, out long id) || string.IsNullOrEmpty(guid)) return null;
            return guid + ":" + id;
        }

        /// <summary>Solta os objetos carregados que ninguém mais usa (sem referência C# guardada, eles saem de verdade).</summary>
        static void Liberar()
        {
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            EditorUtility.UnloadUnusedAssetsImmediate();
            System.GC.Collect();
        }

        static void Guardar(Dictionary<string, string> fica, Mesh m, string motivo)
        {
            var k = Chave(m);
            if (k == null || fica.ContainsKey(k)) return;
            fica[k] = motivo;
        }

        static void GuardarArvore(Dictionary<string, string> fica, Transform t, string motivo)
        {
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) Guardar(fica, mf.sharedMesh, motivo);
            foreach (var mc in t.GetComponentsInChildren<MeshCollider>(true)) Guardar(fica, mc.sharedMesh, motivo);
            foreach (var sk in t.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Guardar(fica, sk.sharedMesh, motivo);
        }

        /// <summary>Uma malha avaliada na etapa 4 (só texto e números — nenhuma referência ao objeto).</summary>
        struct Reg { public string p, chave, nome, motivo; public long b; }

        static void Rodar(bool mudar)
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            var sb = new StringBuilder();
            if (EditorApplication.isPlaying) { Debug.LogError("[Web] malhas legíveis: saia do Play antes"); return; }
            // abre as cenas em modo Single: cena aberta com mudança não salva (ex.: setores gerados sem salvar) seria perdida
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty && !Application.isBatchMode)
                { Debug.LogError("[Web] malhas legíveis: há cena aberta com mudança não salva — salve ou descarte antes"); return; }
            var cenaAntes = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            long memIni = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(), memPico = memIni;
            void Medir() { long a = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(); if (a > memPico) memPico = a; }
            // ---------- 1. cenas da build (Build Settings + cenas Addressables) e raízes de runtime
            var cenas = EditorBuildSettings.scenes.Where(c => c.enabled && File.Exists(c.path)).Select(c => c.path).ToList();
            var raizes = new HashSet<string>();
            var aa = AddressableAssetSettingsDefaultObject.Settings;
            if (aa != null)
                foreach (var g in aa.groups)
                {
                    if (g == null) continue;
                    // 06/11/2026 (agente UU): os grupos de LAYOUT do WebSetoresCenas (assets usados por mais de uma cena, postos explícitos só para
                    // não duplicar nos bundles) não são carregados por código (nenhum LoadAssetAsync no jogo): só as cenas deles contam
                    bool soLayout = g.Name == "CidadeCompartilhado" || g.Name == "SetoresCompartilhados";
                    foreach (var e in g.entries)
                    {
                        var p = e.AssetPath; if (string.IsNullOrEmpty(p)) continue;
                        if (AssetDatabase.IsValidFolder(p)) { foreach (var q in AssetDatabase.FindAssets("", new[] { p }).Select(AssetDatabase.GUIDToAssetPath)) if (q.EndsWith(".unity")) cenas.Add(q); else if (!AssetDatabase.IsValidFolder(q) && !soLayout) raizes.Add(q); }
                        else if (p.EndsWith(".unity")) cenas.Add(p); else if (!soLayout) raizes.Add(p);
                    }
                }
            aa = null;
            cenas = WebTexturasGpu.Filtrar(cenas.Distinct().ToList());   // 06/11 (UU): antes da divisão, sem as cenas de setor velhas
            var resources = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.Contains("/Resources/") && !p.Contains("/Editor/") && !AssetDatabase.IsValidFolder(p)).ToList();
            int raizesAddr = raizes.Count;

            // ---------- 2. percorre as cenas: regras por nome/componente/pele e campos de script (chaves, não objetos)
            var fica = new Dictionary<string, string>();
            int nObjRua = 0;
            int semCaminho = 0; long cpuSemCaminho = 0;
            foreach (var c in cenas)
            {
                var cena = EditorSceneManager.OpenScene(c, OpenSceneMode.Single);
                // a tabela padrão é CreateInstance (não persistente): o OpenScene Single a destrói — pegar de novo a cada cena
                var tab = PipaVerse.GTA4.TabelaObjetosRua.Atual;
                // malhas da cena (para contar as embutidas sem arquivo): o conjunto morre com a cena
                var naCena = new HashSet<Mesh>();
                foreach (var raiz in cena.GetRootGameObjects())
                    foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                    {
                        var go = t.gameObject; var nome = go.name;
                        var mf = go.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) naCena.Add(mf.sharedMesh);
                        var mc = go.GetComponent<MeshCollider>(); if (mc != null && mc.sharedMesh != null) naCena.Add(mc.sharedMesh);
                        var sk = go.GetComponent<SkinnedMeshRenderer>();
                        if (sk != null) { naCena.Add(sk.sharedMesh); Guardar(fica, sk.sharedMesh, "SkinnedMeshRenderer na cena: BakeMesh/ossos (SemPenetracao.cs:102, ChuvaNoNpc.cs:354, PesNoChao.cs:159, AvatarJogador.cs:250)"); }
                        // 03/12/2026 (item 01): malha de fio (material Cabo_*/CF_Fio*) fica legível — FiosLod.cs (Grossa: engrossa a <200 m)
                        if (mf != null && mf.sharedMesh != null && EhRendererDeFio(go.GetComponent<MeshRenderer>()))
                            Guardar(fica, mf.sharedMesh, "fio (material Cabo_/CF_Fio): FiosLod.cs Grossa (lê vértices/normais e engrossa o cabo a <200 m)");
                        foreach (var (n, exato, motivo) in Nomes)
                            if (exato ? nome == n : nome.StartsWith(n)) { GuardarArvore(fica, t, $"objeto \"{n}\": {motivo}"); break; }
                        foreach (var mb in go.GetComponents<MonoBehaviour>())
                        {
                            if (mb == null) continue;
                            var tn = mb.GetType().Name;
                            foreach (var (tipo, motivo) in Componentes) if (tn == tipo) GuardarArvore(fica, t, $"componente {tipo}: {motivo}");
                            Referencias(mb, raizes);
                        }
                        if (tab != null && nome.Length > 0 && nome.Length <= 80)
                        {
                            var f = tab.Achar(nome, null);
                            if (f != null && f.tomba) { GuardarArvore(fica, t, $"objeto de rua \"{f.tipo}\" (InstaladorObjetosRua.cs:62-67 → ObjetoDeRua.cs:264-278, ObjetoQuebravel.cs:162, FraturaProcedural.cs:94-102,396,436)"); nObjRua++; }
                        }
                        var ps = go.GetComponent<ParticleSystem>();
                        if (ps != null)
                        {
                            var sh = ps.shape;
                            if (sh.enabled && sh.mesh != null) { naCena.Add(sh.mesh); Guardar(fica, sh.mesh, "forma de partícula com malha (o Unity lê a malha na CPU)"); }
                            var pr = go.GetComponent<ParticleSystemRenderer>();
                            if (pr != null && pr.renderMode == ParticleSystemRenderMode.Mesh)
                            {
                                var ms = new Mesh[pr.meshCount]; pr.GetMeshes(ms);
                                foreach (var m in ms) if (m != null) { naCena.Add(m); Guardar(fica, m, "partícula de malha (montada na CPU sem instancing)"); }
                            }
                        }
                        if (go.GetComponent<Cloth>() != null) GuardarArvore(fica, t, "Cloth (simulação na CPU)");
                    }
                foreach (var m in naCena.Where(x => x != null && x.isReadable && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(x)))) { semCaminho++; cpuSemCaminho += Cpu(m); }
                naCena = null; tab = null;
                Medir();
            }
            // fecha a última cena (a cidade inteira ficava na memória à toa durante a etapa 4)
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Liberar();
            long memSemCena = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();

            // ---------- 3. dependências: o que vai na build e o que é carregado/instanciado em runtime
            var depRuntime = new HashSet<string>(AssetDatabase.GetDependencies(resources.Concat(raizes).ToArray(), true));
            var depBuild = new HashSet<string>(AssetDatabase.GetDependencies(cenas.ToArray(), true));
            depBuild.UnionWith(depRuntime);

            // ---------- 4. decide malha a malha, em lotes de arquivos (só registros de texto ficam guardados)
            long cpuAntes = 0, cpuDepois = 0, cpuDesl = 0; int nAntes = 0, nDepois = 0, nDesl = 0;
            var porMotivo = new Dictionary<string, (int n, long b)>();
            var desligar = new List<Reg>();
            var modelos = new Dictionary<string, (long b, int n)>();   // caminho do modelo FBX/OBJ -> bytes, malhas
            var ordemModelos = new List<string>();                     // ordem de inserção (lista e relatório como antes)
            var glb = new List<Reg>();
            var listaFica = new List<Reg>();
            var jaDesligadas = new HashSet<string>(File.Exists(Rel + ArqLista) ? File.ReadAllLines(Rel + ArqLista) : new string[0]);
            var religar = new List<Reg>();
            int noLote = 0, lotes = 0, modelosJaDesligados = 0; long bytesLote = 0;
            foreach (var p in depBuild)
            {
                if (!p.StartsWith("Assets/")) continue;   // Packages/ é imutável
                var ext = Path.GetExtension(p).ToLowerInvariant();
                if (ext == ".unity" || ext == ".cs" || ext == ".shader" || ext == ".png" || ext == ".jpg" || ext == ".tga" || ext == ".mat" || ext == ".wav" || ext == ".mp3" || ext == ".ogg" || ext == ".anim" || ext == ".controller") continue;
                var imp = AssetImporter.GetAtPath(p);
                bool ehModelo = imp is ModelImporter, ehGlb = ext == ".glb" || ext == ".gltf";
                if (!ehModelo && !ehGlb && ext != ".asset" && ext != ".prefab" && ext != ".mesh") continue;
                // modelo já sem Read/Write: todas as malhas dele seriam puladas (legivel = importer.isReadable) — nem carrega
                if (ehModelo && !((ModelImporter)imp).isReadable) { modelosJaDesligados++; continue; }
                imp = null;
                var malhas = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>().ToList();
                noLote++;
                if (malhas.Count > 0)
                {
                    var origem = Origem(p);
                    bool naPasta = Pastas.Any(x => origem.Contains(x.trecho));
                    foreach (var m in malhas)
                    {
                        var k = Chave(m);
                        bool emFica = k != null && fica.ContainsKey(k);
                        bool legivel = ehModelo || m.isReadable;   // modelo aqui = importador legível
                        // idempotente: exceção que uma rodada anterior desligou (está na lista) volta a ser legível
                        if (!legivel && !ehModelo && jaDesligadas.Contains(p) && (emFica || m.blendShapeCount > 0 || m.bindposes.Length > 0 || naPasta || depRuntime.Contains(p)))
                        { religar.Add(new Reg { p = p, chave = k, nome = m.name }); legivel = true; }
                        if (!legivel) continue;
                        long b = Cpu(m); nAntes++; cpuAntes += b; bytesLote += b;
                        string motivo = null;
                        if (emFica) motivo = fica[k];
                        if (motivo == null && (m.blendShapeCount > 0 || m.bindposes.Length > 0)) motivo = "malha com ossos/blend shapes: BakeMesh, FormaCorpo.cs:258-300, CabeloSobChapeu.cs:202-211, JogoTrabalhoPipa.cs:387";
                        if (motivo == null) foreach (var (trecho, mt) in Pastas) if (origem.Contains(trecho)) { motivo = "pasta " + trecho.Trim('/') + ": " + mt; break; }
                        if (motivo == null && depRuntime.Contains(p)) motivo = "carregado/instanciado em runtime (Resources, Addressables ou campo de script na cena: Jogo.cs:184, VitrinePrevia.cs:277-294, TrafegoCidade, Vestuario)";
                        if (motivo != null)
                        {
                            nDepois++; cpuDepois += b; listaFica.Add(new Reg { p = p, nome = m.name, b = b, motivo = motivo });
                            var chaveMot = motivo.Split(':')[0];
                            porMotivo.TryGetValue(chaveMot, out var a); porMotivo[chaveMot] = (a.n + 1, a.b + b);
                            continue;
                        }
                        if (ehGlb) { glb.Add(new Reg { p = p, chave = k, nome = m.name, b = b }); nDepois++; cpuDepois += b; continue; }   // glTFast: o importador não tem Read/Write (ver WebGlbNaoLegivel)
                        if (ehModelo) { if (!modelos.TryGetValue(p, out var x)) ordemModelos.Add(p); modelos[p] = (x.b + b, x.n + 1); }
                        else desligar.Add(new Reg { p = p, chave = k, nome = m.name, b = b });
                        nDesl++; cpuDesl += b;
                    }
                }
                malhas = null;
                if (noLote >= LotePastas || bytesLote >= LoteBytes) { Medir(); Liberar(); noLote = 0; bytesLote = 0; lotes++; }
            }
            Medir(); Liberar();

            // ---------- 5. aplica (em lotes: carrega, marca, salva e solta)
            int semChave = 0;
            if (mudar)
            {
                var lista = new List<string>();
                // .asset/.prefab/.mesh: por arquivo, as chaves a religar (true) e a desligar (false)
                var porArquivo = new Dictionary<string, Dictionary<string, bool>>(); var ordemArq = new List<string>();
                void Pedir(Reg r, bool v)
                {
                    if (r.chave == null) { semChave++; return; }
                    if (!porArquivo.TryGetValue(r.p, out var d)) { d = new Dictionary<string, bool>(); porArquivo[r.p] = d; ordemArq.Add(r.p); }
                    d[r.chave] = v;
                }
                foreach (var r in religar) Pedir(r, true);
                foreach (var r in desligar) { Pedir(r, false); lista.Add(r.p); }
                for (int i = 0; i < ordemArq.Count; i += LotePastas)
                {
                    AssetDatabase.StartAssetEditing();
                    try
                    {
                        foreach (var p in ordemArq.Skip(i).Take(LotePastas))
                        {
                            var d = porArquivo[p];
                            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>())
                            { var k = Chave(m); if (k != null && d.TryGetValue(k, out var v)) Marcar(m, v); }
                        }
                    }
                    finally { AssetDatabase.StopAssetEditing(); }
                    AssetDatabase.SaveAssets();   // salva o lote antes de soltar (marca não salva se perderia no Unload)
                    Medir(); Liberar();
                }
                // modelos FBX/OBJ: importador sem Read/Write, reimportados em lotes
                for (int i = 0; i < ordemModelos.Count; i += LotePastas)
                {
                    AssetDatabase.StartAssetEditing();
                    try
                    {
                        foreach (var p in ordemModelos.Skip(i).Take(LotePastas))
                            if (AssetImporter.GetAtPath(p) is ModelImporter mi) { mi.isReadable = false; mi.SaveAndReimport(); }
                    }
                    finally { AssetDatabase.StopAssetEditing(); }
                    Medir(); Liberar();
                }
                lista.AddRange(ordemModelos);
                AssetDatabase.SaveAssets();
                // lista acumulada (rodadas anteriores + esta) para o Reverter
                File.WriteAllLines(Rel + ArqLista, jaDesligadas.Where(x => x.StartsWith("Assets/")).Concat(lista.Select(x => x.Trim()).Where(x => x.Length > 0)).Distinct().ToArray());
            }
            // candidatas do glb (mesmas regras; só faltou a opção no importador): o WebGlbNaoLegivel usa na build, se ligado
            File.WriteAllLines(Rel + ArqGlb, glb.Where(x => x.chave != null).Select(x => $"{x.chave}\t{x.b}\t{x.p}\t{x.nome}").ToArray());

            const float MB = 1048576f;
            sb.AppendLine($"malhas legíveis {(mudar ? "DESLIGADAS" : "(só medição)")} em {relogio.Elapsed.TotalSeconds:F0} s — cenas {cenas.Count}, raízes de runtime: Resources {resources.Count} + Addressables {raizesAddr} + campos de script {raizes.Count - raizesAddr}");
            sb.AppendLine($"ANTES: {nAntes} malhas legíveis na build, {cpuAntes / MB:F1} MB de cópia na CPU (vértices+índices)");
            sb.AppendLine($"DESLIGADAS: {nDesl} malhas, {cpuDesl / MB:F1} MB ({desligar.Count} em .asset, {modelos.Count} modelos FBX/OBJ)");
            sb.AppendLine($"DEPOIS: {nDepois} malhas continuam legíveis, {cpuDepois / MB:F1} MB (exceções + glb)");
            sb.AppendLine($"glb/gltf (glTFast sem opção de Read/Write; candidatas em {ArqGlb} para o WebGlbNaoLegivel): {glb.Count} malhas, {glb.Sum(x => x.b) / MB:F1} MB");
            sb.AppendLine($"religadas (exceções que uma rodada anterior desligou): {religar.Count}{(semChave > 0 ? $"; sem chave (não marcadas): {semChave}" : "")}");
            sb.AppendLine($"malhas da cena sem arquivo (embutidas na cena, não mexidas): {semCaminho}, {cpuSemCaminho / MB:F1} MB; objetos de rua casados: {nObjRua}");
            sb.AppendLine($"memória (Profiler.GetTotalAllocatedMemoryLong): início {memIni / MB:F0} MB, sem a cena {memSemCena / MB:F0} MB, pico medido {memPico / MB:F0} MB; lotes de {LotePastas} arquivos/{LoteBytes / MB:F0} MB: {lotes}; modelos já sem Read/Write (não carregados): {modelosJaDesligados}");
            sb.AppendLine();
            sb.AppendLine("EXCEÇÕES por motivo (qtd / MB):");
            foreach (var kv in porMotivo.OrderByDescending(k => k.Value.b)) sb.AppendLine($"  {kv.Value.n,6}  {kv.Value.b / MB,8:F1} MB  {kv.Key}");
            sb.AppendLine();
            sb.AppendLine("maiores que CONTINUAM legíveis:");
            foreach (var x in listaFica.OrderByDescending(x => x.b).Take(80)) sb.AppendLine($"  {x.b / MB,6:F1} MB  {x.nome}  {x.p}  — {x.motivo}");
            sb.AppendLine();
            sb.AppendLine("maiores DESLIGADAS:");
            foreach (var x in desligar.OrderByDescending(x => x.b).Take(60)) sb.AppendLine($"  {x.b / MB,6:F1} MB  {x.nome}  {x.p}");
            foreach (var p in ordemModelos.OrderByDescending(q => modelos[q].b)) sb.AppendLine($"  {modelos[p].b / MB,6:F1} MB  (modelo, {modelos[p].n} malhas)  {p}");
            sb.AppendLine();
            sb.AppendLine("glb que continuam legíveis (pendente):");
            foreach (var x in glb.OrderByDescending(x => x.b).Take(40)) sb.AppendLine($"  {x.b / MB,6:F1} MB  {x.nome}  {x.p}");
            File.WriteAllText(Rel + ArqRel, sb.ToString());
            if (!Application.isBatchMode && !string.IsNullOrEmpty(cenaAntes) && File.Exists(cenaAntes)) EditorSceneManager.OpenScene(cenaAntes, OpenSceneMode.Single);
            var linhas = sb.ToString().Split('\n');
            Debug.Log("[Web] " + linhas[1].Trim() + " | " + linhas[2].Trim() + " | " + linhas[7].Trim());
        }
    }
}
#endif
