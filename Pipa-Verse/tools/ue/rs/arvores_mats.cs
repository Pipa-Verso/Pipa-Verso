using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
    public static string Run() {
        var raiz = GameObject.Find("ReeloCityBairros"); var cont = new Dictionary<Material, int>();
        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) {
            var n = r.name.ToLowerInvariant(); if (!(n.Contains("arv") || n.Contains("palm") || n.Contains("arbust") || n.Contains("planta") || n.Contains("jacaranda"))) continue;
            foreach (var m in r.sharedMaterials) if (m != null) cont[m] = cont.TryGetValue(m, out var c) ? c + 1 : 1;
        }
        var f = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(x => x.GetType().Name == "FlorestaReelo");
        if (f != null) { var so = new SerializedObject(f); var pm = so.FindProperty("Modelos"); for (int i = 0; i < pm.arraySize; i++) { var pmat = pm.GetArrayElementAtIndex(i).FindPropertyRelative("Materiais"); for (int s = 0; s < pmat.arraySize; s++) { var m = pmat.GetArrayElementAtIndex(s).objectReferenceValue as Material; if (m) cont[m] = cont.TryGetValue(m, out var c) ? c + 10000 : 10000; } } }
        return string.Join(" ; ", cont.OrderByDescending(k => k.Value).Select(k => { var m = k.Key; var t = m.GetTexture("_BaseMap"); return $"{m.name} n={k.Value} shader={m.shader.name} cor={m.GetColor("_BaseColor")} tex={(t ? AssetDatabase.GetAssetPath(t) : "NENHUMA")} clip={m.GetFloat("_AlphaClip")}"; }));
    }
}
