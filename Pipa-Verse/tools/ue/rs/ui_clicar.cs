using UnityEngine; using UnityEngine.UI;
// clica no botão principal do menu (como o mouse)
public static class Script { public static string Run() {
    foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name == "principal" && b.gameObject.activeInHierarchy) { b.onClick.Invoke(); return "clicou: " + b.GetComponentInChildren<Text>().text; }
    return "sem botão";
} }
