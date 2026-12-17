var pos = new UnityEngine.Vector3(0, 1.5f, 95); var alvo = new UnityEngine.Vector3(0, 0, 105);
var rs = UnityEngine.GameObject.Find("ChaoIrregular/grama_obj2_85fddd").GetComponentsInChildren<UnityEngine.MeshRenderer>();
var orig = rs[0].sharedMaterial; var lit = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); lit.color = new UnityEngine.Color(0.3f, 0.5f, 0.2f);
foreach (var r in rs) r.sharedMaterial = lit; Foto("W_lit", pos, alvo, 640, 400);
foreach (var r in rs) r.sharedMaterial = orig; UnityEngine.Object.DestroyImmediate(lit);
return "ok";
