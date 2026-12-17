using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var s = "";
  foreach (var nome in new[]{"ReeloCityBairros/Bairro_Parque/Calcada_externa","ReeloCityBairros/Bairro_Arena/Calcada_externa.001"}) {
  var go = GameObject.Find(nome); if (!go) { s += "sem " + nome + " | "; continue; }
  var mc = go.GetComponent<MeshCollider>(); var m = mc.sharedMesh; var tr = go.transform;
  var v = m.vertices; var t = m.triangles; int up=0, dn=0, lat=0;
  var ys = new SortedDictionary<float,int>();
  for (int i=0;i<t.Length;i+=3){ var a=tr.TransformPoint(v[t[i]]); var b=tr.TransformPoint(v[t[i+1]]); var c=tr.TransformPoint(v[t[i+2]]); var n=Vector3.Cross(b-a,c-a).normalized; if(n.y>0.7f)up++; else if(n.y<-0.7f)dn++; else lat++; }
  foreach (var p in v) { var y = Mathf.Round(tr.TransformPoint(p).y*100)/100f; ys.TryGetValue(y, out var q); ys[y]=q+1; }
  s += $"{nome} v={v.Length} tris={t.Length/3} up={up} down={dn} lat={lat} b={mc.bounds.center}/{mc.bounds.size} conv={mc.convex} readable={m.isReadable} ys={string.Join(",", ys.Take(12).Select(kv=>kv.Key+":"+kv.Value))} filhos={tr.childCount} rot={tr.rotation.eulerAngles} esc={tr.lossyScale} | ";
  }
  return s;
}}
