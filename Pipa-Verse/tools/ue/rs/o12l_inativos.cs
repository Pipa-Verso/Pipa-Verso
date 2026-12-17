// O12L (15/11): só lê. Colisores em objetos DESLIGADOS na fonte (o gerador de setores, CidadeSetoresCenas.Separar, cria o
// "<nome>_colisor" sempre ligado — viram colisores vivos no núcleo). Lista por pai e os que caem dentro de prédio LP_.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var cols = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(c => !c.gameObject.activeInHierarchy).ToList();
    var lps = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).Select(l => l.GetComponentInChildren<BoxCollider>(true)).Where(b => b != null).ToList();
    var sb = new StringBuilder(); var porPai = new Dictionary<string, int>();
    foreach (var c in cols) { var k = c.transform.parent != null ? Cam(c.transform.parent) : "(raiz)"; porPai[k] = porPai.TryGetValue(k, out var v) ? v + 1 : 1; }
    sb.Append($"colisores em objeto desligado: {cols.Count} (ligados como componente: {cols.Count(c => c.enabled)})\n");
    foreach (var kv in porPai.OrderByDescending(k => k.Value).Take(30)) sb.Append($"  {kv.Value} em {kv.Key}\n");
    sb.Append("dentro de LP_:\n");
    foreach (var c in cols) foreach (var b in lps) { var bb = b.bounds; if (bb.Contains(new Vector3(c.bounds.center.x, bb.center.y, c.bounds.center.z))) { sb.Append($"  {Cam(c.transform)} {c.GetType().Name} {c.bounds.center:F2} em {b.name}\n"); break; } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/inativos.txt", sb.ToString());
    System.IO.File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/inativos_nomes.txt", cols.Select(c => c.name).Distinct());
    return sb.ToString();
  }
  static string Cam(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
}
