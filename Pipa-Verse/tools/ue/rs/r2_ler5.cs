// [20/10/2026] R2 — SÓ LEITURA: hierarquia e props do "Dono da oficina (ao telefone)" (procura da peça preta)
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    var sb=new StringBuilder(); var go=GameObject.Find("Moradores/Dono da oficina (ao telefone)"); if(!go) return "sem npc";
    sb.AppendLine("pos="+go.transform.position.ToString("F2")+" comps="+string.Join(",",go.GetComponents<Component>().Select(c=>c.GetType().Name)));
    foreach(var r in go.GetComponentsInChildren<Renderer>(true)){ var mf=r.GetComponent<MeshFilter>(); var sm=r as SkinnedMeshRenderer;
      sb.AppendLine($"{P(r.transform)} act={r.gameObject.activeInHierarchy} b={r.bounds.min.ToString("F2")}..{r.bounds.max.ToString("F2")} mesh={(mf&&mf.sharedMesh?mf.sharedMesh.name:(sm&&sm.sharedMesh?sm.sharedMesh.name:"-"))} mats={string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"null"))}"); }
    foreach(var t in go.GetComponentsInChildren<Transform>(true)) if(t.name.ToLower().Contains("cel")||t.name.ToLower().Contains("phone")||t.name.ToLower().Contains("prop")||t.name.ToLower().Contains("objeto")) sb.AppendLine("T "+P(t)+" "+t.position.ToString("F2"));
    return sb.ToString(); } }
