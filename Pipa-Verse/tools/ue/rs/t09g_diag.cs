using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var campo=GameObject.Find("ReeloCityBairros/Bairro_Praca/Campao_grama_terra"); var col=campo.GetComponent<MeshCollider>(); var b=campo.GetComponent<Renderer>().bounds;
  var cnt=new Dictionary<string,int>(); var rnd=new System.Random(1);
  for(int i=0;i<4000;i++){ float x=b.min.x+(float)rnd.NextDouble()*b.size.x, z=b.min.z+(float)rnd.NextDouble()*b.size.z;
    if(!Physics.Raycast(new Vector3(x,b.max.y+3f,z),Vector3.down,out var h,10f,~0,QueryTriggerInteraction.Ignore)){continue;}
    string k=h.collider==col?"CAMPAO":h.collider.name+" ("+h.collider.GetType().Name+", y="+h.point.y.ToString("F2")+")"; k=System.Text.RegularExpressions.Regex.Replace(k,@"y=\S+","y~"+Mathf.Round(h.point.y*10)/10); cnt[k]=cnt.TryGetValue(k,out var c)?c+1:1; }
  return string.Join("\n",cnt.OrderByDescending(x=>x.Value).Take(15).Select(x=>x.Value+" "+x.Key)); } }
