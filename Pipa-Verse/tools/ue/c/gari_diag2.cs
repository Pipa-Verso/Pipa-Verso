UnityEngine.Transform gari = null;
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("Moradores").transform) if (t.name.Contains("Gari")) gari = t;
var vp = gari.GetComponent<PipaVerse.VarredorPraca>();
var b = UnityEngine.GameObject.Find("obj_vassoura");
string s = "";
foreach (var r in gari.GetComponentsInChildren<UnityEngine.Renderer>()) s += r.name + (r.enabled ? "+" : "-") + " ";
var an = gari.GetComponentInChildren<UnityEngine.Animator>();
string ossos = "";
foreach (var h in new[]{UnityEngine.HumanBodyBones.Hips, UnityEngine.HumanBodyBones.Spine, UnityEngine.HumanBodyBones.Head, UnityEngine.HumanBodyBones.LeftHand, UnityEngine.HumanBodyBones.RightHand, UnityEngine.HumanBodyBones.LeftFoot, UnityEngine.HumanBodyBones.RightFoot})
 { var o = an.GetBoneTransform(h); ossos += h + "=" + (o ? gari.InverseTransformPoint(o.position).ToString("F2") : "-") + " "; }
return $"vp={(vp!=null && vp.enabled)} vassoura={(b? b.transform.position.ToString("F2")+" ativa="+b.activeInHierarchy : "nao")} | {ossos} | {s}";
