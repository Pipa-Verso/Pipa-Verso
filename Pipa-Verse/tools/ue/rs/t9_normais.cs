using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  public static string Run(){
    var sb=new StringBuilder();
    foreach(var nome in new[]{"SM_Rampa_ReeloMecanica","SM_Facade_ReeloMecanica"}){
    var t=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/"+nome).transform;
    var m=t.GetComponent<MeshFilter>().sharedMesh; var M=t.localToWorldMatrix; var v=m.vertices; var nv=m.normals;
    sb.AppendLine(nome+" escala="+t.lossyScale+" det="+M.determinant);
    for(int s=0;s<m.subMeshCount;s++){ var tri=m.GetTriangles(s); int cima=0,baixo=0,vn=0;
      for(int i=0;i<tri.Length;i+=3){ Vector3 a=M.MultiplyPoint3x4(v[tri[i]]),b=M.MultiplyPoint3x4(v[tri[i+1]]),c=M.MultiplyPoint3x4(v[tri[i+2]]);
        var n=Vector3.Cross(b-a,c-a); if(n.magnitude<1e-6f) continue; n.Normalize();
        if(n.y>0.5f) cima++; if(n.y<-0.5f) baixo++;
        var vnn=M.MultiplyVector(nv[tri[i]]).normalized; if(Vector3.Dot(vnn,n)<0) vn++; }
      sb.AppendLine($" sub{s}: tris cima(enrolamento Unity)={cima} baixo={baixo}; normal do vértice contra enrolamento={vn}");
    }}
    var hit=Physics.RaycastAll(new Vector3(-8.5f,5,58.4f),Vector3.down,10); sb.AppendLine("ray: "+string.Join(";",hit.Select(h=>h.collider.name+" "+h.point.y.ToString("F3"))));
    hit=Physics.RaycastAll(new Vector3(-8.5f,-1,58.4f),Vector3.up,10); sb.AppendLine("ray de baixo: "+string.Join(";",hit.Select(h=>h.collider.name+" "+h.point.y.ToString("F3"))));
    return sb.ToString();
  }
}
