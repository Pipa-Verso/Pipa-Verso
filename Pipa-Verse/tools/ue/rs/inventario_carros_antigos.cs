// [17/10/2026] Só leitura: o que sobrou dos carros com marca (prefabs em _Desligados e modelos desligados em ModelosCenario/carro_*)
// e de quais assets eles dependem — para apagar o antigo (lei 17/10) sem quebrar nada.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder();
        sb.Append("play=" + EditorApplication.isPlaying + "\n");
        var cand = new HashSet<string>();
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/PipaVerse/_Desligados/Povoamento_Carros_com_marca" })) {
            var p = AssetDatabase.GUIDToAssetPath(g); sb.Append("prefab " + p + "\n");
            foreach (var d in AssetDatabase.GetDependencies(p, true)) if (!d.EndsWith(".cs") && d != p) cand.Add(d);
        }
        var cena = EditorSceneManager.GetActiveScene(); sb.Append("cena " + cena.name + " suja=" + cena.isDirty + "\n");
        var mc = GameObject.Find("ModelosCenario");
        if (mc != null) foreach (Transform c in mc.transform) {
            if (!c.name.StartsWith("carro_")) continue;
            foreach (Transform v in c) {
                sb.Append($"  {c.name}/{v.name} ativo={v.gameObject.activeSelf} filhos={v.GetComponentsInChildren<Transform>(true).Length}\n");
                if (v.gameObject.activeSelf) continue;
                foreach (var mf in v.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) cand.Add(AssetDatabase.GetAssetPath(mf.sharedMesh));
                foreach (var r in v.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m) { cand.Add(AssetDatabase.GetAssetPath(m)); foreach (var d in AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(m), true)) cand.Add(d); }
            }
        }
        sb.Append("ASSETS:\n");
        foreach (var a in cand.Where(x => !string.IsNullOrEmpty(x)).OrderBy(x => x)) sb.Append(a + " | " + AssetDatabase.AssetPathToGUID(a) + "\n");
        return sb.ToString();
    }
}
