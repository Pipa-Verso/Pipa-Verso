// [20/10/2026] R2 — SÓ LEITURA: linha da guia ao longo da rua da Vila (onde o raio passa de calçada 0,16 a asfalto), x -100..60
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  public static string Run(){
    if (EditorApplication.isPlaying) return "ERRO: em Play"; Physics.SyncTransforms(); var sb=new StringBuilder();
    for(float x=-100;x<=60;x+=2){ float zb=float.NaN; string ant="";
      for(float z=55f; z<=61f; z+=0.01f){ var h=Physics.RaycastAll(new Vector3(x,3,z),Vector3.down,5).Where(q=>q.point.y<0.5f).OrderByDescending(q=>q.point.y).FirstOrDefault();
        string n=h.collider?h.collider.name:"nada"; if(n=="Asfalto"||n.StartsWith("Asfalto")){ zb=z; ant=n; break; } }
      var h2=Physics.RaycastAll(new Vector3(x,3,zb-0.6f),Vector3.down,5).Where(q=>q.point.y<0.5f).OrderByDescending(q=>q.point.y).FirstOrDefault();
      sb.AppendLine($"x={x} borda_asf_z={zb:F2} atras={(h2.collider?h2.collider.name+"@"+h2.point.y.ToString("F3"):"nada")}");
    }
    return sb.ToString();
  }
}
