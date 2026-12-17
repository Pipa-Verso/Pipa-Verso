// [20/10/2026] R2 — SÓ LEITURA: caixa da Vila, objetos *Pedras* da Vila_Rua, portões da Vila.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    var sb=new StringBuilder(); var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila");
    var rs=vila.GetComponentsInChildren<Renderer>(); var b=rs[0].bounds; foreach(var r in rs) b.Encapsulate(r.bounds); sb.AppendLine("Bairro_Vila bounds "+b.min.ToString("F1")+".."+b.max.ToString("F1"));
    foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      var n=t.name; var p=P(t);
      if(n.Contains("_bairros_novos")||(t.parent&&t.parent.name.Contains("_bairros_novos"))) { var r=t.GetComponent<Renderer>(); var c=t.GetComponent<Collider>(); sb.AppendLine("BAIRRO "+p+" "+(c?c.bounds.min.ToString("F1")+".."+c.bounds.max.ToString("F1"):(r?r.bounds.min+".."+r.bounds.max:t.position.ToString()))); }
      if(n.Contains("Pedras")&&!n.StartsWith("Casa_")){ var r=t.GetComponent<Renderer>(); var mf=t.GetComponent<MeshFilter>(); sb.AppendLine("PEDRAS "+p+" act="+t.gameObject.activeInHierarchy+(r?" b="+r.bounds.min.ToString("F1")+".."+r.bounds.max.ToString("F1"):"")+(mf&&mf.sharedMesh?" mesh="+mf.sharedMesh.name+" v"+mf.sharedMesh.vertexCount:"")); }
      if(p.Contains("Bairro_Vila")&&(n.Contains("Portao_Ondulado")||n.Contains("Garagem")||n.Contains("Portao_0")||n.Contains("Portao_1")||n.Contains("Collider_Portao"))&&t.gameObject.activeInHierarchy){ var r=t.GetComponent<Renderer>(); sb.AppendLine("PORTAO "+p+(r?" b="+r.bounds.min.ToString("F2")+".."+r.bounds.max.ToString("F2"):" pos="+t.position.ToString("F2"))); }
    }
    return sb.ToString(); } }
