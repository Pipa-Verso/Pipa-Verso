using UnityEngine; using UnityEditor; using System.Text;
// T01 (21/10): só LÊ a sala do Prólogo adulto (foto no chão, chão, entrada, vizinhos). Não grava nada.
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var raiz = GameObject.Find("Interiores"); if (raiz == null) { foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>()) if (g.name == "Interiores" && g.scene.IsValid()) { raiz = g; break; } }
  if (raiz == null) return "sem Interiores";
  var sala = raiz.transform.Find("Interior_prologo_adulto"); if (sala == null) return "sem sala";
  sb.AppendLine("sala ativa=" + sala.gameObject.activeSelf + " pos=" + sala.position.ToString("F3") + " rot=" + sala.eulerAngles.ToString("F1"));
  var e = sala.Find("entrada"); if (e) sb.AppendLine("entrada " + e.position.ToString("F3") + " fwd=" + e.forward.ToString("F3"));
  Renderer foto = null;
  foreach (var r in sala.GetComponentsInChildren<Renderer>(true)) if (r.name == "Foto_Equipe") foto = r;
  if (foto == null) return sb + "sem foto";
  var t = foto.transform; var mf = foto.GetComponent<MeshFilter>();
  sb.AppendLine("Foto_Equipe pos=" + t.position.ToString("F4") + " rot=" + t.eulerAngles.ToString("F2") + " escala=" + t.lossyScale.ToString("F4") + " bounds c=" + foto.bounds.center.ToString("F4") + " ext=" + foto.bounds.extents.ToString("F4") + " malha=" + (mf && mf.sharedMesh ? mf.sharedMesh.bounds.ToString("F4") : "-") + " pai=" + t.parent.name);
  sb.AppendLine("eixos: right=" + t.right.ToString("F3") + " up=" + t.up.ToString("F3") + " fwd=" + t.forward.ToString("F3"));
  var c = foto.bounds.center;
  foreach (var r in sala.GetComponentsInChildren<Renderer>(true)) {
    if (r == foto) continue; var b = r.bounds; var d = b.SqrDistance(c);
    if (d < 1.2f * 1.2f) sb.AppendLine($"  viz {r.name} d={Mathf.Sqrt(d):F3} c={b.center.ToString("F3")} ext={b.extents.ToString("F3")} col={(r.GetComponent<Collider>()!=null)}");
  }
  foreach (var col in sala.GetComponentsInChildren<Collider>(true)) { var b = col.bounds; if (b.SqrDistance(c) < 1.2f*1.2f) sb.AppendLine($"  col {col.name} {col.GetType().Name} c={b.center.ToString("F3")} ext={b.extents.ToString("F3")}"); }
  return sb.ToString();
}}
