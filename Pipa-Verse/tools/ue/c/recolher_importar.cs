var r = "";
var c = UnityEngine.Resources.Load<UnityEngine.AnimationClip>("AnimacoesJogadorGenies/recolher");
r += "clip recolher: " + (c != null ? c.length.ToString("0.000") + "s humano=" + c.humanMotion + " loop=" + c.isLooping : "NULO") + "\n";
var g = UnityEngine.Resources.Load<UnityEngine.GameObject>("CarretelManivela/carretel_manivela");
if (g == null) return r + "glb NULO";
var inst = UnityEngine.Object.Instantiate(g);
inst.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
// lado da manivela: vértices fora do eixo (puxador). Centro do puxador = média dos vértices com |x| > 0,05
UnityEngine.Vector3 soma = UnityEngine.Vector3.zero; int n = 0; var b = new UnityEngine.Bounds();
bool first = true;
foreach (var mf in inst.GetComponentsInChildren<UnityEngine.MeshFilter>())
    foreach (var v in mf.sharedMesh.vertices)
    {
        var w = mf.transform.TransformPoint(v);
        if (first) { b = new UnityEngine.Bounds(w, UnityEngine.Vector3.zero); first = false; } else b.Encapsulate(w);
        if (UnityEngine.Mathf.Abs(w.x) > 0.05f) { soma += w; n++; }
    }
r += "bounds " + b.min.ToString("F3") + " " + b.max.ToString("F3") + "\n";
r += "pontas |x|>0,05: n=" + n + " media " + (n > 0 ? (soma / n).ToString("F3") : "-");
UnityEngine.Object.DestroyImmediate(inst);
return r;
