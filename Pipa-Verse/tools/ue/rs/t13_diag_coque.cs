// T13 v2: diagnóstico da "bolinha" flutuando sobre a cabeça (só leitura; tudo temporário destruído)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO";
  var sb = new System.Text.StringBuilder();
  var idle = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies").FirstOrDefault(c => c.name == "idle");
  sb.Append("idle=" + (idle ? idle.name + " curvas=" + AnimationUtility.GetCurveBindings(idle).Length : "-") + "\n");
  if (idle) { var ps = AnimationUtility.GetCurveBindings(idle).Select(b => b.path).Distinct().Where(p => !string.IsNullOrEmpty(p)).ToList(); sb.Append("idle caminhos genéricos=" + ps.Count + " ex: " + string.Join(" | ", ps.Take(6)) + "\n"); }
  foreach (var nome in new[] { "adolescente_no_topo_da_escadaria", "morador_da_cidade_21" }) {
    var g = MontadorAvatar.Montar(Resources.Load<TextAsset>("GeniesNpcs/" + nome).text, "t13_diag", null, false);
    foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
    var an = g.GetComponentInChildren<Animator>(true); var head = an.GetBoneTransform(HumanBodyBones.Head);
    System.Action<string> medir = (et) => {
      sb.Append($"{nome} [{et}] head y={head.position.y:F3}\n");
      foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
        var m = new Mesh(); r.BakeMesh(m, true); var vs = m.vertices; var M = r.transform.localToWorldMatrix;
        float top = vs.Length > 0 ? vs.Max(v => M.MultiplyPoint3x4(v).y) : 0;
        sb.Append($"   {r.name} mat={(r.sharedMaterial ? r.sharedMaterial.shader.name : "-")} v={vs.Length} topo={top:F3} raiz={(r.rootBone ? r.rootBone.name : "-")}\n");
        Object.DestroyImmediate(m);
      }
    };
    medir("repouso");
    // ossos extras com nome de cabelo
    foreach (var t in g.GetComponentsInChildren<Transform>(true)) if (t.name.ToLower().Contains("hair") || t.name.ToLower().Contains("bun") || t.name.ToLower().Contains("dyn")) sb.Append($"   osso {t.name} pai={t.parent.name} y={t.position.y:F3}\n");
    if (idle) { idle.SampleAnimation(an.gameObject, idle.length * 0.37f); medir("idle"); }
    Object.DestroyImmediate(g);
  }
  return sb.ToString();
}}
