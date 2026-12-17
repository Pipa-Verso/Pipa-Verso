using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
    var c = Camera.main; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var esc = Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None).Where(i => i.isActiveAndEnabled && i.name == "preto").Select(i => i.color.a);
    return $"cam={(c ? c.name + " " + c.transform.position + " en=" + c.enabled : "nula")} jogador={(j ? j.Posicao.ToString() : "-")} escurecer={string.Join(",", esc)} t={Time.time:F0} focusGame={UnityEditor.EditorWindow.focusedWindow?.titleContent.text}";
} }
