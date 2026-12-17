using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); var cont=new Dictionary<string,int>();
  var chaves=new[]{"muro","mureta","murinho","guarda","parapeito","platibanda","wall","guias","peitoril_","grade","cerca"};
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if(!r.enabled) continue; var p=P(r.transform).ToLower(); if(!chaves.Any(k=>p.Contains(k))) continue; if(p.Contains("vaomureta")||p.Contains("arbusto")) continue;
    var mf=r.GetComponent<MeshFilter>(); if(!mf||!mf.sharedMesh) continue; var mb=mf.sharedMesh.bounds; var s=Vector3.Scale(mb.size, r.transform.lossyScale);
    s=new Vector3(Mathf.Abs(s.x),Mathf.Abs(s.y),Mathf.Abs(s.z)); float esp=Mathf.Min(s.x,s.y,s.z);
    var b=r.bounds; bool col = r.GetComponent<Collider>()!=null || Physics.OverlapBox(b.center, Vector3.Max(b.extents*0.9f, Vector3.one*0.01f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Any(c=>c.transform==r.transform||c.transform.IsChildOf(r.transform.parent));
    string g=string.Join("/",P(r.transform).Split('/').Take(3)) + (col?" [col]":" [SEM col]") + (esp<0.15f?" FINO":"");
    cont[g]=cont.TryGetValue(g,out var q)?q+1:1;
    sb.AppendLine($"{P(r.transform)} | locsz={s.ToString("F2")} esp={esp:F2} world={b.size.ToString("F1")} c={b.center.ToString("F1")} col={(col?"S":"N")} mat={(r.sharedMaterial?r.sharedMaterial.name:"")} v={mf.sharedMesh.vertexCount}");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/levantamento_muros.txt", string.Join("\n",cont.OrderBy(k=>k.Key).Select(k=>k.Value+" "+k.Key))+"\n\n"+sb);
  return "ok";
}
static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
}
