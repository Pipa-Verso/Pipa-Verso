// 19/10/2026 — fotos para o Eduardo conferir (EM PLAY, depois de rodas_entrar.cs): câmera DO JOGO (Camera.main reposicionada no
// beginCameraRendering, mesmo método de tools/ue/rs/chuva_teste_final7.cs — sem câmera nova, sem RenderTexture):
// (1) 4 moradores andando em pisos de pedra (Praça, Alameda, Praça da Laje Nova, Anel da Arena), pé na altura do olho;
// (2) vendedor da loja de rodas atrás do balcão; (3) quem estiver sentado num banco. Céu limpo e tempestade.
// Grava tools/npc_chao/fotos/ + relatorio.txt (folga sola×chão de cada um na hora da foto).
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Rendering;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/npc_chao/fotos/";
  const string CHAVE = "npc_chao_fotos_cb";
  static object G(object o, string n) { var f = o.GetType().GetField(n, F); if (f != null) return f.GetValue(o); var p = o.GetType().GetProperty(n, F); return p?.GetValue(o); }
  static void S(object o, string n, object v) { var f = o.GetType().GetField(n, F); if (f != null) f.SetValue(o, v); }
  static PipaVerse.Jogo jogo; static PipaVerse.Jogador jog; static StringBuilder rel;
  static Vector3 camPos; static Quaternion camRot; static bool camFixa;
  static void Log(string s) { rel.AppendLine(s); System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString()); }
  static void Cb(ScriptableRenderContext c, Camera cam) { if (camFixa && cam == Camera.main) cam.transform.SetPositionAndRotation(camPos, camRot); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(D); foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    var ant = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>; if (ant != null) RenderPipelineManager.beginCameraRendering -= ant;
    System.Action<ScriptableRenderContext, Camera> cb = Cb; RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    jogo.StartCoroutine(Rot()); return "fotos começaram (~4 min)";
  }
  static void Fim() { camFixa = false; var v = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>; if (v != null) RenderPipelineManager.beginCameraRendering -= v; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
  static IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
  static IEnumerator Foto(string nome) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
  static void Clima(PipaVerse.GTA4.ChuvaClima.Teste t) { PipaVerse.GTA4.ChuvaClima.Forcar(t); var c = PipaVerse.GTA4.ChuvaClima.Instancia; if (c != null) { S(c, "nublado", G(c, "alvoTesteN")); S(c, "chuva", G(c, "alvoTesteC")); } }

  // folga da sola mais baixa × chão (o mesmo critério da medição: nada acima de quadril − 25 % da perna conta como chão)
  static string Folga(Animator an, Transform eu) {
    var q = an.GetBoneTransform(HumanBodyBones.Hips); var c = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var j = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
    var pes = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot) };
    var dedos = new[] { an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightToes) };
    float perna = Vector3.Distance(c.position, j.position) + Vector3.Distance(j.position, pes[0].position) + Mathf.Abs(q.position.y - c.position.y);
    float teto = q.position.y - 0.25f * perna, melhor = float.MaxValue; string chao = "-";
    for (int i = 0; i < 2; i++) {
      float sola = pes[i].position.y - 0.11f * perna; if (dedos[i] != null) sola = Mathf.Min(sola, dedos[i].position.y - 0.035f * perna);
      foreach (var h in Physics.RaycastAll(pes[i].position + Vector3.up * 1.2f, Vector3.down, 6f, ~((1 << 8) | (1 << 9) | (1 << 10)), QueryTriggerInteraction.Ignore).OrderBy(x => x.distance)) {
        if (h.collider.transform.IsChildOf(eu) || h.point.y > teto) continue;
        if (sola - h.point.y < melhor) { melhor = sola - h.point.y; chao = h.collider.name; } break; }
    }
    return $"sola×chão {melhor * 100f:0} cm ({chao})";
  }
  static IEnumerator FotoNpc(string nome, Transform npc, bool sentado = false) {
    var an = npc.GetComponent<PipaVerse.Avatares.AvatarJogador>()?.AnimatorVisivel; if (an == null) yield break;
    System.Func<(Vector3, Vector3)> onde = () => {
      var pe = (an.GetBoneTransform(HumanBodyBones.LeftFoot).position + an.GetBoneTransform(HumanBodyBones.RightFoot).position) * 0.5f;
      var f = npc.forward; var r = npc.right;
      var cands = new[] { pe + f * 2.4f + r * 1.0f + Vector3.up * 0.55f, pe - r * 2.4f + f * 0.8f + Vector3.up * 0.55f, pe + r * 2.4f + f * 0.8f + Vector3.up * 0.55f, pe + f * 3.0f + Vector3.up * 0.9f };
      var alvo = pe + Vector3.up * (sentado ? 0.45f : 0.6f);
      foreach (var c in cands) { var d = c - alvo; if (!Physics.Raycast(alvo, d.normalized, d.magnitude, PipaVerse.Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) return (c, alvo); }
      return (cands[0], alvo); };
    camFixa = true;
    for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime) { var o = onde(); camPos = o.Item1; camRot = Quaternion.LookRotation(o.Item2 - o.Item1); yield return null; }
    Log($"{nome}: {npc.name} pos {npc.position.x:0.0},{npc.position.y:0.00},{npc.position.z:0.0} | {Folga(an, npc)}");
    yield return Foto(nome); camFixa = false;
  }
  static Transform MaisPerto(Vector3 p, System.Func<PipaVerse.AgendaNpc, bool> filtro) {
    Transform melhor = null; float md = 60f * 60f;
    foreach (var a in PipaVerse.GTA4.ControleMorador.Todos()) {
      if (a == null || !a.isActiveAndEnabled || a.GetComponent<PipaVerse.GTA4.ControleMorador.Recolhido>() != null || a.Escondido || !filtro(a)) continue;
      var av = a.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null || av.AnimatorVisivel == null) continue;
      float d = (a.transform.position - p).sqrMagnitude; if (d < md) { md = d; melhor = a.transform; } }
    return melhor;
  }
  static readonly string[] PISOS = { "Praca_piso", "Alameda_piso", "Praca_Piso", "Anel_passeio" };
  static IEnumerator Rodada(string clima) {
    int k = 0;
    foreach (var nm in PISOS) {
      var g = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == nm); if (g == null) continue;
      var r = g.GetComponentInChildren<Renderer>(); if (r == null) continue; var c = r.bounds.center;
      if (Physics.Raycast(new Vector3(c.x, r.bounds.max.y + 3f, c.z), Vector3.down, out var h, r.bounds.size.y + 10f, ~0, QueryTriggerInteraction.Ignore)) c = h.point;
      jog.Teleportar(c + Vector3.up * 0.05f); yield return Esperar(18f);
      var npc = MaisPerto(c, a => { var n = a.GetComponent<PipaVerse.NavegacaoNpc>(); return n != null && n.Ativa && n.Velocidade.magnitude > 0.5f; });
      if (npc != null) yield return FotoNpc($"{clima}_{++k:00}_andando_{nm}", npc); else Log($"{clima} {nm}: ninguém andando perto");
      var sent = MaisPerto(c, a => a.Sentado);
      if (sent != null) yield return FotoNpc($"{clima}_{++k:00}_sentado_{nm}", sent, true);
    }
    var vend = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.name.StartsWith("Vendedor da Reelo Bikes Vila"));
    if (vend != null) { jog.Teleportar(vend.transform.position + vend.transform.forward * 3.5f + Vector3.up * 0.05f); yield return Esperar(4f); yield return FotoNpc($"{clima}_{++k:00}_vendedor_bikes_vila", vend.transform); }
  }
  static IEnumerator Rot() {
    rel = new StringBuilder(); jog = (PipaVerse.Jogador)G(jogo, "jogador");
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    float hora0 = PipaVerse.CicloDiaNoite.Hora; var volta = jog.Posicao;
    PipaVerse.CicloDiaNoite.DefinirHora(12f);
    Clima(PipaVerse.GTA4.ChuvaClima.Teste.Limpo); yield return Esperar(2f); yield return Rodada("limpo");
    Clima(PipaVerse.GTA4.ChuvaClima.Teste.Tempestade); yield return Esperar(2f); yield return Rodada("tempestade");
    PipaVerse.GTA4.ChuvaClima.VoltarAoSorteio(); PipaVerse.CicloDiaNoite.DefinirHora(hora0); jog.Teleportar(volta); if (hud) hud.EsconderInicio = false;
    Log("FIM " + System.DateTime.Now.ToString("HH:mm:ss")); Fim();
  }
}
