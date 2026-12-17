#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Web
{
    /// <summary>
    /// 05/11/2026 (agente L, "malhas-iguais"): na cena da cidade da cópia PipaVerse-Web, faz os MeshFilter (e MeshCollider) que
    /// usam malhas IDÊNTICAS — mesmos bytes de vértice em todos os canais, mesmos índices, layout, submalhas e bounds; tolerância
    /// zero — apontarem para UMA malha canônica. O GPU Resident Drawer só instancia mesma malha + mesmo material: a mesma janela,
    /// poste ou peça de casa importada uma vez por casa vira um desenho por cópia. Medido na ReeloCity do projeto principal em
    /// 05/11: 22.096 malhas distintas → 16.691 geometrias únicas; trios malha×submalha×material 24.737 → 19.440.
    ///
    /// LEIS: cada GameObject continua separado (nada é fundido — "mapa por objeto"); nenhum polígono muda (só a referência); só a
    /// cópia Web (o projeto principal não muda). Materiais NÃO são unificados: 1.114 cópias idênticas, mas juntá-las tira só 27
    /// trios a mais e cria risco (script que muda sharedMaterial de um afetaria o outro).
    ///
    /// Exceções (a malha não é trocada nem serve de canônica): o mesmo critério de WebMalhasLegiveis.cs — pastas e objetos cuja
    /// malha é lida/alterada em runtime (veículos, pipas, skate, bike, avatar, água, quadra, objetos de rua que tombam/quebram,
    /// SkinnedMeshRenderer, Cloth, partículas), malhas com ossos/blend shapes e "Combined Mesh" (FraturaProcedural.cs:46).
    /// Ordem no pipeline: DEPOIS de ReimportarGltf/GlbCompr (o reimport refaz as malhas) e ANTES de WebCirurgia/WebLod (eles
    /// passam a simplificar uma malha só por geometria em vez de uma por cópia). Idempotente.
    /// Relatório: tools/web/relatorio_malhas_iguais.txt.
    /// </summary>
    public static class WebMalhasIguais
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string ArqRel = "relatorio_malhas_iguais.txt";
        const string Cena = "Assets/PipaVerse/Cenas/ReeloCity.unity";

        /// <summary>Pastas (caminho do asset da malha) que ficam como estão — cópia da lista de WebMalhasLegiveis.Pastas.</summary>
        static readonly string[] Pastas =
        {
            "/AvatarProprio/", "/Personagens/", "Assets/Genies/", "/Acessorios/", "Objetos dos npcs", "/Otimizado/", "/Lojas/",
            "/PipasModelos/", "/PipaRealista", "/Resources/", "/Veiculos/", "Vehicle_Essentials", "SimpleBikeControl", "SkateBoard",
            "Animals!", "/Animais/",
        };

        /// <summary>Objetos lidos pelo nome (subárvore fica como está) — WebMalhasLegiveis.Nomes.</summary>
        static readonly (string nome, bool exato)[] Nomes =
        {
            ("Lago_agua", true), ("Riacho_agua", true), ("Quadra_piso_tabelas", true), ("crate_1", false), ("carro_", false),
            ("Skating_Board", false), ("sacola", false),
        };

        /// <summary>Componentes cuja subárvore tem a malha lida/alterada em runtime — WebMalhasLegiveis.Componentes.</summary>
        static readonly HashSet<string> Componentes = new HashSet<string>
        {
            "DanoVeiculo", "AtropelamentoTrafego", "Motorista", "CarroDirigivel", "Skate", "Planador", "ObjetoDeRua", "ObjetoQuebravel",
        };

        [MenuItem("Pipa Verse/Web/3b Malhas iguais: aplicar")]
        public static void Aplicar() => Rodar(true);

        [MenuItem("Pipa Verse/Web/3b Malhas iguais: só medir")]
        public static void Medir() => Rodar(false);

        static void Rodar(bool mudar)
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Web] malhas iguais: saia do Play antes"); return; }
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty && !Application.isBatchMode)
                { Debug.LogError("[Web] malhas iguais: há cena aberta com mudança não salva — salve ou descarte antes"); return; }
            var cenaAntes = SceneManager.GetActiveScene().path;
            var cena = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Single);
            var rel = Analisar(cena, mudar);
            if (mudar) { EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); }
            File.WriteAllText(Rel + ArqRel, rel);
            if (!Application.isBatchMode && !string.IsNullOrEmpty(cenaAntes) && cenaAntes != Cena && File.Exists(cenaAntes)) EditorSceneManager.OpenScene(cenaAntes, OpenSceneMode.Single);
            Debug.Log("[Web] malhas iguais: " + rel.Split('\n')[0]);
        }

        static ulong Fnv(ulong h, uint v) { h ^= v; return h * 1099511628211UL; }

        /// <summary>Dois hashes de 64 bits sobre os bytes (lidos de 4 em 4).</summary>
        static void Hash(NativeArray<byte> a, ref ulong h1, ref ulong h2)
        {
            int n4 = a.Length / 4; var u = a.GetSubArray(0, n4 * 4).Reinterpret<uint>(1);
            for (int i = 0; i < n4; i++) { uint v = u[i]; h1 = Fnv(h1, v); h2 = (h2 ^ v) * 0x9E3779B97F4A7C15UL + (ulong)i; }
            for (int i = n4 * 4; i < a.Length; i++) { h1 = Fnv(h1, a[i]); h2 = (h2 ^ a[i]) * 0x9E3779B97F4A7C15UL; }
        }

        /// <summary>Chave de geometria exata da malha (null se não der para ler).</summary>
        static Dictionary<Mesh, string> Chaves(List<Mesh> malhas, out long bytesTotal, Dictionary<Mesh, long> tamanho)
        {
            var r = new Dictionary<Mesh, string>(); bytesTotal = 0;
            for (int b = 0; b < malhas.Count; b += 128)   // lotes: a cópia somente-leitura de cada lote é solta logo
            {
                var lote = malhas.GetRange(b, Mathf.Min(128, malhas.Count - b));
                Mesh.MeshDataArray arr;
                try { arr = Mesh.AcquireReadOnlyMeshData(lote); } catch { continue; }
                try
                {
                    for (int k = 0; k < lote.Count; k++)
                    {
                        var m = lote[k]; var d = arr[k]; ulong h1 = 14695981039346656037UL, h2 = 7UL; long tam = 0;
                        var sb = new StringBuilder();
                        sb.Append(d.vertexCount).Append('|').Append(d.indexFormat).Append('|').Append(d.subMeshCount);
                        for (int s = 0; s < d.vertexBufferCount; s++) { var v = d.GetVertexData<byte>(s); Hash(v, ref h1, ref h2); tam += v.Length; }
                        var ix = d.GetIndexData<byte>(); Hash(ix, ref h1, ref h2); tam += ix.Length;
                        for (int s = 0; s < d.subMeshCount; s++)
                        {
                            var sd = d.GetSubMesh(s);
                            sb.Append('|').Append(sd.indexStart).Append(',').Append(sd.indexCount).Append(',').Append(sd.baseVertex).Append(',').Append((int)sd.topology)
                              .Append(',').Append(sd.bounds.center.ToString("R")).Append(sd.bounds.size.ToString("R"));
                        }
                        foreach (var at in m.GetVertexAttributes()) sb.Append('|').Append((int)at.attribute).Append(',').Append((int)at.format).Append(',').Append(at.dimension).Append(',').Append(at.stream);
                        sb.Append('|').Append(m.bounds.center.ToString("R")).Append(m.bounds.size.ToString("R"));
                        sb.Append('|').Append(h1.ToString("x16")).Append(h2.ToString("x16"));
                        r[m] = sb.ToString(); tamanho[m] = tam; bytesTotal += tam;
                    }
                }
                finally { arr.Dispose(); }
            }
            return r;
        }

        /// <summary>Ordem estável para escolher a canônica: asset em arquivo antes de malha embutida na cena; depois caminho e id.</summary>
        static string Ordem(Mesh m)
        {
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string guid, out long id) && !string.IsNullOrEmpty(guid))
                return "0|" + AssetDatabase.GUIDToAssetPath(guid) + "|" + id.ToString("D20");
            return "1|" + m.name + "|" + m.GetInstanceID().ToString("D12");
        }

        /// <summary>Analisa (e, se mudar, aplica) a cena já aberta. Devolve o relatório.</summary>
        public static string Analisar(Scene cena, bool mudar)
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            // ---------- 1. objetos de exceção (subárvores) e malhas proibidas
            var proibida = new HashSet<Mesh>(); var motivos = new Dictionary<string, int>();
            void Proibir(Mesh m, string mot) { if (m != null && proibida.Add(m)) motivos[mot] = motivos.TryGetValue(mot, out var c) ? c + 1 : 1; }
            void Arvore(Transform t, string mot)
            {
                foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) Proibir(f.sharedMesh, mot);
                foreach (var c in t.GetComponentsInChildren<MeshCollider>(true)) Proibir(c.sharedMesh, mot);
                foreach (var s in t.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Proibir(s.sharedMesh, mot);
            }
            var tab = PipaVerse.GTA4.TabelaObjetosRua.Atual;
            var filtros = new List<MeshFilter>(); var colisores = new List<MeshCollider>();
            foreach (var raiz in cena.GetRootGameObjects())
                foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    var go = t.gameObject; var nome = go.name;
                    var mf = go.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) filtros.Add(mf);
                    foreach (var mc in go.GetComponents<MeshCollider>()) if (mc.sharedMesh != null) colisores.Add(mc);
                    var sk = go.GetComponent<SkinnedMeshRenderer>(); if (sk != null) Proibir(sk.sharedMesh, "SkinnedMeshRenderer");
                    foreach (var (n, exato) in Nomes) if (exato ? nome == n : nome.StartsWith(n)) { Arvore(t, "nome " + n); break; }
                    foreach (var mb in go.GetComponents<MonoBehaviour>()) if (mb != null && Componentes.Contains(mb.GetType().Name)) Arvore(t, "componente " + mb.GetType().Name);
                    if (tab != null && nome.Length > 0 && nome.Length <= 80) { var f = tab.Achar(nome, null); if (f != null && f.tomba) Arvore(t, "objeto de rua que tomba/quebra"); }
                    if (go.GetComponent<Cloth>() != null) Arvore(t, "Cloth");
                    var ps = go.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        var sh = ps.shape; if (sh.enabled && sh.mesh != null) Proibir(sh.mesh, "partícula");
                        var pr = go.GetComponent<ParticleSystemRenderer>();
                        if (pr != null && pr.renderMode == ParticleSystemRenderMode.Mesh) { var ms = new Mesh[pr.meshCount]; pr.GetMeshes(ms); foreach (var m in ms) Proibir(m, "partícula"); }
                    }
                }
            var distintas = filtros.Select(f => f.sharedMesh).Distinct().ToList();
            foreach (var m in distintas)
            {
                if (m.blendShapeCount > 0 || m.bindposes.Length > 0) { Proibir(m, "ossos/blend shapes"); continue; }
                if (m.name.StartsWith("Combined Mesh")) { Proibir(m, "Combined Mesh (FraturaProcedural.cs:46)"); continue; }
                var p = AssetDatabase.GetAssetPath(m);
                if (!string.IsNullOrEmpty(p)) foreach (var x in Pastas) if (p.Contains(x)) { Proibir(m, "pasta " + x.Trim('/')); break; }
            }

            // ---------- 2. chave de geometria e canônica de cada grupo
            var tamanho = new Dictionary<Mesh, long>();
            var candidatas = distintas.Where(m => !proibida.Contains(m)).ToList();
            var chave = Chaves(candidatas, out long bytesTotal, tamanho);
            var troca = new Dictionary<Mesh, Mesh>(); int grupos = 0, gruposDup = 0; long bytesDup = 0;
            foreach (var g in chave.GroupBy(kv => kv.Value))
            {
                grupos++;
                var ms = g.Select(kv => kv.Key).OrderBy(Ordem, System.StringComparer.Ordinal).ToList();
                if (ms.Count < 2) continue;
                gruposDup++;
                for (int i = 1; i < ms.Count; i++) { troca[ms[i]] = ms[0]; bytesDup += tamanho[ms[i]]; }
            }

            // ---------- 3. desenhos estimados: trios (malha, submalha, material) dos MeshRenderer ativos
            var antes = new HashSet<(int, int, int)>(); var depois = new HashSet<(int, int, int)>();
            int nFiltros = 0, nColisores = 0; var porMalha = new Dictionary<string, int>();
            foreach (var f in filtros)
            {
                var m = f.sharedMesh; troca.TryGetValue(m, out var c); var alvo = c ?? m;
                var r = f.GetComponent<MeshRenderer>();
                if (r != null && r.enabled && f.gameObject.activeInHierarchy)
                {
                    var mats = r.sharedMaterials;
                    for (int s = 0; s < m.subMeshCount && s < mats.Length; s++)
                        if (mats[s] != null) { antes.Add((m.GetInstanceID(), s, mats[s].GetInstanceID())); depois.Add((alvo.GetInstanceID(), s, mats[s].GetInstanceID())); }
                }
                if (c == null) continue;
                nFiltros++; porMalha[c.name] = porMalha.TryGetValue(c.name, out var q) ? q + 1 : 1;
                if (mudar) { f.sharedMesh = c; PrefabUtility.RecordPrefabInstancePropertyModifications(f); }
            }
            foreach (var mc in colisores)
            {
                if (!troca.TryGetValue(mc.sharedMesh, out var c)) continue;
                nColisores++;
                if (mudar) { mc.sharedMesh = c; PrefabUtility.RecordPrefabInstancePropertyModifications(mc); }
            }

            const float MB = 1048576f;
            var sb = new StringBuilder();
            sb.AppendLine($"{(mudar ? "APLICADO" : "só medição")} em {relogio.Elapsed.TotalSeconds:F0} s — {cena.path}: trios malha×submalha×material {antes.Count} -> {depois.Count} (a menos: {antes.Count - depois.Count})");
            sb.AppendLine($"MeshFilter {filtros.Count}, MeshCollider {colisores.Count}; malhas distintas nos MeshFilter {distintas.Count} ({proibida.Count(distintas.Contains)} em exceção, ficam como estão)");
            sb.AppendLine($"candidatas {candidatas.Count} ({bytesTotal / MB:F0} MB) -> {grupos} geometrias únicas; {gruposDup} grupos com cópias; {troca.Count} malhas são cópias ({bytesDup / MB:F0} MB de malha a menos na build se nada mais as usar)");
            sb.AppendLine($"trocados: {nFiltros} MeshFilter e {nColisores} MeshCollider passam a usar a malha canônica (cada objeto continua separado; nenhum polígono muda)");
            sb.AppendLine();
            sb.AppendLine("exceções (malhas):");
            foreach (var kv in motivos.OrderByDescending(k => k.Value)) sb.AppendLine($"  {kv.Value,6}  {kv.Key}");
            sb.AppendLine();
            sb.AppendLine("malhas canônicas que mais recebem objetos:");
            foreach (var kv in porMalha.OrderByDescending(k => k.Value).Take(60)) sb.AppendLine($"  {kv.Value,6}  {kv.Key}");
            return sb.ToString();
        }
    }
}
#endif
