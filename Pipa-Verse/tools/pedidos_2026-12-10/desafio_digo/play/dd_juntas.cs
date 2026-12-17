// 10/12/2026: juntas do Digo empinando (lei da biomecânica): joelho 0..140 (só para trás), cotovelo 0..145, tornozelo (dorsi ≤20, plantar ≤35,
// relativo à pose de ligação), punho ≤80. Mede no corpo visível (Digo_visual_novo), no quadro atual.
using UnityEngine; using System.Text; using PipaVerse;
public static class Script {
  static float Ang(Vector3 a, Vector3 b) => Vector3.Angle(a, b);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var d = GameObject.Find("Digo"); if (d == null) return "sem Digo";
    var vis = d.GetComponent<PipaVerse.Avatares.DigoNovoVisual>(); if (vis == null || vis.Visual == null) return "sem visual";
    var an = vis.Visual.GetComponent<Animator>(); var sb = new StringBuilder();
    Transform B(HumanBodyBones h) => an.GetBoneTransform(h);
    var emp = d.GetComponent<EmpinarComoJogador>();
    var pd = d.GetComponent<Personagem>();
    sb.Append($"npc={vis.AnimandoComoNpc} clipe={pd?.Animacao} pose={(emp ? emp.PoseClipe : "-")} ");
    // pose de ligação (neutro do esqueleto): posições dos ossos pelas bindposes da pele
    foreach (var smr in vis.Visual.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      var bs = smr.bones; var bp = smr.sharedMesh != null ? smr.sharedMesh.bindposes : null; if (bp == null) continue;
      int Ix(Transform t) { for (int i = 0; i < bs.Length; i++) if (bs[i] == t) return i; return -1; }
      var ll = B(HumanBodyBones.RightLowerLeg); var ft = B(HumanBodyBones.RightFoot); var tz = B(HumanBodyBones.RightToes);
      int a = Ix(ll), b = Ix(ft), c = Ix(tz); if (a < 0 || b < 0 || c < 0) continue;
      Vector3 P(int i) => (Vector3)bp[i].inverse.GetColumn(3);
      sb.Append($"[neutro canela×pé {Vector3.Angle(P(b) - P(a), P(c) - P(b)):0}°] "); break;
    }
    var hips = B(HumanBodyBones.Hips); var fwd = d.transform.forward;
    foreach (var lado in new[] { "E", "D" }) {
      bool e = lado == "E";
      var coxa = B(e ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg); var jo = B(e ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
      var pe = B(e ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var dedo = B(e ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
      var ombro = B(e ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); var cot = B(e ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
      var mao = B(e ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
      var thigh = jo.position - coxa.position; var shin = pe.position - jo.position;
      float joelho = Ang(thigh, shin);
      // para trás: o joelho fica à frente da linha quadril→tornozelo
      var lin = pe.position - coxa.position; var meio = coxa.position + Vector3.Project(jo.position - coxa.position, lin);
      float frente = Vector3.Dot(jo.position - meio, fwd);
      float cotovelo = Ang(cot.position - ombro.position, mao.position - cot.position);
      float tornoz = dedo != null ? Ang(shin, dedo.position - pe.position) : -1f;
      var fil = mao.childCount > 0 ? mao.GetChild(0) : null;
      float punho = -1f; var med = B(e ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal); if (med == null) foreach (var c in mao.GetComponentsInChildren<Transform>()) if (c.name.Contains("Middle")) { med = c; break; } if (med != null) punho = Ang(mao.position - cot.position, med.position - mao.position);
      sb.Append($"| {lado}: joelho {joelho:0}° (frente {frente*1000:0} mm) cotovelo {cotovelo:0}° canela×pé {tornoz:0}° punho {punho:0}° ");
    }
    return sb.ToString();
  }
}
