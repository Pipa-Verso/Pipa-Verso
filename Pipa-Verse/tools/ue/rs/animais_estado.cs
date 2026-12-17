// Em Play: onde estão os cães, fase/clipe, velocidade real, distância do pé até o chão.
using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Text;
public static class Script {
    public static string Run() {
        var sb = new StringBuilder(); var raiz = GameObject.Find("AnimaisCidade"); if (!raiz) return "sem AnimaisCidade";
        var j = GameObject.Find("Jogador");
        foreach (Transform c in raiz.transform) {
            var ag = c.GetComponent<NavMeshAgent>(); var an = c.GetComponentInChildren<Animator>(); var smr = c.GetComponentInChildren<SkinnedMeshRenderer>();
            var st = an.GetCurrentAnimatorClipInfo(0); string clip = st.Length > 0 ? st[0].clip.name : "-";
            float pe = 9; foreach (var b in smr.bones.Where(b => b.name.Contains("toe"))) { if (Physics.Raycast(b.position + Vector3.up * 0.5f, Vector3.down, out var h, 2f, ~(1 << 8 | 1 << 9))) pe = Mathf.Min(pe, b.position.y - h.point.y); }
            sb.AppendLine($"{c.name} pos={c.position.ToString("F1")} v={ag.velocity.magnitude:F2} vmax={ag.speed:F2} clip={clip} animSpeed={an.speed:F2} peMaisBaixo-chao={pe:F3} distJog={(j ? Vector3.Distance(j.transform.position, c.position) : -1):F0}");
        }
        return sb.ToString();
    }
}
