var m = UnityEngine.GameObject.Find("ChaoIrregular/grama_obj2_85fddd/grama_obj2_85fddd_200_600").GetComponent<UnityEngine.MeshFilter>().sharedMesh;
var v = m.vertices; var t = m.triangles; int cima = 0, baixo = 0, deg = 0; float zmin=999,zmax=-999;
for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i+1]]; var c = v[t[i+2]]; float zc = (a.z+b.z+c.z)/3; if (zc < 109.3f || zc > 111.2f || System.Math.Abs(a.x) > 20) continue;
  var n = UnityEngine.Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-10) deg++; else if (n.y > 0) cima++; else baixo++; zmin = System.Math.Min(zmin, zc); zmax = System.Math.Max(zmax, zc); }
int cima2=0, baixo2=0; for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i+1]]; var c = v[t[i+2]]; var n = UnityEngine.Vector3.Cross(b - a, c - a); if (n.y > 0) cima2++; else baixo2++; }
return "faixa: cima=" + cima + " baixo=" + baixo + " degen=" + deg + " z " + zmin + ".." + zmax + " | total cima=" + cima2 + " baixo=" + baixo2;
