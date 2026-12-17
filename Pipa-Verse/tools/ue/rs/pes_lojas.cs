using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var n in new[] { "Vendedor da loja de pipas", "Vendedora da loja de roupas", "Dono da oficina (ao telefone)" }) { var m = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == n); if (!m) continue;
    var pn = m.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var a = av.AnimatorVisivel; var l = a.GetBoneTransform(HumanBodyBones.LeftFoot);
    var hs = Physics.RaycastAll(l.position + Vector3.up * 1.2f, Vector3.down, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Select(h => h.collider.name + "@" + h.point.y.ToString("F2"));
    sb.Append($"{n}: raiz {m.transform.position} pé {l.position.y:F2} PesNoChao={(pn ? pn.enabled + " ajuste " + pn.Ajuste.ToString("F2") + " res " + pn.Residuo.ToString("F2") : "nenhum")} anim {m.model?.Animacao} | raios: {string.Join(", ", hs.Take(4))} || "); }
  return sb.ToString(); } }
