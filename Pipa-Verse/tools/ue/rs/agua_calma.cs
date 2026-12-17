using UnityEngine; using UnityEditor;
public static class Script {
    public static string Run() {
        var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Agua/AguaLago.mat");
        m.SetFloat("_ForcaNormal", 0.32f); m.SetFloat("_EscalaNormal1", 11f); m.SetFloat("_EscalaNormal2", 3.6f);
        EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); return "agua mais calma";
    }
}
