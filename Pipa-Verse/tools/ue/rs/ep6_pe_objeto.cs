// 04/12/2026 (ep. 6, LEI 5 "objetos são sólidos", pedido do avaliador da correção 2): SÓ NO PLAY, só leitura. PÉ×OBJETO em mm na MALHA:
// por 90 s, Mãe no piquenique 3, Morador da cidade 36 (e os outros de ALVOS): assa a malha (BakeMesh) e pega os vértices dos pés (osso
// dominante LeftFoot/RightFoot/LeftToes/RightToes); contra cada colisor de cenário a até 1 m dos pés (cadeira "banquinho", "_colisor" do
// banco = a malha do visual): vértice DENTRO (paridade de cascas por raios para cima, como o AssentoNpc) e profundidade (até sair por cima);
// fora, a folga até a casca mais perto (raios em 6 direções, até 5 cm). Pior penetração e menor folga por fase (clipe/seatPhase).
// Lei: penetração ≤ 1 mm. Grava pe_objeto.txt.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  static readonly string[] ALVOS = { "Mãe no piquenique 3", "Morador da cidade 36", "Mãe no piquenique 2", "Pai no piquenique 2" };
  public static string Run() { if (!Application.isPlaying) return "fora"; Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(L()); return "90 s → pe_objeto.txt"; }
  static readonly Vector3[] DIRS = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
  static bool Dentro(Collider c, Vector3 p, out float prof) {
    prof = 0f; int n = 0; var o = p; float primeira = -1f;
    for (int i = 0; i < 16; i++) { if (!c.Raycast(new Ray(o, Vector3.up), out var h, 3f)) break; n++; if (primeira < 0f) primeira = (h.point - p).magnitude; o = h.point + Vector3.up * 0.0005f; }
    if (n % 2 == 1) { prof = primeira; return true; } return false; }
  static float Folga(Collider c, Vector3 p) { float m = 0.05f; foreach (var d in DIRS) if (c.Raycast(new Ray(p, d), out var h, 0.05f)) m = Mathf.Min(m, h.distance); return m; }
  static IEnumerator L() {
    var todos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None); var sb = new StringBuilder();
    var ps = ALVOS.Select(n => todos.FirstOrDefault(p => p.name == n)).Where(p => p != null && p.Animator != null && p.Animator.isHuman).ToList();
    var res = new Dictionary<string, (float pen, float folga, int dentro, int n)>(); var malha = new Mesh(); float t0 = Time.time;
    var fFase = typeof(PipaVerse.Morador).GetField("seatPhase", BindingFlags.NonPublic | BindingFlags.Instance);
    while (Time.time - t0 < 90f) { yield return new WaitForEndOfFrame();
      foreach (var p in ps) { if (p == null) continue; var an = p.Animator;
        var pes = new HashSet<Transform> { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot), an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightToes) }; pes.Remove(null);
        var centro = (an.GetBoneTransform(HumanBodyBones.LeftFoot).position + an.GetBoneTransform(HumanBodyBones.RightFoot).position) * 0.5f;
        var cols = Physics.OverlapSphere(centro, 1f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(p.transform) && c.bounds.size.y < 3f && c.bounds.size.x < 6f && c.bounds.size.z < 6f).ToList();   // só objetos (cadeira, banco), fora o chão grande
        if (cols.Count == 0) continue;
        var m = p.GetComponent<PipaVerse.Morador>(); string chave = $"{p.name} | {p.ClipeReal}/{(m != null ? fFase.GetValue(m) ?? "-" : "-")}";
        float pen = 0f, folga = 0.05f; int dentro = 0;
        foreach (var r in p.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!r.enabled || !r.gameObject.activeInHierarchy || r.sharedMesh == null) continue;
          var bones = r.bones; var bw = r.sharedMesh.boneWeights; if (bw.Length == 0) continue; r.BakeMesh(malha, true); var vs = malha.vertices; var mat = r.transform.localToWorldMatrix;
          for (int i = 0; i < vs.Length && i < bw.Length; i++) { int b = bw[i].boneIndex0; if (b < 0 || b >= bones.Length || !pes.Contains(bones[b])) continue;
            var w = mat.MultiplyPoint3x4(vs[i]);
            foreach (var c in cols) { if (Dentro(c, w, out var pr)) { dentro++; pen = Mathf.Max(pen, pr); } else folga = Mathf.Min(folga, Folga(c, w)); } } }
        res.TryGetValue(chave, out var a); res[chave] = (Mathf.Max(a.pen, pen), a.n == 0 ? folga : Mathf.Min(a.folga, folga), Mathf.Max(a.dentro, dentro), a.n + 1); } }
    sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} PÉ×OBJETO (malha do pé × malha do colisor da cadeira/banco), 90 s. Lei: penetração ≤ 1 mm.");
    foreach (var kv in res.OrderBy(k => k.Key)) sb.AppendLine($"  {kv.Key}: {kv.Value.n} quadros, pior penetração {kv.Value.pen * 1000f:0.0} mm ({kv.Value.dentro} vértices dentro), menor folga fora {kv.Value.folga * 1000f:0.0} mm {(kv.Value.pen > 0.001f ? "FALHA" : "ok")}");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/pe_objeto.txt", sb.ToString()); } }
