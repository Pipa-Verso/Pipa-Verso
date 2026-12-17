// T13 20/10 — aplica T13/r1_conflitos.json (casas de favela que invadem a pegada de pista+calçada+muros do R1): recua para o
// fundo (dx,dz) e reassenta no chão por 9 raios (desnível ≤ 0,40 m, sem cair em rua/calçada/escada); se não der, remove.
// Atômico: salva a cena. Só com play=False.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var raiz = GameObject.Find("ReeloCityBairros")?.transform.Find("CasasNovas/LajeNova_Favela"); if (!raiz) return "sem raiz";
  var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T13/r1_conflitos.json"));
  int rec = 0, rem = 0, remChao = 0; Physics.SyncTransforms();
  foreach (var a in (JArray)J["acoes"]) {
    var c = raiz.Find((string)a["raiz"]); if (!c) continue;
    if ((string)a["acao"] == "remover") { Object.DestroyImmediate(c.gameObject); rem++; continue; }
    var p = c.position + new Vector3((float)a["dx"], 0, (float)a["dz"]);
    var rs = c.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("LOD0_")).ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var ext = b.extents; var cen = b.center + new Vector3((float)a["dx"], 0, (float)a["dz"]);
    float yMin = float.MaxValue, yMax = float.MinValue; bool ok = true;
    for (int ix = -1; ix <= 1 && ok; ix++) for (int iz = -1; iz <= 1 && ok; iz++) {
      var o = new Vector3(cen.x + ix * (ext.x - 0.6f), 150, cen.z + iz * (ext.z - 0.6f));
      var h = Physics.RaycastAll(o, Vector3.down, 400, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance).FirstOrDefault(x => !x.collider.transform.IsChildOf(raiz));
      if (!h.collider) { ok = false; break; }
      string cam = h.collider.name; for (var t = h.collider.transform.parent; t; t = t.parent) cam = t.name + "/" + cam; var low = cam.ToLowerInvariant();
      if (low.Contains("alcad") || low.Contains("sfalto") || low.Contains("escada") || low.Contains("meio_fio") || low.Contains("malhaviaria")) { ok = false; break; }
      yMin = Mathf.Min(yMin, h.point.y); yMax = Mathf.Max(yMax, h.point.y); }
    if (!ok || yMax - yMin > 0.40f) { Object.DestroyImmediate(c.gameObject); remChao++; continue; }
    c.position = new Vector3(p.x, yMin, p.z); rec++;
  }
  var cena = raiz.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena); bool s = EditorSceneManager.SaveScene(cena);
  return $"recuadas {rec}, removidas (sem lugar) {rem}, removidas (chão ruim após recuo) {remChao}, restam {raiz.childCount}, salvo={s}";
} }
