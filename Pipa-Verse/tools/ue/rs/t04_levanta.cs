using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); var cont=new Dictionary<string,int>();
  foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if(!mr.enabled) continue; var b=mr.bounds; float h=b.size.y, mn=Mathf.Min(b.size.x,b.size.z), mx=Mathf.Max(b.size.x,b.size.z);
    if (h<0.3f||h>4f||mn>0.16f||mx<1.5f) continue;
    var n=mr.name.ToLower(); 
    var col = mr.GetComponentInParent<Collider>()!=null || Physics.OverlapBox(b.center, Vector3.Max(b.extents-Vector3.one*0.02f, Vector3.one*0.01f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Length>0;
    var mf=mr.GetComponent<MeshFilter>(); int vc = mf&&mf.sharedMesh?mf.sharedMesh.vertexCount:0;
    var p=P(mr.transform); var grupo=string.Join("/",p.Split('/').Take(3));
    sb.AppendLine($"{p} | sz={b.size.ToString("F2")} c={b.center.ToString("F1")} col={(col?"S":"N")} v={vc} mat={(mr.sharedMaterial?mr.sharedMaterial.name:"")}");
    cont[grupo+(col?" [col]":" [SEM col]")]=cont.TryGetValue(grupo+(col?" [col]":" [SEM col]"),out var q)?q+1:1;
  }
  var res=string.Join("\n",cont.OrderByDescending(k=>k.Value).Select(k=>k.Value+" "+k.Key));
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/levantamento_finos.txt", res+"\n\n"+sb.ToString());
  return "ok";
}
static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
}
