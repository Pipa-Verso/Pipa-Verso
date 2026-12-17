// 19/10/2026 — sonda 4 (EM PLAY, só lê): os 4 ossos que o PesNoChaoNpc usa no vendedor (pé/dedo E/D) e a folga de cada um
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script {
  static string C(Transform t) { var s = t.name; for (var p = t.parent; p != null && s.Length < 160; p = p.parent) s = p.name + "/" + s; return s; }
  public static string Run() {
    var v = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.name.StartsWith("Vendedor da Reelo Bikes Vila"));
    var pn = v.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var F = BindingFlags.Instance | BindingFlags.NonPublic;
    string r = "";
    foreach (var n in new[] { "peE", "peD", "dedoE", "dedoD", "quadril" }) {
      var t = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField(n, F).GetValue(pn) as Transform;
      if (t == null) { r += n + "=null | "; continue; }
      bool hit = Physics.Raycast(t.position + Vector3.up * 1.2f, Vector3.down, out var h, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
      r += $"{n}={C(t)} y {t.position.y:0.000} ativo={t.gameObject.activeInHierarchy} chão {(hit ? h.point.y.ToString("0.000") + " " + h.collider.name : "nada")} | ";
    }
    return r;
  }
}
