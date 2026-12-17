using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var jog = PipaVerse.Jogador.Atual.transform.position;
  var ps = Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_") && (x.transform.position - jog).magnitude < 40f).Take(6);
  return string.Join(" | ", ps.Select(p => { var an = p.GetComponent<Animator>() ?? p.GetComponentInChildren<Animator>(); var pe = an && an.avatar && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
    var pers = p.GetComponentInParent<PipaVerse.Personagem>(); return $"{p.name} enabled={p.enabled} anim={(an ? an.name : "-")} avatar={(an && an.avatar ? "sim" : "não")} pe={(pe ? pe.position.ToString("F3") : "-")} raiz={p.transform.position:F2} clipe={(pers ? pers.ClipeReal : "-")} personagemAnim={(pers && pers.Animator ? pers.Animator.name : "-")}"; }));
} }
