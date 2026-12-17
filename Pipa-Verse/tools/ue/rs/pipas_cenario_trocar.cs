// 17/10/2026: troca as pipas de cenário (Hall da Fama, oficina do Digo, quarto do Prólogo, casa G129) pela pipa REALISTA:
// cria "PipaRealista_<nome>" (componente PipaDecorativa) no mesmo lugar, com a cor/tamanho da antiga, e DESLIGA a antiga
// (não apaga). Rabiolas do varal da oficina viram tiras de sacola. Rodar de novo refaz. Fora do Play.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Text.RegularExpressions; using System.Collections.Generic;
public static class Script {
  static Color Cor(Material m) { if (!m) return Color.white; foreach (var p in new[] { "_BaseColor", "baseColorFactor", "_Color" }) if (m.HasProperty(p)) { var c = m.GetColor(p); c.a = 1; return c; } return Color.white; }
  static Bounds B(IEnumerable<Renderer> rs) { var l = rs.ToList(); var b = l[0].bounds; foreach (var r in l) b.Encapsulate(r.bounds); return b; }
  static PipaVerse.PipaDecorativa Novo(Transform velho, string nome) {
    var pai = velho.parent; var ex = pai.Find(nome); if (ex) Object.DestroyImmediate(ex.gameObject);
    var g = new GameObject(nome); g.layer = velho.gameObject.layer; g.transform.SetParent(pai, false);
    return g.AddComponent<PipaVerse.PipaDecorativa>(); }
  // as varetas da pipa realista arqueiam para trás (pontas 4,75 cm atrás do papel numa pipa de 62 cm): a pipa encostada na
  // parede fica afastada o arco + 1 cm, senão as pontas entram na parede
  static float Afasta(float altura) => 0.0475f * altura / 0.608f + 0.01f;
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não mexo";
    foreach (var x in Object.FindObjectsByType<PipaVerse.PipaDecorativa>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(x.gameObject);
    var sb = new StringBuilder(); var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    // ---- Hall da Fama: 13 pipas com rabiola
    var hall = todos.FirstOrDefault(t => t.name == "Hall_Exposicao"); var cHall = hall ? B(hall.GetComponentsInChildren<Renderer>(true)).center : Vector3.zero;
    foreach (var t in todos.Where(t => Regex.IsMatch(t.name, @"^Pipa_(Leste|Oeste)_\d+$"))) {
      var rs = t.GetComponentsInChildren<Renderer>(true);
      var seda = rs.Where(r => r.sharedMaterial && r.sharedMaterial.name.StartsWith("Seda_")).ToList(); if (seda.Count == 0) continue;
      var bs = B(seda); var tudo = B(rs);
      var frente = new Vector3(Mathf.Sign(cHall.x - bs.center.x), 0, 0); var up = Vector3.ProjectOnPlane(t.up, frente).normalized;
      float h = bs.size.y; float rab = Mathf.Max(0.3f, (bs.min.y - tudo.min.y));
      var cores = rs.Where(r => r.name.Contains("_laco") && r.sharedMaterial).Select(r => Cor(r.sharedMaterial)).Distinct().Take(3).ToArray();
      var d = Novo(t, "PipaRealista_" + t.name);
      d.transform.SetPositionAndRotation(bs.center + frente * Afasta(h), Quaternion.LookRotation(frente, up));
      d.cima = d.baixo = Cor(seda[0].sharedMaterial); d.altura = h; d.comRabiola = true; d.coresRabiola = cores.Length > 0 ? cores : new[] { Color.white };
      d.escalaRabiola = Mathf.Clamp(rab / (2f * h / 0.608f), 0.15f, 1f);
      t.gameObject.SetActive(false);
      sb.AppendLine($"{t.name}: altura {h:0.00} rabiola {rab:0.00} m (esc {d.escalaRabiola:0.00}) cor {ColorUtility.ToHtmlStringRGB(d.cima)} frente {frente}"); }
    // ---- oficina: 3 pipas na parede + rabiolas do varal
    foreach (var t in todos.Where(t => Regex.IsMatch(t.name, @"^OF_pipa_parede_\d$"))) {
      var r = t.GetComponent<Renderer>(); var b = r.bounds; var pc = B(t.parent.GetComponentsInChildren<Renderer>(true)).center;
      var frente = new Vector3(0, 0, Mathf.Sign(pc.z - b.center.z));
      var d = Novo(t, "PipaRealista_" + t.name);
      // o losango antigo: bico em +0,55h e ponta de baixo em −0,45h a partir da origem; centro do losango = centro das caixas
      d.transform.SetPositionAndRotation(b.center + frente * Afasta(b.size.y), Quaternion.LookRotation(frente, Vector3.up));
      d.cima = d.baixo = Cor(r.sharedMaterial); d.altura = b.size.y; d.comRabiola = false;
      t.gameObject.SetActive(false); sb.AppendLine($"{t.name}: altura {b.size.y:0.00} cor {ColorUtility.ToHtmlStringRGB(d.cima)}"); }
    var varal = todos.FirstOrDefault(t => t.name == "OF_varal");
    foreach (var t in todos.Where(t => Regex.IsMatch(t.name, @"^OF_rabiola_\d$"))) {
      var r = t.GetComponent<Renderer>(); var b = r.bounds;
      var d = Novo(t, "Tira_" + t.name); d.tipo = PipaVerse.PipaDecorativa.Tipo.Tira; d.cima = Cor(r.sharedMaterial); d.altura = 0.26f;
      var y = varal ? varal.GetComponent<Renderer>().bounds.center.y : b.max.y;
      d.transform.SetPositionAndRotation(new Vector3(b.center.x, y, b.center.z), Quaternion.LookRotation(Vector3.back, Vector3.right) * Quaternion.Euler(0, 0, (t.GetSiblingIndex() % 3 - 1) * 6f));
      t.gameObject.SetActive(false); }
    sb.AppendLine("oficina: varal com " + todos.Count(t => Regex.IsMatch(t.name, @"^OF_rabiola_\d$")) + " tiras");
    // ---- quarto do Prólogo e casa G129: pipa na parede
    foreach (var t in todos.Where(t => t.name == "Pipa_Parede")) {
      var r = t.GetComponent<Renderer>(); var b = r.bounds; var pc = B(t.parent.GetComponentsInChildren<Renderer>(true)).center;
      var frente = new Vector3(Mathf.Sign(pc.x - b.center.x), 0, 0);
      var d = Novo(t, "PipaRealista_" + t.name);
      d.transform.SetPositionAndRotation(b.center + frente * Afasta(b.size.y), Quaternion.LookRotation(frente, Vector3.up));
      d.cima = d.baixo = Cor(r.sharedMaterial); d.altura = b.size.y; d.comRabiola = false;
      t.gameObject.SetActive(false); sb.AppendLine($"Pipa_Parede em {t.root.name}/{t.parent.name} z={b.center.z:0}: altura {b.size.y:0.00} frente {frente}"); }
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    return sb.ToString(); } }
