using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
    var d = GameObject.Find("Digo"); if (!d) return "sem Digo";
    var sb = new StringBuilder($"Digo pos={d.transform.position} ativo={d.activeSelf}\n");
    foreach (var c in d.GetComponents<Component>()) sb.Append(c.GetType().Name + ", "); sb.AppendLine();
    foreach (Transform c in d.transform) sb.AppendLine(" filho " + c.name);
    var smr = d.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    sb.AppendLine("smr=" + smr.Length + (smr.Length > 0 ? " ossos: " + string.Join(",", smr[0].bones.Take(12).Select(b => b ? b.name : "null")) + " raiz=" + smr[0].rootBone?.name : ""));
    var an = d.GetComponentInChildren<Animator>(true); sb.AppendLine("animator=" + (an ? an.name + " avatar=" + (an.avatar ? an.avatar.name : "-") : "-"));
    return sb.ToString();
} }
