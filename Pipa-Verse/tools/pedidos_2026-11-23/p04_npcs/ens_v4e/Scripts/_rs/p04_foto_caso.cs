// 25/11/2026 (P04_V3): foto DE PERTO por caso. @ARG@ = "<pedaço do nome>" | "solta".
// Acha o Animator (NPC/bicho) cujo nome do objeto (ou de um pai) contém o pedaço, visível e mais perto do jogador, e põe a câmera do jogo
// (CameraRig.retrato, o mesmo do p04_retrato) mirando o quadril dele pela frente, a 2,5 m (bicho: 1,8 m). Só vale nesta sessão de Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var g = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (g == null) return "sem Jogo";
    const BindingFlags B = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    var rig = g.GetType().GetField("rig", B).GetValue(g) as PipaVerse.CameraRig;
    var j = PipaVerse.Jogador.Atual;
    // 25/11 (P04_V4): o ponto ORIGINAL do jogador no setor fica guardado; cada caso parte dele e o "solta" devolve o jogador a ele
    string so = SessionState.GetString("p04_foto_orig", "");
    if (ARG == "solta") { rig.retrato = null; if (so != "" && j != null) { var v = so.Split(';').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); j.Teleportar(new Vector3(v[0], v[1], v[2])); } SessionState.SetString("p04_foto_orig", ""); return "retrato solto; jogador de volta a " + so; }
    if (so == "" && j != null) { var q0 = j.transform.position; so = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0};{1};{2}", q0.x, q0.y, q0.z); SessionState.SetString("p04_foto_orig", so); }
    Vector3 pj = Vector3.zero; if (so != "") { var v0 = so.Split(';').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); pj = new Vector3(v0[0], v0[1], v0[2]); }
    bool Casa(Transform t) { for (var x = t; x != null; x = x.parent) if (x.name.IndexOf(ARG, System.StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }
    var alvo = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)
      .Where(a => a.isActiveAndEnabled && (j == null || a.GetComponentInParent<PipaVerse.Jogador>() == null) && Casa(a.transform))
      .Where(a => a.GetComponentsInChildren<Renderer>().Any(r => r.enabled))
      .OrderBy(a => (a.transform.position - pj).sqrMagnitude).FirstOrDefault();
    if (alvo == null) return "não achei " + ARG;
    var q = alvo.isHuman ? alvo.GetBoneTransform(HumanBodyBones.Hips) : null;
    Vector3 c = q != null ? q.position : alvo.transform.position + Vector3.up * 0.3f;
    Vector3 fr = alvo.transform.forward; fr.y = 0; if (fr.sqrMagnitude < 1e-4f) fr = Vector3.forward; fr.Normalize();
    // 25/11 (P04_V4): alvo longe (> 15 m) -> o jogador vai para 4 m à frente dele (a foto de perto e a vista do jogador mostram o caso)
    if (j != null && (c - pj).magnitude > 15f) { var pos = c + fr * 4f; pos.y = c.y; if (UnityEngine.AI.NavMesh.SamplePosition(pos, out var nh, 3f, UnityEngine.AI.NavMesh.AllAreas)) pos = nh.position; j.Teleportar(pos); }
    rig.retrato = (c, fr, alvo.isHuman ? 2.5f : 1.8f);
    var raiz = alvo.transform; while (raiz.parent != null && raiz.parent.GetComponent<Animator>() == null && raiz.parent.parent != null) raiz = raiz.parent;
    float dj = j != null ? (j.transform.position - c).magnitude : -1f;
    return $"retrato em {raiz.name} ({alvo.name}) @{c:F1} a {(c - pj).magnitude:0} m do ponto do setor; jogador a {dj:0.0} m do alvo";
  }
}
