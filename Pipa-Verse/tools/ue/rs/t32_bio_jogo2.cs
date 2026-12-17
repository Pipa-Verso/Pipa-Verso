// 30/10 T32 — tornozelo/joelho no esqueleto do JOGO (EsqueletoAvatar), com os clipes de travessia como o Animator toca
// (músculos das curvas do .anim). Mesma definição do biomecanica.py: canela×pé relativo ao repouso do próprio esqueleto.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    var pre = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/AvatarProprio/EsqueletoAvatar.prefab");
    var go = (GameObject)Object.Instantiate(pre); go.hideFlags = HideFlags.DontSave; go.transform.position = new Vector3(0, -600, 0);
    var an = go.GetComponentInChildren<Animator>(); var sb = new StringBuilder();
    try {
      Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
      float Raw(string l) {
        var K = B(l == "E" ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg).position;
        var A = B(l == "E" ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
        var T = B(l == "E" ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position;
        return Vector3.Angle(A - K, T - A);
      }
      float Joelho(string l) {
        var H = B(l == "E" ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg).position;
        var K = B(l == "E" ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg).position;
        var A = B(l == "E" ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
        return Vector3.Angle(K - H, A - K);
      }
      float rE = Raw("E"), rD = Raw("D");      // repouso do prefab (sem animação)
      var hp = new HumanPoseHandler(an.avatar, an.transform); var pose = new HumanPose(); hp.GetHumanPose(ref pose);
      var nomes = HumanTrait.MuscleName;
      foreach (var n in new[] { "045" }) {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/PipaVerse/Resources/AnimacoesJogadorGenies/travessia_" + n + ".anim");
        var bind = AnimationUtility.GetCurveBindings(clip).Where(b => b.type == typeof(Animator)).ToDictionary(b => b.propertyName, b => b);
        var cv = nomes.Select(m => bind.ContainsKey(m) ? AnimationUtility.GetEditorCurve(clip, bind[m]) : null).ToArray();
        int nq = Mathf.RoundToInt(clip.length * 30f) + 1; float mnE = 99, mxE = -99, mnD = 99, mxD = -99, jmx = 0; int fora = 0;
        for (int k = 0; k < nq; k++) {
          float t = Mathf.Min(k / 30f, clip.length); var m = (float[])pose.muscles.Clone();
          for (int i = 0; i < m.Length; i++) if (cv[i] != null) m[i] = cv[i].Evaluate(t);
          pose.muscles = m; hp.SetHumanPose(ref pose);
          float tE = -(Raw("E") - rE), tD = -(Raw("D") - rD);
          mnE = Mathf.Min(mnE, tE); mxE = Mathf.Max(mxE, tE); mnD = Mathf.Min(mnD, tD); mxD = Mathf.Max(mxD, tD);
          jmx = Mathf.Max(jmx, Joelho("E"), Joelho("D"));
          if (tE < -20.5f || tE > 35.5f || tD < -20.5f || tD > 35.5f) fora++; if (tD > 28f || tE > 28f) sb.Append($"q{k + 1}: E {tE:F1} D {tD:F1}; ");
        }
        sb.Append($"travessia_{n}: tornozelo E {mnE:+0;-0}…{mxE:+0;-0}° D {mnD:+0;-0}…{mxD:+0;-0}° (fora {fora}/{nq}), joelho máx {jmx:F0}° | ");
      }
      hp.Dispose();
    } finally { Object.DestroyImmediate(go); }
    return sb.ToString();
  }
}
