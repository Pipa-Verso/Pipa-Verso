// O12L (15/11): só lê. Exporta a caixa (OBB no mundo) dos colisores dos prédios LP_* e das casas (CasasNovas/*) da cena aberta,
// para a varredura das faixas do trânsito (tools/agentes_2026-11-12/o12l/caixas.json).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Globalization;
public static class Script {
  static string F(float v) => v.ToString("F3", CultureInfo.InvariantCulture);
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb = new StringBuilder("["); int n = 0, nlp = 0, ncasa = 0;
    foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (c.isTrigger) continue;
      var lg = c.GetComponentInParent<LODGroup>(true);
      string dono = null, tipo = null;
      if (lg != null && lg.name.StartsWith("LP_")) { dono = lg.name; tipo = "lp"; }
      else {
        // casa: algum ancestral chamado CasaNova_*
        for (var t = c.transform; t != null; t = t.parent) if (t.name.StartsWith("CasaNova_")) { dono = t.name; tipo = t.GetComponentInParent<Transform>().parent != null && t.parent.name == "Vila_O12I" ? "vila" : "casa"; break; }
      }
      if (dono == null) continue;
      Bounds lb; Transform tr = c.transform;
      if (c is BoxCollider b) lb = new Bounds(b.center, b.size);
      else if (c is MeshCollider m && m.sharedMesh != null) lb = m.sharedMesh.bounds;
      else lb = new Bounds(tr.InverseTransformPoint(c.bounds.center), c.bounds.size);
      // eixos no mundo (com escala)
      var cx = tr.TransformVector(new Vector3(lb.extents.x, 0, 0)); var cy = tr.TransformVector(new Vector3(0, lb.extents.y, 0)); var cz = tr.TransformVector(new Vector3(0, 0, lb.extents.z));
      var ce = tr.TransformPoint(lb.center);
      if (n++ > 0) sb.Append(",\n");
      sb.Append($"{{\"dono\":\"{dono}\",\"tipo\":\"{tipo}\",\"col\":\"{c.name.Replace("\"", "")}\",\"c\":[{F(ce.x)},{F(ce.y)},{F(ce.z)}],\"ax\":[{F(cx.x)},{F(cx.y)},{F(cx.z)}],\"ay\":[{F(cy.x)},{F(cy.y)},{F(cy.z)}],\"az\":[{F(cz.x)},{F(cz.y)},{F(cz.z)}],\"lig\":{(c.enabled && c.gameObject.activeInHierarchy ? "true" : "false")}}}");
      if (tipo == "lp") nlp++; else ncasa++;
    }
    sb.Append("]");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/caixas.json", sb.ToString());
    var donos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.parent != null && t.parent.name == "Vila_O12I").Count();
    return $"colisores {n} (lp {nlp}, casas {ncasa}); filhos de Vila_O12I {donos}";
  }
}
