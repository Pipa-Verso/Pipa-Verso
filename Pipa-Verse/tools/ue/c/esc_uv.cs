var mf = UnityEngine.GameObject.Find("EscadasBlender/Escada_1461").GetComponent<UnityEngine.MeshFilter>();
var m = mf.sharedMesh; var uv = m.uv;
float a=1e9f,b=-1e9f; foreach(var u in uv){a=UnityEngine.Mathf.Min(a,u.x);b=UnityEngine.Mathf.Max(b,u.x);}
var outros = new System.Collections.Generic.List<string>();
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("EscadasBlender").transform) { var r=t.GetComponent<UnityEngine.MeshRenderer>(); if(r) outros.Add(t.name+":"+r.sharedMaterial?.name); }
return $"mesh={m.name} verts={m.vertexCount} uv={uv.Length} ux=[{a:F2},{b:F2}] submeshes={m.subMeshCount} | " + string.Join(" ", outros);
