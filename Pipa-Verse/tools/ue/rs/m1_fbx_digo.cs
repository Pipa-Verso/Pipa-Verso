using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
    var g = Resources.Load<GameObject>("DigoGenies/digo_genies"); if (!g) return "não carregou";
    var o = Object.Instantiate(g); var sb = new StringBuilder($"raiz rot={o.transform.rotation.eulerAngles} escala={o.transform.localScale}\n");
    foreach (Transform c in o.transform) sb.AppendLine($" filho {c.name} rot={c.localRotation.eulerAngles} esc={c.localScale}");
    var smr = o.GetComponentInChildren<SkinnedMeshRenderer>(); sb.AppendLine($"smr={smr.name} ossos={smr.bones.Length} b={smr.bounds.size}");
    Transform A(string n) => o.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == n);
    var hips = A("Hips"); var head = A("Head"); var toe = A("LeftToeBase"); var foot = A("LeftFoot"); var lh = A("LeftHand"); var rh = A("RightHand");
    sb.AppendLine($"Hips {hips.position} Head {head.position} LeftFoot {foot.position} LeftToe {toe.position} LeftHand {lh.position} RightHand {rh.position}");
    var an = o.GetComponentInChildren<Animator>(); sb.AppendLine("animator=" + (an ? "sim avatar=" + (an.avatar ? an.avatar.name : "-") : "não"));
    Object.DestroyImmediate(o);
    return sb.ToString();
} }
