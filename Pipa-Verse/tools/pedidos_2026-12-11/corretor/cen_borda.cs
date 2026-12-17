// arestas de borda do piso (sub0) de um objeto dentro da caixa ARG2
using UnityEngine; using System.Linq; using System.Globalization; using System.Collections.Generic;
public static class Script { public static string Run() { var a="@ARG@".Split('|'); var g=GameObject.Find(a[0]); var bx=a[1].Split(';').Select(x=>float.Parse(x,CultureInfo.InvariantCulture)).ToArray(); var m=g.GetComponent<MeshFilter>().sharedMesh; var W=g.transform.localToWorldMatrix; var v=m.vertices; var t=m.GetTriangles(0);
  string K(Vector3 p)=>p.x.ToString("F2",CultureInfo.InvariantCulture)+";"+p.z.ToString("F2",CultureInfo.InvariantCulture); var c=new Dictionary<string,int>();
  for(int i=0;i<t.Length;i+=3) for(int e=0;e<3;e++){ var A=W.MultiplyPoint3x4(v[t[i+e]]); var B=W.MultiplyPoint3x4(v[t[i+(e+1)%3]]); string ka=K(A),kb=K(B); string k=string.CompareOrdinal(ka,kb)<0?ka+"→"+kb:kb+"→"+ka; c[k]=c.TryGetValue(k,out int q)?q+1:1; }
  var l=c.Where(kv=>kv.Value==1).Select(kv=>kv.Key).Where(k=>{ var p=k.Split((char)8594)[0].Split((char)59).Select(x=>float.Parse(x,CultureInfo.InvariantCulture)).ToArray(); return p[0]>=bx[0]&&p[0]<=bx[1]&&p[1]>=bx[2]&&p[1]<=bx[3]; }).OrderBy(k=>k);
  return string.Join(" ", l); } }
