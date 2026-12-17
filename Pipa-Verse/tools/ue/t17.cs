var m = UnityEngine.GameObject.Find("ChaoIrregular/grama_obj2_85fddd/grama_obj2_85fddd_200_600").GetComponent<UnityEngine.MeshFilter>().sharedMesh;
var v = m.vertices; var n = m.normals;
var sb = new System.Text.StringBuilder();
float ymin = 9, ymax = -9, nmin = 9; UnityEngine.Vector3 pmin = default;
for (int i = 0; i < v.Length; i++) if (v[i].z > 108 && v[i].z < 113 && System.Math.Abs(v[i].x) < 30) { ymin = System.Math.Min(ymin, v[i].y); ymax = System.Math.Max(ymax, v[i].y); if (n[i].y < nmin) { nmin = n[i].y; pmin = v[i]; } }
sb.AppendLine("y " + ymin + ".." + ymax + " normal.y min " + nmin + " em " + pmin);
// linhas por z: y médio
for (float z = 108.9f; z < 112f; z += 0.35f) { float s = 0; int c = 0; for (int i = 0; i < v.Length; i++) if (System.Math.Abs(v[i].z - z) < 0.1f && System.Math.Abs(v[i].x) < 30) { s += v[i].y; c++; } sb.Append(z.ToString("F2") + ":" + (c>0 ? (s/c*100).ToString("F2") : "-") + " "); }
return sb.ToString();
