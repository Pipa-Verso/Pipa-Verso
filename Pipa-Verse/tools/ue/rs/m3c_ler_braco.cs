// 11/11/2026 (mãos do Digo, leitura): hierarquia da mão esquerda no prefab Digo_genies2 + bindposes do catálogo.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
using PipaVerse.AvatarProprio;
public static class Script {
  static string V(Vector3 v) => $"({v.x:F4},{v.y:F4},{v.z:F4})";
  public static string Run() {
    var sb = new StringBuilder();
    sb.AppendLine($"play={EditorApplication.isPlaying} compilando={EditorApplication.isCompiling}");
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/DigoGenies2/Digo_genies2.prefab");
    var mao = pf.GetComponentsInChildren<Transform>(true).First(t => t.name == "LeftShoulder");
    sb.AppendLine($"raiz {pf.transform.position} rot {pf.transform.rotation.eulerAngles}  Model={(pf.transform.Find("Model") ? V(pf.transform.Find("Model").localPosition) : "-")}");
    var an = pf.GetComponent<Animator>(); sb.AppendLine($"animator ctrl={(an && an.runtimeAnimatorController ? an.runtimeAnimatorController.name : "-")} avatar={(an && an.avatar ? an.avatar.name : "-")}");
    void Dump(Transform t, int d) {
      sb.AppendLine($"{new string(' ', d * 2)}{t.name} local {V(t.localPosition)} mundo {V(pf.transform.InverseTransformPoint(t.position))} rotL {V(t.localEulerAngles)} esc {V(t.localScale)}");
      foreach (Transform c in t) if (!c.name.StartsWith("LeftHand")) Dump(c, d + 1); else sb.AppendLine(new string(' ', d * 2 + 2) + c.name + " ...");
    }
    Dump(mao, 0);
    var basePeca = AssetDatabase.LoadAssetAtPath<PecaAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Pecas/AvatarBase_recmdZ4c4ENEO817.asset");
    var partes = basePeca.partesMasculino.Count > 0 ? basePeca.partesMasculino : basePeca.partes;
    var bp = new Dictionary<string, Matrix4x4>();
    foreach (var pa in partes) { if (pa.malha == null) continue; var b = pa.malha.bindposes; for (int i = 0; i < pa.ossos.Length && i < b.Length; i++) if (pa.ossos[i] != null && !bp.ContainsKey(pa.ossos[i])) bp[pa.ossos[i]] = b[i]; }
    foreach (var n in new[] { "LeftShoulderBind","LeftArmTwist1Bind","LeftArmTwist2Bind","LeftArmTwist3Bind","LeftForeArmTwist1Bind","LeftForeArmTwist2Bind","LeftForeArmTwist3Bind","LeftHandBind" })
      if (bp.TryGetValue(n, out var m)) { var w = m.inverse; sb.AppendLine($"bindpose {n}: pos {V(w.GetColumn(3))} rot {V(w.rotation.eulerAngles)}"); }
    var sk = pf.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Digo_corpo_0");
    sb.AppendLine($"corpo_0 renderer local {V(sk.transform.localPosition)} root {sk.rootBone?.name}");
    return sb.ToString();
  }
}
