using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using Newtonsoft.Json.Linq;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() {
    var pai = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/Quadras_T07"); if (!pai) return "sem Quadras_T07";
    var P = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/v3/plano_colocar.json"));
    int n = 0, bateu = 0, flut = 0, enterr = 0, semCol = 0, semLod = 0; float maxFlut = 0, maxEnt = 0; var sb = new StringBuilder(); var tipos = new System.Collections.Generic.Dictionary<string,int>();
    int N0 = int.Parse("@ARG@"); int Num(Transform t) { var mm = System.Text.RegularExpressions.Regex.Match(t.name, @"^CasaNova_T07_(\d+)_"); return mm.Success ? int.Parse(mm.Groups[1].Value) : 0; }
    var casas = pai.Cast<Transform>().Where(t => Num(t) > N0).OrderBy(Num).ToList();
    int vilaPraca = pai.Cast<Transform>().Count(t => t.name.Contains("Vila_Casa") && t.position.x > 575 && t.position.x < 990 && t.position.z > -140 && t.position.z < 180); if (casas.Count != P.Count) return $"contagem difere {casas.Count} x {P.Count}";
    for (int i = 0; i < casas.Count; i++) { var t = casas[i]; var p = (JObject)P[i]; n++;
      float x=(float)p["x"], z=(float)p["z"], w=(float)p["w"], d=(float)p["dep"], y=(float)p["y"]; var f = new Vector3((float)p["fx"],0,(float)p["fz"]);
      var q = Quaternion.LookRotation(f); var c = new Vector3(x, y + 3.5f, z);
      var hits = Physics.OverlapBox(c, new Vector3(w/2 - 0.02f, 3.2f, d/2 - 0.02f), q, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(t) && !(h.bounds.size.x > 60 || h.bounds.size.z > 60)).ToList();
      if (hits.Count > 0) { bateu++; foreach (var h in hits.Take(2)) { var k = System.Text.RegularExpressions.Regex.Replace(Cam(h.transform), @"\d+", "#"); tipos[k] = (tipos.TryGetValue(k, out var v) ? v : 0) + 1; } if (bateu <= 12) sb.AppendLine($"BATE {t.name}: {string.Join(", ", hits.Take(3).Select(h => Cam(h.transform)))}"); }
      var lod0 = t.GetComponent<LODGroup>().GetLODs()[0].renderers.Where(r => r).ToArray();
      var b = lod0.Select(r => r.bounds).Aggregate((a, bb) => { a.Encapsulate(bb); return a; });
      // chão real sob os 4 cantos e o centro (ignorando a própria casa): base da casa x chão
      foreach (var o in new[]{new Vector2(0,0),new Vector2(1,1),new Vector2(-1,1),new Vector2(1,-1),new Vector2(-1,-1)}) { var pt = new Vector3(x,0,z) + q * new Vector3(o.x*(w/2-0.3f), 0, o.y*(d/2-0.3f));
        var hs = Physics.RaycastAll(new Vector3(pt.x, 150, pt.z), Vector3.down, 300, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(t)).OrderBy(h => h.distance).ToArray();
        if (hs.Length == 0) continue; float g = hs[0].point.y; float dz = b.min.y - g; if (dz > 0.03f) { flut++; maxFlut = Mathf.Max(maxFlut, dz); } if (dz < -0.10f) { enterr++; maxEnt = Mathf.Max(maxEnt, -dz); } }
      if (t.GetComponentsInChildren<Collider>().Length == 0) semCol++; if (!t.GetComponent<LODGroup>()) semLod++;
    }
    return $"Quadras_T07_total={pai.childCount} vila_T07_na_praca={vilaPraca} novas={n} casas_com_sobreposicao={bateu} pontos_flutuando(>3cm)={flut} max={maxFlut:F3} pontos_enterrados(>10cm)={enterr} max={maxEnt:F3} sem_colisor={semCol} sem_LOD={semLod}\nTIPOS {string.Join(" | ", tipos.OrderByDescending(k=>k.Value).Take(15).Select(k=>k.Key+"="+k.Value))}\n" + sb;
  }
}
