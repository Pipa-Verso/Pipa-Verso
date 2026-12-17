// 18/10/2026 — Teste em Play das 29 manobras ASSADAS (aprovadas no Blender e levadas pelo exportar_vm_unity.py). Já na cidade
// (rodas_entrar.cs): na pista da Vila, 16 aéreas e 3 de chão (manual, nose manual, casper) no plano, 10 grinds/slides no flatbar.
// Mede: voou/pousou e se seguiu de fakie/shape virado (aéreas); se entrou e ficou no manual; se encaixou no trilho, quanto deslizou
// e a distância vertical do shape ao trilho (malha do shape × linha de contato do Grind_, em mm). 3 fotos de cada em
// tools/ue/fotos_skate_assadas. Vagas só em memória (o save não muda).
using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j.GetComponent<PipaVerse.Skate>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var meu = (PipaVerse.Skateboard)typeof(PipaVerse.Jogo).GetField("meuSkate", F).GetValue(jogo);
    string P = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_skate_assadas/"; System.IO.Directory.CreateDirectory(P);
    foreach (var f in System.IO.Directory.GetFiles(P)) System.IO.File.Delete(f);
    string atual = null; PipaVerse.Skate.ManobraNaVaga = i => atual;
    var rel = new StringBuilder(); var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo);
    var pista = GameObject.Find("Pontos/pista_skate_vila").transform;
    var trilho = GameObject.Find("Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_rail_flatbar").transform;
    void V(float v) => typeof(PipaVerse.Skate).GetField("v", F).SetValue(sk, v);
    object Campo(string n) => typeof(PipaVerse.Skate).GetField(n, F).GetValue(sk);
    void Camera(Vector3 alvo, Vector3 de) { var d = alvo - de; rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(d.x, -d.z)); rig.GetType().GetField("pitch").SetValue(rig, -0.15f); }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + n + ".png", t.EncodeToPNG()); Object.Destroy(t); }
    IEnumerator Montar(Vector3 p, Vector3 frente) {
      if (sk.Ativo) sk.Desmontar(); yield return null;
      meu.Estacionar(p, PipaVerse.Tri.YawDe(frente)); j.Teleportar(p + Vector3.Cross(Vector3.up, frente).normalized * -0.6f); yield return new WaitForSeconds(0.5f);
      sk.AlternarMontar(true); yield return new WaitForSeconds(0.6f);
    }
    // distância vertical da malha do shape à linha de contato do trilho (vértices a ≤ 3 cm do trilho na horizontal)
    float ShapeTrilho(Vector3 a, Vector3 b) {
      var d = (b - a).normalized; float menor = 9f;
      foreach (var mf in meu.GetComponentsInChildren<MeshFilter>()) {
        if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue; var M = mf.transform.localToWorldMatrix;
        foreach (var v0 in mf.sharedMesh.vertices) {
          var v = M.MultiplyPoint3x4(v0); var p = a + d * Vector3.Dot(v - a, d); var h = v - p; float vert = h.y; h.y = 0f;
          if (h.magnitude <= 0.03f) menor = Mathf.Min(menor, vert);
        }
      }
      return menor;
    }
    IEnumerator Ar(string id) {
      atual = id; var frente = pista.right; var p = pista.TransformPoint(new Vector3(-6f, 0f, -2f));
      yield return Montar(p, frente); V(4.5f); yield return new WaitForSeconds(0.3f);
      sk.vaga = 0; bool voou = false; int fotos = 0; float t0 = Time.time; bool pousou = false;
      while (Time.time - t0 < 1.8f) {
        V(4.5f); var b = meu.transform; if (sk.NoAr) voou = true; else if (voou) pousou = true;
        Camera(b.position, b.position - Vector3.Cross(Vector3.up, frente) * 3f);
        if (sk.NoAr && fotos < 3 && Time.time - t0 > 0.12f + fotos * 0.09f) { yield return Foto($"{id}_{fotos}"); fotos++; }
        yield return null;
      }
      rel.AppendLine($"{id}: voou={voou} pousou={pousou} | fakie={Campo("fakie")} virado={Campo("shapeVirado")} | fotos {fotos}");
    }
    IEnumerator Chao(string id) {
      atual = id; var frente = pista.right; var p = pista.TransformPoint(new Vector3(-6f, 0f, -2f));
      yield return Montar(p, frente); V(3f); yield return new WaitForSeconds(0.3f);
      sk.vaga = 0; int fotos = 0; float t0 = Time.time; int noManual = 0, quadros = 0;
      while (Time.time - t0 < 2.0f) {
        V(3f); quadros++; if (Campo("anim").ToString() == "Manual") noManual++;
        var b = meu.transform; Camera(b.position, b.position - Vector3.Cross(Vector3.up, frente) * 3f);
        if (fotos < 3 && Time.time - t0 > 0.5f + fotos * 0.5f) { yield return Foto($"{id}_{fotos}"); fotos++; }
        yield return null;
      }
      if (Campo("anim").ToString() == "Manual") sk.vaga = 0;
      rel.AppendLine($"{id}: no manual em {noManual}/{quadros} quadros | fotos {fotos}");
    }
    IEnumerator Grind(string id) {
      atual = id; var a = trilho.position - trilho.forward * 2.5f; var lado = Vector3.Cross(Vector3.up, trilho.forward).normalized;
      var p = a - trilho.forward * 2.5f; p.y = pista.position.y;
      yield return Montar(p, trilho.forward); V(5f); yield return new WaitForSeconds(0.25f);
      sk.vaga = 0; float t0 = Time.time, tg = 0f; bool entrou = false; Vector3 ini = Vector3.zero, fim = Vector3.zero; int fotos = 0;
      var dist = new List<float>();
      while (Time.time - t0 < 3f) {
        bool g = (bool)Campo("grindando");
        if (g && !entrou) { entrou = true; ini = j.transform.position; }
        if (g) {
          tg += Time.deltaTime; fim = j.transform.position;
          var gA = (Vector3)Campo("gA"); var gB = (Vector3)Campo("gB"); dist.Add(ShapeTrilho(gA, gB));
          if (fotos < 3 && tg > 0.1f + fotos * 0.25f) { Camera(meu.transform.position, meu.transform.position - lado * 3f); yield return Foto($"{id}_{fotos}"); fotos++; }
        }
        yield return null;
      }
      dist.Sort(); string d = dist.Count > 0 ? $"shape acima da linha do trilho {dist[0] * 1000:0.0}..{dist[dist.Count - 1] * 1000:0.0} mm" : "sem medida";
      rel.AppendLine($"{id}: entrou no trilho={entrou} deslizou {Vector3.Distance(ini, fim):0.00} m em {tg:0.00} s | {d} | fotos {fotos}");
    }
    IEnumerator Tudo() {
      yield return new WaitForSeconds(1f);
      foreach (var id in new[] { "kickflip", "heelflip", "pop_shove_it", "shove_360", "varial_kickflip", "varial_heelflip", "hardflip", "inward_heelflip",
                                 "tre_flip", "laser_flip", "double_kickflip", "impossible", "nollie", "fs_180", "bs_180", "bigspin" }) yield return Ar(id);
      foreach (var id in new[] { "manual", "nose_manual", "casper" }) yield return Chao(id);
      foreach (var id in new[] { "grind_50_50", "grind_5_0", "nosegrind", "smith", "feeble", "crooked", "boardslide", "lipslide", "tailslide", "darkslide" }) yield return Grind(id);
      if (sk.Ativo) sk.Desmontar();
      System.IO.File.WriteAllText(P + "relatorio.txt", rel.ToString()); System.IO.File.WriteAllText(P + "pronto.txt", "ok");
    }
    j.StartCoroutine(Tudo()); return "teste iniciado";
  }
}
