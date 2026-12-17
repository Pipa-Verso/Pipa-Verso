// T13 (20/10) — SÓ LEITURA: lista as casas da Laje Nova (CasasNovas/LajeNova, LajeNova_mais) e os Predio_* do Bairro_LajeNova
// com posição, giro, caixa e chão sob o centro → tools/agentes_20-10/T13/casas_laje_atuais.json. Não grava nada na cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static string F(float v) => v.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
  public static string Run() {
    if (EditorApplication.isCompiling) return "compilando";
    var sb = new StringBuilder("[\n"); int n = 0; var cont = new Dictionary<string,int>();
    void Add(Transform t, string grupo) {
      var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return;
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      string chao = "nada"; float chaoY = float.NaN;
      if (Physics.Raycast(new Vector3(b.center.x, b.max.y + 30f, b.center.z), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore)) {
        // pula o próprio objeto
        var hits = Physics.RaycastAll(new Vector3(b.center.x, b.max.y + 30f, b.center.z), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance);
        foreach (var x in hits) { if (x.collider.transform.IsChildOf(t)) continue; chao = x.collider.name; chaoY = x.point.y; break; }
      }
      if (n++ > 0) sb.Append(",\n");
      sb.Append($"{{\"grupo\":\"{grupo}\",\"nome\":\"{t.name}\",\"ativo\":{(t.gameObject.activeInHierarchy ? "true" : "false")},\"pos\":[{F(t.position.x)},{F(t.position.y)},{F(t.position.z)}],\"rotY\":{F(t.eulerAngles.y)},\"bmin\":[{F(b.min.x)},{F(b.min.y)},{F(b.min.z)}],\"bmax\":[{F(b.max.x)},{F(b.max.y)},{F(b.max.z)}],\"chao\":\"{chao.Replace("\"","'")}\",\"chaoY\":{(float.IsNaN(chaoY) ? "null" : F(chaoY))}}}");
      cont[grupo] = cont.TryGetValue(grupo, out var c) ? c + 1 : 1;
    }
    var raiz = GameObject.Find("ReeloCityBairros");
    foreach (var g in new[] { "CasasNovas/LajeNova", "CasasNovas/LajeNova_mais" }) { var p = raiz ? raiz.transform.Find(g) : null; if (p) foreach (Transform t in p) Add(t, g); }
    foreach (var go in Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid() && t.name.StartsWith("Predio_") && t.parent && t.parent.name.Contains("LajeNova"))) Add(go, "Bairro_LajeNova/" + go.parent.name);
    sb.Append("\n]\n");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T13/casas_laje_atuais.json", sb.ToString());
    return "ok " + string.Join(", ", cont.Select(k => k.Key + "=" + k.Value));
  }
}
