var mf = UnityEngine.GameObject.Find("ChaoIrregular/grama_obj2_85fddd/grama_obj2_85fddd_200_600").GetComponent<UnityEngine.MeshFilter>();
var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles;
int perto = 0; foreach (var p in v) if (p.z > 109 && p.z < 111.5f) perto++;
int tris = 0; for (int i = 0; i < t.Length; i += 3) { float z = (v[t[i]].z + v[t[i+1]].z + v[t[i+2]].z) / 3f; if (z > 109 && z < 111.5f) tris++; }
return "asset=" + UnityEditor.AssetDatabase.GetAssetPath(m) + " verts=" + v.Length + " tris=" + t.Length/3 + " vertsZ109-111=" + perto + " trisZ=" + tris + " esperado cel=" + (200*129);
