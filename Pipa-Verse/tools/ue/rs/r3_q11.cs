using UnityEngine; using System.Linq; using System.Text;
public static class Script { static string Hit(Vector3 o, Vector3 d, float L){ var h=Physics.RaycastAll(o,d,L).OrderBy(x=>x.distance).FirstOrDefault(); return h.collider? h.collider.name+"@"+h.distance.ToString("F2"):"livre"; }
 public static string Run(){ var sb=new StringBuilder();
  // G64: portas visíveis? raio de fora até a porta
  foreach(var (n,o,d) in new[]{("porta12",new Vector3(1.14f,7f,-16f),Vector3.back),("porta10",new Vector3(-2f,7f,-28.1f),Vector3.right),("porta05_G49",new Vector3(-34.2f,7f,-37f),Vector3.back)}) sb.AppendLine(n+": "+Hit(o,d,6f));
  // G49 porta 06: faces candidatas do corpo fc7446 (x -38.74..-32.85, y 9..11.8, z -53.23..-46.34)
  var cands=new (string,Vector3,Vector3)[]{("face -z",new Vector3(-35.8f,0,-53.23f),Vector3.back),("face -x",new Vector3(-38.74f,0,-49.8f),Vector3.left),("face +x",new Vector3(-32.85f,0,-49.8f),Vector3.right)};
  foreach(var (n,p,nr) in cands){ for(float off=-2f;off<=2f;off+=1f){ var u=Vector3.Cross(Vector3.up,nr); var q=p+u*off; var fora=q+nr*0.6f;
      var chao=Physics.RaycastAll(fora+Vector3.up*11.0f,Vector3.down,4f).OrderBy(x=>x.distance).FirstOrDefault(); float y=chao.collider?chao.point.y:-99;
      var bloq=Physics.OverlapBox(q+nr*0.5f+Vector3.up*10.1f,new Vector3(0.6f,1.05f,0.4f),Quaternion.LookRotation(nr)).Select(c=>c.name).Distinct().ToArray();
      sb.AppendLine($"{n} off {off}: chão fora y={y:F2} ({(chao.collider?chao.collider.name:"-")}) bloqueio={string.Join(",",bloq)}"); } }
  return sb.ToString(); } }
