// 26/11/2026 (P04 SOLA DO APOIO, prova da v6b): acha um NPC humano PARADO com um pé sobre uma borda (guia, degrau): o chão sob o osso do pé
// e o chão sob o osso da ponta do MESMO pé diferem mais de 5 cm. "Morador da cidade 38" = nome preferido (ex.: Morador da cidade 38) — se ele servir, é ele;
// senão o mais perto do jogador. Só lê. Devolve "DEGRAU=<nome>; POS x y z; ..." (POS = 1,5 m ao lado dele, para o tp) ou "DEGRAU=; nenhum ...".
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Globalization;
public static class Script { const string ARG = "Morador da cidade 38";
  static float Chao(Vector3 p) { return Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var h, 3f, PipaVerse.ChaoMundo.Mascara, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN; }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    const BindingFlags B = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public; var ci = CultureInfo.InvariantCulture;
    var j = PipaVerse.Jogador.Atual; var pj = j != null ? j.transform.position : Vector3.zero; var fAnim = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField("anim", B);
    PipaVerse.Avatares.PesNoChaoNpc melhor = null; float md = float.MaxValue, mDif = 0f; int vistos = 0, parados = 0; string onde38 = "";
    foreach (var pes in Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsSortMode.None)) {
      if (pes == null || !pes.isActiveAndEnabled) continue; var an = fAnim.GetValue(pes) as Animator; if (an == null || !an.isHuman) continue; vistos++;
      var p = pes.GetComponent<PipaVerse.Personagem>() ?? pes.GetComponentInChildren<PipaVerse.Personagem>(); string clipe = p != null ? (p.Animacao ?? "") : "";
      bool ehPreferido = ARG.Length > 1 && pes.name.Contains(ARG);
      if (ehPreferido) onde38 = string.Format(ci, "{0} em ({1:F1}, {2:F1}, {3:F1}) clipe {4}", pes.name, pes.transform.position.x, pes.transform.position.y, pes.transform.position.z, clipe);
      if (clipe.StartsWith("andar") || clipe.StartsWith("correr") || clipe.StartsWith("sentad") || clipe.StartsWith("escada")) continue; parados++;
      float dif = 0f;
      foreach (var par in new[] { (HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes), (HumanBodyBones.RightFoot, HumanBodyBones.RightToes) }) {
        var a = an.GetBoneTransform(par.Item1); var b = an.GetBoneTransform(par.Item2); if (a == null || b == null) continue;
        float ca = Chao(a.position), cb = Chao(b.position); if (float.IsNaN(ca) || float.IsNaN(cb)) continue; dif = Mathf.Max(dif, Mathf.Abs(ca - cb)); }
      if (dif < 0.05f || dif > 0.6f) continue;
      float d = ehPreferido ? -1f : (pes.transform.position - pj).sqrMagnitude; if (d < md) { md = d; melhor = pes; mDif = dif; }
    }
    if (melhor == null) return "DEGRAU=; nenhum NPC parado sobre guia/degrau entre " + parados + " parados de " + vistos + " humanos carregados" + (onde38 != "" ? " | " + onde38 : " | " + ARG + " não carregado");
    var q = melhor.transform.position + melhor.transform.right * 1.5f;
    return string.Format(ci, "DEGRAU={0}; POS {1:F1} {2:F1} {3:F1}; diferença de chão no mesmo pé {4:F0} mm; {5} parados de {6} humanos{7}", melhor.name, q.x, q.y + 0.5f, q.z, mDif * 1000f, parados, vistos, onde38 != "" ? " | " + onde38 : "");
  }
}
