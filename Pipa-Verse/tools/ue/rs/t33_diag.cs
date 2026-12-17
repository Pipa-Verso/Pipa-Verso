// 22/11/2026 (T33): diagnóstico de um corrimão: grind básico pelo Espaço, congela no meio (timeScale 0) e tira fotos de perto
// de 3 ângulos + mede trilho (gatilho) × topo sólido de verdade (raio de cima) e malha do skate × perfil.
using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Globalization;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t33_corrimao/";
  static string ALVO = "@ARG@";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); System.IO.File.Delete(P + "t33_diag_pronto.txt");
    jogo.StartCoroutine(Diag(jogo)); return "diag " + ALVO;
  }
  static string N(float f) => f.ToString("0.000", CultureInfo.InvariantCulture);
  static IEnumerator Diag(PipaVerse.Jogo jogo) {
    var rel = new StringBuilder(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j.GetComponent<PipaVerse.Skate>();
    var meu = (PipaVerse.Skateboard)typeof(PipaVerse.Jogo).GetField("meuSkate", F).GetValue(jogo);
    var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo); var T = typeof(PipaVerse.Skate);
    var tr = GameObject.Find(ALVO).transform; var bc = tr.GetComponent<BoxCollider>();
    var c0 = tr.TransformPoint(bc.center); var meio = tr.forward * (bc.size.z * tr.lossyScale.z * 0.5f);
    Vector3 A = c0 - meio, B = c0 + meio; if (A.y < B.y) { var x = A; A = B; B = x; }
    Vector3 dir = (B - A).normalized, dh = new Vector3(dir.x, 0, dir.z).normalized, lado = Vector3.Cross(Vector3.up, dh).normalized; float len = (B - A).magnitude;
    string nome = tr.name;
    rel.AppendLine($"{ALVO}: A={A} B={B} len={N(len)} caixa={bc.size} escala={tr.lossyScale}");
    if (Vector3.Distance(j.transform.position, A) > 30f) { if (sk.Ativo) sk.Desmontar(); yield return null; j.Teleportar(A - dh * 3f + Vector3.up * 1f); yield return new WaitForSeconds(8f); }
    // topo sólido de verdade sob a linha do gatilho: raio de cima em 5 pontos, varrendo 12 cm para os lados
    for (int k = 0; k <= 4; k++) {
      var p = A + dir * (len * k / 4f); var sb = new StringBuilder($"  s={N(len * k / 4f)}: ");
      for (float w = -0.12f; w <= 0.121f; w += 0.04f) {
        var o = p + lado * w + Vector3.up * 0.6f;
        if (Physics.Raycast(o, Vector3.down, out var h, 1.2f, ~0, QueryTriggerInteraction.Ignore)) sb.Append($"[w{w * 100f:0}: {(h.point.y - p.y) * 1000f:0} mm {h.collider.name}] ");
        else sb.Append($"[w{w * 100f:0}: -] ");
      }
      rel.AppendLine(sb.ToString());
    }
    // grind: começa na plataforma de cima, paralelo, 30 cm do lado
    float Chao(Vector3 p) => Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
    var ini = A - dh * 3f + lado * 0.3f; ini.y = Chao(ini);
    if (sk.Ativo) sk.Desmontar(); yield return null;
    for (int k = 0; k < 6 && !sk.Ativo; k++) { meu.Estacionar(ini, PipaVerse.Tri.YawDe(dh)); j.Teleportar(ini - lado * 0.6f); yield return new WaitForSeconds(0.6f); sk.AlternarMontar(true); yield return new WaitForSeconds(1.2f); }
    bool pediu = false; float t0 = Time.time; float tg = 0f;
    while (Time.time - t0 < 5f) {
      var pc = j.transform.position;
      if (!pediu) { PipaVerse.Skate.FrenteTeste = 1f; T.GetField("v", F).SetValue(sk, 4.5f); if (Vector3.Dot(A + dh * 0.3f - pc, dh) <= 4.5f * 0.32f) { PipaVerse.Skate.PularTeste = true; pediu = true; } }
      else PipaVerse.Skate.FrenteTeste = null;
      if (sk.Grindando) { tg += Time.deltaTime; if (tg > 0.25f) break; }
      yield return null;
    }
    if (!sk.Grindando) { rel.AppendLine("não encaixou"); System.IO.File.WriteAllText(P + $"t33_diag_{nome}.txt", rel.ToString()); System.IO.File.WriteAllText(P + "t33_diag_pronto.txt", "ok"); yield break; }
    Time.timeScale = 0.0001f; yield return null;
    var gA = (Vector3)T.GetField("gA", F).GetValue(sk); var gB = (Vector3)T.GetField("gB", F).GetValue(sk);
    rel.AppendLine($"encaixou em {T.GetField("gId", F).GetValue(sk)} trilho gA={gA} gB={gB} (é o alvo: {(Vector3.Distance(gA, A) < 0.05f || Vector3.Distance(gA, B) < 0.05f)})");
    rel.AppendLine($"contato malha×perfil (MedirContatoGrind) = {N(sk.MedirContatoGrind() * 1000f)} mm peça {sk.ContatoPeca}; ContatoGrind do jogo = {N(sk.ContatoGrind * 1000f)} mm");
    // malha do skate × colisor sólido do corrimão: vértice mais baixo × topo sólido embaixo dele
    float pior = 9f; int n = 0; var m = new Mesh();
    foreach (var r in meu.GetComponentsInChildren<Renderer>()) {
      Matrix4x4 M; var vs = new System.Collections.Generic.List<Vector3>();
      if (r is SkinnedMeshRenderer sr) { sr.BakeMesh(m, false); M = Matrix4x4.TRS(sr.transform.position, sr.transform.rotation, Vector3.one); m.GetVertices(vs); }
      else if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null && mf.sharedMesh.isReadable) { M = r.transform.localToWorldMatrix; mf.sharedMesh.GetVertices(vs); } else continue;
      for (int i = 0; i < vs.Count; i += 3) { var v = M.MultiplyPoint3x4(vs[i]);
        if (Physics.Raycast(v + Vector3.up * 0.3f, Vector3.down, out var h, 0.6f, ~0, QueryTriggerInteraction.Ignore) && h.collider.transform.IsChildOf(meu.transform) == false && h.collider.GetComponentInParent<PipaVerse.Jogador>() == null) {
          float f = v.y - h.point.y; if (f < pior) pior = f; n++; } }
    }
    rel.AppendLine($"malha do skate × colisor embaixo (raio): menor folga {N(pior * 1000f)} mm ({n} vértices)");
    // fotos pelo próprio rig da câmera (sem câmera temporária nem RenderTexture no Play): jogo quase parado, gira o rig
    Time.timeScale = 0.0001f; var pb = meu.transform.position;
    foreach (var (nm, de) in new[] { ("lado", pb + lado * 3f), ("frente", pb + dh * 3f), ("tras", pb - dh * 3f) }) {
      var d = pb - de; rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(d.x, -d.z)); rig.GetType().GetField("pitch").SetValue(rig, -0.05f);
      yield return new WaitForSecondsRealtime(0.8f); yield return new WaitForEndOfFrame();
      var tex = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + $"t33_diag_{nome}_{nm}.png", tex.EncodeToPNG()); Object.Destroy(tex);
    }
    Time.timeScale = 1f; PipaVerse.Skate.FrenteTeste = null;
    System.IO.File.WriteAllText(P + $"t33_diag_{nome}.txt", rel.ToString()); System.IO.File.WriteAllText(P + "t33_diag_pronto.txt", "ok");
  }
}
