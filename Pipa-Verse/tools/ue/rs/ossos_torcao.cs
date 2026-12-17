// [07/10/2026] Só lê: procura ossos de torção do antebraço (…ForeArmTwist…Bind) no avatar do jogador (cena e prefabs/modelos).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.Contains("ForeArmTwist") || t.name == "LeftForeArm") sb.Append("cena:" + t.root.name + "/" + t.name + "; ");
        int n = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Model Genies").Take(20)) {
            var p = AssetDatabase.GUIDToAssetPath(g); var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (go == null) continue;
            var nomes = go.GetComponentsInChildren<Transform>(true).Where(x => x.name.Contains("ForeArmTwist")).Select(x => x.name).ToArray();
            sb.Append("modelo " + p + ": " + string.Join(",", nomes.Take(6)) + " | "); if (++n > 6) break;
        }
        var s = sb.ToString(); return s.Length > 1800 ? s.Substring(0, 1800) : s;
    }
}
