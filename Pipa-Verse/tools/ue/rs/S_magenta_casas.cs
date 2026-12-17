using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

// Agente S (05/11): onde estão as instâncias das CasaFavela_A..D (glb) na cena e o que aconteceu com o nó "COL"
// (primitiva sem material no glb). Só lê.
public static class Script
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var porGlb = new Dictionary<string, List<GameObject>>();
        foreach (var raiz in cena.GetRootGameObjects())
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;
            var p = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
            if (p == null || !p.Contains("CasasFavelaLN")) continue;
            if (!porGlb.TryGetValue(p, out var l)) porGlb[p] = l = new List<GameObject>();
            l.Add(t.gameObject);
        }
        // malhas usadas por qualquer renderer da cena vindas dos glb da favela (instâncias desempacotadas)
        var malhaCont = new Dictionary<string, int>();
        int colRend = 0, colAtivo = 0;
        var colEx = new List<string>();
        foreach (var raiz in cena.GetRootGameObjects())
        foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
            var ap = AssetDatabase.GetAssetPath(mf.sharedMesh);
            if (!ap.Contains("CasasFavelaLN")) continue;
            var k = Path.GetFileName(ap) + ":" + mf.sharedMesh.name;
            malhaCont[k] = malhaCont.TryGetValue(k, out var c) ? c + 1 : 1;
            if (mf.sharedMesh.name.StartsWith("COL") || r.name == "COL")
            {
                colRend++; if (r.enabled && r.gameObject.activeInHierarchy) colAtivo++;
                if (colEx.Count < 5) colEx.Add(r.transform.parent?.name + "/" + r.name + " mats=" + string.Join(",", r.sharedMaterials.Select(m => m == null ? "NULO" : m.name + "[" + m.shader.name + "]")) + " en=" + r.enabled + " ativo=" + r.gameObject.activeInHierarchy);
            }
        }
        foreach (var kv in porGlb)
        {
            sb.AppendLine(kv.Key + " instancias(raiz prefab)=" + kv.Value.Count);
            var g = kv.Value[0];
            var col = g.GetComponentsInChildren<Transform>(true).Where(x => x.name == "COL").ToList();
            sb.AppendLine("  ex " + g.name + " pos=" + g.transform.position + " COL nos=" + col.Count);
        }
        sb.AppendLine("COL renderers na cena=" + colRend + " ativos=" + colAtivo);
        foreach (var e in colEx) sb.AppendLine("  " + e);
        sb.AppendLine("malhas da favela usadas: " + malhaCont.Count + " tipos, " + malhaCont.Values.Sum() + " renderers");
        foreach (var kv in malhaCont.Where(k => k.Key.Contains("COL"))) sb.AppendLine("  " + kv.Key + " x" + kv.Value);
        // o asset cru: o renderer do COL no glb importado
        foreach (var n in new[] { "A", "B", "C", "D" })
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/CasasFavelaLN/CasaFavela_" + n + ".glb");
            if (go == null) { sb.AppendLine(n + ": glb nao carregou"); continue; }
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true).Where(x => x.name == "COL"))
                sb.AppendLine("glb " + n + " COL cru: mats=" + string.Join(",", r.sharedMaterials.Select(m => m == null ? "NULO" : m.name + "[" + (m.shader ? m.shader.name : "sem shader") + "]")) + " en=" + r.enabled);
        }
        return sb.ToString();
    }
}
