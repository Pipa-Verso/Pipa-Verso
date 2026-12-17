// Em Play: cada galinha — posição, distância do terreiro, clipe, velocidade da animação, sola até o chão (malha assada).
using UnityEngine; using System.Linq; using System.Text; using System.Reflection;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var raiz = GameObject.Find("Galinhas"); if (!raiz) return "sem Galinhas";
    var t = System.Type.GetType("PipaVerse.Galinha, Assembly-CSharp"); var fCasa = t.GetField("casa", BindingFlags.NonPublic | BindingFlags.Instance); var fVel = t.GetField("velAtual", BindingFlags.NonPublic | BindingFlags.Instance);
    var m = new Mesh();
    foreach (Transform g in raiz.transform) {
        var c = g.GetComponent(t); var an = g.GetComponentInChildren<Animator>(); var smr = g.GetComponentInChildren<SkinnedMeshRenderer>();
        var info = an.GetCurrentAnimatorClipInfo(0); string clip = info.Length > 0 ? info[0].clip.name : "-";
        smr.BakeMesh(m, true); var ys = m.vertices.Select(v => smr.transform.TransformPoint(v).y).ToArray(); float base_ = ys.Min();
        float chao = Physics.Raycast(g.position + Vector3.up * 0.5f, Vector3.down, out var h, 1.2f, PipaVerse.Tri.MascaraCenario) ? h.point.y : float.NaN;
        var casa = (Vector3)fCasa.GetValue(c);
        sb.AppendLine($"{g.name} pos={g.position.ToString("F2")} dCasa={Vector3.Distance(g.position, casa):F1} clipe={clip} animSpeed={an.speed:F2} vel={(float)fVel.GetValue(c):F3} malhaMin-chão={(base_ - chao) * 1000:F1}mm");
    }
    return sb.ToString();
} }
