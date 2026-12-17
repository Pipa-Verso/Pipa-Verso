// [06/10/2026] Fauna (NVJOB Simple Boids): copia materiais e prefabs do pacote para Assets/PipaVerse/Fauna trocando o shader pelo
// porte URP (PipaVerse/Boids/Passaro e /Peixe). O pacote original fica intocado. Mede o tamanho de cada bicho.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
    const string PK = "Assets/#NVJOB Boids/Simple Boids/"; const string FA = "Assets/PipaVerse/Fauna/";
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        foreach (var d in new[] { "Materiais", "Prefabs" }) if (!AssetDatabase.IsValidFolder(FA + d)) AssetDatabase.CreateFolder("Assets/PipaVerse/Fauna", d);
        var sP = Shader.Find("PipaVerse/Boids/Passaro"); var sF = Shader.Find("PipaVerse/Boids/Peixe");
        if (sP == null || sF == null) return "ERRO: shaders URP nao compilaram";
        var sb = new System.Text.StringBuilder(); var novo = new Dictionary<Material, Material>();
        string[] prefs = { "Prefabs/Bird/Bird Pref B.prefab", "Prefabs/Bird/Bird Pref W.prefab", "Prefabs/Butterfly/Butterfly.prefab",
                           "Prefabs/Fish/Fish 0 Pref.prefab", "Prefabs/Fish/Fish 1 Pref.prefab", "Prefabs/Fish/Fish 2 Pref.prefab", "Prefabs/Fish/Fish 2a Pref.prefab" };
        foreach (var p in prefs) {
            string dst = FA + "Prefabs/" + System.IO.Path.GetFileName(p);
            AssetDatabase.DeleteAsset(dst); AssetDatabase.CopyAsset(PK + p, dst);
            var raiz = PrefabUtility.LoadPrefabContents(dst);
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) {
                    var m = ms[i]; if (m == null) continue;
                    if (!novo.TryGetValue(m, out var c)) {
                        string mp = FA + "Materiais/" + m.name + ".mat"; AssetDatabase.DeleteAsset(mp);
                        c = new Material(m); bool peixe = m.shader.name.Contains("Fish"); bool borb = m.IsKeywordEnabled("BUTTERFLY") || m.name.Contains("Butterfly");
                        c.shader = peixe ? sF : sP; if (borb) { c.SetFloat("_FillWithRed", 1f); c.EnableKeyword("BUTTERFLY"); }
                        c.enableInstancing = true; AssetDatabase.CreateAsset(c, mp); novo[m] = c;
                    }
                    ms[i] = c;
                }
                r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            int nc = 0; foreach (var col in raiz.GetComponentsInChildren<Collider>(true)) { Object.DestroyImmediate(col); nc++; }
            var b = raiz.GetComponentsInChildren<Renderer>(true).Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
            sb.Append($"{System.IO.Path.GetFileName(p)}: tamanho {b.size:F2} colisores tirados {nc} escala {raiz.transform.localScale}; ");
            PrefabUtility.SaveAsPrefabAsset(raiz, dst); PrefabUtility.UnloadPrefabContents(raiz);
        }
        AssetDatabase.SaveAssets();
        return sb + $" materiais {novo.Count}";
    }
}
