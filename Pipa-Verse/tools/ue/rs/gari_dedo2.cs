using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var av = g.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var a = av.AnimatorVisivel; var s = "";
  var i0 = a.GetBoneTransform(HumanBodyBones.RightIndexProximal); var i1 = a.GetBoneTransform(HumanBodyBones.RightIndexIntermediate);
  s += $"IndexProx={i0.name} Inter={i1.name} seg={(i1.position-i0.position).magnitude*1000:F1}mm | ";
  var smr = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.sharedMesh.vertexCount == 3718);
  var m = new Mesh(); smr.BakeMesh(m, false); var vs = m.vertices; var bw = smr.sharedMesh.boneWeights; var ob = smr.bones; var tr = smr.transform.localToWorldMatrix; s += "rootBone=" + (smr.rootBone? smr.rootBone.name:"-") + " smrT=" + smr.transform.name + " ";
  var ds = new List<float>(); var dsBone = new List<float>(); Transform bb = null;
  for (int i = 0; i < vs.Length; i++) { var w = bw[i]; var n = ob[w.boneIndex0].name; if (n != "RightHandIndex1Bind" && n != "RightHandIndex1") continue; bb = ob[w.boneIndex0];
    var p = tr.MultiplyPoint3x4(vs[i]); var sg = i1.position - i0.position; float u = Mathf.Clamp01(Vector3.Dot(p - i0.position, sg) / sg.sqrMagnitude); ds.Add((p - (i0.position + sg * u)).magnitude); dsBone.Add((p - bb.position).magnitude); }
  ds.Sort(); dsBone.Sort();
  s += $"n={ds.Count} mediana={ds[ds.Count/2]*1000:F1}mm min={ds[0]*1000:F1} | osso skin {bb?.name} pos-dif-prox={(bb.position-i0.position).magnitude*1000:F1}mm mediana até skin bone={dsBone[dsBone.Count/2]*1000:F1} | smr esc {smr.transform.lossyScale}";
  return s; } }
