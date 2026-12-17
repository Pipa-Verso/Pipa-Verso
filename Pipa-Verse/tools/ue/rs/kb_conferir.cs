// [07/10/2026] Confere a integração dos golpes: código novo do Golpes carregado e as 8 poses importadas.
using UnityEngine; using UnityEditor;
public static class Script {
    public static string Run() {
        AssetDatabase.Refresh();
        var t = System.Type.GetType("PipaVerse.Golpes, Assembly-CSharp");
        bool novo = t != null && t.GetField("idxChute", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance) != null;
        var sb = new System.Text.StringBuilder("Golpes novo=" + novo + " | ");
        foreach (var n in new[] { "pose_kb_guarda", "pose_kb_jab", "pose_kb_direto", "pose_kb_gancho", "pose_kb_uppercut", "pose_kb_circular", "pose_kb_teep", "pose_kb_joelhada" }) {
            var ta = Resources.Load<TextAsset>(n); sb.Append(n.Replace("pose_kb_", "") + "=" + (ta != null ? JsonUtility.FromJson<Cab>(ta.text).quadros.ToString() : "FALTA") + " ");
        }
        return sb.ToString() + " compilando=" + EditorApplication.isCompiling;
    }
    [System.Serializable] class Cab { public int quadros; }
}
