// 19/10/2026 — Entrada NATURAL no grind (ollie de verdade pelo chão) no flatbar da Vila: 4 ângulos de chegada (0° = paralelo a
// 30 cm do lado; 15°, 30°, 45° cruzando o trilho no meio dele) × 3 velocidades (3; 4,5; 6 m/s) × 3 momentos do ollie (cedo, no
// ponto, tarde: o skate passaria sobre o trilho 0,10 / 0,20 / 0,30 s depois de decolar). Vida cheia a cada tentativa. Conta quantas
// entram e deslizam ≥ 0,5 m sem cair. Relatório em tools/ue/fotos_skate_grinds/entrada.txt (+ 1 foto por ângulo).
using UnityEngine; using System.Collections; using System.Reflection; using System.Text;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j.GetComponent<PipaVerse.Skate>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var meu = (PipaVerse.Skateboard)typeof(PipaVerse.Jogo).GetField("meuSkate", F).GetValue(jogo);
    string P = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_skate_grinds/";
    foreach (var f in System.IO.Directory.GetFiles(P, "entrada*")) System.IO.File.Delete(f);
    PipaVerse.Skate.ManobraNaVaga = i => "grind_50_50";
    var rel = new StringBuilder(); var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo);
    var trilho = GameObject.Find("Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_rail_flatbar").transform;
    var T = typeof(PipaVerse.Skate);
    void Set(string n, object v) => T.GetField(n, F).SetValue(sk, v);
    object Get(string n) => T.GetField(n, F).GetValue(sk);
    void Vida() => typeof(PipaVerse.Jogo).GetField("vida", F).SetValue(jogo, PipaVerse.Jogo.VIDA_MAX);
    void Camera(Vector3 alvo, Vector3 de) { var d = alvo - de; rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(d.x, -d.z)); rig.GetType().GetField("pitch").SetValue(rig, -0.12f); }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + n + ".png", t.EncodeToPNG()); Object.Destroy(t); }
    var bc = trilho.GetComponent<BoxCollider>(); var c0 = trilho.TransformPoint(bc.center); var meio = trilho.forward * (bc.size.z * trilho.lossyScale.z * 0.5f);
    Vector3 A = c0 - meio, B = c0 + meio, dir = (B - A).normalized, lado = Vector3.Cross(Vector3.up, dir).normalized; float len = (B - A).magnitude;
    float Chao(Vector3 p) => Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : p.y;
    IEnumerator Montar(Vector3 p, Vector3 frente) {
      if (sk.Ativo) sk.Desmontar(); yield return null;
      meu.Estacionar(p, PipaVerse.Tri.YawDe(frente)); j.Teleportar(p + Vector3.Cross(Vector3.up, frente).normalized * -0.6f); yield return new WaitForSeconds(0.5f);
      sk.AlternarMontar(true); yield return new WaitForSeconds(0.6f);
    }
    int ok = 0, total = 0;
    IEnumerator Tentar(float ang, float vel, float tAte) {
      Vida(); total++;
      // ponto onde o skate deve passar sobre o trilho (meio dele) e direção de chegada
      var cruza = A + dir * (len * 0.45f);
      var dChega = Quaternion.AngleAxis(-ang, Vector3.up) * dir;
      if (ang == 0f) cruza += lado * 0.3f;                                      // paralelo, 30 cm do lado
      var ini = cruza - dChega * 4.5f; ini.y = Chao(ini);
      yield return Montar(ini, dChega);
      // decola de modo a passar sobre "cruza" tAte s depois: o pop sai ~0,1 s depois do pedido
      float tDispara = tAte + 0.1f; bool pediu = false, entrou = false; float t0 = Time.time, tg = 0f; Vector3 pi = Vector3.zero, pf = Vector3.zero; float vida0 = jogo.Vida;
      while (Time.time - t0 < 4f) {
        if (!pediu) {
          Set("v", vel); var pc = j.transform.position; float falta = Vector3.Dot(cruza - pc, dChega);
          if (ang == 0f) falta = Vector3.Dot(A + dir * 0.15f - pc, dir) + vel * 0.12f;      // paralelo: perto do começo do trilho
          if (falta <= vel * tDispara) { sk.vaga = 0; pediu = true; }
        }
        bool g = sk.Grindando;
        if (g && !entrou) { entrou = true; pi = j.transform.position; }
        if (g) { tg += Time.deltaTime; pf = j.transform.position; }
        else if (entrou) break;
        yield return null;
      }
      bool deu = entrou && Vector3.Distance(pi, pf) >= 0.5f && jogo.Vida >= vida0;
      if (deu) ok++;
      rel.AppendLine($"{ang,2}° {vel:0.0} m/s ollie {(tAte < 0.15f ? "tarde" : tAte < 0.25f ? "no ponto" : "cedo")}: {(deu ? "ENTROU" : "NÃO")} deslizou {Vector3.Distance(pi, pf):0.00} m vida {vida0:0}→{jogo.Vida:0}");
    }
    IEnumerator Tudo() {
      yield return new WaitForSeconds(1f);
      foreach (var ang in new[] { 0f, 15f, 30f, 45f }) {
        foreach (var vel in new[] { 3f, 4.5f, 6f }) foreach (var tAte in new[] { 0.3f, 0.2f, 0.1f }) yield return Tentar(ang, vel, tAte);
      }
      if (sk.Ativo) sk.Desmontar();
      rel.Insert(0, $"entrada natural: {ok}/{total} entraram\n");
      System.IO.File.WriteAllText(P + "entrada.txt", rel.ToString()); System.IO.File.WriteAllText(P + "entrada_pronto.txt", "ok");
    }
    j.StartCoroutine(Tudo()); return "teste iniciado";
  }
}
