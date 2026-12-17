using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// QQ 07/11/2026: só LÊ. Interiores_Antigos na ReeloCity: tamanho, referências de fora para dentro e assets que só ele usa.
public static class Script
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var cena = SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity");
        if (!cena.IsValid() || !cena.isLoaded) return "ReeloCity não está aberta";
        sb.Append($"cena suja={cena.isDirty}; ");
        var raiz = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "Interiores_Antigos");
        if (raiz == null) return sb + "Interiores_Antigos não existe";
        var dentro = new HashSet<Object>();
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) { dentro.Add(t); dentro.Add(t.gameObject); foreach (var c in t.GetComponents<Component>()) if (c != null) dentro.Add(c); }
        sb.Append($"objetos {raiz.GetComponentsInChildren<Transform>(true).Length}, renderizadores {raiz.GetComponentsInChildren<Renderer>(true).Length}, colisores {raiz.GetComponentsInChildren<Collider>(true).Length}, ativo={raiz.activeSelf}; ");
        // referências de fora para dentro (qualquer componente fora da raiz, em qualquer cena aberta)
        int refs = 0; var exemplos = new List<string>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var sc = SceneManager.GetSceneAt(i); if (!sc.isLoaded) continue;
            foreach (var g in sc.GetRootGameObjects())
                foreach (var c in g.GetComponentsInChildren<Component>(true))
                {
                    if (c == null || dentro.Contains(c) || c is Transform) continue;
                    var so = new SerializedObject(c); var p = so.GetIterator();
                    while (p.NextVisible(true))
                        if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != null && dentro.Contains(p.objectReferenceValue))
                        { refs++; if (exemplos.Count < 10) exemplos.Add($"{c.GetType().Name} em {c.gameObject.name}.{p.propertyPath}"); }
                }
        }
        sb.Append($"referências de fora para dentro: {refs} {string.Join(" | ", exemplos)}; ");
        // assets usados dentro x fora (nesta cena)
        HashSet<string> Assets(IEnumerable<GameObject> gs)
        {
            var h = new HashSet<string>();
            foreach (var g in gs)
                foreach (var d in EditorUtility.CollectDependencies(new Object[] { g }))
                {
                    if (d == null || d is GameObject || d is Component) continue;
                    var p = AssetDatabase.GetAssetPath(d); if (!string.IsNullOrEmpty(p) && p.StartsWith("Assets/")) h.Add(p);
                }
            return h;
        }
        var deDentro = Assets(new[] { raiz });
        var deFora = Assets(cena.GetRootGameObjects().Where(g => g != raiz));
        var soDentro = deDentro.Where(p => !deFora.Contains(p) && !p.EndsWith(".cs")).ToList();
        // usados por outra cena do build, Resources ou entradas Addressables (dependências): não são órfãos
        var outras = EditorBuildSettings.scenes.Where(s => s.enabled && s.path != cena.path).Select(s => s.path).ToList();
        outras.AddRange(AssetDatabase.FindAssets("", new[] { "Assets/PipaVerse/Resources" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p)));
        var usadosFora = new HashSet<string>(AssetDatabase.GetDependencies(outras.ToArray(), true));
        var orfaos = soDentro.Where(p => !usadosFora.Contains(p)).ToList();
        long bytes = 0; var porExt = new Dictionary<string, (int n, long b)>();
        foreach (var p in orfaos)
        {
            long b = File.Exists(p) ? new FileInfo(p).Length : 0; bytes += b;
            var e = Path.GetExtension(p).ToLowerInvariant(); porExt.TryGetValue(e, out var x); porExt[e] = (x.n + 1, x.b + b);
        }
        File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/QQ_streaming/interiores_antigos_orfaos.txt",
            orfaos.Select(p => (File.Exists(p) ? new FileInfo(p).Length / 1048576.0 : 0).ToString("F2") + " MB\t" + p).OrderByDescending(x => x));
        sb.Append($"assets só dele: {soDentro.Count}; órfãos depois de apagar (fora das outras cenas e de Resources): {orfaos.Count}, {bytes / 1048576.0:F1} MB no disco (" +
                  string.Join(", ", porExt.OrderByDescending(k => k.Value.b).Select(k => $"{k.Key} {k.Value.n} / {k.Value.b / 1048576.0:F1} MB")) + ")");
        return sb.ToString();
    }
}
