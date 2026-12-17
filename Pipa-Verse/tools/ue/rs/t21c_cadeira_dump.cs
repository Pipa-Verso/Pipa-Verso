using UnityEngine; using System.Linq; using System.Text;
// T21 (29/10): só leitura — onde está a cadeira do corte, para onde ela olha (encosto) e o ponto "cena"
public static class Script { public static string Run() { var s=new StringBuilder();
  var sala=Resources.FindObjectsOfTypeAll<Transform>().Where(t=>t.name=="cena" && t.gameObject.scene.IsValid() && (t.position-new Vector3(38.95f,0f,52.45f)).magnitude<1f).Select(t=>t.parent).FirstOrDefault();
  foreach (var t in Resources.FindObjectsOfTypeAll<Transform>().Where(t=>t.name=="T22_Cadeira_Modelo"||t.name=="cadeira_barbeiro")) { var q=t; string p2=q.name; while(q.parent){q=q.parent;p2=q.name+"/"+p2;} s.AppendLine("ACHEI "+p2+" "+t.position.ToString("F2")); }
  if(!sala) return "sem sala"; var c=sala.Find("cena"); s.AppendLine("sala "+sala.position+" ativa="+sala.gameObject.activeInHierarchy+" cena "+(c? c.position+" frente "+c.forward:"-"));
  foreach (Transform ch in sala) { var rs=ch.GetComponentsInChildren<Renderer>(true); var cs=ch.GetComponentsInChildren<Collider>(true); if(rs.Length==0&&cs.Length==0) continue;
    var b=rs.Length>0?rs[0].bounds:cs[0].bounds; foreach(var r in rs) b.Encapsulate(r.bounds); foreach(var k in cs) b.Encapsulate(k.bounds);
    s.AppendLine($"{ch.name} pos={ch.position:F2} rot={ch.eulerAngles:F0} static={ch.gameObject.isStatic} rend={rs.Length} col={cs.Length} b={b.min:F2}..{b.max:F2}"); }
  var cad=sala.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="T22_Cadeira_Modelo");
  if(cad){ float zEnc=0,nE=0,zAss=0,nA=0; foreach(var mf in cad.GetComponentsInChildren<MeshFilter>(true)){ if(!mf.sharedMesh||!mf.sharedMesh.isReadable) continue; foreach(var v in mf.sharedMesh.vertices){ var w=mf.transform.TransformPoint(v); if(w.y>0.95f){zEnc+=w.z;nE++;} else if(w.y>0.45f&&w.y<0.6f){zAss+=w.z;nA++;} } }
    s.AppendLine($"T22_Cadeira_Modelo pai={cad.parent.name} pos={cad.position:F2} rot={cad.eulerAngles:F0}; z médio do encosto (y>0,95)={(nE>0?zEnc/nE:0):F3} ({nE}), z médio do assento (0,45–0,6)={(nA>0?zAss/nA:0):F3} ({nA})"); }
  return s.ToString(); } }
