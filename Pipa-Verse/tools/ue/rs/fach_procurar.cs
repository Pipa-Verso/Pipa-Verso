using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
// Todas as cópias das casas das lojas (G121/G122/G124) e placas/toldos antigos, com caminho, posição e se estão ativas.
public static class Script { public static string Run() {
    var sb = new StringBuilder(); sb.AppendLine($"play={EditorApplication.isPlaying} cena={UnityEngine.SceneManagement.SceneManager.GetActiveScene().path}");
    string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    var todos = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid()).ToArray();
    foreach (var t in todos)
    {
        var n = t.name;
        bool casa = n == "Casa_G121" || n == "Casa_G122" || n == "Casa_G124" || n.StartsWith("Casa_G121 ") || n.StartsWith("Casa_G122 ") || n.StartsWith("Casa_G124 ") || n.StartsWith("Casa_G121(") ;
        bool placa = (n.Contains("Placa") || n.Contains("Toldo") || n.Contains("lona")) && (Caminho(t).Contains("G121") || Caminho(t).Contains("G122") || Caminho(t).Contains("G124"));
        if (!casa && !placa) continue;
        var r = t.GetComponentsInChildren<Renderer>(true); var b = r.Length > 0 ? r[0].bounds : new Bounds(t.position, Vector3.zero); foreach (var x in r) b.Encapsulate(x.bounds);
        sb.AppendLine($"{(casa ? "CASA " : "PECA ")}{Caminho(t)} ativo={t.gameObject.activeInHierarchy} pos={t.position} bounds x {b.min.x:F1}..{b.max.x:F1} y {b.min.y:F1}..{b.max.y:F1} z {b.min.z:F1}..{b.max.z:F1} rends={r.Length}");
    }
    return sb.ToString();
} }
