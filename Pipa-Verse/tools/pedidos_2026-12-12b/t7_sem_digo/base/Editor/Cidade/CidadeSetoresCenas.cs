// o12f (12/11/2026): PORTADO de tools/web/WebSetoresCenas.cs (pipeline da cópia Web) para o projeto principal por tools/agentes_2026-11-12/o12f_novo/portar.py.
// Mesmo algoritmo; muda só: namespace/classe, pastas em Assets/PipaVerse/Gerado/, cena = núcleo gerado (a fonte ReeloCity.unity não é tocada),
// sem MenuItem e, no Registrar, só as entradas de cena (Use Asset Database no editor). Ver GeradorCidade.cs.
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

namespace PipaVerse.EditorTools.Cidade
{
    /// <summary>
    /// Cenas aditivas por setor — streaming de verdade (04/11/2026; refeito em 06/11/2026 pelo agente QQ, com as regras do agente SS).
    /// Roda DEPOIS de <see cref="CidadeSetores.GerarV6"/>, na mesma sessão, na cena da cópia.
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
    public static class CidadeSetoresCenas
    {
        static string Rel => GeradorCidade.Relatorios;
        const string CenaPrincipal = GeradorCidade.Nucleo;
        static string CenaOriginal => GeradorCidade.FonteAbs;
        public const string PastaCenas = GeradorCidade.Gerado + "/Cidade/Setores";
        public const float GRANDE = 160f;
        /// <summary>Lado da cena de setor = lado da célula (06/11, ordem do Eduardo: 50 m; uma cena por célula).</summary>
        public static float SETOR => CidadeSetores.CELULA;
        /// <summary>true: o colisor vai para a cena do setor junto com o visual (menos as exceções de <see cref="ColisorFica"/>). false: modelo do SS, todo colisor fica no núcleo.</summary>
        public static bool COLISOR_VAI_JUNTO = true;
        const string Grupo = "SetoresCidade", GrupoNucleo = "CidadeNucleo", GrupoComNucleo = "CidadeCompartilhado", GrupoEntreSetores = "SetoresCompartilhados";
        // 06/11 (TT): os interiores (~640 MB, Casa_G129, barbearia) ficavam sempre na núcleo; vão para a cena perto da célula deles
        static readonly string[] Raizes = { "ReeloCityBairros", "ModelosCenario", "Interiores" };   // 07/11 (b12): Interiores_Antigos foi APAGADA da ReeloCity (Eduardo aprovou)
        /// <summary>
        /// Nomes (contém) que scripts procuram na partida — ficam na cena principal (ver docs/architecture/setores-cidade-streaming.md).
        /// 06/11/2026 (agente SS): saíram da lista os que deixaram de precisar do objeto no núcleo — Poste (CicloDiaNoite: lâmpadas no
        /// DadosSetoresCidade), Porta/porta/Banco/banco/Barraca (LugaresCidade: candidatos no DadosSetoresCidade), Toldo/Marquise/
        /// Cobertura/Placa (só pelo nome do colisor, que fica: ChaoAlcancavel; CAM-04 pela ColisorSetor),
        /// Lixeira/Cone/Hidrante/Orelhao (o que o InstaladorObjetosRua instala já fica pela tabela) e Caixa (só a "Caixa_Fundo" do
        /// quarto do Prólogo era procurada; "Caixa" prendia toda Casa_*_CaixaDagua e a lotérica). Entraram os nomes exatos:
        /// Caixa_Fundo e Casa_G131_ (JogoPrologo: paredes e porta da casa do jogador), PF_Shop_/PF_loja_ (raiz da loja).
        /// </summary>
        // 06/11 (QQ): "grama" saiu — só o PeladaPES procura o gramado, e na hora da pelada o jogador está no campinho (célula carregada);
        // sons, pegadas e pneus leem o nome na hora do toque
        // 06/11 (QQ): "Oficina_Quintal" saiu — o JogoTrabalhoPipa só precisa do crate_1 (que fica pelo nome) e tem busca global de reserva.
        // 06/11 (QQ): "carro_" saiu — os carros parados chegam com a cena perto e o TrafegoCidade/ReguladorTransito/GerenteCenarios os arrumam
        // pelo StreamingSetores.CenaMudou (TrafegoCidade.CarrosProntos)
        // 06/11 (agente WW, bce5ed5fe): Vitrine, PF_Shop_, PF_loja_, Casa_G131_, Trave_, Campinho, Passagem_Campinho, Lago_agua e
        // Riacho_agua viraram "marcos"/"aguas" no DadosSetoresCidade (Coleta.De); Caixa_Fundo e Biruta não existem na ReeloCity;
        // Cap2_ é ligado/desligado pelo código na chegada. Ficam só estes (e as salas Interiores/Interior_*, regra à parte).
        public static readonly string[] Nucleo = { "crate_1", "Quadra_piso" };
        /// <summary>06/11/2026 (agente SS): vazia — os pisos dos cães vão no DadosSetoresCidade (bounds medidos antes de mover).</summary>
        static readonly string[] NucleoComeco = { };
        /// <summary>
        /// 06/11/2026 (agente QQ): colisores (nome do objeto ou do pai, minúsculo, contém) que FICAM no núcleo mesmo com o visual indo
        /// para o setor: chão de rua/calçada (PovoarCidade, LugaresCidade, ChaoAlcancavel, NPCs e trânsito longe do jogador) e
        /// coberturas.
        /// </summary>
        public static readonly string[] ColisorFica = { "calcada", "calçada", "asfalto", "rua", "beco", "viela", "grama", "chao", "chão", "piso", "passeio", "meio_fio", "meiofio",
            "toldo", "marquise", "cobertura", "placa", "banco" };   // banco: LugaresCidade.Banco mede o assento no próprio colisor (SS)
        static readonly System.Type[] SoVisual = { typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer), typeof(LODGroup) };
        static PipaVerse.GTA4.TabelaObjetosRua tabelaRua;
        static HashSet<Object> referidos;
        static readonly Dictionary<GameObject, string> veredito = new Dictionary<GameObject, string>();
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
            Debug.Log("[Cidade] ReeloCity restaurada do projeto principal antes do pipeline");
        }

        static List<GameObject> plano; static Dictionary<string, int> porqueFica; static int fica; static Scene cenaPlano;
        /// <summary>07/11/2026 (b11): por que cada renderizador que ficou no núcleo ficou (relatório dos 20 maiores por MB).</summary>
        static readonly Dictionary<Renderer, string> motivoFica = new Dictionary<Renderer, string>();

        /// <summary>
        /// Escolhe as subárvores que vão para as cenas (antes do GerarV6, na cena aberta) e põe em <see cref="CidadeSetores.CentroDe"/> o
        /// centro da subárvore de cada renderizador: a versão distante de cada célula fica com exatamente o que a cena dela leva.
        /// </summary>
        public static string Planejar()
        {
            var cena = SceneManager.GetSceneByPath(CenaPrincipal);
            if (!cena.IsValid() || !cena.isLoaded) cena = EditorSceneManager.OpenScene(CenaPrincipal, OpenSceneMode.Single);
            SceneManager.SetActiveScene(cena);
            cenaPlano = cena;
            linhaElevadores = ComPilha(() => PrepararElevadores(cena));   // antes do Referidos: as portas saem da torre (07/11, b9)
            referidos = Referidos(cena);
            linhaRecorte = ComPilha(() => RecortarPisos(cena));
            veredito.Clear(); MarcarRua.Clear(); motivoFica.Clear();
            tabelaRua = PipaVerse.GTA4.TabelaObjetosRua.Atual;
            porqueFica = new Dictionary<string, int>();
            var vai = new HashSet<GameObject>(); fica = 0;
            foreach (var raiz in cena.GetRootGameObjects().Where(g => Raizes.Contains(g.name)))
            foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (vai.Contains(r.gameObject)) continue;
                if (!GeradorCidade.NaArea(r.bounds.center)) { fica++; porqueFica["fora da área de teste"] = porqueFica.TryGetValue("fora da área de teste", out int qa) ? qa + 1 : 1; continue; }
                string porque = null; GameObject escolhida = null;
                // 07/11 (b9): peça sob um script do vento (AlinharAoVento/FolhasNoVento) desce só junto com o dono do script, inteira
                var dono = DonoDoVento(r.transform);
                foreach (var cand in dono != null ? new[] { dono } : Candidatas(r.gameObject))
                {
                    if (vai.Contains(cand)) { escolhida = cand; porque = null; break; }
                    // 06/11 (build 1): uma pasta grande (ex.: 40 mil peças do Centro) caía inteira na célula do centro dela — a cena perto
                    // dela só carregava perto daquele ponto. Subárvore com mais de 1,5 célula de lado desce para as menores.
                    if (cand != r.gameObject && cand != dono && !LodDono.Contains(cand)) { var bx = Caixa(cand); if (Mathf.Max(bx.size.x, bx.size.z) > 1.5f * SETOR) continue; }
                    porque = Veredito(cand);
                    if (porque == null) { escolhida = cand; break; }
                }
                if (escolhida == null && porque == null) porque = "script entre a peça e o dono do LOD";
                if (escolhida == null) { fica++; porqueFica[porque] = porqueFica.TryGetValue(porque, out int q) ? q + 1 : 1; motivoFica[r] = porque; continue; }
                vai.Add(escolhida);
            }
            plano = vai.Where(g => { for (var p = g.transform.parent; p != null; p = p.parent) if (vai.Contains(p.gameObject)) return false; return true; }).ToList();
            var centro = new Dictionary<Renderer, Vector3>();
            foreach (var g in plano) { var c = Caixa(g).center; foreach (var r in g.GetComponentsInChildren<Renderer>(true)) centro[r] = c; }
            CidadeSetores.CentroDe = r => centro.TryGetValue(r, out var c) ? c : r.bounds.center;
            return $"plano: {plano.Count} subárvores vão, {fica} renderizadores ficam";
        }

        public static string Dividir(bool registrar)
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            var cena = SceneManager.GetSceneByPath(CenaPrincipal);
            if (!cena.IsValid() || !cena.isLoaded) cena = EditorSceneManager.OpenScene(CenaPrincipal, OpenSceneMode.Single);
            SceneManager.SetActiveScene(cena);
            if (plano == null || cenaPlano != cena || plano.Any(g => g == null)) Planejar();
            var celulas = Object.FindObjectsByType<PipaVerse.Mundo.SetorCidade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (celulas.Length == 0) return "ERRO: rode CidadeSetores.GerarV6 antes";
            if (celulas.Any(c => !string.IsNullOrEmpty(c.cenaSetor))) return "ERRO: a cena já foi dividida (RestaurarCena + GerarV6 antes)";
            // cena sem nome aberta (calibração da versão distante) impede criar cena aditiva: fecha
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc != cena && string.IsNullOrEmpty(sc.path)) EditorSceneManager.CloseScene(sc, true);
            }
            if (AssetDatabase.IsValidFolder(PastaCenas)) AssetDatabase.DeleteAsset(PastaCenas);
            Directory.CreateDirectory(PastaCenas); AssetDatabase.Refresh();
            var celDe = new Dictionary<Renderer, PipaVerse.Mundo.SetorCidade>();
            foreach (var c in celulas) if (c.detalhe != null) foreach (var r in c.detalhe) if (r != null) celDe[r] = c;
            // 06/11/2026 (agente SS): dados leves medidos ANTES de mover o visual (postes, lugares, pisos dos cães); ficam no núcleo
            var coleta = PipaVerse.Mundo.DadosSetoresCidade.Coleta.De(cena);
            string linhaMalhas = ExtrairMalhasDeModelo(cena);
            string linhaColisorGlobal = ComPilha(() => ColisorSoGlobal(cena));   // 07/11 (b10): malha só de colisão em todo colisor sem visual
            int naoEstaticos = 0, ruasMarcadas = 0;

            // 2) uma cena por célula: a do centro da subárvore (o mesmo ponto que pôs os renderizadores dela na célula da versão distante)
            var porSetor = new Dictionary<Vector2Int, List<GameObject>>();
            foreach (var g in plano)
            {
                var c = Caixa(g).center; var sk = new Vector2Int(Mathf.FloorToInt(c.x / SETOR), Mathf.FloorToInt(c.z / SETOR));
                if (!porSetor.TryGetValue(sk, out var l)) porSetor[sk] = l = new List<GameObject>();
                l.Add(g);
            }

            // 3) três cenas por célula (anéis): PERTO = as subárvores com os colisores; MÉDIO = cópia só do LOD mais simples que o
            //    próprio modelo já tem (sem colisor, sem sombra), do que é visível além de 50 m; LONGE = a versão distante da célula
            var linhas = new List<string>(); var enderecos = new List<string>(); var caixas = new List<Bounds>(); var nCols = new List<int>();
            var niveis = new List<int>(); var chavesIdx = new List<Vector2Int>();
            var porChave = new Dictionary<Vector2Int, PipaVerse.Mundo.SetorCidade>();
            foreach (var c in celulas) porChave[c.chave] = c;
            var paiCel = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "SetoresCidade");
            var cenasDe = new Dictionary<PipaVerse.Mundo.SetorCidade, string[]>();
            long movidos = 0, rendsMovidos = 0, colsMovidos = 0, colsFicaram = 0, medios = 0, mediosFora = 0;
            PipaVerse.Mundo.SetorCidade Celula(Vector2Int k, Bounds cx)
            {
                if (porChave.TryGetValue(k, out var c)) return c;
                var go = new GameObject($"Setor_{k.x}_{k.y}"); if (paiCel != null) go.transform.SetParent(paiCel.transform, false); else SceneManager.MoveGameObjectToScene(go, cena);
                go.transform.position = new Vector3((k.x + 0.5f) * SETOR, 0f, (k.y + 0.5f) * SETOR); go.isStatic = true;
                c = go.AddComponent<PipaVerse.Mundo.SetorCidade>(); c.chave = k; c.caixa = cx; c.detalhe = new Renderer[0];
                porChave[k] = c; return c;
            }
            string Salvar(string nome, int nivel, Vector2Int k, Scene nova, PipaVerse.Mundo.SetorConteudo conteudo, List<Renderer> rends, Bounds cx, int cols)
            {
                conteudo.endereco = nome; conteudo.nivel = nivel;
                conteudo.chaves = new[] { k }; conteudo.inicio = new[] { 0, rends.Count }; conteudo.renderers = rends.ToArray();
                EditorSceneManager.SaveScene(nova, $"{PastaCenas}/{nome}.unity");
                EditorSceneManager.CloseScene(nova, true);
                enderecos.Add(nome); caixas.Add(cx); nCols.Add(cols); niveis.Add(nivel); chavesIdx.Add(k);
                return nome;
            }
            var medioDe = new Dictionary<Vector2Int, (GameObject topo, List<Renderer> rends, Bounds cx)>();
            Vector2Int Bloco(Vector2Int k) => new Vector2Int(Mathf.FloorToInt(k.x / 2f), Mathf.FloorToInt(k.y / 2f));
            // várias células numa cena (blocos de 2x2 = 100 m: médio e longe, menos cenas/bundles)
            string SalvarBloco(string nome, int nivel, List<(Vector2Int k, GameObject topo, List<Renderer> rends, Bounds cx)> itens)
            {
                var nova = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                var raiz = new GameObject(nome); SceneManager.MoveGameObjectToScene(raiz, nova);
                var c = raiz.AddComponent<PipaVerse.Mundo.SetorConteudo>();
                var ch = new List<Vector2Int>(); var ini = new List<int>(); var rs = new List<Renderer>(); Bounds cx = default; bool tem = false;
                foreach (var it in itens.OrderBy(i => i.k.x).ThenBy(i => i.k.y))
                {
                    it.topo.transform.SetParent(null, true); SceneManager.MoveGameObjectToScene(it.topo, nova); it.topo.transform.SetParent(raiz.transform, true);
                    ch.Add(it.k); ini.Add(rs.Count); rs.AddRange(it.rends);
                    if (tem) cx.Encapsulate(it.cx); else { cx = it.cx; tem = true; }
                }
                ini.Add(rs.Count);
                c.endereco = nome; c.nivel = nivel; c.chaves = ch.ToArray(); c.inicio = ini.ToArray(); c.renderers = rs.ToArray();
                EditorSceneManager.SaveScene(nova, $"{PastaCenas}/{nome}.unity");
                EditorSceneManager.CloseScene(nova, true);
                enderecos.Add(nome); caixas.Add(cx); nCols.Add(0); niveis.Add(nivel); chavesIdx.Add(itens[0].k);
                return nome;
            }
            var plantas = ComPilha(() => PlantasPorCelula(cena, porSetor.Keys));   // 07/11 (b10): as plantas por instância descem com a célula
            foreach (var kv in porSetor.OrderBy(k => k.Key.x).ThenBy(k => k.Key.y))
            {
                var k = kv.Key;
                // ---- perto
                var nova = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                string nome = $"Perto_{k.x}_{k.y}";
                EditorSceneManager.SaveScene(nova, $"{PastaCenas}/{nome}.unity");   // a Unity não abre outra cena aditiva com uma sem nome aberta
                var topo = new GameObject(nome); SceneManager.MoveGameObjectToScene(topo, nova);
                var conteudo = topo.AddComponent<PipaVerse.Mundo.SetorConteudo>();
                var rends = new List<Renderer>(); Bounds cx = default; bool temCx = false; int cols = 0;
                // ---- médio (montado antes de mover, com as posições no mundo)
                var topoM = new GameObject($"medio_{k.x}_{k.y}"); SceneManager.MoveGameObjectToScene(topoM, cena);
                var rendsM = new List<Renderer>(); Bounds cxM = default; bool temM = false;
                var ventoMedio = new Dictionary<PipaVerse.Historia.AlinharAoVento, Transform>();
                foreach (var g in kv.Value)
                {
                    DesfazerPrefab(g);
                    bool malhaViaria = g.GetComponentsInParent<Transform>(true).Any(t => t.name == "MalhaViaria");
                    colsFicaram += Separar(g, todos: malhaViaria || !COLISOR_VAI_JUNTO);
                    CortePorTamanho(g);
                    foreach (var lg in g.GetComponentsInChildren<LODGroup>(true))
                    {
                        var lods = lg.GetLODs(); if (lods.Length == 0) continue;
                        var ult = lods[lods.Length - 1];
                        var es = lg.transform.lossyScale; float tam = lg.size * Mathf.Max(Mathf.Abs(es.x), Mathf.Max(Mathf.Abs(es.y), Mathf.Abs(es.z)));
                        float h = Mathf.Max(1e-4f, ult.screenRelativeTransitionHeight);
                        // some antes de 50 m (lodBias 2, FOV 60): não vai para o anel médio
                        if (tam * 2f / (2f * h * Mathf.Tan(30f * Mathf.Deg2Rad)) < 50f) { mediosFora++; continue; }
                        foreach (var r0 in ult.renderers)
                        {
                            var mr = r0 as MeshRenderer; var mf = r0 != null ? r0.GetComponent<MeshFilter>() : null;
                            if (mr == null || mf == null || mf.sharedMesh == null) continue;
                            if (!r0.gameObject.activeInHierarchy || !mr.enabled) continue;   // desligado (inativo que desceu): sem cópia no médio
                            if (r0.GetComponentInParent<PipaVerse.Historia.FolhasNoVento>(true) != null) continue;   // 07/11: as folhas andam — sem cópia parada no médio
                            var go = new GameObject(r0.name + "_medio") { layer = r0.gameObject.layer };
                            go.transform.SetParent(PaiMedio(r0.transform, topoM.transform, ventoMedio), false);
                            go.transform.SetPositionAndRotation(r0.transform.position, r0.transform.rotation);
                            go.transform.localScale = r0.transform.lossyScale;
                            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                            var nr = go.AddComponent<MeshRenderer>(); EditorUtility.CopySerialized(mr, nr);
                            nr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; nr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                            nr.forceRenderingOff = false; nr.enabled = true;
                            // mesmo corte do original: a mesma distância em que o LOD mais simples dele some
                            var ng = go.AddComponent<LODGroup>(); ng.fadeMode = LODFadeMode.None;
                            ng.SetLODs(new[] { new LOD(h, new Renderer[] { nr }) }); ng.RecalculateBounds();
                            var es2 = go.transform.lossyScale; float tam2 = ng.size * Mathf.Max(Mathf.Abs(es2.x), Mathf.Max(Mathf.Abs(es2.y), Mathf.Abs(es2.z)));
                            if (tam > 1e-4f && tam2 > 1e-4f) ng.SetLODs(new[] { new LOD(Mathf.Clamp(h * tam2 / tam, 1e-4f, 1f), new Renderer[] { nr }) });
                            rendsM.Add(nr); medios++;
                            if (temM) cxM.Encapsulate(nr.bounds); else { cxM = nr.bounds; temM = true; }
                        }
                    }
                    foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { rends.Add(r); if (temCx) cx.Encapsulate(r.bounds); else { cx = r.bounds; temCx = true; } }
                    foreach (var col in g.GetComponentsInChildren<Collider>(true))
                    {
                        cols++; if (temCx) cx.Encapsulate(col.bounds); else { cx = col.bounds; temCx = true; }
                        // a marca guarda o pai/material de ANTES de mover (CAM-04 decide pelo nome do pai)
                        if (col.GetComponent<PipaVerse.Mundo.ColisorSetor>() == null) PipaVerse.Mundo.ColisorSetor.Preencher(col, col.gameObject.AddComponent<PipaVerse.Mundo.ColisorSetor>());
                    }
                    if (!g.isStatic) naoEstaticos++;
                    foreach (var tr in g.GetComponentsInChildren<Transform>(true))
                        if (MarcarRua.Contains(tr.gameObject) && tr.GetComponent<PipaVerse.GTA4.ObjetoRuaNoSetor>() == null) { tr.gameObject.AddComponent<PipaVerse.GTA4.ObjetoRuaNoSetor>(); ruasMarcadas++; }
                    bool ligado = g.activeInHierarchy;   // desligado por um pai que fica (Cap2_): continua desligado
                    g.transform.SetParent(null, true);
                    SceneManager.MoveGameObjectToScene(g, nova);
                    g.transform.SetParent(topo.transform, true);
                    if (!ligado) g.SetActive(false);
                    movidos++;
                }
                if (plantas.perto.TryGetValue(k, out var plP))
                {
                    PlantasNaCena(plantas, plP, topo.transform, null);
                    if (temCx) cx.Encapsulate(plP.caixa); else { cx = plP.caixa; temCx = true; }
                }
                bool comPlantasMedio = plantas.medio.TryGetValue(k, out var plM);
                if (comPlantasMedio)
                {
                    PlantasNaCena(plantas, plM, topoM.transform, nome);
                    if (temM) cxM.Encapsulate(plM.caixa); else { cxM = plM.caixa; temM = true; }
                }
                var cel = Celula(k, cx);
                rendsMovidos += rends.Count; colsMovidos += cols;
                coleta.Marcar(nova, nome);   // 06/11/2026 (agente SS): o que foi para esta cena (lâmpada só acende com ela carregada)
                var n0 = Salvar(nome, 0, k, nova, conteudo, rends, cx, cols);
                if (rendsM.Count > 0 || comPlantasMedio) medioDe[k] = (topoM, rendsM, cxM); else Object.DestroyImmediate(topoM);
                cenasDe[cel] = new[] { n0, "", "" };
                linhas.Add($"  {nome}: {kv.Value.Count} subárvores, {rends.Count} renderizadores, {cols} colisores, médio {rendsM.Count}, caixa {cx.size.x:F0}×{cx.size.z:F0} m");
            }
            // ---- médio em blocos de 2x2 células
            foreach (var g in medioDe.GroupBy(x => Bloco(x.Key)))
            {
                var nomeM = SalvarBloco($"Medio_{g.Key.x}_{g.Key.y}", 1, g.Select(x => (x.Key, x.Value.topo, x.Value.rends, x.Value.cx)).ToList());
                foreach (var x in g) cenasDe[porChave[x.Key]][1] = nomeM;
            }
            // ---- longe: a versão distante de cada célula sai do núcleo, em blocos de 2x2 células
            int longes = 0;
            var longeDe = new List<(Vector2Int k, GameObject topo, List<Renderer> rends, Bounds cx)>();
            foreach (var cel in porChave.Values)
            {
                var mrD = cel.GetComponent<MeshRenderer>(); var mfD = cel.GetComponent<MeshFilter>();
                if (mrD == null || mfD == null || mfD.sharedMesh == null) continue;
                var go = new GameObject($"versao_distante_{cel.chave.x}_{cel.chave.y}") { layer = cel.gameObject.layer };
                SceneManager.MoveGameObjectToScene(go, cena);
                go.transform.SetPositionAndRotation(cel.transform.position, cel.transform.rotation); go.isStatic = true;
                go.AddComponent<MeshFilter>().sharedMesh = mfD.sharedMesh;
                var nr = go.AddComponent<MeshRenderer>(); EditorUtility.CopySerialized(mrD, nr); nr.enabled = true;
                Object.DestroyImmediate(mrD); Object.DestroyImmediate(mfD);
                longeDe.Add((cel.chave, go, new List<Renderer> { nr }, nr.bounds));
            }
            foreach (var g in longeDe.GroupBy(x => Bloco(x.k)))
            {
                var nomeL = SalvarBloco($"Longe_{g.Key.x}_{g.Key.y}", 2, g.ToList());
                foreach (var x in g) { var cel = porChave[x.k]; if (!cenasDe.TryGetValue(cel, out var arr)) cenasDe[cel] = arr = new[] { "", "", "" }; arr[2] = nomeL; }
                longes++;
            }
            foreach (var cel in porChave.Values)
            {
                if (cel.detalhe != null) cel.detalhe = cel.detalhe.Where(r => r != null && r.gameObject.scene == cena).ToArray();
                if (cenasDe.TryGetValue(cel, out var arr)) { cel.cenas = arr; cel.cenaSetor = arr[0]; }
                EditorUtility.SetDirty(cel);
            }
            // índice das cenas e dados do SS no núcleo
            var pai = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "SetoresCidade");
            var io = new GameObject("IndiceCenasSetores"); if (pai != null) io.transform.SetParent(pai.transform, false); else SceneManager.MoveGameObjectToScene(io, cena);
            var indice = io.AddComponent<PipaVerse.Mundo.IndiceCenasSetores>();
            indice.enderecos = enderecos.ToArray(); indice.caixas = caixas.ToArray(); indice.colisores = nCols.ToArray();
            indice.niveis = niveis.ToArray(); indice.chaves = chavesIdx.ToArray(); indice.celula = SETOR;
            var dadosGo = Object.FindObjectsByType<PipaVerse.Mundo.DadosSetoresCidade>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(d => d.gameObject.scene == cena);
            if (dadosGo == null) { var g = new GameObject("DadosSetoresCidade"); SceneManager.MoveGameObjectToScene(g, cena); dadosGo = g.AddComponent<PipaVerse.Mundo.DadosSetoresCidade>(); }
            string linhaPisosCaes = ComPilha(() => PisosDosCaes(coleta.pacote));   // 07/11 (b9): o pedaço recortado não vira piso novo dos cães
            dadosGo.dados = coleta.pacote; EditorUtility.SetDirty(dadosGo);
            string linhaDados = $"dados no núcleo (DadosSetoresCidade): {coleta.Lampadas} lâmpadas de poste, {coleta.Lugares} candidatos de lugar, {coleta.Pisos} pisos dos cães, {coleta.Marcos} marcos, {coleta.Aguas} águas; {coleta.NoSetor()} deles com o visual numa cena de setor";
            string linhaAneis = $"anéis: {niveis.Count(x => x == 0)} cenas perto (1 célula), {niveis.Count(x => x == 1)} médio (blocos de 2x2 células; {medios} cópias do LOD mais simples; {mediosFora} grupos somem antes de 50 m e ficam só no perto), {longes} longe";
            string linhaColisorSo = ComPilha(() => ColisorSoPosicao(cena));   // 07/11 (b9): colisor sem visual no núcleo = malha só de colisão
            EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);

            int rendsNucleo = 0, colsNucleo = 0;
            foreach (var g in cena.GetRootGameObjects()) { rendsNucleo += g.GetComponentsInChildren<Renderer>(true).Length; colsNucleo += g.GetComponentsInChildren<Collider>(true).Length; }
            string linhaNucleoMb = ComPilha(() => NucleoPorMb(cena));

            var sb = new StringBuilder();
            sb.AppendLine($"Cenas de setor (06/11, streaming em anéis): {porSetor.Count} células de {SETOR} m com cena perto; {movidos} subárvores com {rendsMovidos} renderizadores e {colsMovidos} colisores movidos " +
                          $"({naoEstaticos} subárvores sem a marca de estático tratadas como cenário parado; {colsFicaram} colisores separados no núcleo: MalhaViaria, chão, coberturas); {relogio.Elapsed.TotalSeconds:F0} s");
            sb.AppendLine($"núcleo depois: {rendsNucleo} renderizadores, {colsNucleo} colisores (cenário que ficou: {fica} renderizadores)");
            sb.AppendLine("ficaram no núcleo por (renderizadores): " + string.Join(", ", porqueFica.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value}")));
            sb.AppendLine(linhaDados);
            sb.AppendLine(linhaAneis);
            sb.AppendLine(linhaMalhas);
            sb.AppendLine(linhaRecorte);
            sb.AppendLine(linhaElevadores);
            sb.AppendLine(linhaColisorGlobal);
            sb.AppendLine(linhaNucleoMb);
            sb.AppendLine(plantas.linha);
            sb.AppendLine(linhaColisorSo);
            sb.AppendLine(linhaPisosCaes);
            sb.AppendLine($"objetos de rua da tabela nas cenas de setor (instalados quando a cena chega, ObjetoRuaNoSetor): {ruasMarcadas}");
            if (registrar) sb.AppendLine(Registrar(enderecos));
            plano = null; CidadeSetores.CentroDe = null;
            sb.AppendLine(string.Join("\n", linhas));
            File.WriteAllText(Rel + "relatorio_setores_cenas.txt", sb.ToString());
            Debug.Log("[Cidade] " + sb.ToString().Replace("\n", " | "));
            return string.Join(" | ", sb.ToString().Split('\n').Take(5));
        }

        /// <summary>Subárvores candidatas, da maior (até 3 pais acima, sem passar das raízes da cidade nem de pastas com > 64 filhos) ao próprio objeto.</summary>
        static IEnumerable<GameObject> Candidatas(GameObject g)
        {
            // 06/11 (build 2: 28.843 renderizadores ficaram por "LODGroup no pai"): o dono do LODGroup acima é um objeto só (o prédio
            // .glb com dezenas de peças) — sobe até ele SEMPRE, mesmo com mais de 64 filhos ou mais de 1,5 célula; daí para cima, as regras de sempre
            var l = new List<GameObject> { g }; var t = g.transform;
            Transform dono = null;
            for (var p = g.transform.parent; p != null && p.parent != null; p = p.parent) if (p.GetComponent<LODGroup>() != null) { dono = p; break; }
            if (dono != null)
            {
                for (var p = g.transform.parent; p != null && p != dono.parent; p = p.parent)
                {
                    if (p.GetComponents<Component>().Any(c => c != null && !SoVisual.Contains(c.GetType()) && !(c is Collider))) { l.Clear(); break; }
                    l.Add(p.gameObject);
                }
                if (l.Count == 0) yield break;   // script entre a peça e o dono do LOD: fica
                l.RemoveRange(0, l.Count - 1);   // abaixo do dono não vale (as referências do LODGroup não atravessam cenas)
                t = dono; LodDono.Add(dono.gameObject);
            }
            for (int i = 0; i < 3 && t.parent != null && t.parent.parent != null; i++)
            {
                t = t.parent;
                if (t.GetComponents<Component>().Any(c => c != null && !SoVisual.Contains(c.GetType()) && !(c is Collider))) break;
                if (t.childCount > 64) break;
                l.Add(t.gameObject);
            }
            for (int i = l.Count - 1; i >= 0; i--) yield return l[i];
        }
        /// <summary>Donos de LODGroup (um objeto só, pode ser maior que 1,5 célula).</summary>
        static readonly HashSet<GameObject> LodDono = new HashSet<GameObject>();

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
                if (i < 5) { var mb = tp.GetComponents<MonoBehaviour>().FirstOrDefault(b => b != null); if (mb != null) return "script no pai: " + mb.GetType().Name; }
                if (tp.GetComponent<LODGroup>() != null) return "LODGroup no pai";
                if (referidos.Contains(tp.gameObject) || referidos.Contains(tp)) return "pai referenciado por script";
            }
            var todos = new HashSet<Transform>(raiz.GetComponentsInChildren<Transform>(true));
            foreach (var t in todos)
            {
                foreach (var n in Nucleo) if (t.name.Contains(n)) return "nome procurado por script: " + n;
                // salas de interior: só os filhos diretos de Interiores que começam com Interior_ (WW)
                // 18/11/2026 (T14): SÓ o nó da sala fica; os móveis dela descem soltos para a cena perto (GuardaRoupa da casa em
                // Perto_-17_-15). Quem procura peça da sala por nome usa PipaVerse.Mundo.PecasDaSala (cenas perto carregadas), não sala.Find.
                if (t.name.StartsWith("Interior_") && t.parent != null && t.parent.name == "Interiores") return "nome procurado por script: Interiores/Interior_*";
                var baixo = t.name.ToLowerInvariant();
                if (NucleoComeco.Any(n => baixo.StartsWith(n))) return "chão que os animais procuram";
                var ficha = tabelaRua != null ? tabelaRua.Achar(t.name, null) : null;
                if (ficha != null && ficha.tomba)
                {
                    // 06/11 (coordenador): o objeto de rua que o InstaladorObjetosRua instalaria VAI para a célula com a marca
                    // ObjetoRuaNoSetor (instala quando a cena chega); o que ele pularia (ModelosCenario, GTA4_Pedacos...) fica, para
                    // a varredura da partida não instalar com o caminho novo
                    if (!VaiInstalar(t, ficha)) return "objeto de rua (tabela) que o instalador pula";
                    MarcarRua.Add(t.gameObject);
                }
                // 07/11 (coordenador): o desligado desce com a célula e continua desligado na cena do setor (Dividir preserva). Só fica o que
                // um script referencia (regra "referência de script" abaixo) — o GameObject.Find por nome não acha objeto desligado.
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
                    if (!SoVisual.Contains(c.GetType()) && !(c is MonoBehaviour mv && VentoDesce(mv))) return "componente extra";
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

        const string PastaMalhas = GeradorCidade.Gerado + "/MalhasSetor";
        const string PastaPisos = GeradorCidade.Gerado + "/PisosCelula";
        static string linhaRecorte = "";

        /// <summary>
        /// 07/11/2026 (agente QQ; coordenador): os pisos maiores que 160 m (MalhaViaria, calçadas, gramados da cidade inteira) ficavam
        /// INTEIROS no núcleo. O VISUAL de cada um é recortado por célula de 50 m: cada triângulo vai para a célula do seu centroide
        /// (triângulos inteiros: nada de buraco nem de triângulo duplicado), com os mesmos vértices, UV, normais, cores e submalhas
        /// (mesmos materiais) — nenhum polígono a menos. Os pedaços são objetos novos irmãos do original e descem com a célula deles
        /// (o médio usa o mesmo pedaço, sem colisor). O ORIGINAL fica no núcleo só com o colisor (o chão contínuo onde se pisa) e uma
        /// ColisorSetor com o que o Renderer dizia (poças, passos, câmera). Só na cópia da build; a cena do principal não muda.
        /// </summary>
        static string RecortarPisos(Scene cena)
        {
            if (!AssetDatabase.IsValidFolder(PastaPisos)) { Directory.CreateDirectory(PastaPisos); AssetDatabase.Refresh(); }
            int pisos = 0, pedacos = 0, pisosColDesce = 0, pisosColFica = 0; long tris = 0, bytesCol = 0; float lado = SETOR;
            var lista = new List<MeshRenderer>();
            foreach (var raiz in cena.GetRootGameObjects().Where(g => Raizes.Contains(g.name)))
                foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy || r.GetComponent<PipaVerse.Mundo.SetorCidade>() != null) continue;
                    if (Mathf.Max(r.bounds.size.x, r.bounds.size.z) <= GRANDE) continue;
                    var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                    if (r.GetComponentInParent<LODGroup>(true) != null || r.gameObject.layer == PipaVerse.Tri.CamadaPanorama) continue;
                    if (r.sharedMaterials.Any(m => m != null && m.shader != null && m.shader.name.Contains("Agua"))) continue;
                    bool script = false; var t = r.transform;
                    for (int i = 0; i < 6 && t != null; i++, t = t.parent) if (t.GetComponents<MonoBehaviour>().Any(b => b != null)) { script = true; break; }
                    if (script || referidos.Contains(r) || referidos.Contains(r.gameObject) || referidos.Contains(mf)) continue;
                    lista.Add(r);
                }
            if (lista.Count > 0) { pedacoPiso.Clear(); pisosOrig.Clear(); }   // 2ª chamada (Dividir replaneja): os pisos já foram recortados, guarda os da 1ª
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var r in lista)
                {
                    var mf = r.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var tr = r.transform; var W = tr.localToWorldMatrix;
                    var v = m.vertices; if (v.Length == 0) continue;
                    var nrm = m.normals; var tan = m.tangents; var col = m.colors32;
                    var uvs = new List<Vector4>[4]; for (int c = 0; c < 4; c++) { uvs[c] = new List<Vector4>(); m.GetUVs(c, uvs[c]); }
                    var porCel = new Dictionary<Vector2Int, List<int>[]>();
                    for (int sm = 0; sm < m.subMeshCount; sm++)
                    {
                        if (m.GetTopology(sm) != MeshTopology.Triangles) continue;
                        var ind = m.GetTriangles(sm);
                        for (int k = 0; k + 2 < ind.Length; k += 3)
                        {
                            var cw = W.MultiplyPoint3x4((v[ind[k]] + v[ind[k + 1]] + v[ind[k + 2]]) / 3f);
                            var key = new Vector2Int(Mathf.FloorToInt(cw.x / lado), Mathf.FloorToInt(cw.z / lado));
                            if (!porCel.TryGetValue(key, out var arr)) { arr = new List<int>[m.subMeshCount]; for (int q = 0; q < arr.Length; q++) arr[q] = new List<int>(); porCel[key] = arr; }
                            arr[sm].Add(ind[k]); arr[sm].Add(ind[k + 1]); arr[sm].Add(ind[k + 2]);
                        }
                    }
                    if (porCel.Count < 2) continue;
                    var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m));
                    // 07/11/2026 (b9, coordenador): o COLISOR do piso também vai em pedaços — os MESMOS triângulos de cada pedaço do visual,
                    // numa malha só de colisão (posição + índice, sem normal/UV/cor; ninguém lê triangleIndex/textureCoord) que nenhum
                    // renderizador usa, sem Read/Write (a colisão é assada na build). O pedaço leva o colisor e desce com a célula perto.
                    // Fica no núcleo (só trocado pela malha de colisão, ColisorSoPosicao) o chão que os sistemas sondam na partida pela
                    // cidade inteira: nome de ColisorFica (rua, calçada, grama, chão, piso...) e a MalhaViaria — TrafegoCidade.Medir mede
                    // a altura de TODAS as faixas por raio no Start, e PovoarCidade/LugaresCidade/ChaoAlcancavel sondam longe do jogador.
                    var mcs = r.GetComponents<MeshCollider>().Where(mc => mc.sharedMesh == m && !mc.convex).ToList();
                    bool colDesce = mcs.Count > 0 && !mcs.Any(Fica) && !tr.GetComponentsInParent<Transform>(true).Any(x => x.name == "MalhaViaria");
                    if (mcs.Count > 0) { if (colDesce) pisosColDesce++; else pisosColFica++; }
                    int iOrig = pisosOrig.Count;
                    pisosOrig.Add((r.bounds, PipaVerse.AnimaisCidade.PisoNome(r, out _)));
                    foreach (var kv in porCel)
                    {
                        var mapa = new Dictionary<int, int>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>(); var nc = new List<Color32>();
                        var nu = new List<Vector4>[4]; for (int c = 0; c < 4; c++) nu[c] = new List<Vector4>();
                        var subs = new List<int>[kv.Value.Length];
                        for (int sm = 0; sm < kv.Value.Length; sm++)
                        {
                            subs[sm] = new List<int>(kv.Value[sm].Count);
                            foreach (int vi in kv.Value[sm])
                            {
                                if (!mapa.TryGetValue(vi, out int ni))
                                {
                                    ni = nv.Count; mapa[vi] = ni; nv.Add(v[vi]);
                                    if (nrm.Length == v.Length) nn.Add(nrm[vi]);
                                    if (tan.Length == v.Length) nt.Add(tan[vi]);
                                    if (col.Length == v.Length) nc.Add(col[vi]);
                                    for (int c = 0; c < 4; c++) if (uvs[c].Count == v.Length) nu[c].Add(uvs[c][vi]);
                                }
                                subs[sm].Add(ni);
                            }
                        }
                        var pm = new Mesh { name = m.name + "_c_" + kv.Key.x + "_" + kv.Key.y };
                        pm.indexFormat = nv.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                        pm.SetVertices(nv);
                        if (nn.Count == nv.Count) pm.SetNormals(nn);
                        if (nt.Count == nv.Count) pm.SetTangents(nt);
                        if (nc.Count == nv.Count) pm.SetColors(nc);
                        for (int c = 0; c < 4; c++) if (nu[c].Count == nv.Count) pm.SetUVs(c, nu[c]);
                        pm.subMeshCount = subs.Length;
                        for (int sm = 0; sm < subs.Length; sm++) pm.SetTriangles(subs[sm], sm, false);
                        pm.RecalculateBounds();
                        var arq = PastaPisos + "/" + guid + "_" + LimpoPiso(m.name) + "_" + kv.Key.x + "_" + kv.Key.y + "_" + pisos + ".asset";
                        AssetDatabase.CreateAsset(pm, arq);
                        using (var so = new SerializedObject(pm)) { var pr = so.FindProperty("m_IsReadable"); if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); } }
                        var go = new GameObject(r.name + "_c_" + kv.Key.x + "_" + kv.Key.y) { layer = r.gameObject.layer, tag = r.gameObject.tag };
                        GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(r.gameObject));
                        SceneManager.MoveGameObjectToScene(go, cena);
                        go.transform.SetParent(tr.parent, false);
                        go.transform.localPosition = tr.localPosition; go.transform.localRotation = tr.localRotation; go.transform.localScale = tr.localScale;
                        go.AddComponent<MeshFilter>().sharedMesh = pm;
                        var nr = go.AddComponent<MeshRenderer>(); EditorUtility.CopySerialized(r, nr);
                        pedacos++; tris += subs.Sum(x => x.Count) / 3;
                        pedacoPiso[nr.bounds] = iOrig;
                        if (colDesce)
                        {
                            var cms = MalhasColisao(nv, subs, pm.name);
                            var ncol = go.AddComponent<MeshCollider>(); EditorUtility.CopySerialized(mcs[0], ncol);
                            for (int ci = 0; ci < cms.Count; ci++)
                            {
                                AssetDatabase.CreateAsset(cms[ci], arq.Substring(0, arq.Length - ".asset".Length) + (cms.Count > 1 ? "_p" + ci : "") + "_col.asset"); SemLeitura(cms[ci]);
                                bytesCol += Bytes(cms[ci]);
                            }
                            if (cms.Count > 0) PorColisao(ncol, cms); else Object.DestroyImmediate(ncol);
                        }
                    }
                    if (colDesce) foreach (var mc in mcs) Object.DestroyImmediate(mc);
                    foreach (var c in r.GetComponents<Collider>()) if (c.GetComponent<PipaVerse.Mundo.ColisorSetor>() == null) PipaVerse.Mundo.ColisorSetor.Preencher(c, c.gameObject.AddComponent<PipaVerse.Mundo.ColisorSetor>());
                    Object.DestroyImmediate(r); Object.DestroyImmediate(mf);
                    pisos++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            return "pisos maiores que " + GRANDE + " m recortados por célula: " + pisos + " pisos em " + pedacos + " pedaços, " + (tris / 1000) + " mil triângulos (os mesmos, nenhum a menos); " +
                   $"colisor em pedaços (malha só de colisão, desce com a célula): {pisosColDesce} pisos, {bytesCol / 1048576f:F1} MB; colisor fica no núcleo (chão sondado na partida, ColisorFica/MalhaViaria): {pisosColFica} pisos";
        }

        // ------------------------------------------------------------------ b9 (07/11/2026, agente QQ; coordenador)

        static string linhaElevadores = "";
        const string PastaColisor = GeradorCidade.Gerado + "/ColisorSo";
        /// <summary>Caixa de cada pedaço de piso recortado → índice do piso original em <see cref="pisosOrig"/>.</summary>
        static readonly Dictionary<Bounds, int> pedacoPiso = new Dictionary<Bounds, int>();
        /// <summary>Piso recortado: caixa do original e se ele contava como piso dos cães (AnimaisCidade.PisoNome).</summary>
        static readonly List<(Bounds b, bool contava)> pisosOrig = new List<(Bounds, bool)>();

        /// <summary>Scripts do vento que moram na própria célula (só leem o vento do Jogo no Start/Update; nada os referencia).</summary>
        static bool VentoDesce(MonoBehaviour b) => b is PipaVerse.Historia.AlinharAoVento || b is PipaVerse.Historia.FolhasNoVento;

        /// <summary>O objeto com AlinharAoVento/FolhasNoVento acima da peça (ela mesma inclusive): a subárvore desce inteira com ele.</summary>
        static GameObject DonoDoVento(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
                if (p.GetComponent<PipaVerse.Historia.AlinharAoVento>() != null || p.GetComponent<PipaVerse.Historia.FolhasNoVento>() != null) return p.gameObject;
            return null;
        }

        /// <summary>Pai da cópia do médio: sob um AlinharAoVento, um objeto na mesma pose do dono com o mesmo script (gira igual ao perto).</summary>
        static Transform PaiMedio(Transform r0, Transform topo, Dictionary<PipaVerse.Historia.AlinharAoVento, Transform> d)
        {
            var a = r0.GetComponentInParent<PipaVerse.Historia.AlinharAoVento>(true);
            if (a == null) return topo;
            if (!d.TryGetValue(a, out var w))
            {
                var go = new GameObject(a.name + "_medio_vento") { layer = a.gameObject.layer };
                go.transform.SetParent(topo, false);
                go.transform.SetPositionAndRotation(a.transform.position, a.transform.rotation);
                go.AddComponent<PipaVerse.Historia.AlinharAoVento>();
                w = go.transform; d[a] = w;
            }
            return w;
        }

        /// <summary>
        /// 07/11/2026 (b9): o ElevadorTorre fica no núcleo só com as peças que ele MOVE (folhas da porta da cabine nas duas paradas e
        /// as folhas de vidro da entrada: as referências do script continuam na mesma cena) e com as luzes; o resto da torre (estático)
        /// sai de baixo do script e desce com a célula, como as outras torres. Os andares/portas já estão no próprio componente em
        /// coordenadas do mundo (centro, frente, chamar, entrada, dobradiças), nada a gravar à parte. A peça que sai dos LODGroups da
        /// torre leva um LODGroup próprio com as mesmas distâncias de troca. Só na cópia da build.
        /// </summary>
        static string PrepararElevadores(Scene cena)
        {
            int torres = 0, moveis = 0, livres = 0, lods = 0;
            foreach (var e in Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (e.gameObject.scene != cena) continue;
                torres++;
                var pecas = new List<Transform>();
                foreach (var p in new[] { e.terreo, e.topo }) { if (p == null) continue; if (p.portaEsq) pecas.Add(p.portaEsq); if (p.portaDir) pecas.Add(p.portaDir); }
                if (e.vidro != null) foreach (var v in e.vidro) if (v != null && v.folha) pecas.Add(v.folha);
                pecas = pecas.Distinct().ToList();
                foreach (var t in pecas)
                {
                    var pre = PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject);
                    if (pre != null) PrefabUtility.UnpackPrefabInstance(pre, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
                var grupos = e.GetComponentsInChildren<LODGroup>(true);
                foreach (var t in pecas)
                {
                    if (t == null || t == e.transform || !t.IsChildOf(e.transform) || t.parent == e.transform) continue;
                    var niveis = new List<(float h, List<Renderer> rs)>(); float tamOrig = 0f;
                    foreach (var lg in grupos)
                    {
                        if (lg == null || lg.transform.IsChildOf(t)) continue;
                        var ls = lg.GetLODs(); bool mudou = false;
                        for (int i = 0; i < ls.Length; i++)
                        {
                            var fica = new List<Renderer>(); var sai = new List<Renderer>();
                            foreach (var rr in ls[i].renderers) { if (rr == null) continue; if (rr.transform.IsChildOf(t)) sai.Add(rr); else fica.Add(rr); }
                            if (sai.Count == 0) continue;
                            mudou = true;
                            while (niveis.Count <= i) niveis.Add((ls[niveis.Count].screenRelativeTransitionHeight, new List<Renderer>()));
                            niveis[i].rs.AddRange(sai);
                            ls[i].renderers = fica.ToArray();
                        }
                        if (!mudou) continue;
                        var es = lg.transform.lossyScale; tamOrig = Mathf.Max(tamOrig, lg.size * Mathf.Max(Mathf.Abs(es.x), Mathf.Max(Mathf.Abs(es.y), Mathf.Abs(es.z))));
                        lg.SetLODs(ls); lg.RecalculateBounds();
                    }
                    t.SetParent(e.transform, true); moveis++;
                    if (niveis.Count == 0 || t.GetComponent<LODGroup>() != null) continue;
                    var ng = t.gameObject.AddComponent<LODGroup>(); ng.fadeMode = LODFadeMode.None;
                    LOD[] Montar(float k)
                    {
                        var arr = new LOD[niveis.Count]; float ant = 1f;
                        for (int i = 0; i < arr.Length; i++)
                        {
                            float h = Mathf.Clamp(niveis[i].h * k, 1e-4f, 1f); if (h >= ant) h = ant * 0.999f; ant = h;
                            arr[i] = new LOD(h, niveis[i].rs.ToArray());
                        }
                        return arr;
                    }
                    ng.SetLODs(Montar(1f)); ng.RecalculateBounds();
                    var es2 = t.lossyScale; float tam2 = ng.size * Mathf.Max(Mathf.Abs(es2.x), Mathf.Max(Mathf.Abs(es2.y), Mathf.Abs(es2.z)));
                    if (tamOrig > 1e-4f && tam2 > 1e-4f) ng.SetLODs(Montar(tam2 / tamOrig));   // mesma distância de troca da torre
                    lods++;
                }
                foreach (var f in e.transform.Cast<Transform>().ToList())
                    if (!pecas.Contains(f) && f.GetComponentInChildren<Renderer>(true) != null) { f.SetParent(e.transform.parent, true); livres++; }
            }
            return $"elevadores das torres: {torres} torres; {moveis} peças que o ElevadorTorre move ficam no núcleo com ele ({lods} com LODGroup próprio); {livres} subárvores da torre saíram de baixo do script";
        }

        /// <summary>Malha só de colisão: as mesmas posições e os mesmos triângulos (por submalha, na mesma ordem), vértices iguais soldados.</summary>
        static Mesh MalhaColisao(IList<Vector3> v, IList<List<int>> subs, string nome)
        {
            var mapa = new Dictionary<Vector3, int>(); var nv = new List<Vector3>(); var ns = new List<int>[subs.Count];
            for (int s = 0; s < subs.Count; s++)
            {
                ns[s] = new List<int>(subs[s].Count);
                foreach (int vi in subs[s])
                {
                    var p = v[vi];
                    if (!mapa.TryGetValue(p, out int ni)) { ni = nv.Count; mapa[p] = ni; nv.Add(p); }
                    ns[s].Add(ni);
                }
            }
            var cm = new Mesh { name = nome };
            cm.indexFormat = nv.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            cm.SetVertices(nv); cm.subMeshCount = ns.Length;
            for (int s = 0; s < ns.Length; s++) cm.SetTriangles(ns[s], s, false);
            cm.RecalculateBounds();
            return cm;
        }

        // ------------------------------------------------------------------ b11 (07/11/2026, agente QQ; coordenador)

        /// <summary>Malha já é só de colisão (feita aqui; o CreateAsset dá ao objeto o nome do arquivo, por isso vale também a pasta).</summary>
        static bool EhColisao(Mesh m)
        {
            if (m.name.EndsWith("_col") || m.name.Contains("_col_p")) return true;
            var c = AssetDatabase.GetAssetPath(m);
            return !string.IsNullOrEmpty(c) && (c.StartsWith(PastaColisor + "/") || c.EndsWith("_col.asset"));
        }

        /// <summary>
        /// 07/11/2026 (b11; censo da b10: f3612cd6… 7,05 MB com 123.855 vértices — JÁ era a malha só de colisão, soldada; o peso era o
        /// ÍNDICE de 32 bits de ~490 mil triângulos): cópia só de colisão gravada em ColisorSo. Acima de 65.535 vértices a malha sai em
        /// PEDAÇOS de até 65.535 vértices — os mesmos triângulos, na mesma ordem, repartidos — e o índice vira de 16 bits (metade).
        /// Null = não dá (topologia que não é de triângulos).
        /// </summary>
        static List<Mesh> CopiaColisao(Mesh m)
        {
            for (int s = 0; s < m.subMeshCount; s++) if (m.GetTopology(s) != MeshTopology.Triangles) return null;
            if (m.vertexCount == 0) return null;
            var subs = new List<int>[m.subMeshCount]; for (int s = 0; s < subs.Length; s++) subs[s] = new List<int>(m.GetTriangles(s));
            var partes = MalhasColisao(m.vertices, subs, m.name);
            if (partes.Count == 0) return null;   // b11 caiu aqui: malha com vértices e nenhum triângulo (a lista vazia quebrava o PorColisao)
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string g, out long lid);
            string baseArq = $"{PastaColisor}/{(string.IsNullOrEmpty(g) ? "sem_" + m.GetInstanceID() : g)}_{lid}";
            for (int i = 0; i < partes.Count; i++)
            {
                var arq = baseArq + (partes.Count > 1 ? "_p" + i : "") + "_col.asset";
                if (File.Exists(arq)) AssetDatabase.DeleteAsset(arq);
                AssetDatabase.CreateAsset(partes[i], arq); SemLeitura(partes[i]);
            }
            return partes;
        }

        /// <summary>O colisor passa a usar as malhas de colisão; da 2ª em diante entra um MeshCollider irmão (mesmas opções) no mesmo objeto.</summary>
        static void PorColisao(MeshCollider mc, List<Mesh> ms)
        {
            if (ms == null || ms.Count == 0) return;
            mc.sharedMesh = ms[0];
            for (int i = 1; i < ms.Count; i++) { var extra = mc.gameObject.AddComponent<MeshCollider>(); EditorUtility.CopySerialized(mc, extra); extra.sharedMesh = ms[i]; }
        }

        /// <summary>Como <see cref="MalhaColisao"/>, repartida em malhas de até 65.535 vértices (índice de 16 bits).</summary>
        static List<Mesh> MalhasColisao(IList<Vector3> v, IList<List<int>> subs, string nome)
        {
            var saida = new List<Mesh>();
            Dictionary<Vector3, int> mapa = null; List<Vector3> nv = null; List<int>[] ns = null;
            void Novo() { mapa = new Dictionary<Vector3, int>(); nv = new List<Vector3>(); ns = new List<int>[subs.Count]; for (int s = 0; s < ns.Length; s++) ns[s] = new List<int>(); }
            void Fechar()
            {
                if (nv.Count == 0) return;
                var cm = new Mesh { name = nome + "_col" + (saida.Count > 0 ? "_p" + saida.Count : "") };
                cm.indexFormat = nv.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                cm.SetVertices(nv); cm.subMeshCount = ns.Length;
                for (int s = 0; s < ns.Length; s++) cm.SetTriangles(ns[s], s, false);
                cm.RecalculateBounds();
                saida.Add(cm);
            }
            Novo();
            for (int s = 0; s < subs.Count; s++)
                for (int k = 0; k + 2 < subs[s].Count; k += 3)
                {
                    int novos = 0;
                    for (int j = 0; j < 3; j++) if (!mapa.ContainsKey(v[subs[s][k + j]])) novos++;
                    if (nv.Count + novos > 65535) { Fechar(); Novo(); }
                    for (int j = 0; j < 3; j++)
                    {
                        var p = v[subs[s][k + j]];
                        if (!mapa.TryGetValue(p, out int ni)) { ni = nv.Count; mapa[p] = ni; nv.Add(p); }
                        ns[s].Add(ni);
                    }
                }
            Fechar();
            return saida;
        }

        /// <summary>
        /// 07/11/2026 (b11): o que o núcleo ainda segura de malha de DESENHO (MeshFilter/pele/planta/abertura, cada malha uma vez) e os
        /// 20 maiores renderizadores por MB, com o motivo de terem ficado (o do Planejar; os criados depois têm o nome do sistema).
        /// </summary>
        static string NucleoPorMb(Scene cena)
        {
            var vistas = new HashSet<Mesh>(); long total = 0; var lista = new List<(Renderer r, long b)>();
            foreach (var raiz in cena.GetRootGameObjects())
                foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
                {
                    Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : (r.TryGetComponent<MeshFilter>(out var mfN) ? mfN.sharedMesh : null);
                    if (m == null) continue;
                    long b = Bytes(m);
                    if (vistas.Add(m)) total += b;
                    lista.Add((r, b));
                }
            long inst = 0;
            foreach (var raiz in cena.GetRootGameObjects())
            {
                foreach (var pi in raiz.GetComponentsInChildren<PipaVerse.PlantasInstanciadas>(true))
                    if (pi.Tipos != null) foreach (var tp in pi.Tipos) if (tp?.Niveis != null) foreach (var nv in tp.Niveis) if (nv?.Partes != null) foreach (var pt in nv.Partes) if (pt?.Malha != null && vistas.Add(pt.Malha)) inst += Bytes(pt.Malha);
                foreach (var ab in raiz.GetComponentsInChildren<PipaVerse.AberturasInstanciadas>(true))
                    if (ab.Pecas != null) foreach (var pc in ab.Pecas) { if (pc?.Perto != null && vistas.Add(pc.Perto)) inst += Bytes(pc.Perto); if (pc?.Longe != null && vistas.Add(pc.Longe)) inst += Bytes(pc.Longe); }
            }
            string Caminho(Transform t) { var l = new List<string>(); for (int i = 0; t != null && i < 4; i++, t = t.parent) l.Add(t.name); l.Reverse(); return string.Join("/", l); }
            var sb = new StringBuilder();
            sb.Append($"núcleo, malhas de desenho (cada uma uma vez): {total / 1048576f:F1} MB em {vistas.Count} malhas + {inst / 1048576f:F1} MB das desenhadas por instância (plantas/aberturas); 20 maiores renderizadores:");
            foreach (var x in lista.OrderByDescending(x => x.b).Take(20))
                sb.Append($"\n    {x.b / 1048576f,6:F2} MB  {Caminho(x.r.transform)}  [{(motivoFica.TryGetValue(x.r, out var mo) ? mo : "criado pelo pipeline/sistema")}]");
            return sb.ToString();
        }

        static void SemLeitura(Mesh m)
        {
            using (var so = new SerializedObject(m)) { var pr = so.FindProperty("m_IsReadable"); if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); } }
        }

        static long Bytes(Mesh m)
        {
            long b = 0;
            for (int s = 0; s < m.vertexBufferCount; s++) b += (long)m.GetVertexBufferStride(s) * m.vertexCount;
            long idx = 0; for (int s = 0; s < m.subMeshCount; s++) idx += m.GetIndexCount(s);
            return b + idx * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
        }

        /// <summary>
        /// 07/11/2026 (b9): todo colisor do NÚCLEO que o pipeline separou do visual (objeto com ColisorSetor e sem renderizador: os
        /// "_colisor" de <see cref="Separar"/> e os pisos recortados que ficam) passa a usar uma malha só de colisão — as mesmas
        /// posições e os mesmos triângulos, sem normal/UV/tangente/cor, sem Read/Write. Antes ele segurava a malha do VISUAL inteira
        /// (com todos os atributos) mesmo com a célula do visual descarregada: era parte do "sem renderer" do censo. Colisão idêntica.
        /// </summary>
        static string ColisorSoPosicao(Scene cena)
        {
            if (!AssetDatabase.IsValidFolder(PastaColisor)) { Directory.CreateDirectory(PastaColisor); AssetDatabase.Refresh(); }
            var visual = new HashSet<Mesh>();
            foreach (var raiz in cena.GetRootGameObjects())
            {
                foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) visual.Add(mf.sharedMesh);
                foreach (var sk in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (sk.sharedMesh != null) visual.Add(sk.sharedMesh);
            }
            var feitas = new Dictionary<Mesh, List<Mesh>>(); int trocados = 0, pulados = 0; long antes = 0, depois = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var raiz in cena.GetRootGameObjects())
                    foreach (var mc in raiz.GetComponentsInChildren<MeshCollider>(true))
                    {
                        var m = mc.sharedMesh;
                        if (m == null || visual.Contains(m) || EhColisao(m)) continue;
                        if (mc.GetComponent<PipaVerse.Mundo.ColisorSetor>() == null || mc.GetComponent<Renderer>() != null || mc.GetComponent<MeshFilter>() != null) continue;
                        if (mc.GetComponentInParent<Rigidbody>(true) != null) { pulados++; continue; }
                        if (!feitas.TryGetValue(m, out var cm))
                        {
                            cm = CopiaColisao(m);
                            if (cm != null) { antes += Bytes(m); foreach (var x in cm) depois += Bytes(x); }
                            feitas[m] = cm;
                        }
                        if (cm == null) { pulados++; continue; }
                        PorColisao(mc, cm); trocados++;
                    }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            return $"colisores do núcleo sem visual com malha só de colisão: {trocados} colisores, {feitas.Count(x => x.Value != null)} malhas, {antes / 1048576f:F1} MB → {depois / 1048576f:F1} MB (mesmos triângulos); {pulados} ficaram como estavam (corpo rígido/topologia)";
        }

        /// <summary>
        /// 07/11/2026 (b9): na b8 os pedaços dos pisos recortados viraram 836 pisos dos cães (eram 114): pedaço de piso de mais de 200 m
        /// passava no AnimaisCidade.PisoNome (que corta acima de 200 m) e cada pedaço sorteava os próprios pontos. Aqui o pacote volta a
        /// ter o piso ORIGINAL (a caixa dele, uma vez, se contava antes) no lugar dos pedaços. Os cães só leem a caixa e sondam o NavMesh
        /// (núcleo): nenhum piso descarregado é referenciado.
        /// </summary>
        static string PisosDosCaes(PipaVerse.Mundo.PacoteDadosSetores p)
        {
            if (p == null || p.pisos == null || pedacoPiso.Count == 0) return "pisos dos cães: sem pisos recortados";
            var nb = new List<Bounds>(); var ns = new List<string>(); var ja = new HashSet<int>(); int tirados = 0, voltaram = 0;
            for (int i = 0; i < p.pisos.Length; i++)
            {
                if (pedacoPiso.TryGetValue(p.pisos[i], out int k))
                {
                    tirados++;
                    if (pisosOrig[k].contava && ja.Add(k)) { nb.Add(pisosOrig[k].b); ns.Add(""); voltaram++; }
                    continue;
                }
                nb.Add(p.pisos[i]); ns.Add(p.setorPiso != null && i < p.setorPiso.Length ? p.setorPiso[i] : "");
            }
            p.pisos = nb.ToArray(); p.setorPiso = ns.ToArray();
            return $"pisos dos cães: {p.pisos.Length} ({tirados} pedaços de piso recortado tirados, {voltaram} pisos originais de volta, como antes do recorte)";
        }

        // ------------------------------------------------------------------ b10 (07/11/2026, agente QQ; coordenador)

        /// <summary>Plantas de uma célula já gravadas: tipos usados (na ordem dos dados), dados e caixa das posições.</summary>
        sealed class PlantasDaCelula { public PipaVerse.PlantasInstanciadas.Tipo[] tipos; public TextAsset dados; public Bounds caixa; public int n; }
        sealed class PlanoPlantas
        {
            public readonly Dictionary<Vector2Int, PlantasDaCelula> perto = new Dictionary<Vector2Int, PlantasDaCelula>(), medio = new Dictionary<Vector2Int, PlantasDaCelula>();
            public PipaVerse.PlantasInstanciadas origem; public float tamCelula = 40f; public int camada; public string linha = "plantas por instância: nenhuma";
        }
        const string PastaPlantas = GeradorCidade.Gerado + "/PlantasCelula";

        /// <summary>
        /// 07/11/2026 (b10; censo da b9: Vinca_* e Arbusto_* eram o "sem renderer" maior — desenhadas por instância, nenhum renderizador):
        /// o PlantasInstanciadas da cidade inteira ficava no núcleo com TODOS os tipos, e as malhas (Vincas legíveis de 5 MB) ficavam
        /// sempre na memória. As plantas vão para a cena PERTO da célula de 50 m de cada uma (mesmos tipos, mesmos níveis, mesmas
        /// matrizes e alturas de troca: nada muda no desenho perto) e a cena MÉDIO da célula leva uma cópia só com o ÚLTIMO nível,
        /// para as plantas que ainda aparecem além de 50 m (regra do médio: lodBias 2, FOV 60), que não desenha com a perto carregada
        /// (PlantasInstanciadas.cenaPerto). Célula sem cena perto: a planta fica no núcleo, como antes.
        /// </summary>
        static PlanoPlantas PlantasPorCelula(Scene cena, ICollection<Vector2Int> comPerto)
        {
            var pl = new PlanoPlantas();
            var org = Object.FindObjectsByType<PipaVerse.PlantasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.gameObject.scene == cena);
            if (org == null || org.Dados == null || org.Tipos == null || org.Tipos.Length == 0) return pl;
            pl.origem = org; pl.tamCelula = org.TamanhoCelula; pl.camada = org.gameObject.layer;
            int T = org.Tipos.Length; var by = org.Dados.bytes; int q = 0;
            // por célula e tipo: os registros crus (perto) e os do médio (só a última altura)
            var pertoReg = new Dictionary<Vector2Int, List<byte[]>[]>(); var medioReg = new Dictionary<Vector2Int, List<byte[]>[]>(); var ficaReg = new List<byte[]>[T];
            for (int t = 0; t < T; t++) ficaReg[t] = new List<byte[]>();
            var caixas = new Dictionary<Vector2Int, Bounds>();
            int total = 0, noMedio = 0, ficam = 0;
            float k50 = 2f / (2f * Mathf.Tan(30f * Mathf.Deg2Rad));
            List<byte[]>[] Lista(Dictionary<Vector2Int, List<byte[]>[]> d, Vector2Int c) { if (!d.TryGetValue(c, out var l)) { l = new List<byte[]>[T]; for (int t = 0; t < T; t++) l[t] = new List<byte[]>(); d[c] = l; } return l; }
            for (int t = 0; t < T && q < by.Length; t++)
            {
                int n = System.BitConverter.ToInt32(by, q); q += 4;
                int nN = org.Tipos[t].Niveis?.Length ?? 0, tamReg = (16 + 1 + 3 + nN) * 4;
                for (int i = 0; i < n; i++)
                {
                    var reg = new byte[tamReg]; System.Buffer.BlockCopy(by, q, reg, 0, tamReg); q += tamReg; total++;
                    var pos = new Vector3(System.BitConverter.ToSingle(reg, 3 * 4), System.BitConverter.ToSingle(reg, 7 * 4), System.BitConverter.ToSingle(reg, 11 * 4));
                    var c = new Vector2Int(Mathf.FloorToInt(pos.x / SETOR), Mathf.FloorToInt(pos.z / SETOR));
                    if (!comPerto.Contains(c)) { ficaReg[t].Add(reg); ficam++; continue; }
                    Lista(pertoReg, c)[t].Add(reg);
                    if (caixas.TryGetValue(c, out var bx)) { bx.Encapsulate(pos); caixas[c] = bx; } else caixas[c] = new Bounds(pos, Vector3.one * 2f);
                    if (nN == 0) continue;
                    // escala da planta (maior coluna da matriz) e altura de troca do último nível: some antes de 50 m → não vai ao médio
                    float esc = 0f;
                    for (int col = 0; col < 3; col++)
                    {
                        float x = System.BitConverter.ToSingle(reg, (0 * 4 + col) * 4), y = System.BitConverter.ToSingle(reg, (1 * 4 + col) * 4), z = System.BitConverter.ToSingle(reg, (2 * 4 + col) * 4);
                        esc = Mathf.Max(esc, Mathf.Sqrt(x * x + y * y + z * z));
                    }
                    float tam = System.BitConverter.ToSingle(reg, 16 * 4) * esc, hUlt = Mathf.Max(1e-4f, System.BitConverter.ToSingle(reg, (20 + nN - 1) * 4));
                    if (tam * k50 / hUlt < 50f) continue;
                    var m = new byte[(16 + 1 + 3 + 1) * 4]; System.Buffer.BlockCopy(reg, 0, m, 0, 20 * 4); System.Buffer.BlockCopy(reg, (20 + nN - 1) * 4, m, 20 * 4, 4);
                    Lista(medioReg, c)[t].Add(m); noMedio++;
                }
            }
            if (!AssetDatabase.IsValidFolder(PastaPlantas)) { Directory.CreateDirectory(PastaPlantas); AssetDatabase.Refresh(); }
            foreach (var f in Directory.GetFiles(PastaPlantas, "*.bytes")) File.Delete(f);
            var arquivos = new List<(Vector2Int c, bool medio, string arq, PipaVerse.PlantasInstanciadas.Tipo[] tipos, int n)>();
            // grava um arquivo com só os tipos presentes (na ordem original); médio = tipos com um nível só (o último)
            (PipaVerse.PlantasInstanciadas.Tipo[], byte[], int) Montar(List<byte[]>[] regs, bool medio)
            {
                var tipos = new List<PipaVerse.PlantasInstanciadas.Tipo>(); var ms = new MemoryStream(); var bw = new BinaryWriter(ms); int n = 0;
                for (int t = 0; t < T; t++)
                {
                    if (regs[t].Count == 0) continue;
                    var o = org.Tipos[t];
                    var nv = medio ? new[] { new PipaVerse.PlantasInstanciadas.Nivel { Altura = o.Niveis[o.Niveis.Length - 1].Altura, Partes = o.Niveis[o.Niveis.Length - 1].Partes } } : o.Niveis;
                    tipos.Add(new PipaVerse.PlantasInstanciadas.Tipo { Nome = o.Nome, Niveis = nv, Tamanho = o.Tamanho, Referencia = o.Referencia });
                    bw.Write(regs[t].Count); foreach (var r in regs[t]) bw.Write(r); n += regs[t].Count;
                }
                bw.Flush();
                return (tipos.ToArray(), ms.ToArray(), n);
            }
            void Gravar(Vector2Int c, bool medio, List<byte[]>[] regs)
            {
                var (tipos, bytes, n) = Montar(regs, medio);
                if (n == 0) return;
                var arq = $"{PastaPlantas}/plantas_{c.x}_{c.y}{(medio ? "_medio" : "")}.bytes";
                File.WriteAllBytes(arq, bytes);
                arquivos.Add((c, medio, arq, tipos, n));
            }
            foreach (var kv in pertoReg) Gravar(kv.Key, false, kv.Value);
            foreach (var kv in medioReg) Gravar(kv.Key, true, kv.Value);
            var (tiposFica, bytesFica, nFica) = Montar(ficaReg, false);
            string arqFica = $"{PastaPlantas}/plantas_nucleo.bytes";
            if (nFica > 0) File.WriteAllBytes(arqFica, bytesFica);
            AssetDatabase.Refresh();
            foreach (var a in arquivos)
            {
                var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(a.arq);
                if (ta == null) continue;
                var cx = caixas.TryGetValue(a.c, out var b) ? b : new Bounds(new Vector3((a.c.x + 0.5f) * SETOR, 0f, (a.c.y + 0.5f) * SETOR), Vector3.one * SETOR);
                cx.Expand(new Vector3(4f, 8f, 4f));
                (a.medio ? pl.medio : pl.perto)[a.c] = new PlantasDaCelula { tipos = a.tipos, dados = ta, caixa = cx, n = a.n };
            }
            // o do núcleo fica só com as plantas de células sem cena perto (e só com os tipos delas)
            if (nFica > 0) { org.Tipos = tiposFica; org.Dados = AssetDatabase.LoadAssetAtPath<TextAsset>(arqFica); }
            else { org.Tipos = new PipaVerse.PlantasInstanciadas.Tipo[0]; org.Dados = null; }
            EditorUtility.SetDirty(org);
            pl.linha = $"plantas por instância: {total} plantas; {total - ficam} descem para {pl.perto.Count} cenas perto (todos os níveis), {noMedio} também no médio de {pl.medio.Count} células (só o último nível, as que aparecem além de 50 m); {ficam} ficam no núcleo (célula sem cena perto)";
            return pl;
        }

        /// <summary>Põe as plantas da célula numa cena (perto: todos os níveis; médio: o último, calado com a perto carregada).</summary>
        static GameObject PlantasNaCena(PlanoPlantas pl, PlantasDaCelula d, Transform pai, string cenaPerto)
        {
            var go = new GameObject("PlantasInstanciadas" + (cenaPerto != null ? "_medio" : "")) { layer = pl.camada };
            go.transform.SetParent(pai, false);
            var p = go.AddComponent<PipaVerse.PlantasInstanciadas>();
            p.Tipos = d.tipos; p.Dados = d.dados; p.TamanhoCelula = pl.tamCelula; p.cenaPerto = cenaPerto;
            return go;
        }

        /// <summary>
        /// 07/11/2026 (b10; censo da b9: 852 malhas de MeshCollider no "sem renderer", 37 MB — R1_MalhaViaria_Preenchimento_frestas, as
        /// colisao_face_dupla do T14...): TODA malha que na cidade só serve de colisor (nenhum MeshFilter, pele, planta ou abertura a
        /// usa) passa para a malha só de colisão — as mesmas posições e os mesmos triângulos, sem atributos de desenho, sem Read/Write —
        /// no núcleo e nas cenas de setor. Rodado antes de mover. Fica como está: colisor com corpo rígido, com script no objeto, de objeto
        /// de rua da tabela (FraturaProcedural/ObjetoDeRua leem a malha do colisor) e dos nomes do núcleo (crate_1 vira visual no jogo).
        /// </summary>
        static string ColisorSoGlobal(Scene cena)
        {
            if (!AssetDatabase.IsValidFolder(PastaColisor)) { Directory.CreateDirectory(PastaColisor); AssetDatabase.Refresh(); }
            var visual = new HashSet<Mesh>();
            foreach (var raiz in cena.GetRootGameObjects())
            {
                foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) visual.Add(mf.sharedMesh);
                foreach (var sk in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (sk.sharedMesh != null) visual.Add(sk.sharedMesh);
                foreach (var ps in raiz.GetComponentsInChildren<ParticleSystemRenderer>(true)) { var ms = new Mesh[4]; int n = ps.GetMeshes(ms); for (int i = 0; i < n; i++) if (ms[i] != null) visual.Add(ms[i]); }
                foreach (var pi in raiz.GetComponentsInChildren<PipaVerse.PlantasInstanciadas>(true))
                    if (pi.Tipos != null) foreach (var tp in pi.Tipos) if (tp?.Niveis != null) foreach (var nv in tp.Niveis) if (nv?.Partes != null) foreach (var pt in nv.Partes) if (pt?.Malha != null) visual.Add(pt.Malha);
                foreach (var ab in raiz.GetComponentsInChildren<PipaVerse.AberturasInstanciadas>(true))
                    if (ab.Pecas != null) foreach (var pc in ab.Pecas) { if (pc?.Perto != null) visual.Add(pc.Perto); if (pc?.Longe != null) visual.Add(pc.Longe); }
            }
            var feitas = new Dictionary<Mesh, List<Mesh>>(); int trocados = 0, pulados = 0; long antes = 0, depois = 0;
            bool Pula(MeshCollider mc)
            {
                if (mc.GetComponentInParent<Rigidbody>(true) != null) return true;
                if (mc.GetComponents<MonoBehaviour>().Any(b => b != null && !(b is PipaVerse.Mundo.ColisorSetor))) return true;
                for (var t = mc.transform; t != null; t = t.parent)
                {
                    if (MarcarRua.Contains(t.gameObject)) return true;
                    foreach (var n in Nucleo) if (t.name.Contains(n)) return true;
                    if (tabelaRua != null && tabelaRua.Achar(t.name, null) != null) return true;
                }
                return false;
            }
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var raiz in cena.GetRootGameObjects())
                    foreach (var mc in raiz.GetComponentsInChildren<MeshCollider>(true))
                    {
                        var m = mc.sharedMesh;
                        if (m == null || visual.Contains(m) || EhColisao(m)) continue;
                        if (Pula(mc)) { pulados++; continue; }
                        if (!feitas.TryGetValue(m, out var cm))
                        {
                            cm = CopiaColisao(m);
                            if (cm != null) { antes += Bytes(m); foreach (var x in cm) depois += Bytes(x); }
                            feitas[m] = cm;
                        }
                        if (cm == null) { pulados++; continue; }
                        PorColisao(mc, cm); trocados++;
                    }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            return $"malhas só de colisor na cidade inteira (núcleo e setores) trocadas pela malha só de colisão: {trocados} colisores, {feitas.Count(x => x.Value != null)} malhas, {antes / 1048576f:F1} MB → {depois / 1048576f:F1} MB (mesmos triângulos); {pulados} colisores ficaram como estavam (corpo rígido, script, objeto de rua, núcleo)";
        }

        /// <summary>07/11 (b12): a b11 caiu com "Index was out of range" sem pilha (o WebOtimizar só mostra a mensagem): as etapas novas
        /// gravam a pilha inteira no log antes de repassar o erro.</summary>
        static T ComPilha<T>(System.Func<T> f)
        {
            try { return f(); }
            catch (System.Exception e) { Debug.LogError("[Cidade] erro com pilha: " + e); throw; }
        }

        static string LimpoPiso(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Length > 40 ? s.Substring(0, 40) : s; }

        /// <summary>
        /// 06/11/2026 (UU mediu: 142 .glb em 2-3 bundles, 340 MB de malha repetida): o arquivo de modelo compartilhado fica implícito (senão
        /// é pré-carregado inteiro) e por isso cada bundle que usa uma malha dele levava a SUA cópia — perto e médio carregados juntos
        /// punham a mesma malha duas vezes na placa. Aqui toda malha de arquivo de modelo usada pelas subárvores que vão para as cenas
        /// vira um .asset (cópia idêntica, mesmos vértices e o mesmo Read/Write) e TODA referência da cena (núcleo inclusive) passa para
        /// ele; o Registrar deixa o .asset explícito quando mais de uma cena o usa — uma cópia só na memória.
        /// </summary>
        static string ExtrairMalhasDeModelo(Scene cena)
        {
            var mapa = new Dictionary<Mesh, Mesh>();
            if (!AssetDatabase.IsValidFolder(PastaMalhas)) { Directory.CreateDirectory(PastaMalhas); AssetDatabase.Refresh(); }
            var usadas = new HashSet<Mesh>();
            foreach (var g in plano)
            {
                if (g == null) continue;
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) usadas.Add(mf.sharedMesh);
                foreach (var mc in g.GetComponentsInChildren<MeshCollider>(true)) if (mc.sharedMesh != null) usadas.Add(mc.sharedMesh);
            }
            int criadas = 0, reaproveitadas = 0, velhas = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var m in usadas)
                {
                    var caminho = AssetDatabase.GetAssetPath(m);
                    if (string.IsNullOrEmpty(caminho) || !Modelo(caminho)) continue;
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string guidM, out long lid);
                    string versao = AssetDatabase.GetAssetDependencyHash(caminho).ToString();
                    if (versao.Length > 16) versao = versao.Substring(0, 16);
                    string arq = $"{PastaMalhas}/{guidM}_{lid}_v{versao}.asset";
                    var pronta = AssetDatabase.LoadAssetAtPath<Mesh>(arq);
                    if (pronta == null)
                    {
                        // versões velhas desta malha (o nome sem versão, de antes de 13/11, ou outra versão): apagadas
                        foreach (var velho in Directory.GetFiles(PastaMalhas, $"{guidM}_{lid}*.asset"))
                        {
                            var rel = velho.Replace('\\', '/'); var nome = Path.GetFileName(rel);
                            if (rel == arq || !(nome == $"{guidM}_{lid}.asset" || nome.StartsWith($"{guidM}_{lid}_v"))) continue;
                            AssetDatabase.DeleteAsset(rel); velhas++;
                        }
                        pronta = Object.Instantiate(m); pronta.name = m.name;
                        AssetDatabase.CreateAsset(pronta, arq);
                        // mesmo Read/Write do original (a cópia nasce legível)
                        using (var so = new SerializedObject(pronta)) { var pr = so.FindProperty("m_IsReadable"); if (pr != null) { pr.boolValue = m.isReadable; so.ApplyModifiedPropertiesWithoutUndo(); } }
                        criadas++;
                    }
                    else reaproveitadas++;
                    mapa[m] = pronta;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            int trocas = 0;
            foreach (var raiz in cena.GetRootGameObjects())
            {
                foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null && mapa.TryGetValue(mf.sharedMesh, out var n)) { mf.sharedMesh = n; trocas++; }
                foreach (var mc in raiz.GetComponentsInChildren<MeshCollider>(true)) if (mc.sharedMesh != null && mapa.TryGetValue(mc.sharedMesh, out var n)) { mc.sharedMesh = n; trocas++; }
            }
            AssetDatabase.SaveAssets();
            return $"malhas de arquivo de modelo viradas .asset (sem cópia repetida entre bundles): {mapa.Count} ({criadas} novas, {reaproveitadas} já existiam na mesma versão do modelo, {velhas} versões velhas apagadas), {trocas} referências trocadas na cena";
        }

        /// <summary>Objetos de rua que ganham a marca ObjetoRuaNoSetor ao irem para uma cena de setor.</summary>
        static readonly HashSet<GameObject> MarcarRua = new HashSet<GameObject>();

        /// <summary>A mesma decisão do InstaladorObjetosRua.Start/Pular, com o caminho original (antes de mover).</summary>
        static bool VaiInstalar(Transform t, PipaVerse.GTA4.FichaObjetoRua f)
        {
            var caminho = PipaVerse.GTA4.InstaladorObjetosRua.Caminho(t);
            if (!f.Casa(t.name, caminho)) return false;
            if (t.parent != null && t.parent.GetComponentInParent<PipaVerse.GTA4.ObjetoDeRua>() != null) return false;
            if (t.GetComponentInParent<Rigidbody>() != null || t.GetComponentInParent<CharacterController>() != null) return false;
            if (caminho.Contains("ModelosCenario") || caminho.Contains("GTA4_Pedacos")) return false;   // 07/11 (b12): Interiores_Antigos não existe mais
            if (t.GetComponentInChildren<Renderer>() == null) return false;
            return true;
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

        /// <summary>
        /// 01/12/2026 (bug 3, "obstáculo invisível" no skate na orla): começo de nome (do colisor ou do pai, minúsculo) cujo colisor
        /// NUNCA fica no núcleo — vegetação e postes vão com o visual para a cena do setor. "Arvore_rua", "Palmeira_rua", "Poste_rua",
        /// "Arvore_Rua_Lateral_Oeste" ficavam pelo "rua" do <see cref="ColisorFica"/> e viravam tronco/poste invisível quando o visual
        /// não carregava ou mudava (o núcleo tinha 80 Arvore_rua, 33 Palmeira_rua, 28 Arvore_Rua_Lateral_Oeste e 91 Poste_rua "_colisor").
        /// </summary>
        public static readonly string[] ColisorNuncaFica = { "arvore", "árvore", "palmeira", "coqueiro", "poste" };

        static bool Fica(Collider col)
        {
            // 01/12/2026: antes bastava o nome CONTER a palavra ("Arvore_rua" ficava pelo "rua"). Agora a palavra de chão tem que começar um
            // pedaço do nome ("Rua_SO_h", "Calcada_quadra", "Garagem_Piso", "Campo_grama", "R_SUL_L_Rua_Asfalto" ficam) e vegetação/poste
            // nunca fica (ColisorNuncaFica). Vale na próxima geração dos setores.
            string o0 = col.name, o1 = col.transform.parent != null ? col.transform.parent.name : "";
            string n0 = o0.ToLowerInvariant(), n1 = o1.ToLowerInvariant();
            if (ComecaCom(n0, ColisorNuncaFica) || ComecaCom(n1, ColisorNuncaFica)) return false;
            return TemPalavraFica(n0, o0) || TemPalavraFica(n1, o1);
        }

        static bool ComecaCom(string n, string[] lista)
        {
            foreach (var s in lista) if (n.StartsWith(s, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Alguma palavra do <see cref="ColisorFica"/> começa um pedaço do nome (início, depois de algo que não é letra ou numa
        /// maiúscula do nome original, "PracaPiso")? n = nome minúsculo, orig = o mesmo nome como está na cena.</summary>
        static bool TemPalavraFica(string n, string orig)
        {
            foreach (var s in ColisorFica)
                for (int i = n.IndexOf(s, System.StringComparison.Ordinal); i >= 0; i = n.IndexOf(s, i + 1, System.StringComparison.Ordinal))
                    if (i == 0 || !char.IsLetter(n[i - 1]) || (i < orig.Length && n.Length == orig.Length && char.IsUpper(orig[i]))) return true;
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
                // 15/11/2026 (o12l): colisor de objeto DESLIGADO (ou componente desligado) não vira "_colisor" — o objeto novo nascia
                // ligado e deixava parede invisível no núcleo (134 casos, ex.: árvores desligadas dentro dos prédios low poly);
                // ele segue desligado junto com o visual.
                if (!col.gameObject.activeInHierarchy || !col.enabled) continue;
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
            // 06/11 (build 3): com a ReeloCity na lista de cenas do build o Addressables não criava a entrada dela (o catálogo saiu sem a
            // cidade e o jogo não carregou). Sai da lista ANTES de registrar; a entrada é conferida.
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(c => c.path != CenaPrincipal).ToArray();
            var eN = aa.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(CenaPrincipal), gN, false, false);
            if (eN == null) throw new System.Exception("Addressables: a ReeloCity não virou entrada (" + CenaPrincipal + ")");
            eN.address = "ReeloCity";
            var caminhos = new List<string> { CenaPrincipal };
            foreach (var s in setores)
            {
                var c = $"{PastaCenas}/{s}.unity";
                var e = aa.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(c), gS, false, false); e.address = s;
                caminhos.Add(c);
            }
            if (GeradorCidade.SoEntradasDeCena)
            {
                foreach (var gx in new[] { gC, gE }) if (gx != null && gx.entries.Count == 0) aa.RemoveGroup(gx);
                aa.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
                AssetDatabase.SaveAssets();
                return $"Addressables (projeto principal, Use Asset Database): núcleo {CenaPrincipal} endereço ReeloCity ({GrupoNucleo}) + {setores.Count} cenas ({Grupo}); sem grupos compartilhados (só a build precisa)";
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
            int comNucleo = 0, entreSetores = 0, exclusivos = 0, modelos = 0; var assinaturas = new HashSet<string>();
            long bytesCom = 0, bytesEntre = 0;
            foreach (var kv in usos)
            {
                if (kv.Value.Count < 2) { exclusivos++; continue; }
                // 06/11 (build 3, TT): arquivo de modelo explícito é pré-carregado INTEIRO com qualquer cena que use uma peça dele (todas
                // as malhas e as texturas embutidas: ~2,5 GB a mais na carga da cidade, soltos só no UnloadUnusedAssets). Modelo fica
                // implícito (por objeto); explícitos só texturas, materiais e .asset.
                if (Modelo(kv.Key)) { modelos++; continue; }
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
            return $"Addressables: ReeloCity ({GrupoNucleo}) + {setores.Count} cenas ({Grupo}, um bundle por cena); {exclusivos} assets só de uma cena (no bundle dela); {modelos} arquivos de modelo/prefab compartilhados ficaram implícitos (não pré-carregam inteiros); " +
                   $"{comNucleo} assets do núcleo usados por setores → {GrupoComNucleo} ({bytesCom / 1048576} MB de arquivo-fonte); {entreSetores} assets só entre setores → {GrupoEntreSetores} " +
                   $"em {assinaturas.Count} bundles por conjunto de setores ({bytesEntre / 1048576} MB de fonte); dependências em Resources (duplicadas se o jogo também as carregar por nome): núcleo {resNucleo}, setores {resSetor}";
        }

        /// <summary>Registra de novo (Addressables) a cidade e as cenas já geradas em <see cref="PastaCenas"/>, sem dividir de novo.</summary>
        public static string RegistrarDeNovo()
        {
            var nomes = Directory.GetFiles(PastaCenas, "*.unity").Select(Path.GetFileNameWithoutExtension).OrderBy(x => x).ToList();
            var r = Registrar(nomes);
            var e = AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(CenaPrincipal));
            if (e == null || e.address != "ReeloCity") throw new System.Exception("Addressables: ReeloCity sem entrada depois de registrar");
            return r;
        }

        static bool Modelo(string p)
        {
            var x = p.ToLowerInvariant();
            return x.EndsWith(".glb") || x.EndsWith(".gltf") || x.EndsWith(".fbx") || x.EndsWith(".obj") || x.EndsWith(".blend") || x.EndsWith(".dae") || x.EndsWith(".prefab");
        }

        static string Hash(string s)
        {
            unchecked { ulong h = 1469598103934665603UL; foreach (char c in s) { h ^= c; h *= 1099511628211UL; } return h.ToString("x16"); }
        }
    }
}
#endif
