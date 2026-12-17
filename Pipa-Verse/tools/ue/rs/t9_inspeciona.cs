// T9: só lê — (1) normais das faces de ponta das pedras da guia; (2) objetos pequenos soltos na calçada da mecânica; (3) UV da rampa; (4) faixa branca perto do pilar; (5) estado do meio-fio na Calcadas atual
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    var sb = new StringBuilder();
    var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var m = pt.GetComponent<MeshFilter>().sharedMesh; var M = pt.transform.localToWorldMatrix; var v = m.vertices; var n = m.normals; var uv = m.uv;
    var t = m.triangles;
    for (int i = 0; i < t.Length; i += 3) { Vector3 a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i+1]]), c = M.MultiplyPoint3x4(v[t[i+2]]); var ce = (a+b+c)/3; if (ce.x < -2.2f || ce.x > -0.8f) continue;
      var fn = Vector3.Cross(b-a, c-a).normalized; var vn = M.MultiplyVector(n[t[i]]).normalized;
      sb.AppendLine($" pedra tri c={ce.ToString("F3")} nface={fn.ToString("F2")} nvert={vn.ToString("F2")} uv={uv[t[i]].ToString("F2")},{uv[t[i+1]].ToString("F2")},{uv[t[i+2]].ToString("F2")}"); }
    var B = new Bounds(); B.SetMinMax(new Vector3(-14, 0.05f, 55.3f), new Vector3(1, 0.6f, 58.3f));
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (!r.enabled || !r.bounds.Intersects(B)) continue; var s = r.bounds.size; if (s.x > 3 || s.z > 3) continue;
      sb.AppendLine($" pequeno: {P(r.transform)} b={r.bounds.min.ToString("F2")}..{r.bounds.max.ToString("F2")} mats={string.Join(",", r.sharedMaterials.Select(q => q ? q.name : "null"))}"); }
    var rt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/SM_Rampa_ReeloMecanica"); var rm = rt.GetComponent<MeshFilter>().sharedMesh; var RM = rt.transform.localToWorldMatrix; var rv = rm.vertices; var ruv = rm.uv;
    int sc = System.Array.FindIndex(rt.GetComponent<MeshRenderer>().sharedMaterials, q => q.name.Contains("Concreto"));
    foreach (var i in rm.GetTriangles(sc).Distinct().Take(400)) { var w = RM.MultiplyPoint3x4(rv[i]); if (w.y > 0.155f && Mathf.Abs(w.x + 8f) < 2.5f) { sb.AppendLine($" rampa topo v {w.ToString("F3")} uv {ruv[i].ToString("F3")}"); } }
    sb.AppendLine(" rampa uv2? " + (rm.uv2 != null && rm.uv2.Length > 0) + " tangentes " + (rm.tangents.Length));
    var sw = GameObject.Find("ReeloCityBairros/MalhaViaria/Sinalizacao_branca"); var sm = sw.GetComponent<MeshFilter>().sharedMesh; var SM = sw.transform.localToWorldMatrix;
    var ps = sm.vertices.Select(q => SM.MultiplyPoint3x4(q)).Where(q => q.x > -7 && q.x < -5 && q.z > 58.2f && q.z < 59.2f).ToList();
    sb.AppendLine(" faixa branca perto do pilar: " + string.Join(" ", ps.Select(q => q.ToString("F3"))));
    var cal = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas"); var cm = cal.GetComponent<MeshFilter>().sharedMesh; sb.AppendLine(" Calcadas usa " + cm.name + " v" + cm.vertexCount + " [" + AssetDatabase.GetAssetPath(cm) + "]");
    return sb.ToString();
  }
}
