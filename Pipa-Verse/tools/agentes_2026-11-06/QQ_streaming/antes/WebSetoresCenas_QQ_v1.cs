#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Web
{
    /// <summary>
    /// Cenas aditivas por setor — streaming de verdade (04/11/2026; refeito em 06/11/2026 pelo agente QQ, com as regras do agente SS).
    /// Roda DEPOIS de <see cref="WebSetores.GerarV6"/>, na mesma sessão, na cena da cópia.
    /// <para>Medido em 06/11 (tools/agentes_2026-11-06/QQ_streaming/medicoes/diag_nucleo.txt): a versão de 04/11 só movia o detalhe das
    /// células (159 MB de malhas); os prédios PESADOS e o resto fora das células (47,6 mil renderizadores, 1,14 GB de malhas + 312 MB
    /// de texturas) e 23,6 mil MeshColliders (566 MB) ficavam sempre na memória. Agora vai para a cena do setor TODO cenário parado
    /// (subárvore só com Transform/MeshFilter/MeshRenderer/LODGroup/Collider), estático ou não (o "não estático" era cenário sem a
    /// marca), COM os colisores (<see cref="COLISOR_VAI_JUNTO"/>; cada um leva uma ColisorSetor preenchida antes de mover). Ficam no
    /// núcleo, separados do visual (objeto "_colisor" com ColisorSetor, regra do SS): os colisores da MalhaViaria, do chão de
    /// rua/calçada e de toldo/marquise/cobertura/placa (<see cref="ColisorFica"/>), que sistemas sondam na partida.</para>
    /// <para>Ficam inteiros no núcleo: nomes que scripts procuram (<see cref="Nucleo"/>, lista do SS), objetos referenciados por script,
    /// com componente extra, com script nos 5 pais ou LODGroup no pai, inativos, água, panorama e maiores que 160 m.</para>
    /// <para>A ReeloCity vira cena Addressables (grupo "CidadeNucleo"; BuildWindows.CidadeEnderecavel tira ela das cenas do build). Os
    /// assets usados por mais de uma cena ficam explícitos: com o núcleo → "CidadeCompartilhado" (um bundle, carregado com a cidade);
    /// só entre setores → "SetoresCompartilhados", um bundle por CONJUNTO de setores que usa (rótulo = assinatura), que sai quando
    /// nenhum desses setores está carregado. Nada fica duplicado. Índice das cenas: <c>IndiceCenasSetores</c>.</para>
    /// Relatório: tools/web/relatorio_setores_cenas.txt.
    /// </summary>
    public static class WebSetoresCenas
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string CenaPrincipal = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        const string CenaOriginal = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity";
        public const string PastaCenas = WebSetores.Pasta + "/Cenas";
        public const float GRANDE = 160f;
        /// <summary>Lado da cena de setor = lado da célula (06/11, ordem do Eduardo: 50 m; uma cena por célula).</summary>
        public static float SETOR => WebSetores.CELULA;
        /// <summary>true: o colisor vai para a cena do setor junto com o visual (menos as exceções de <see cref="ColisorFica"/>). false: modelo do SS, todo colisor fica no núcleo.</summary>
        public static bool COLISOR_VAI_JUNTO = true;
        const string Grupo = "SetoresCidade", GrupoNucleo = "CidadeNucleo", GrupoComNucleo = "CidadeCompartilhado", GrupoEntreSetores = "SetoresCompartilhados";
        static readonly string[] Raizes = { "ReeloCityBairros", "ModelosCenario" };
        /// <summary>
        /// Nomes (contém) que scripts procuram na partida — ficam na cena principal (ver docs/architecture/setores-cidade-streaming.md).
        /// 06/11/2026 (agente SS): saíram da lista os que deixaram de precisar do objeto no núcleo — Poste (CicloDiaNoite: lâmpadas no
        /// DadosSetoresCidade), Porta/porta/Banco/banco/Barraca (LugaresCidade: candidatos no DadosSetoresCidade), Toldo/Marquise/
        /// Cobertura/Placa (só pelo nome do colisor, que fica: ChaoAlcancavel, AbrigosChuva, ChuvaClima; CAM-04 pela ColisorSetor),
        /// Lixeira/Cone/Hidrante/Orelhao (o que o InstaladorObjetosRua instala já fica pela tabela) e Caixa (só a "Caixa_Fundo" do
        /// quarto do Prólogo era procurada; "Caixa" prendia toda Casa_*_CaixaDagua e a lotérica). Entraram os nomes exatos:
        /// Caixa_Fundo e Casa_G131_ (JogoPrologo: paredes e porta da casa do jogador), PF_Shop_/PF_loja_ (ChuvaGotas acha a raiz da loja).
        /// </summary>
        public static readonly string[] Nucleo = { "carro_", "Biruta", "biruta", "Quadra_piso", "Trave_", "Campinho", "Passagem_Campinho", "grama",
            "Lago_agua", "Riacho_agua", "crate_1", "Cap2_", "Interior_", "Vitrine", "Caixa_Fundo", "Oficina_Quintal", "Casa_G131_", "PF_Shop_", "PF_loja_" };
        /// <summary>06/11/2026 (agente SS): vazia — os pisos dos cães vão no DadosSetoresCidade (bounds medidos antes de mover).</summary>
        static readonly string[] NucleoComeco = { };
        /// <summary>
        /// 06/11/2026 (agente QQ): colisores (nome do objeto ou do pai, minúsculo, contém) que FICAM no núcleo mesmo com o visual indo
        /// para o setor: chão de rua/calçada (PovoarCidade, LugaresCidade, ChaoAlcancavel, NPCs e trânsito longe do jogador) e
        /// coberturas (AbrigosChuva.Toldos varre os colisores na partida).
        /// </summary>
        public static readonly string[] ColisorFica = { "calcada", "calçada", "asfalto", "rua", "beco", "viela", "grama", "chao", "chão", "piso", "passeio", "meio_fio", "meiofio",
            "toldo", "marquise", "cobertura", "placa", "banco" };   // banco: LugaresCidade.Banco mede o assento no próprio colisor (SS)
        static readonly System.Type[] SoVisual = { typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer), typeof(LODGroup) };
        static PipaVerse.GTA4.TabelaObjetosRua tabelaRua;
        static HashSet<Object> referidos;
        static readonly Dictionary<GameObject, string> veredito = new Dictionary<GameObject, string>();

        [MenuItem("Pipa Verse/Web/4e Setores em cenas aditivas")]
        public static void Aplicar() => Dividir(true);

        /// <summary>
        /// A divisão TIRA o cenário da ReeloCity da cópia e grava a cena: rodar de novo sobre ela acharia a cidade vazia. Antes do
        /// pipeline a cena volta a ser a do projeto principal (o mesmo arquivo que o sincronizar.py copia).
        /// </summary>
        public static void RestaurarCena()
        {
            if (!File.Exists(CenaOriginal)) throw new System.Exception("cena original não achada: " + CenaOriginal);
            if (SceneManager.GetActiveScene().path == CenaPrincipal) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            File.Copy(CenaOriginal, CenaPrincipal, true);
            AssetDatabase.ImportAsset(CenaPrincipal, ImportAssetOptions.ForceUpdate);
            Debug.Log("[Web] ReeloCity restaurada do projeto principal antes do pipeline");
        }

        static List<GameObject> plano; static Dictionary<string, int> porqueFica; static int fica; static Scene cenaPlano;

        /// <summary>
        /// Escolhe as subárvores que vão para as cenas (antes do GerarV6, na cena aberta) e põe em <see cref="WebSetores.CentroDe"/> o
        /// centro da subárvore de cada renderizador: a versão distante de cada célula fica com exatamente o que a cena dela leva.
        /// </summary>
        public static string Planejar()
        {
            var cena = SceneManager.GetActiveScene();
            if (cena.path != CenaPrincipal) cena = EditorSceneManager.OpenScene(CenaPrincipal, OpenSceneMode.Single);
            cenaPlano = cena;
            referidos = Referidos(cena); veredito.Clear();
            tabelaRua = PipaVerse.GTA4.TabelaObjetosRua.Atual;
            porqueFica = new Dictionary<string, int>();
            var vai = new HashSet<GameObject>(); fica = 0;
            foreach (var raiz in cena.GetRootGameObjects().Where(g => Raizes.Contains(g.name)))
            foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (vai.Contains(r.gameObject)) continue;
                string porque = null; GameObject escolhida = null;
                foreach (var cand in Candidatas(r.gameObject))
                {
                    if (vai.Contains(cand)) { escolhida = cand; porque = null; break; }
                    porque = Veredito(cand);
                    if (porque == null) { escolhida = cand; break; }
                }
                if (escolhida == null) { fica++; porqueFica[porque] = porqueFica.TryGetValue(porque, out int q) ? q + 1 : 1; continue; }
                vai.Add(escolhida);
            }
            plano = vai.Where(g => { for (var p = g.transform.parent; p != null; p = p.parent) if (vai.Contains(p.gameObject)) return false; return true; }).ToList();
            var centro = new Dictionary<Renderer, Vector3>();
            foreach (var g in plano) { var c = Caixa(g).center; foreach (var r in g.GetComponentsInChildren<Renderer>(true)) centro[r] = c; }
            WebSetores.CentroDe = r => centro.TryGetValue(r, out var c) ? c : r.bounds.center;
            return $"plano: {plano.Count} subárvores vão, {fica} renderizadores ficam";
        }

        public static string Dividir(bool registrar)
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            var cena = SceneManager.GetActiveScene();
            if (cena.path != CenaPrincipal) cena = EditorSceneManager.OpenScene(CenaPrincipal, OpenSceneMode.Single);
            if (plano == null || cenaPlano != cena || plano.Any(g => g == null)) Planejar();
            var celulas = Object.FindObjectsByType<PipaVerse.Mundo.SetorCidade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (celulas.Length == 0) return "ERRO: rode WebSetores.GerarV6 antes";
            if (celulas.Any(c => !string.IsNullOrEmpty(c.cenaSetor))) return "ERRO: a cena já foi dividida (RestaurarCena + GerarV6 antes)";
            if (AssetDatabase.IsValidFolder(PastaCenas)) AssetDatabase.DeleteAsset(PastaCenas);
            Directory.CreateDirectory(PastaCenas); AssetDatabase.Refresh();
            var celDe = new Dictionary<Renderer, PipaVerse.Mundo.SetorCidade>();
            foreach (var c in celulas) if (c.detalhe != null) foreach (var r in c.detalhe) if (r != null) celDe[r] = c;
            // 06/11/2026 (agente SS): dados leves medidos ANTES de mover o visual (postes, lugares, pisos dos cães); ficam no núcleo
            var coleta = PipaVerse.Mundo.DadosSetoresCidade.Coleta.De(cena);
            int naoEstaticos = 0;

            // 2) uma cena por célula: a do centro da subárvore (o mesmo ponto que pôs os renderizadores dela na célula da versão distante)
            var porSetor = new Dictionary<Vector2Int, List<GameObject>>();
            foreach (var g in plano)
            {
                var c = Caixa(g).center; var sk = new Vector2Int(Mathf.FloorToInt(c.x / SETOR), Mathf.FloorToInt(c.z / SETOR));
                if (!porSetor.TryGetValue(sk, out var l)) porSetor[sk] = l = new List<GameObject>();
                l.Add(g);
            }

            // 3) uma cena por setor
            var linhas = new List<string>(); var enderecos = new List<string>(); var caixas = new List<Bounds>(); var nCols = new List<int>();
            var cenasDaCelula = new Dictionary<PipaVerse.Mundo.SetorCidade, List<string>>();
            long movidos = 0, rendsMovidos = 0, colsMovidos = 0, colsFicaram = 0;
            foreach (var kv in porSetor.OrderBy(k => k.Key.x).ThenBy(k => k.Key.y))
            {
                string nome = $"SetorCena_{kv.Key.x}_{kv.Key.y}", caminho = $"{PastaCenas}/{nome}.unity";
                var nova = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                var topo = new GameObject(nome); SceneManager.MoveGameObjectToScene(topo, nova);
                var conteudo = topo.AddComponent<PipaVerse.Mundo.SetorConteudo>(); conteudo.endereco = nome;
                var deCel = new Dictionary<PipaVerse.Mundo.SetorCidade, List<Renderer>>(); var soltos = new List<Renderer>();
                Bounds cx = default; bool temCx = false; int cols = 0;
                foreach (var g in kv.Value)
                {
                    DesfazerPrefab(g);
                    bool malhaViaria = g.GetComponentsInParent<Transform>(true).Any(t => t.name == "MalhaViaria");
                    colsFicaram += Separar(g, todos: malhaViaria || !COLISOR_VAI_JUNTO);
                    CortePorTamanho(g);
                    foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                    {
                        if (celDe.TryGetValue(r, out var cel)) { if (!deCel.TryGetValue(cel, out var l)) deCel[cel] = l = new List<Renderer>(); l.Add(r); }
                        else soltos.Add(r);
                        if (temCx) cx.Encapsulate(r.bounds); else { cx = r.bounds; temCx = true; }
                    }
                    foreach (var col in g.GetComponentsInChildren<Collider>(true))
                    {
                        cols++; if (temCx) cx.Encapsulate(col.bounds); else { cx = col.bounds; temCx = true; }
                        // a marca guarda o pai/material de ANTES de mover (CAM-04 decide pelo nome do pai)
                        if (col.GetComponent<PipaVerse.Mundo.ColisorSetor>() == null) PipaVerse.Mundo.ColisorSetor.Preencher(col, col.gameObject.AddComponent<PipaVerse.Mundo.ColisorSetor>());
                    }
                    if (!g.isStatic) naoEstaticos++;
                    g.transform.SetParent(null, true);
                    SceneManager.MoveGameObjectToScene(g, nova);
                    g.transform.SetParent(topo.transform, true);
                    movidos++;
                }
                var chaves = new List<Vector2Int>(); var inicio = new List<int>(); var rends = new List<Renderer>();
                foreach (var c in deCel.OrderBy(c => c.Key.chave.x).ThenBy(c => c.Key.chave.y))
                {
                    chaves.Add(c.Key.chave); inicio.Add(rends.Count); rends.AddRange(c.Value);
                    if (!cenasDaCelula.TryGetValue(c.Key, out var lc)) cenasDaCelula[c.Key] = lc = new List<string>();
                    if (!lc.Contains(nome)) lc.Add(nome);
                }
                inicio.Add(rends.Count);
                rends.AddRange(soltos);   // os sem célula (pesados): aparecem enquanto a cena está carregada (o LODGroup deles cuida)
                conteudo.chaves = chaves.ToArray(); conteudo.inicio = inicio.ToArray(); conteudo.renderers = rends.ToArray();
                rendsMovidos += rends.Count; colsMovidos += cols;
                coleta.Marcar(nova, nome);   // 06/11/2026 (agente SS): o que foi para esta cena (lâmpada só acende com ela carregada)
                EditorSceneManager.SaveScene(nova, caminho);
                linhas.Add($"  {nome}: {kv.Value.Count} subárvores, {chaves.Count} células, {rends.Count} renderizadores ({soltos.Count} fora de célula), {cols} colisores, caixa {cx.size.x:F0}×{cx.size.z:F0} m");
                EditorSceneManager.CloseScene(nova, true);
                enderecos.Add(nome); caixas.Add(cx); nCols.Add(cols);
            }
            foreach (var cel in celulas)
            {
                if (cel.detalhe != null) cel.detalhe = cel.detalhe.Where(r => r != null && r.gameObject.scene == cena).ToArray();
                if (cenasDaCelula.TryGetValue(cel, out var lc)) { cel.cenas = lc.ToArray(); cel.cenaSetor = lc[0]; }
            }
            // índice das cenas e dados do SS no núcleo
            var pai = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "SetoresCidade");
            var io = new GameObject("IndiceCenasSetores"); if (pai != null) io.transform.SetParent(pai.transform, false); else SceneManager.MoveGameObjectToScene(io, cena);
            var indice = io.AddComponent<PipaVerse.Mundo.IndiceCenasSetores>();
            indice.enderecos = enderecos.ToArray(); indice.caixas = caixas.ToArray(); indice.colisores = nCols.ToArray();
            var dadosGo = Object.FindObjectsByType<PipaVerse.Mundo.DadosSetoresCidade>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(d => d.gameObject.scene == cena);
            if (dadosGo == null) { var g = new GameObject("DadosSetoresCidade"); SceneManager.MoveGameObjectToScene(g, cena); dadosGo = g.AddComponent<PipaVerse.Mundo.DadosSetoresCidade>(); }
            dadosGo.dados = coleta.pacote; EditorUtility.SetDirty(dadosGo);
            string linhaDados = $"dados no núcleo (DadosSetoresCidade): {coleta.Lampadas} lâmpadas de poste, {coleta.Lugares} candidatos de lugar, {coleta.Pisos} pisos dos cães; {coleta.NoSetor()} deles com o visual numa cena de setor";
            EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);

            int rendsNucleo = 0, colsNucleo = 0;
            foreach (var g in cena.GetRootGameObjects()) { rendsNucleo += g.GetComponentsInChildren<Renderer>(true).Length; colsNucleo += g.GetComponentsInChildren<Collider>(true).Length; }

            var sb = new StringBuilder();
            sb.AppendLine($"Cenas de setor (06/11, streaming): {porSetor.Count} cenas de {SETOR} m; {movidos} subárvores com {rendsMovidos} renderizadores e {colsMovidos} colisores movidos " +
                          $"({naoEstaticos} subárvores sem a marca de estático tratadas como cenário parado; {colsFicaram} colisores separados no núcleo: MalhaViaria, chão, coberturas); {relogio.Elapsed.TotalSeconds:F0} s");
            sb.AppendLine($"núcleo depois: {rendsNucleo} renderizadores, {colsNucleo} colisores (cenário que ficou: {fica} renderizadores)");
            sb.AppendLine("ficaram no núcleo por (renderizadores): " + string.Join(", ", porqueFica.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value}")));
            sb.AppendLine(linhaDados);
            if (registrar) sb.AppendLine(Registrar(enderecos));
            plano = null; WebSetores.CentroDe = null;
            sb.AppendLine(string.Join("\n", linhas));
            File.WriteAllText(Rel + "relatorio_setores_cenas.txt", sb.ToString());
            Debug.Log("[Web] " + sb.ToString().Replace("\n", " | "));
            return string.Join(" | ", sb.ToString().Split('\n').Take(5));
        }

        /// <summary>Subárvores candidatas, da maior (até 3 pais acima, sem passar das raízes da cidade nem de pastas com > 64 filhos) ao próprio objeto.</summary>
        static IEnumerable<GameObject> Candidatas(GameObject g)
        {
            var l = new List<GameObject> { g }; var t = g.transform;
            for (int i = 0; i < 3 && t.parent != null && t.parent.parent != null; i++)
            {
                t = t.parent;
                if (t.GetComponents<Component>().Any(c => c != null && !SoVisual.Contains(c.GetType()) && !(c is Collider))) break;
                if (t.childCount > 64) break;
                l.Add(t.gameObject);
            }
            for (int i = l.Count - 1; i >= 0; i--) yield return l[i];
        }

        static string Veredito(GameObject cand)
        {
            if (veredito.TryGetValue(cand, out var v)) return v;
            v = PorqueFica(cand); veredito[cand] = v; return v;
        }

        /// <summary>Por que a subárvore não pode sair do núcleo (null = pode).</summary>
        static string PorqueFica(GameObject raiz)
        {
            // pais: script até 5 acima (pode procurar os filhos), LODGroup (as referências dele não atravessam cenas) ou referência
            var tp = raiz.transform.parent;
            for (int i = 0; tp != null; i++, tp = tp.parent)
            {
                if (i < 5 && tp.GetComponents<MonoBehaviour>().Any(b => b != null)) return "script no pai";
                if (tp.GetComponent<LODGroup>() != null) return "LODGroup no pai";
                if (referidos.Contains(tp.gameObject) || referidos.Contains(tp)) return "pai referenciado por script";
            }
            var todos = new HashSet<Transform>(raiz.GetComponentsInChildren<Transform>(true));
            foreach (var t in todos)
            {
                if (Nucleo.Any(n => t.name.Contains(n))) return "nome procurado por script";
                var baixo = t.name.ToLowerInvariant();
                if (NucleoComeco.Any(n => baixo.StartsWith(n))) return "chão que os animais procuram";
                var ficha = tabelaRua != null ? tabelaRua.Achar(t.name, null) : null;
                if (ficha != null && ficha.tomba) return "objeto de rua (tabela)";
                if (!t.gameObject.activeSelf) return "inativo (script pode ligar)";
                if (referidos.Contains(t.gameObject) || referidos.Contains(t)) return "referência de script";
                foreach (var c in t.GetComponents<Component>())
                {
                    if (c == null) return "componente perdido";
                    if (c is Collider col)
                    {
                        if (referidos.Contains(c)) return "referência de script";
                        if (Mathf.Max(col.bounds.size.x, col.bounds.size.z) > GRANDE) return "maior que 160 m";
                        continue;
                    }
                    if (!SoVisual.Contains(c.GetType())) return "componente extra";
                    if (referidos.Contains(c)) return "referência de script";
                }
                var r = t.GetComponent<MeshRenderer>();
                if (r != null)
                {
                    if (!r.enabled) return "renderizador desligado";
                    if (r.gameObject.layer == PipaVerse.Tri.CamadaPanorama) return "panorama";
                    if (Mathf.Max(r.bounds.size.x, r.bounds.size.z) > GRANDE) return "maior que 160 m";
                    foreach (var m in r.sharedMaterials) if (m != null && m.shader != null && m.shader.name.Contains("Agua")) return "água";
                }
                var lg = t.GetComponent<LODGroup>();
                if (lg != null) foreach (var lod in lg.GetLODs()) foreach (var lr in lod.renderers) if (lr != null && !todos.Contains(lr.transform)) return "LOD com renderizador fora";
            }
            return null;
        }

        static Bounds Caixa(GameObject g)
        {
            Bounds b = default; bool tem = false;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { if (tem) b.Encapsulate(r.bounds); else { b = r.bounds; tem = true; } }
            if (!tem) b = new Bounds(g.transform.position, Vector3.zero);
            return b;
        }

        /// <summary>LODGroup de 1 nível (CortePorTamanho do jogo) nos renderizadores sem LOD que vão para um setor; na fraca o StreamingSetores troca para 2%.</summary>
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

        static void DesfazerPrefab(GameObject raiz)
        {
            var pre = PrefabUtility.GetOutermostPrefabInstanceRoot(raiz);
            if (pre != null) PrefabUtility.UnpackPrefabInstance(pre, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        static bool Fica(Collider col)
        {
            var n = col.name.ToLowerInvariant() + "/" + (col.transform.parent != null ? col.transform.parent.name.ToLowerInvariant() : "");
            foreach (var s in ColisorFica) if (n.Contains(s)) return true;
            return false;
        }

        /// <summary>
        /// Deixa no núcleo um objeto "_colisor" com cada colisor da subárvore que precisa ficar (<paramref name="todos"/>: todos; senão
        /// só os de <see cref="ColisorFica"/>); o visual sai sem ele. A ColisorSetor guarda o que os sistemas liam do Renderer (SS).
        /// </summary>
        static int Separar(GameObject raiz, bool todos)
        {
            int n = 0;
            foreach (var col in raiz.GetComponentsInChildren<Collider>(true))
            {
                if (!todos && !Fica(col)) continue;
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
                n++;
            }
            return n;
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

        // ------------------------------------------------------------------ Addressables

        static AddressableAssetGroup GrupoLimpo(AddressableAssetSettings aa, string nome, BundledAssetGroupSchema.BundlePackingMode modo)
        {
            var g = aa.FindGroup(nome);
            if (g != null) foreach (var e in g.entries.ToList()) g.RemoveAssetEntry(e, false);
            else g = aa.CreateGroup(nome, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var bs = g.GetSchema<BundledAssetGroupSchema>() ?? g.AddSchema<BundledAssetGroupSchema>();
            bs.BundleMode = modo;
            bs.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
            bs.IncludeInBuild = true;
            bs.BuildPath.SetVariableByName(aa, AddressableAssetSettings.kLocalBuildPath);
            bs.LoadPath.SetVariableByName(aa, AddressableAssetSettings.kLocalLoadPath);
            return g;
        }

        static bool Enderecavel(string p)
        {
            if (!(p.StartsWith("Assets/") || p.StartsWith("Packages/"))) return false;
            var x = p.ToLowerInvariant();
            if (x.EndsWith(".cs") || x.EndsWith(".dll") || x.EndsWith(".asmdef") || x.EndsWith(".asmref") || x.EndsWith(".unity")) return false;
            if (x.Contains("/editor/") || x.Contains("/resources/") || x.StartsWith("assets/addressableassetsdata")) return false;
            return true;
        }

        /// <summary>Registra a ReeloCity e as cenas de setor e deixa explícito, por conjunto de cenas que usa, tudo que é usado por mais de uma.</summary>
        static string Registrar(List<string> setores)
        {
            var aa = AddressableAssetSettingsDefaultObject.GetSettings(true);
            var gS = GrupoLimpo(aa, Grupo, BundledAssetGroupSchema.BundlePackingMode.PackSeparately);
            var gN = GrupoLimpo(aa, GrupoNucleo, BundledAssetGroupSchema.BundlePackingMode.PackSeparately);
            var gC = GrupoLimpo(aa, GrupoComNucleo, BundledAssetGroupSchema.BundlePackingMode.PackTogether);
            var gE = GrupoLimpo(aa, GrupoEntreSetores, BundledAssetGroupSchema.BundlePackingMode.PackTogetherByLabel);
            foreach (var l in aa.GetLabels().Where(l => l.StartsWith("sset_")).ToList()) aa.RemoveLabel(l, false);
            var eN = aa.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(CenaPrincipal), gN, false, false); eN.address = "ReeloCity";
            var caminhos = new List<string> { CenaPrincipal };
            foreach (var s in setores)
            {
                var c = $"{PastaCenas}/{s}.unity";
                var e = aa.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(c), gS, false, false); e.address = s;
                caminhos.Add(c);
            }
            var usos = new Dictionary<string, List<int>>();
            int resNucleo = 0, resSetor = 0;
            for (int i = 0; i < caminhos.Count; i++)
                foreach (var d in AssetDatabase.GetDependencies(caminhos[i], true))
                {
                    if (d == caminhos[i]) continue;
                    if (!Enderecavel(d)) { if (d.Contains("/Resources/")) { if (i == 0) resNucleo++; else resSetor++; } continue; }
                    if (!usos.TryGetValue(d, out var l)) usos[d] = l = new List<int>();
                    l.Add(i);
                }
            int comNucleo = 0, entreSetores = 0, exclusivos = 0; var assinaturas = new HashSet<string>();
            long bytesCom = 0, bytesEntre = 0;
            foreach (var kv in usos)
            {
                if (kv.Value.Count < 2) { exclusivos++; continue; }
                var guid = AssetDatabase.AssetPathToGUID(kv.Key);
                long tam = 0; try { tam = new FileInfo(kv.Key).Length; } catch { }
                if (kv.Value.Contains(0)) { aa.CreateOrMoveEntry(guid, gC, false, false); comNucleo++; bytesCom += tam; continue; }
                var sig = "sset_" + Hash(string.Join(",", kv.Value));
                if (assinaturas.Add(sig)) aa.AddLabel(sig, false);
                var e = aa.CreateOrMoveEntry(guid, gE, false, false);
                e.labels.Clear(); e.SetLabel(sig, true, false, false);
                entreSetores++; bytesEntre += tam;
            }
            aa.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
            AssetDatabase.SaveAssets();
            return $"Addressables: ReeloCity ({GrupoNucleo}) + {setores.Count} cenas ({Grupo}, um bundle por cena); {exclusivos} assets só de uma cena (no bundle dela); " +
                   $"{comNucleo} assets do núcleo usados por setores → {GrupoComNucleo} ({bytesCom / 1048576} MB de arquivo-fonte); {entreSetores} assets só entre setores → {GrupoEntreSetores} " +
                   $"em {assinaturas.Count} bundles por conjunto de setores ({bytesEntre / 1048576} MB de fonte); dependências em Resources (duplicadas se o jogo também as carregar por nome): núcleo {resNucleo}, setores {resSetor}";
        }

        static string Hash(string s)
        {
            unchecked { ulong h = 1469598103934665603UL; foreach (char c in s) { h ^= c; h *= 1099511628211UL; } return h.ToString("x16"); }
        }
    }
}
#endif
