using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var av = g.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var a = av.AnimatorVisivel; var s = "";
  var smr = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.sharedMesh.vertexCount == 3718);
  var mesh = smr.sharedMesh; var bp = mesh.bindposes; var ob = smr.bones; var bw = mesh.boneWeights; var v0 = mesh.vertices;
  var m1 = new Mesh(); smr.BakeMesh(m1, true); var vb = m1.vertices; var T = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
  var i0 = a.GetBoneTransform(HumanBodyBones.RightIndexProximal).position; float best = 9; int bi = -1;
  for (int i = 0; i < v0.Length; i++) { var w = bw[i]; Vector3 p = Vector3.zero;
    void A(int b, float ww) { if (ww <= 0) return; p += (ob[b].localToWorldMatrix * bp[b]).MultiplyPoint3x4(v0[i]) * ww; }
    A(w.boneIndex0, w.weight0); A(w.boneIndex1, w.weight1); A(w.boneIndex2, w.weight2); A(w.boneIndex3, w.weight3);
    float d = (p - i0).magnitude; if (d < best) { best = d; bi = i; } }
  var ww0 = bw[bi]; var manual = Vector3.zero; void B(int b, float ww) { if (ww > 0) manual += (ob[b].localToWorldMatrix * bp[b]).MultiplyPoint3x4(v0[bi]) * ww; }
  B(ww0.boneIndex0, ww0.weight0); B(ww0.boneIndex1, ww0.weight1); B(ww0.boneIndex2, ww0.weight2); B(ww0.boneIndex3, ww0.weight3);
  s += $"vértice mais perto do Index1 (skin manual): {best*1000:F1}mm osso {ob[ww0.boneIndex0].name} | assado-T dif manual={(T.MultiplyPoint3x4(vb[bi]) - manual).magnitude*1000:F1}mm | assado-l2w dif={(smr.transform.localToWorldMatrix.MultiplyPoint3x4(vb[bi]) - manual).magnitude*1000:F1}mm";
  var m2 = new Mesh(); smr.BakeMesh(m2, false); s += $" | assadoSemEsc-l2w dif={(smr.transform.localToWorldMatrix.MultiplyPoint3x4(m2.vertices[bi]) - manual).magnitude*1000:F1}mm blendshapes={mesh.blendShapeCount}";
  return s; } }
