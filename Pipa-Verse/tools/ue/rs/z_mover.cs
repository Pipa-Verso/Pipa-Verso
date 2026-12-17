// 05/11/2026 agente Z — abaixa uma unidade inteira (o objeto e tudo dentro) por dy, conta aberturas instanciadas na caixa e salva.
// Pedido em Z_casas/mover.txt: "<caminho> <dy m> <simular|aplicar>"
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script {
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
    var a = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Z_casas/mover.txt").Trim().Split(' ');
    var go = GameObject.Find(a[0]); if (!go) return "nao achou";
    float dy = float.Parse(a[1], CultureInfo.InvariantCulture);
    var rr = go.GetComponentsInChildren<Renderer>(); var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds); b.Expand(0.3f);
    int ab = 0; foreach (var x in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (x.Dados) { var by = x.Dados.bytes; int p = 0; for (int q = 0; q < (x.Pecas?.Length ?? 0) && p < by.Length; q++) { int n = System.BitConverter.ToInt32(by, p); p += 4; for (int i = 0; i < n; i++) { var pos = new Vector3(System.BitConverter.ToSingle(by, p + 12), System.BitConverter.ToSingle(by, p + 28), System.BitConverter.ToSingle(by, p + 44)); p += 64; if (b.Contains(pos)) ab++; } } }
    string s = $"{go.name} y={go.transform.position.y:F3} dy={dy} aberturas_na_caixa={ab}";
    if (a[2] == "aplicar") { if (ab > 0) return s + " NAO MOVIDO (aberturas)"; go.transform.position += Vector3.up * dy; var c = go.scene; UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(c); s += " -> y=" + go.transform.position.y.ToString("F3") + (UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c) ? " CENA SALVA" : " ERRO"); }
    return s;
  }
}
