// 11/10: texto de todos os balões de fala na tela agora (para comparar com o roteiro do Digo)
using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var raiz = GameObject.Find("BaloesDeFala");
    var sb = new StringBuilder($"t={Time.time:F1}\n");
    if (raiz != null)
        foreach (var t in raiz.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            if (!string.IsNullOrEmpty(t.text)) sb.AppendLine($"[{(t.gameObject.activeInHierarchy ? "VISÍVEL" : "oculto")}] {t.transform.parent?.name}/{t.name}: \"{t.text}\"");
    var d = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
    if (d != null) sb.AppendLine("caixa: " + d.GetType().GetField("textoCompleto", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(d));
    var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
    if (m != null) sb.AppendLine("fase: " + m.GetType().GetField("fase", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(m));
    return sb.ToString();
} }
