using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
    var sb = new System.Text.StringBuilder();
    var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Objetos/Bicicleta/Bicicleta.prefab");
    foreach (var r in go.GetComponentsInChildren<Renderer>())
        foreach (var m in r.sharedMaterials) sb.AppendLine($"{r.name}: {(m ? m.name + " / " + m.shader.name + " tex=" + (m.mainTexture ? m.mainTexture.name : "-") : "null")}");
    return sb.ToString();
} }
