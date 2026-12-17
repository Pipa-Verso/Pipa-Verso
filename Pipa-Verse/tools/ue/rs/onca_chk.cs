using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
    var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.FaunaMata+Especie")).FirstOrDefault(x => x != null);
    var pf = Resources.Load<GameObject>("Animais/Mata/Onca");
    return "campo onca: " + (t != null && t.GetField("onca") != null) + " | prefab: " + (pf != null) + " | erros de compilação: " + UnityEditor.EditorUtility.scriptCompilationFailed;
} }
