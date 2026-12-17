// 19/10/2026 — sonda 3 (EM PLAY, só lê): o que o raio do PesNoChaoNpc (pé cru + 1,2 m) acha embaixo do pé do vendedor
using System.Linq; using UnityEngine;
public static class Script {
  static string C(Transform t) { var s = t.name; for (var p = t.parent; p != null && s.Length < 160; p = p.parent) s = p.name + "/" + s; return s; }
  public static string Run() {
    var v = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.name.StartsWith("Vendedor da Reelo Bikes Vila"));
    if (v == null) return "sem vendedor";
    var pe = v.AnimatorVisivel.GetBoneTransform(HumanBodyBones.LeftFoot).position; var pn = v.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
    var o = new Vector3(pe.x, pe.y - pn.Ajuste + 1.2f, pe.z);
    var hs = Physics.RaycastAll(o, Vector3.down, 3f, ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance);
    return $"origem y {o.y:0.000} | " + string.Join(" ; ", hs.Select(h => $"{C(h.collider.transform)} [{h.collider.GetType().Name} camada {h.collider.gameObject.layer} trigger={h.collider.isTrigger} y {h.point.y:0.000} rb={(h.collider.attachedRigidbody != null)}]"));
  }
}
