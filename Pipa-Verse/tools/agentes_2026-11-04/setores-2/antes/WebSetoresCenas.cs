#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Web
{
    /// <summary>
    /// Cenas aditivas por setor (04/11/2026, plano de otimização, etapa 3, parte "liberar memória"). Roda DEPOIS de
    /// <see cref="WebSetores.Gerar"/>, na mesma sessão, na cena da cópia. Agrupa as células em setores de <see cref="SETOR"/> m e
    /// move para uma cena por setor (Assets/WebGerado/Setores/Cenas/Setor_a_b.unity, Addressables, grupo "SetoresCidade") só o
    /// cenário VISUAL parado: subárvores cujos componentes são apenas Transform/MeshFilter/MeshRenderer/LODGroup. O que tem colisor
    /// fica: um objeto só com os colisores (mesma posição, camada, tag e estático) continua na cena principal e o visual vai para o
    /// setor — o chão está sempre pronto antes de pisar. Ficam de fora (núcleo) por nome tudo o que algum script acha na partida
    /// (carros parados, postes, objetos de rua, biruta, quadra, campinho, água, caixote da oficina, objetos de capítulo) e todo
    /// objeto referenciado por algum script da cena. Na cena principal cada <c>SetorCidade</c> ganha <c>cenaSetor</c> e perde do
    /// <c>detalhe</c> o que saiu; na cena do setor, um <c>SetorConteudo</c> lista o detalhe por célula.
    /// Mede o que cada cena pode liberar ao descarregar: malhas/texturas exclusivas dela × compartilhadas com o núcleo/outros setores.
    /// Relatório: tools/web/relatorio_setores_cenas.txt. <paramref name="registrar"/> = false (teste): grava as cenas de setor mas não
    /// mexe nos Addressables nem salva a ReeloCity.
    /// </summary>
    public static class WebSetoresCenas
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        public const string PastaCenas = WebSetores.Pasta + "/Cenas";
        public const float SETOR = 200f;
        const string Grupo = "SetoresCidade";
        /// <summary>Nomes (contém) que scripts procuram na partida — ficam na cena principal (ver docs/setores-cidade-streaming.md).</summary>
        static readonly string[] Nucleo = { "carro_", "Poste", "Biruta", "biruta", "Quadra_piso", "Trave_", "Campinho", "Passagem_Campinho", "grama",
            "Lago_agua", "Riacho_agua", "crate_1", "Cap2_", "Interior_", "Porta", "porta", "Vitrine", "Banco", "banco", "Barraca", "Toldo", "toldo",
            "Marquise", "marquise", "Cobertura", "Placa", "placa", "Lixeira", "lixeira", "Cone", "cone", "Hidrante", "Orelhao", "Caixa", "Oficina_Quintal" };
        static readonly System.Type[] SoVisual = { typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer), typeof(LODGroup) };

        [MenuItem("Pipa Verse/Web/4e Setores em cenas aditivas")]
        public static void Aplicar() => Dividir(true);

        public static string Dividir(bool registrar)
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            var cena = SceneManager.GetActiveScene();
            var celulas = Object.FindObjectsByType<PipaVerse.Mundo.SetorCidade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (celulas.Length == 0) return "ERRO: rode WebSetores.Gerar antes";
            if (AssetDatabase.IsValidFolder(PastaCenas)) AssetDatabase.DeleteAsset(PastaCenas);
            Directory.CreateDirectory(PastaCenas); AssetDatabase.Refresh();

            var referidos = Referidos(cena);
            // raiz movível de cada renderizador de detalhe
            var porSetor = new Dictionary<Vector2Int, List<(PipaVerse.Mundo.SetorCidade cel, GameObject raiz)>>();
            var jaVai = new HashSet<GameObject>();
            int ficou = 0, comColisor = 0;
            foreach (var cel in celulas)
            {
                if (cel.detalhe == null) continue;
                var sk = new Vector2Int(Mathf.FloorToInt(cel.chave.x * WebSetores.CELULA / SETOR), Mathf.FloorToInt(cel.chave.y * WebSetores.CELULA / SETOR));
                foreach (var r in cel.detalhe)
                {
                    if (r == null) continue;
                    var raiz = Raiz(r.gameObject);
                    if (raiz == null || !Movivel(raiz, referidos)) { ficou++; continue; }
                    if (!jaVai.Add(raiz)) continue;
                    if (raiz.GetComponentsInChildren<Collider>(true).Length > 0) comColisor++;
                    if (!porSetor.TryGetValue(sk, out var l)) porSetor[sk] = l = new List<(PipaVerse.Mundo.SetorCidade, GameObject)>();
                    l.Add((cel, raiz));
                }
            }

            AddressableAssetSettings aa = null; AddressableAssetGroup grupo = null;
            if (registrar)
            {
                aa = AddressableAssetSettingsDefaultObject.GetSettings(true);
                grupo = aa.FindGroup(Grupo) ?? aa.CreateGroup(Grupo, false, false, true, null,
                    typeof(UnityEditor.AddressableAssets.Settings.GroupSchemas.BundledAssetGroupSchema), typeof(UnityEditor.AddressableAssets.Settings.GroupSchemas.ContentUpdateGroupSchema));
                var bs = grupo.GetSchema<UnityEditor.AddressableAssets.Settings.GroupSchemas.BundledAssetGroupSchema>();
                if (bs != null) bs.BundleMode = UnityEditor.AddressableAssets.Settings.GroupSchemas.BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
            }

            var sb = new StringBuilder(); var linhas = new List<string>();
            long movidos = 0;
            foreach (var kv in porSetor.OrderBy(k => k.Key.x).ThenBy(k => k.Key.y))
            {
                string nome = $"Setor_{kv.Key.x}_{kv.Key.y}", caminho = $"{PastaCenas}/{nome}.unity";
                var nova = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                var topo = new GameObject(nome); SceneManager.MoveGameObjectToScene(topo, nova);
                var conteudo = topo.AddComponent<PipaVerse.Mundo.SetorConteudo>(); conteudo.endereco = nome;
                var chaves = new List<Vector2Int>(); var inicio = new List<int>(); var rends = new List<Renderer>();
                foreach (var g in kv.Value.GroupBy(x => x.cel))
                {
                    chaves.Add(g.Key.chave); inicio.Add(rends.Count);
                    var saem = new HashSet<Renderer>();
                    foreach (var (_, raiz) in g)
                    {
                        Separar(raiz, cena);
                        raiz.transform.SetParent(null, true);
                        SceneManager.MoveGameObjectToScene(raiz, nova);
                        raiz.transform.SetParent(topo.transform, true);
                        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) { rends.Add(r); saem.Add(r); }
                        movidos++;
                    }
                    g.Key.detalhe = g.Key.detalhe.Where(r => r != null && !saem.Contains(r)).ToArray();
                    g.Key.cenaSetor = nome;
                }
                inicio.Add(rends.Count);
                conteudo.chaves = chaves.ToArray(); conteudo.inicio = inicio.ToArray(); conteudo.renderers = rends.ToArray();
                EditorSceneManager.SaveScene(nova, caminho);
                linhas.Add($"  {nome}: {chaves.Count} células, {rends.Count} renderizadores");
                EditorSceneManager.CloseScene(nova, true);
                if (registrar)
                {
                    var e = aa.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(caminho), grupo, false, false);
                    e.address = nome;
                }
            }
            // renderizador que foi junto com a subárvore de outra célula: some do detalhe dela também (referência entre cenas não vale)
            foreach (var cel in celulas) if (cel.detalhe != null) cel.detalhe = cel.detalhe.Where(r => r != null && r.gameObject.scene == cena).ToArray();
            if (registrar)
            {
                aa.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
                EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
                AssetDatabase.SaveAssets();
            }
            sb.AppendLine($"Cenas de setor: {porSetor.Count} cenas de {SETOR} m; {movidos} objetos (subárvores) de cenário visual movidos, {comColisor} deles com colisor deixado no núcleo; " +
                          $"{ficou} renderizadores de detalhe ficaram no núcleo (nome procurado por script, referência de script ou componente extra); {relogio.Elapsed.TotalSeconds:F0} s");
            sb.AppendLine(Memoria(cena));
            sb.AppendLine(string.Join("\n", linhas));
            File.WriteAllText(Rel + "relatorio_setores_cenas.txt", sb.ToString());
            Debug.Log("[Web] " + sb.ToString().Split('\n')[0]);
            return sb.ToString().Split('\n')[0] + " | " + sb.ToString().Split('\n')[1];
        }

        /// <summary>Sobe do renderizador até o maior pai que ainda é só cenário visual parado (sem passar das raízes da cidade).</summary>
        static GameObject Raiz(GameObject g)
        {
            var t = g.transform; GameObject melhor = g;
            for (int i = 0; i < 3 && t.parent != null && t.parent.parent != null; i++)
            {
                t = t.parent;
                if (t.GetComponents<Component>().Any(c => c != null && !SoVisual.Contains(c.GetType()) && !(c is Collider))) break;
                if (t.childCount > 64) break;   // pastas grandes (bairro, quadra) não sobem inteiras
                melhor = t.gameObject;
            }
            return melhor;
        }

        static bool Movivel(GameObject raiz, HashSet<Object> referidos)
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (Nucleo.Any(n => t.name.Contains(n))) return false;
                if (referidos.Contains(t.gameObject) || referidos.Contains(t)) return false;
                foreach (var c in t.GetComponents<Component>())
                {
                    if (c == null) return false;
                    if (c is Collider) continue;
                    if (!SoVisual.Contains(c.GetType())) return false;
                    if (referidos.Contains(c)) return false;
                }
                if (!t.gameObject.isStatic) return false;
            }
            return true;
        }

        /// <summary>Desfaz o prefab (na memória) e deixa no núcleo um objeto com os colisores da subárvore; o visual sai sem colisor.</summary>
        static void Separar(GameObject raiz, Scene cena)
        {
            var pre = PrefabUtility.GetOutermostPrefabInstanceRoot(raiz);
            if (pre != null) PrefabUtility.UnpackPrefabInstance(pre, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var col in raiz.GetComponentsInChildren<Collider>(true))
            {
                var t = col.transform;
                var fica = new GameObject(t.name + "_colisor") { layer = t.gameObject.layer, tag = t.gameObject.tag };
                GameObjectUtility.SetStaticEditorFlags(fica, GameObjectUtility.GetStaticEditorFlags(t.gameObject));
                fica.transform.SetParent(raiz.transform.parent, false);
                fica.transform.SetPositionAndRotation(t.position, t.rotation);
                fica.transform.localScale = t.lossyScale;   // sem cisalhamento nos pais (cenário estático)
                var novo = (Collider)fica.AddComponent(col.GetType());
                EditorUtility.CopySerialized(col, novo);
                Object.DestroyImmediate(col);
            }
        }

        /// <summary>Tudo que algum MonoBehaviour da cena referencia (campos serializados).</summary>
        static HashSet<Object> Referidos(Scene cena)
        {
            var h = new HashSet<Object>();
            foreach (var raiz in cena.GetRootGameObjects())
            foreach (var mb in raiz.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb is PipaVerse.Mundo.SetorCidade) continue;
                var so = new SerializedObject(mb); var p = so.GetIterator();
                while (p.NextVisible(true))
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != null) h.Add(p.objectReferenceValue);
            }
            return h;
        }

        /// <summary>Memória (aprox., tamanho em execução no editor) das malhas/texturas de cada cena exclusivas dela × compartilhadas.</summary>
        static string Memoria(Scene principal)
        {
            var nucleo = new HashSet<Object>(EditorUtility.CollectDependencies(principal.GetRootGameObjects()).Where(o => o is Mesh || o is Texture));
            var usos = new Dictionary<string, int>(); var porCena = new Dictionary<string, string[]>();
            foreach (var c in Directory.GetFiles(PastaCenas, "*.unity"))
            {
                var dep = AssetDatabase.GetDependencies(c.Replace('\\', '/'), true).Where(d => d != c.Replace('\\', '/')).ToArray();
                porCena[c] = dep; foreach (var d in dep) usos[d] = usos.TryGetValue(d, out int n) ? n + 1 : 1;
            }
            long exclusivo = 0, compartilhado = 0, noNucleo = 0; long maior = 0; string qual = "";
            foreach (var kv in porCena)
            {
                long ex = 0;
                foreach (var d in kv.Value)
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(d).Where(o => o is Mesh || o is Texture))
                {
                    long b = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(o);
                    if (nucleo.Contains(o)) noNucleo += b;
                    else if (usos[d] > 1) compartilhado += b;
                    else { exclusivo += b; ex += b; }
                }
                if (ex > maior) { maior = ex; qual = Path.GetFileNameWithoutExtension(kv.Key); }
            }
            return $"memória das cenas de setor (malhas+texturas, tamanho no editor): exclusiva de 1 setor {exclusivo / 1048576} MB (sai ao descarregar), " +
                   $"compartilhada entre setores {compartilhado / 1048576} MB (contada 1× por cena que usa), presa pelo núcleo {noNucleo / 1048576} MB; maior setor {qual} {maior / 1048576} MB exclusivos";
        }
    }
}
#endif
