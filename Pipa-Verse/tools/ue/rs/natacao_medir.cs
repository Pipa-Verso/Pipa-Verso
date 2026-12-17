using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = j.transform.position; float? ag = PipaVerse.AguaMundo.Nivel(p);
        var an = j.personagem != null ? j.personagem.Animator : null;
        string cab = "?";
        if (an != null && an.isHuman && ag != null) { var h = an.GetBoneTransform(HumanBodyBones.Head); var q = an.GetBoneTransform(HumanBodyBones.Hips); cab = $"cabeca {h.position.y - ag.Value:F2} m acima d'agua, quadril {q.position.y - ag.Value:F2}; humanScale {an.humanScale:F3}"; }
        bool chao = Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var hit, 40f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
        return $"t={Time.time:F1} nadando={j.Nadando} pes={p.y:F2} agua={(ag.HasValue ? ag.Value.ToString("F2") : "-")} fundo={(chao ? hit.point.y.ToString("F2") : "-")} anim={j.personagem?.Animacao} {cab} speed={j.speed:F2}";
    }
}
