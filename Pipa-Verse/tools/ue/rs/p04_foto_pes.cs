// 26/11/2026 (P04 SOLA DO APOIO): foto em ZOOM dos PÉS de um humano, pela câmera do jogo (CameraRig.retrato — nada de câmera temporária).
// "@ARG@" = "lado <nome>" | "frente <nome>" | "ver" | "solta". A câmera SEGUE os pés a cada quadro (quem joga bola anda): fica a 0,9 m do
// meio dos dois pés (osso do pé do avatar VISÍVEL), um pouco acima do tornozelo, de lado ou de frente, até o "solta".
// "ver" devolve NO_QUADRO=True/False (os dois pés dentro da tela, à frente da câmera) e a distância — conferir ANTES de tirar a foto.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "@ARG@";
  const BindingFlags B = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static Transform peE, peD, raiz; static bool deFrente; static PipaVerse.CameraRig rigS; static string id, nomeS = "";
  static void Seguir() {
    if (SessionState.GetString("p04_foto_pes", "") != id || !EditorApplication.isPlaying || rigS == null || peE == null || peD == null) { EditorApplication.update -= Seguir; return; }
    var meio = (peE.position + peD.position) * 0.5f; var fr = raiz.forward; fr.y = 0f; if (fr.sqrMagnitude < 1e-6f) fr = Vector3.forward; fr.Normalize();
    rigS.retrato = (meio + Vector3.up * 0.10f, deFrente ? fr : new Vector3(fr.z, 0f, -fr.x), 0.9f);
  }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var g = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (g == null) return "sem Jogo";
    var rig = g.GetType().GetField("rig", B).GetValue(g) as PipaVerse.CameraRig; if (rig == null) return "sem CameraRig";
    if (ARG == "solta") { SessionState.SetString("p04_foto_pes", ""); EditorApplication.update -= Seguir; rig.retrato = null; return "solto"; }
    if (ARG == "ver") {
      var cam = Camera.main; if (cam == null || peE == null || peD == null) return "NO_QUADRO=False (sem câmera ou sem alvo)";
      Vector3 a1 = cam.WorldToViewportPoint(peE.position), a2 = cam.WorldToViewportPoint(peD.position);
      bool ok = a1.z > 0.1f && a2.z > 0.1f && a1.x > 0.05f && a1.x < 0.95f && a1.y > 0.05f && a1.y < 0.95f && a2.x > 0.05f && a2.x < 0.95f && a2.y > 0.05f && a2.y < 0.95f;
      return string.Format(System.Globalization.CultureInfo.InvariantCulture, "NO_QUADRO={0} {1}: pé E na tela ({2:F2}, {3:F2}), pé D ({4:F2}, {5:F2}), câmera a {6:F2} m", ok, nomeS, a1.x, a1.y, a2.x, a2.y, Vector3.Distance(cam.transform.position, (peE.position + peD.position) * 0.5f));
    }
    var a = ARG.Split(new[] { ' ' }, 2); if (a.Length < 2) return "uso: lado|frente <nome> | ver | solta";
    var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => x != null && x.name == a[1])
         ?? Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => x != null && x.name.Contains(a[1]));
    if (p == null) return "não achei " + a[1];
    var pes = p.GetComponentInParent<PipaVerse.Avatares.PesNoChaoNpc>() ?? p.GetComponentInChildren<PipaVerse.Avatares.PesNoChaoNpc>(true);
    Animator an = null; if (pes != null) { var f = pes.GetType().GetField("anim", B); if (f != null) an = f.GetValue(pes) as Animator; }
    if (an == null) an = p.Animator; if (an == null || !an.isHuman) return "sem Animator humanoide em " + a[1];
    peE = an.GetBoneTransform(HumanBodyBones.LeftFoot); peD = an.GetBoneTransform(HumanBodyBones.RightFoot); if (peE == null || peD == null) return "sem ossos dos pés";
    raiz = an.transform; deFrente = a[0] == "frente"; rigS = rig; nomeS = p.name; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_foto_pes", id);
    EditorApplication.update -= Seguir; EditorApplication.update += Seguir; Seguir();
    return string.Format(System.Globalization.CultureInfo.InvariantCulture, "retrato dos pés ({0}, seguindo) de {1}: pé E y {2:F3}, pé D y {3:F3}, avatar {4}", a[0], p.name, peE.position.y, peD.position.y, an.name);
  }
}
