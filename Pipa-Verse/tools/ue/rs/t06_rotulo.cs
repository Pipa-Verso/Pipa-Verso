// 06/12 prova CQ item 4 (sem gravar): rótulo de metros só com a pipa visível. Uma pipa da turma presa 8 m ATRÁS de um objeto do
// cenário (raio da câmera bate nele) e outra no céu aberto, as duas na tela; mede MetrosPipa.Ocultos e se cada uma tem rótulo; foto.
using UnityEngine; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/provas/";
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j); var cam = rig.camera;
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var ks = new List<PipaVerse.Pipa>();
    foreach (var e in (IList)G(mis, "praca_")) if ((int)G(e, "grupo") == 2) ks.Add((PipaVerse.Pipa)G(e, "kite"));
    var v = ks.Where(k => k.state == PipaVerse.EstadoPipa.Voando).ToList(); if (v.Count < 2) return "poucas";
    // procura, perto do centro da tela, um ponto do cenário a 20–120 m (o raio da câmera bate)
    Vector3 atras = Vector3.zero, aberto = Vector3.zero; bool achou = false;
    for (float y = 0.45f; y <= 0.6f && !achou; y += 0.03f) for (float x = 0.3f; x <= 0.7f && !achou; x += 0.05f) {
      var r = cam.ViewportPointToRay(new Vector3(x, y, 0)); if (Physics.Raycast(r, out var h, 120f, PipaVerse.Tri.MascaraCenario) && h.distance > 20f) { atras = h.point + r.direction * 8f; achou = true; } }
    if (!achou) return "nenhum cenário no meio da tela";
    var ra = cam.ViewportPointToRay(new Vector3(0.5f, 0.8f, 0)); aberto = ra.origin + ra.direction * 60f;
    j.StartCoroutine(R(v[0], v[1], atras, aberto, cam)); return $"atrás em {atras:F0}, aberto em {aberto:F0}";
  }
  static IEnumerator R(PipaVerse.Pipa a, PipaVerse.Pipa b, Vector3 atras, Vector3 aberto, Camera cam) {
    var mp = Object.FindFirstObjectByType<PipaVerse.UI.MetrosPipa>(); var mem = mp.GetType().GetField("memoria", F);
    for (float t = 0; t < 4f; t += Time.deltaTime) { a.position = atras; b.position = aberto; a.velocity = b.velocity = Vector3.zero; yield return null; }
    yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(DIR + "i4_rotulo_atras_de_casa.png");
    var memo = (IDictionary)mem.GetValue(mp); string est(PipaVerse.Pipa p) { if (!memo.Contains(p)) return "sem memória"; var m = memo[p]; return "oculto=" + G(m, "oculto"); }
    Debug.Log($"[T06l] Ocultos={mp.Ocultos} | pipa atrás do cenário: {est(a)} tela {cam.WorldToViewportPoint(a.position):F2} | pipa no céu aberto: {est(b)} tela {cam.WorldToViewportPoint(b.position):F2}");
    Debug.Log("[T06l] fim"); } }
