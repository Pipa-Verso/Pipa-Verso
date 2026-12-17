// 09/10: todos os textos de UI na cena que tenham "Pipeiro" ou "E aí" (onde está o texto que o Eduardo vê)
using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var t in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Text>())
    {
        if (t == null || string.IsNullOrEmpty(t.text) || t.gameObject.scene.name == null) continue;
        if (t.text.Contains("Pipeiro") || t.text.Contains("E aí") || t.text.Contains("Chegou"))
        {
            var cam = "";
            var tr = t.transform; var caminho = tr.name; while (tr.parent != null) { tr = tr.parent; caminho = tr.name + "/" + caminho; }
            sb.AppendLine($"[{(t.gameObject.activeInHierarchy ? "VISÍVEL" : "oculto")}] {caminho}: \"{t.text}\"{cam}");
        }
    }
    foreach (var t in Resources.FindObjectsOfTypeAll<TMPro.TMP_Text>())
    {
        if (t == null || string.IsNullOrEmpty(t.text) || t.gameObject.scene.name == null) continue;
        if (t.text.Contains("Pipeiro") || t.text.Contains("E aí") || t.text.Contains("Chegou"))
            sb.AppendLine($"[TMP {(t.gameObject.activeInHierarchy ? "VISÍVEL" : "oculto")}] {t.name}: \"{t.text}\"");
    }
    return sb.Length == 0 ? "nenhum texto com Pipeiro/E aí" : sb.ToString();
} }
