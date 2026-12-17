// R1 (20/10): SÓ LEITURA, fora do Play — pegadas (cantos das caixas de cada malha, mundo xz) de casas/prédios/lojas/escadas/postes/árvores na Laje Nova
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var arr = new JArray(); var raizes = new List<Transform>();
    void Add(string cam, bool filhos) { var g = GameObject.Find(cam); if (!g) return; if (filhos) foreach (Transform t in g.transform) raizes.Add(t); else raizes.Add(g.transform); }
    Add("ReeloCityBairros/CasasNovas/LajeNova", true); Add("ReeloCityBairros/CasasNovas/LajeNova_mais", true); Add("ReeloCityBairros/CasasNovas/Quadras", true);
    Add("ReeloCityBairros/Bairro_LajeNova", true); Add("Lojas_Rodas", true); Add("ReeloCityBairros/RedeEletrica/RE_Postes", true);
    foreach (var t in raizes) {
      if (!t.gameObject.activeInHierarchy) continue;
      var pts = new JArray(); float ymin = 1e9f, ymax = -1e9f; bool fora = true;
      foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) { if (!mf.sharedMesh) continue; var r = mf.GetComponent<Renderer>(); if (r && !r.enabled) continue; var b = mf.sharedMesh.bounds;
        for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
          var w = mf.transform.TransformPoint(c); pts.Add(new JArray(System.Math.Round(w.x, 3), System.Math.Round(w.z, 3))); ymin = Mathf.Min(ymin, w.y); ymax = Mathf.Max(ymax, w.y);
          if (w.x > -215 && w.x < 190 && w.z > 185 && w.z < 560) fora = false; } }
      if (pts.Count == 0 || fora) continue;
      var cols = t.GetComponentsInChildren<Collider>().Length;
      arr.Add(new JObject { ["raiz"] = Cam(t), ["pos"] = new JArray(t.position.x, t.position.y, t.position.z), ["ymin"] = ymin, ["ymax"] = ymax, ["cols"] = cols, ["pts"] = pts });
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/saida/pegadas.json", arr.ToString(Newtonsoft.Json.Formatting.None));
    return "ok " + arr.Count;
  } }
