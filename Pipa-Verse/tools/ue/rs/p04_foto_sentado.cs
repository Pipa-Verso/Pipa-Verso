// 25/11/2026 (P04_V5): foto DE PERTO de um sentado, com o alvo CONFERIDO no quadro. @ARG@ =
//   "frente <nome>" | "lado <nome>"   câmera do jogo (CameraRig.retrato) a 2,5 m do quadril do NPC "nome", de frente ou de lado
//   "ver <nome>"                       devolve NO_QUADRO=True/False: quadril e cabeça dentro da tela (viewport 0,05–0,95, à frente) e distância
//   "solta"                            solta o retrato
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var g = Object.FindFirstObjectByType<PipaVerse.Jogo>(); const BindingFlags B = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    var rig = g.GetType().GetField("rig", B).GetValue(g) as PipaVerse.CameraRig;
    if (ARG == "solta") { rig.retrato = null; return "solto"; }
    var a = ARG.Split(new[] { ' ' }, 2); if (a.Length < 2) return "uso: frente|lado|ver <nome>";
    // 25/11 V5c: primeiro o MORADOR pelo nome exato (o corpo dele = m.model); só depois as buscas por nome nos parentes
    PipaVerse.Personagem p = null; { var mx = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).FirstOrDefault(x => x.name.Replace("(Clone)", "").Trim() == a[1].Replace("(Clone)", "").Trim()); if (mx != null) p = mx.model; }
    if (p == null) p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => x.GetComponentInParent<PipaVerse.AgendaNpc>() != null && x.GetComponentInParent<PipaVerse.AgendaNpc>().name.Replace("(Clone)", "").Trim() == a[1].Replace("(Clone)", "").Trim())
            ?? Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == a[1]);
    // 25/11 V5: o corpo Genies não fica sob o AgendaNpc -> o Personagem cujo objeto OU algum pai tem o nome (como o p04_foto_caso)
    if (p == null) p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => { for (var t = x.transform; t != null; t = t.parent) if (t.name.IndexOf(a[1], System.StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; });
    if (p == null) { var m = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).FirstOrDefault(x => x.name.Replace("(Clone)", "").Trim() == a[1]); if (m != null) p = m.model; }
    if (p == null || p.Animator == null || !p.Animator.isHuman) return "não achei " + a[1];
    var hq = p.Animator.GetBoneTransform(HumanBodyBones.Hips); var hd = p.Animator.GetBoneTransform(HumanBodyBones.Head);
    var fr = p.transform.forward; fr.y = 0; fr.Normalize();
    if (a[0].StartsWith("giro")) {   // 25/11 V5: "giroNN <nome>" = direção girada NN graus em torno do NPC (0 = frente), para fugir de obstáculo
      float gr = float.Parse(a[0].Substring(4), System.Globalization.CultureInfo.InvariantCulture);
      rig.retrato = (hq.position + Vector3.up * 0.1f, Quaternion.Euler(0, gr, 0) * fr, 2.5f); return $"retrato giro {gr} em {a[1]}";
    }
    if (a[0] == "frente" || a[0] == "lado") {
      var dir = a[0] == "frente" ? fr : new Vector3(fr.z, 0, -fr.x);
      rig.retrato = (hq.position + Vector3.up * 0.1f, dir, 2.5f); return $"retrato {a[0]} em {a[1]}";
    }
    var cam = Camera.main; if (cam == null) return "sem câmera";
    bool Dentro(Vector3 w) { var v = cam.WorldToViewportPoint(w); return v.z > 0.2f && v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f; }
    bool ok = Dentro(hq.position) && (hd == null || Dentro(hd.position)); float dist = Vector3.Distance(cam.transform.position, hq.position);
    // 25/11 V5c: nada na frente (lixeira, poste): o raio câmera → quadril só pode tocar o próprio NPC ou o assento (nome Banco*/cadeira/Object_*)
    var rc = hq.position - cam.transform.position; string frente = "";
    foreach (var h in Physics.RaycastAll(cam.transform.position, rc.normalized, Mathf.Max(0f, rc.magnitude - 0.35f), ~0, QueryTriggerInteraction.Ignore)) {
      var n = h.collider.name; if (h.collider.transform.IsChildOf(p.transform.root) || n.StartsWith("Banco") || n.Contains("cadeira") || n.StartsWith("Object_")) continue;
      frente += (frente == "" ? "" : ",") + n + "@" + h.distance.ToString("0.00"); }
    if (frente != "") ok = false;
    return $"NO_QUADRO={ok && dist < 4f} câmera a {dist:0.0} m do quadril; quadril {cam.WorldToViewportPoint(hq.position):F2}" + (frente != "" ? " | NA FRENTE: " + frente : "");
  }
}
