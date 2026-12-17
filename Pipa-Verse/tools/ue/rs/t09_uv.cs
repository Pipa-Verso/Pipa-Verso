// T09 (21/10): só leitura — metros por unidade de UV no Campao e nos canteiros; quem usa Grama_canteiro/Campao_grama_terra
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string Med(Transform t) {
    var m = t.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var U = m.uv; var T = m.triangles; var M = t.localToWorldMatrix;
    var lu = new List<float>(); var lv = new List<float>(); float umin=9,umax=-9,vmin=9,vmax=-9;
    foreach (var uv in U){umin=Mathf.Min(umin,uv.x);umax=Mathf.Max(umax,uv.x);vmin=Mathf.Min(vmin,uv.y);vmax=Mathf.Max(vmax,uv.y);}
    for (int i = 0; i < T.Length; i += 3) {
      Vector3 p0=M.MultiplyPoint3x4(V[T[i]]),p1=M.MultiplyPoint3x4(V[T[i+1]]),p2=M.MultiplyPoint3x4(V[T[i+2]]);
      Vector2 a=U[T[i]],b=U[T[i+1]],c=U[T[i+2]]; Vector3 e1=p1-p0,e2=p2-p0; Vector2 d1=b-a,d2=c-a; float det=d1.x*d2.y-d2.x*d1.y; if (Mathf.Abs(det)<1e-9f) continue;
      var dPdu=(e1*d2.y-e2*d1.y)/det; var dPdv=(e2*d1.x-e1*d2.x)/det; lu.Add(dPdu.magnitude); lv.Add(dPdv.magnitude); }
    lu.Sort(); lv.Sort(); System.Func<List<float>,float,float> q=(l,f)=>l.Count==0?-1:l[(int)(f*(l.Count-1))];
    return $"tris={T.Length/3} uv=[{umin:F2}..{umax:F2}]x[{vmin:F2}..{vmax:F2}] m/U p10={q(lu,.1f):F1} p50={q(lu,.5f):F1} p90={q(lu,.9f):F1} | m/V p10={q(lv,.1f):F1} p50={q(lv,.5f):F1} p90={q(lv,.9f):F1}";
  }
  public static string Run() {
    var sb = new StringBuilder();
    var cam = GameObject.Find("ReeloCityBairros/Bairro_Praca/Campao_grama_terra").transform; sb.AppendLine("Campao: " + Med(cam));
    var mc = cam.GetComponent<Collider>(); sb.AppendLine("colisor campao: " + (mc ? mc.GetType().Name : "NENHUM"));
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!r.sharedMaterials.Any(m => m && (m.name == "Grama_canteiro" || m.name == "Campao_grama_terra"))) continue;
      var mf = r.GetComponent<MeshFilter>();
      sb.AppendLine($"{AnimationUtility.CalculateTransformPath(r.transform, null)} mats=[{string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))}] " + (mf && mf.sharedMesh && mf.sharedMesh.subMeshCount==1 && r.name.StartsWith("Canteiro_00") ? Med(r.transform) : ""));
    }
    return sb.ToString();
  }
}
