// O12L (16/11): bandos de pássaros e borboletas (NVBoids): alcance de cada bando (raio = fragmentedFlock + fragmentedBirds;
// altura = ± a fração Y) contra as caixas dos 82 prédios LP_. ARG "listar" | "aplicar":
//  - pássaros: o bando sobe até os pássaros passarem 3 m acima do prédio mais alto que ele cruza;
//  - borboletas: ficam perto do chão; o bando vai para o lugar mais perto (até 40 m) longe de todo prédio LP_.
// Não grava a cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb = new StringBuilder(); bool ap = "@ARG@" == "aplicar";
    var caixas = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).Select(l => l.GetComponent<BoxCollider>()).Where(c => c != null).Select(c => c.bounds).ToList();
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("NVBoids")).FirstOrDefault(t => t != null);
    bool Cruza(Bounds c, Vector3 q, float R, float H) => new Vector2(Mathf.Max(c.min.x - q.x, 0, q.x - c.max.x), Mathf.Max(c.min.z - q.z, 0, q.z - c.max.z)).magnitude < R && c.max.y > q.y - H && c.min.y < q.y + H;
    foreach (var b in Object.FindObjectsByType(tipo, FindObjectsInactive.Include, FindObjectsSortMode.None).Cast<MonoBehaviour>()) {
      float ff = (int)tipo.GetField("fragmentedFlock").GetValue(b), fy = (float)tipo.GetField("fragmentedFlockYLimit").GetValue(b);
      float fb = (int)tipo.GetField("fragmentedBirds").GetValue(b), fby = (float)tipo.GetField("fragmentedBirdsYLimit").GetValue(b);
      var p = b.transform.position; float R = ff + fb, H = ff * fy + fb * fby;
      var cruz = caixas.Where(c => Cruza(c, p, R, H)).ToList(); if (cruz.Count == 0) continue;
      float topo = cruz.Max(c => c.max.y);
      if (!b.name.StartsWith("Borboleta")) {
        float ny = topo + 3f + H;
        sb.Append($"{b.name} em {p:F1} raio {R:F0} altura ±{H:F1} cruza {cruz.Count} prédios (mais alto {topo:F1} m) -> y {ny:F1}\n");
        if (ap) { Undo.RecordObject(b.transform, "o12l"); b.transform.position = new Vector3(p.x, ny, p.z); }
        continue;
      }
      Vector3? novo = null;
      for (float r = 1f; r <= 40f && novo == null; r += 1f)
        for (int a = 0; a < 24 && novo == null; a++) { float g = a * Mathf.PI / 12f; var q = p + new Vector3(Mathf.Cos(g) * r, 0, Mathf.Sin(g) * r); if (!caixas.Any(c => Cruza(c, q, R + 0.5f, H))) novo = q; }
      sb.Append($"{b.name} em {p:F1} raio {R:F0} cruza {cruz.Count} prédios -> {(novo.HasValue ? novo.Value.ToString("F1") : "SEM LUGAR")}\n");
      if (ap && novo.HasValue) { Undo.RecordObject(b.transform, "o12l"); b.transform.position = novo.Value; }
    }
    if (ap) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    return sb.Length == 0 ? "nenhum bando cruza prédio LP_" : sb.ToString();
  }
}
