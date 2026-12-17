// caixa dos pontos (passo 0,25) em ARG "x0;x1;z0;z1" cuja 1ª superfície (colisor) está abaixo de 0,1 m e o nome contém NO_v1; e altura da calçada vizinha
using UnityEngine; using System.Globalization;
public static class Script { public static string Run() { Physics.SyncTransforms(); var a = "@ARG@".Split(';'); var ci = CultureInfo.InvariantCulture;
  float x0=float.Parse(a[0],ci),x1=float.Parse(a[1],ci),z0=float.Parse(a[2],ci),z1=float.Parse(a[3],ci); var b = new Bounds(); bool tem=false; float ycal=-9; int n=0;
  for (float x=x0;x<=x1;x+=0.25f) for (float z=z0;z<=z1;z+=0.25f) if (Physics.Raycast(new Vector3(x,5,z),Vector3.down,out var h,10f,~0,QueryTriggerInteraction.Ignore)) {
    if (h.collider.name.Contains("NO_v1")) { var p=new Vector3(x,0,z); if(!tem){b=new Bounds(p,Vector3.zero);tem=true;} else b.Encapsulate(p); n++; }
    else if (h.collider.name.Contains("Calcada")) ycal=Mathf.Max(ycal,h.point.y); }
  return $"buraco n={n} min={b.min:F2} max={b.max:F2} calçada y={ycal:F3}"; } }
