using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using Newtonsoft.Json.Linq;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() {
    var pai = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/Quadras_T07"); if (!pai) return "sem Quadras_T07";
    var P = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/plano_colocar.json"));
    int n = 0, bateu = 0, flut = 0, semCol = 0, semLod = 0; float maxVao = 0, minVaoNova = 99; var sb = new StringBuilder();
    var casas = pai.Cast<Transform>().ToList();
    for (int i = 0; i < casas.Count; i++) { var t = casas[i]; var p = (JObject)P[i]; n++;
      float x=(float)p["x"], z=(float)p["z"], w=(float)p["w"], d=(float)p["dep"], y=(float)p["y"]; var f = new Vector3((float)p["fx"],0,(float)p["fz"]);
      var q = Quaternion.LookRotation(f); var c = new Vector3(x, y + 4.1f, z);
      var hits = Physics.OverlapBox(c, new Vector3(w/2 - 0.05f, 3.9f, d/2 - 0.05f), q, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(t) && !(h.bounds.size.x > 60 || h.bounds.size.z > 60)).ToList();
      if (hits.Count > 0) { bateu++; if (bateu <= 15) sb.AppendLine($"BATE {t.name}: {string.Join(", ", hits.Take(3).Select(h => Cam(h.transform)))}"); }
      foreach (var o in new[]{new Vector2(1,1),new Vector2(-1,1),new Vector2(1,-1),new Vector2(-1,-1)}) { var pt = c + q * new Vector3(o.x*(w/2-0.2f), 0, o.y*(d/2-0.2f)); pt.y = y + 0.3f;
        if (Physics.Raycast(pt, Vector3.down, out var h, 5, ~0, QueryTriggerInteraction.Ignore)) { var gap = 0.3f - h.distance; maxVao = Mathf.Max(maxVao, Mathf.Abs(h.point.y - y)); } }
      var lod0 = t.GetComponent<LODGroup>().GetLODs()[0].renderers.Where(r => r).ToArray();
      var b = lod0.Select(r => r.bounds).Aggregate((a, bb) => { a.Encapsulate(bb); return a; });
      if (Mathf.Abs(b.min.y - y) > 0.03f) { flut++; if (flut <= 5) sb.AppendLine($"BASE {t.name} base={b.min.y:F3} chao={y:F3}"); }
      if (t.GetComponentsInChildren<Collider>().Length == 0) semCol++; if (!t.GetComponent<LODGroup>()) semLod++;
    }
    return $"casas={n} sobreposicao={bateu} base_fora_do_chao(>3cm)={flut} desnivel_chao_max={maxVao:F3} m sem_colisor={semCol} sem_LOD={semLod}\n" + sb;
  }
}
