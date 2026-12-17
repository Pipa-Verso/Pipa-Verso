using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run(){
    var sb=new StringBuilder(); var vila=GameObject.Find("ReeloCityBairros/Bairro_Vila");
    var B=new Bounds(); bool f=true; foreach(var r in vila.GetComponentsInChildren<Renderer>()){ if(f){B=r.bounds;f=false;} else B.Encapsulate(r.bounds);} sb.AppendLine("Vila bounds "+B.min.ToString("F0")+".."+B.max.ToString("F0"));
    float st=0.5f; int nx=(int)((B.size.x)/st), nz=(int)(B.size.z/st);
    var h=new float[nx,nz]; var nm=new string[nx,nz];
    for(int i=0;i<nx;i++)for(int k=0;k<nz;k++){ var p=new Vector3(B.min.x+i*st,30,B.min.z+k*st);
      if(Physics.Raycast(p,Vector3.down,out var hit,40)){h[i,k]=hit.point.y; nm[i,k]=hit.collider.name;} else h[i,k]=float.NaN; }
    // célula de calçada (Calcadas) com vizinho de Calcadas/terreno caminhável com desnível 0,3..3 m
    var cont=new Dictionary<string,int>(); var ex=new List<string>();
    for(int i=1;i<nx-1;i++)for(int k=1;k<nz-1;k++){ if(nm[i,k]==null||!(nm[i,k].Contains("Calcad")||nm[i,k].Contains("Passeio")||nm[i,k].Contains("Preench"))) continue;
      foreach(var d in new[]{(1,0),(0,1)}){ int a=i+d.Item1,b=k+d.Item2; if(nm[a,b]==null) continue; float dy=Mathf.Abs(h[a,b]-h[i,k]);
        if(dy>0.3f&&dy<4f){ string key=nm[i,k]+"|"+nm[a,b]; cont[key]=cont.TryGetValue(key,out var c)?c+1:1; if(ex.Count<80) ex.Add($"({B.min.x+i*st:F1},{B.min.z+k*st:F1}) {nm[i,k]} {h[i,k]:F2} -> {nm[a,b]} {h[a,b]:F2}"); } } }
    foreach(var kv in cont.OrderByDescending(x=>x.Value)) sb.AppendLine(kv.Value+" "+kv.Key);
    sb.AppendLine(string.Join("\n",ex));
    return sb.ToString();
  }
}
