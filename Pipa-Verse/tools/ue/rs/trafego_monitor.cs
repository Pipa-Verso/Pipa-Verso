// [09/10/2026] Monitor passivo (não mexe em nada) por 120 s: carro do trânsito entrando em carro parado (ModelosCenario/carro_*)
// ou em outro carro do trânsito, com o estado do motorista no quadro. Log: tools/ue/fotos_trafego/monitor_log.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic; using System.Text;
public static class Script {
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
  static StringBuilder log = new StringBuilder(); static double t0; static Dictionary<int, float> pior = new Dictionary<int, float>();
  static List<(Transform t, Collider[] cs)> parados;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    System.IO.Directory.CreateDirectory("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_trafego");
    log.Clear(); pior.Clear(); t0 = EditorApplication.timeSinceStartup;
    var mc = GameObject.Find("ModelosCenario");
    parados = mc.transform.Cast<Transform>().Where(c => c.name.StartsWith("carro_")).Select(c => (c, c.GetComponentsInChildren<Collider>())).ToList();
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return "monitor ligado";
  }
  static readonly Collider[] buf = new Collider[64];
  static bool Vis(PipaVerse.Motorista m) => (bool)m.GetType().GetMethod("Visivel", BF).Invoke(m, null);
  static void Tick() {
    double t = EditorApplication.timeSinceStartup - t0;
    if (!EditorApplication.isPlaying || t > 120) { EditorApplication.update -= Tick; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_trafego/monitor_log.txt", log.ToString() + "\nfim " + t.ToString("0")); return; }
    var tr = PipaVerse.TrafegoCidade.Instancia; if (tr == null) return;
    foreach (var m in tr.Motoristas) {
      if (m == null) continue;
      var bc = m.GetComponent<BoxCollider>(); if (bc == null) continue;
      // caixa do carro (planta), um pouco menor (5 cm) — encosta não conta, entrar conta
      var cen = m.transform.TransformPoint(bc.center); var meia = Vector3.Scale(bc.size / 2f, m.transform.lossyScale) - Vector3.one * 0.05f;
      meia.y += 0.15f; cen.y -= 0.15f;
      int n = Physics.OverlapBoxNonAlloc(cen, meia, buf, m.transform.rotation, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
      for (int i = 0; i < n; i++) {
        var k = buf[i]; if (k.transform.IsChildOf(m.transform)) continue;
        var outro = k.attachedRigidbody != null ? k.attachedRigidbody.GetComponent<PipaVerse.Motorista>() : null;
        bool parado = parados.Any(p => k.transform.IsChildOf(p.t));
        bool visto = Vis(m) || (outro != null && Vis(outro));
        if (!parado && outro == null) continue;
        Physics.ComputePenetration(bc, m.transform.position, m.transform.rotation, k, k.transform.position, k.transform.rotation, out var dir, out var dist);
        string chave = m.name + "|" + (outro != null ? outro.name : k.transform.root.name + "/" + k.transform.parent?.name);
        int id = chave.GetHashCode();
        if (pior.TryGetValue(id, out var p0) && dist < p0 + 0.1f) continue; pior[id] = dist;
        var at = m.Atual;
        log.AppendLine($"{t:0.0}s {(visto ? "NA_TELA" : "fora")} {m.name} DENTRO de {(outro != null ? "trânsito " + outro.name : "parado " + k.name)} {dist:0.00} m | v {m.v:0.0} desvio {m.desvio:0.00} alvo {F(m, "desvioAlvo")} bloq {F(m, "bloqueioAbs")} sAbs {F(m, "sAbs")} s {m.s:0.0} trecho {(at != null ? at.id + (at.conexao ? " conv" : "") : "-")} re {F(m, "re")} emerg {F(m, "emergencia")} pos {m.pos}"
          + (outro != null ? $" | outro v {outro.v:0.0} desvio {outro.desvio:0.00} pos {outro.pos}" : ""));
      }
    }
  }
}
