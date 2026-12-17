using UnityEngine; using UnityEditor; using System.Linq;
// T18 r4 (29/10): só leitura — renderers dentro da Reelo Wear em coordenadas locais da loja
public static class Script { public static string Run() {
  var T=GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloWear").transform; string s="loja pos="+T.position+" rot="+T.eulerAngles+"\n";
  foreach (var r in T.GetComponentsInChildren<Renderer>()) { var b=r.bounds; var mn=T.InverseTransformPoint(b.min); var mx=T.InverseTransformPoint(b.max);
    s+=r.name+" | "+Vector3.Min(mn,mx).ToString("F2")+" .. "+Vector3.Max(mn,mx).ToString("F2")+"\n"; }
  return s; } }
