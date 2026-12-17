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
    /// 06/11/2026 (agente UU, item 4 do TT: 13.721 de 15.284 malhas legíveis na cidade). O <see cref="WebGlbNaoLegivel"/> age no
    /// IProcessSceneWithReport, que só roda nas cenas da lista do build (Abertura, Quarto): as 603 cenas de setor do Addressables
    /// (agente QQ) não passam por ele, e toda malha de .glb (glTFast sem opção de Read/Write) ia legível.
    ///
    /// Este passo faz o mesmo de forma PERSISTENTE na cópia, depois do <c>WebMalhasLegiveis.Aplicar</c> (que escreve as candidatas
    /// com as exceções de quem lê vértices) e ANTES do <c>WebSetoresCenas.RegistrarDeNovo</c> (que refaz o layout dos bundles com
    /// as cópias — nenhuma cópia duplicada entre cenas). Para cada MeshFilter cuja malha é candidata: troca por uma cópia idêntica
    /// (Object.Instantiate: mesmos vértices, índices, submalhas, bounds — nenhum polígono muda) gravada em
    /// Assets/WebGerado/MalhaGlb/&lt;guid&gt;_&lt;localId&gt;.asset com m_IsReadable = false. Conservador: malha usada por MeshCollider,
    /// SkinnedMeshRenderer ou partícula em QUALQUER cena fica a original (se uma cena trocou e outra precisa da original, a troca é
    /// desfeita no fim, senão as duas iriam para a placa).
    /// Relatório: tools/web/relatorio_glb_nao_legivel_cenas.txt.
    /// </summary>
    public static class WebGlbNaoLegivelCenas
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string PG = "Assets/WebGerado/MalhaGlb";

        static string Arq(string chave) => $"{PG}/{chave.Replace(':', '_')}.asset";

        static List<string> Cenas()
        {
            var cenas = EditorBuildSettings.scenes.Where(c => c.enabled && File.Exists(c.path)).Select(c => c.path).ToList();
            var aa = AddressableAssetSettingsDefaultObject.Settings;
            if (aa != null)
                foreach (var g in aa.groups)
                {
                    if (g == null) continue;
                    foreach (var e in g.entries) { var p = e.AssetPath; if (!string.IsNullOrEmpty(p) && p.EndsWith(".unity")) cenas.Add(p); }
                }
            if (File.Exists("Assets/PipaVerse/Cenas/ReeloCity.unity")) cenas.Add("Assets/PipaVerse/Cenas/ReeloCity.unity");
            return WebTexturasGpu.Filtrar(cenas.Distinct().ToList());
        }

        static void Liberar() { System.GC.Collect(); EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); }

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

        /// <summary>Passo do pipeline (cópia). Exemplo: <c>Log("x.txt", WebGlbNaoLegivelCenas.Aplicar());</c></summary>
        [MenuItem("Pipa Verse/Web/4d Malhas de glb sem Read/Write (cenas)")]
        public static string Aplicar()
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            if (!File.Exists(Rel + WebMalhasLegiveis.ArqGlb)) return "glb não legível (cenas): sem " + WebMalhasLegiveis.ArqGlb;
            var candidatas = new Dictionary<string, long>();
            foreach (var l in File.ReadAllLines(Rel + WebMalhasLegiveis.ArqGlb))
            {
                var c = l.Split('\t'); if (c.Length >= 2 && long.TryParse(c[1], out long b)) candidatas[c[0]] = b;
            }
            Directory.CreateDirectory(PG);
            var cenas = Cenas();
            var precisaOriginal = new HashSet<string>();                 // chave usada por colisor/pele/partícula em alguma cena
            var trocasPorCena = new Dictionary<string, HashSet<string>>();
            int novas = 0, objetos = 0, n = 0;
            foreach (var c in cenas)
            {
                var cena = EditorSceneManager.OpenScene(c, OpenSceneMode.Single);
                var aqui = new HashSet<string>();
                foreach (var r in cena.GetRootGameObjects())
                {
                    foreach (var mc in r.GetComponentsInChildren<MeshCollider>(true)) { var k = WebMalhasLegiveis.Chave(mc.sharedMesh); if (k != null) precisaOriginal.Add(k); }
                    foreach (var sk in r.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var k = WebMalhasLegiveis.Chave(sk.sharedMesh); if (k != null) precisaOriginal.Add(k); }
                    foreach (var ps in r.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    {
                        var ms = new Mesh[ps.meshCount]; ps.GetMeshes(ms);
                        foreach (var m in ms) { var k = WebMalhasLegiveis.Chave(m); if (k != null) precisaOriginal.Add(k); }
                    }
                }
                bool mudou = false;
                foreach (var r in cena.GetRootGameObjects())
                    foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var m = mf.sharedMesh; if (m == null || !m.isReadable) continue;
                        // 03/12/2026 (item 01): fio (material Cabo_/CF_Fio) fica com a malha legível — FiosLod engrossa em runtime
                        if (WebMalhasLegiveis.EhRendererDeFio(mf.GetComponent<MeshRenderer>())) continue;
                        var k = WebMalhasLegiveis.Chave(m);
                        if (k == null || !candidatas.ContainsKey(k) || precisaOriginal.Contains(k)) continue;
                        var arq = Arq(k);
                        var copia = AssetDatabase.LoadAssetAtPath<Mesh>(arq);
                        if (copia == null)
                        {
                            copia = Object.Instantiate(m); copia.name = m.name;
                            AssetDatabase.CreateAsset(copia, arq);
                            using (var so = new SerializedObject(copia)) { var pr = so.FindProperty("m_IsReadable"); if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); } }
                            EditorUtility.SetDirty(copia); novas++;
                        }
                        mf.sharedMesh = copia; aqui.Add(k); objetos++; mudou = true;
                    }
                if (mudou) { EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); trocasPorCena[c] = aqui; }
                if (++n % 24 == 0) { AssetDatabase.SaveAssets(); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Liberar(); }
            }
            AssetDatabase.SaveAssets();
            // conflitos: trocada numa cena e precisando da original em outra → desfaz (uma malha só na placa)
            var conflito = new HashSet<string>(trocasPorCena.Values.SelectMany(x => x).Where(precisaOriginal.Contains));
            int desfeitas = 0;
            if (conflito.Count > 0)
                foreach (var kv in trocasPorCena.Where(kv => kv.Value.Overlaps(conflito)).ToList())
                {
                    var cena = EditorSceneManager.OpenScene(kv.Key, OpenSceneMode.Single);
                    foreach (var r in cena.GetRootGameObjects())
                        foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true))
                        {
                            var m = mf.sharedMesh; if (m == null) continue;
                            var p = AssetDatabase.GetAssetPath(m); if (!p.StartsWith(PG + "/")) continue;
                            var k = Path.GetFileNameWithoutExtension(p); int u = k.IndexOf('_'); if (u != 32) continue;
                            var chave = k.Substring(0, 32) + ":" + k.Substring(33);
                            if (!conflito.Contains(chave)) continue;
                            var orig = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(k.Substring(0, 32))).OfType<Mesh>().FirstOrDefault(x => WebMalhasLegiveis.Chave(x) == chave);
                            if (orig != null) { mf.sharedMesh = orig; desfeitas++; kv.Value.Remove(chave); }
                        }
                    EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
                }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var usadas = new HashSet<string>(trocasPorCena.Values.SelectMany(x => x));
            long bytes = usadas.Sum(k => candidatas.TryGetValue(k, out long b) ? b : 0);
            const float MB = 1048576f;
            var txt = $"glb não legível (cenas) em {relogio.Elapsed.TotalSeconds:F0} s: {cenas.Count} cenas, {trocasPorCena.Count} mudaram; {usadas.Count} malhas de glb trocadas por cópia sem Read/Write " +
                      $"({bytes / MB:F1} MB de cópia da CPU a menos), {objetos} MeshFilter, {novas} cópias novas; ficam originais por colisor/pele/partícula {precisaOriginal.Count(candidatas.ContainsKey)}; " +
                      $"conflitos desfeitos {conflito.Count} malhas / {desfeitas} MeshFilter; candidatas {candidatas.Count}";
            File.WriteAllText(Rel + "relatorio_glb_nao_legivel_cenas.txt", txt, Encoding.UTF8);
            Debug.Log("[Web] " + txt);
            Liberar();
            return txt;
        }
    }
}
#endif
