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
        /// <summary>
        /// Nomes (contém) que scripts procuram na partida — ficam na cena principal (ver docs/architecture/setores-cidade-streaming.md).
        /// 06/11/2026 (agente SS): saíram da lista os que deixaram de precisar do objeto no núcleo — Poste (CicloDiaNoite: lâmpadas no
        /// DadosSetoresCidade), Porta/porta/Banco/banco/Barraca (LugaresCidade: candidatos no DadosSetoresCidade), Toldo/Marquise/
        /// Cobertura/Placa (só pelo nome do colisor, que fica: ChaoAlcancavel, AbrigosChuva, ChuvaClima; CAM-04 pela ColisorSetor),
        /// Lixeira/Cone/Hidrante/Orelhao (o que o InstaladorObjetosRua instala já fica pela tabela) e Caixa (só a "Caixa_Fundo" do
        /// quarto do Prólogo era procurada; "Caixa" prendia toda Casa_*_CaixaDagua e a lotérica). Entraram os nomes exatos:
        /// Caixa_Fundo e Casa_G131_ (JogoPrologo: paredes e porta da casa do jogador), PF_Shop_/PF_loja_ (ChuvaGotas acha a raiz da loja).
        /// </summary>
        static readonly string[] Nucleo = { "carro_", "Biruta", "biruta", "Quadra_piso", "Trave_", "Campinho", "Passagem_Campinho", "grama",
            "Lago_agua", "Riacho_agua", "crate_1", "Cap2_", "Interior_", "Vitrine", "Caixa_Fundo", "Oficina_Quintal", "Casa_G131_", "PF_Shop_", "PF_loja_" };
        static readonly System.Type[] SoVisual = { typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer), typeof(LODGroup) };
        /// <summary>
        /// C2 (04/11 noite): começos de nome (minúsculo) que o AnimaisCidade.ColetarPontosRua procura pelo MeshRenderer (calçada, asfalto,
        /// gramado, rua, beco, viela): o visual deles fica no núcleo (os bounds do renderer são o ponto dos cães).
        /// </summary>
        /// 06/11/2026 (agente SS): vazia — os pisos dos cães vão no DadosSetoresCidade (bounds medidos antes de mover).
        static readonly string[] NucleoComeco = { };
        /// <summary>Renderizadores de detalhe de alguma célula (só eles podem sair; o que não está em célula — pesado, com script — fica).</summary>
        static HashSet<Renderer> deCelula;
        static PipaVerse.GTA4.TabelaObjetosRua tabelaRua;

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
            deCelula = new HashSet<Renderer>(celulas.Where(c => c.detalhe != null).SelectMany(c => c.detalhe).Where(r => r != null));
            tabelaRua = PipaVerse.GTA4.TabelaObjetosRua.Atual;
            // 06/11/2026 (agente SS): dados leves medidos ANTES de mover o visual (postes, lugares, pisos dos cães); ficam no núcleo
            var coleta = PipaVerse.Mundo.DadosSetoresCidade.Coleta.De(cena);
            var porqueFica = new Dictionary<string, int>();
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
                    string porque = raiz == null ? "sem raiz" : PorqueFica(raiz, referidos);
                    if (porque != null) { ficou++; porqueFica[porque] = porqueFica.TryGetValue(porque, out int q) ? q + 1 : 1; continue; }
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
                        CortePorTamanho(raiz);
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
                coleta.Marcar(nova, nome);   // 06/11/2026 (agente SS): o que foi para esta cena (lâmpada só acende com ela carregada)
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
            // 06/11/2026 (agente SS): o pacote de dados no núcleo (um objeto só, refeito a cada geração)
            var dadosGo = Object.FindObjectsByType<PipaVerse.Mundo.DadosSetoresCidade>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(d => d.gameObject.scene == cena);
            if (dadosGo == null) { var g = new GameObject("DadosSetoresCidade"); SceneManager.MoveGameObjectToScene(g, cena); dadosGo = g.AddComponent<PipaVerse.Mundo.DadosSetoresCidade>(); }
            dadosGo.dados = coleta.pacote; EditorUtility.SetDirty(dadosGo);
            string linhaDados = $"dados no núcleo (DadosSetoresCidade): {coleta.Lampadas} lâmpadas de poste, {coleta.Lugares} candidatos de lugar, {coleta.Pisos} pisos dos cães; {coleta.NoSetor()} deles com o visual numa cena de setor";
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
            sb.AppendLine("ficaram no núcleo por: " + string.Join(", ", porqueFica.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value}")));
            sb.AppendLine(linhaDados);
            // a medição carrega TODAS as malhas/texturas de todas as cenas (o Editor da cópia passou de 18 GB em 04/11): só no teste
            if (!registrar) { sb.AppendLine(Memoria(cena)); sb.AppendLine(Conferir(cena)); }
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

        /// <summary>Por que a subárvore não pode sair do núcleo (null = pode). Os motivos vão contados para o relatório.</summary>
        static string PorqueFica(GameObject raiz, HashSet<Object> referidos)
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (Nucleo.Any(n => t.name.Contains(n))) return "nome procurado por script";
                var baixo = t.name.ToLowerInvariant();
                if (NucleoComeco.Any(n => baixo.StartsWith(n))) return "chão que os animais procuram";
                // InstaladorObjetosRua: o que a tabela de objetos de rua instala pelo nome (física, tombar)
                var ficha = tabelaRua != null ? tabelaRua.Achar(t.name, null) : null;
                if (ficha != null && ficha.tomba) return "objeto de rua (tabela)";
                if (referidos.Contains(t.gameObject) || referidos.Contains(t)) return "referência de script";
                var r = t.GetComponent<Renderer>(); var col = t.GetComponent<Collider>();
                if (r != null && !deCelula.Contains(r)) return "renderizador fora das células";
                // 06/11/2026 (agente SS): chão de rua (poças) e vidro/folha (câmera) com colisor SAEM: o "_colisor" leva uma
                // ColisorSetor com o que ChuvaPocas, CAM-04, passos, pegadas, pneus e chuva liam do Renderer do próprio colisor
                foreach (var c in t.GetComponents<Component>())
                {
                    if (c == null) return "componente perdido";
                    if (c is Collider) continue;
                    if (!SoVisual.Contains(c.GetType())) return "componente extra";
                    if (referidos.Contains(c)) return "referência de script";
                }
                // só o que desenha ou colide precisa ser estático (pastas vazias que agrupam as peças não precisam)
                if ((r != null || col != null) && !t.gameObject.isStatic) return "não estático";
            }
            return null;
        }

        /// <summary>
        /// O CortePorTamanho do jogo dá um LODGroup de 1 nível (some abaixo de 0,6% da tela) só aos objetos da cena principal, na
        /// carga dela. Os que vão para um setor ganham o mesmo LODGroup aqui (gravado na cena do setor); na máquina fraca o
        /// StreamingSetores troca para 2% quando o setor entra.
        /// </summary>
        static void CortePorTamanho(GameObject raiz)
        {
            foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponentInParent<LODGroup>(true) != null) continue;
                var g = r.gameObject.AddComponent<LODGroup>();
                g.fadeMode = LODFadeMode.None;
                g.SetLODs(new[] { new LOD(PipaVerse.Mundo.StreamingSetores.CORTE_NORMAL, new Renderer[] { r }) });
                g.RecalculateBounds();
            }
        }

        /// <summary>Confere as cenas de setor: nenhum colisor, nenhum script além do SetorConteudo, nada com nome de porta/loja/missão.</summary>
        static string Conferir(Scene principal)
        {
            int colisores = 0, scripts = 0, nomes = 0, rends = 0, objs = 0; var ruins = new List<string>();
            foreach (var c in Directory.GetFiles(PastaCenas, "*.unity"))
            {
                var cs = EditorSceneManager.OpenScene(c.Replace('\\', '/'), OpenSceneMode.Additive);
                foreach (var raiz in cs.GetRootGameObjects())
                {
                    colisores += raiz.GetComponentsInChildren<Collider>(true).Length;
                    scripts += raiz.GetComponentsInChildren<MonoBehaviour>(true).Count(m => !(m is PipaVerse.Mundo.SetorConteudo));
                    rends += raiz.GetComponentsInChildren<Renderer>(true).Length;
                    foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                    {
                        objs++;
                        var n = t.name.ToLowerInvariant();
                        if (n.Contains("porta") || n.Contains("loja") || n.Contains("missao") || n.Contains("missão") || n.Contains("interior_")) { nomes++; if (ruins.Count < 8) ruins.Add(t.name); }
                    }
                }
                EditorSceneManager.CloseScene(cs, true);
            }
            int colNucleo = 0; foreach (var raiz in principal.GetRootGameObjects()) colNucleo += raiz.GetComponentsInChildren<Collider>(true).Length;
            return $"conferência das cenas de setor: {objs} objetos, {rends} renderizadores, {colisores} colisores, {scripts} scripts além do SetorConteudo, {nomes} nomes de porta/loja/missão/interior [{string.Join(", ", ruins)}]; colisores no núcleo: {colNucleo}";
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
                // 06/11/2026 (agente SS): o que os sistemas liam do Renderer do próprio colisor (e do nome do pai) vai junto
                PipaVerse.Mundo.ColisorSetor.Preencher(col, fica.AddComponent<PipaVerse.Mundo.ColisorSetor>());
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
