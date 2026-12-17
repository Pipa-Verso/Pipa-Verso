// [20/10/2026] T12 — só leitura: renderers e triângulos de asfalto/calçada na Laje Nova (x -140..130, z 250..380)
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var I=System.Globalization.CultureInfo.InvariantCulture; string D="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T12/";
    var sb=new StringBuilder(); var tri=new StringBuilder(); int n=0, nt=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
      if(!r.enabled||!r.gameObject.activeInHierarchy) continue;
      var b=r.bounds; if(b.max.x<-140||b.min.x>130||b.max.z<250||b.min.z>380) continue;
      var mats=string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"null"));
      sb.Append(P(r.transform).Replace("\t"," ")).Append('\t').Append(string.Format(I,"{0:F2}\t{1:F2}\t{2:F2}\t{3:F2}\t{4:F2}\t{5:F2}",b.min.x,b.min.y,b.min.z,b.max.x,b.max.y,b.max.z)).Append('\t').Append(mats).Append('\t').Append(r.GetComponent<Collider>()?1:0).Append('\n'); n++;
      bool rua = mats.Contains("Rua_")||mats.ToLower().Contains("asfalt")||mats.ToLower().Contains("calcada");
      var mf=r.GetComponent<MeshFilter>(); if(!rua||!mf||!mf.sharedMesh||!mf.sharedMesh.isReadable) continue;
      var m=mf.sharedMesh; var V=m.vertices; var M=r.transform.localToWorldMatrix;
      for(int s=0;s<m.subMeshCount&&s<r.sharedMaterials.Length;s++){ var mn=r.sharedMaterials[s]?r.sharedMaterials[s].name:"null"; var T=m.GetTriangles(s);
        for(int i=0;i<T.Length;i+=3){ var a=M.MultiplyPoint3x4(V[T[i]]); var b2=M.MultiplyPoint3x4(V[T[i+1]]); var c=M.MultiplyPoint3x4(V[T[i+2]]);
          var cc=(a+b2+c)/3; if(cc.x<-140||cc.x>130||cc.z<250||cc.z>380) continue;
          tri.Append(mn).Append('\t').Append(string.Format(I,"{0:F2}\t{1:F2}\t{2:F2}\t{3:F2}\t{4:F2}\t{5:F2}\t{6:F2}\t{7:F2}\t{8:F2}",a.x,a.y,a.z,b2.x,b2.y,b2.z,c.x,c.y,c.z)).Append('\t').Append(r.name).Append('\n'); nt++; } }
    }
    System.IO.File.WriteAllText(D+"cena_renderers.tsv",sb.ToString()); System.IO.File.WriteAllText(D+"cena_tris.tsv",tri.ToString());
    return "renderers "+n+" tris "+nt;
  }
}
