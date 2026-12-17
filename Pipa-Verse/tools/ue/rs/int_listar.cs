using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var raiz = Resources.FindObjectsOfTypeAll<Transform>().First(t => t.name == "Interiores" && t.gameObject.scene.IsValid() && t.parent == null);
    foreach (Transform sala in raiz) {
        var rs = sala.GetComponentsInChildren<Renderer>(true); var b = rs.Length > 0 ? rs[0].bounds : new Bounds(); foreach (var r in rs) b.Encapsulate(r.bounds);
        sb.AppendLine($"== {sala.name} pos={sala.position} rot={sala.eulerAngles} ativo={sala.gameObject.activeSelf} filhos={sala.childCount} bounds min={b.min} max={b.max}");
        foreach (Transform c in sala) {
            var r = c.GetComponentsInChildren<Renderer>(true); string bb = r.Length > 0 ? $"{r[0].bounds.center} tam {r[0].bounds.size}" : "-";
            var comps = string.Join(",", c.GetComponents<Component>().Select(x => x.GetType().Name).Where(n => n != "Transform"));
            sb.AppendLine($"  {c.name} lp={c.localPosition} fwd={c.forward} filhos={c.childCount} [{comps}] {bb}");
        }
    }
    return sb.ToString();
} }
