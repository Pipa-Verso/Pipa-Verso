// 23/11/2026 (P03): pente fino no Play — em cada ponto, depois que os setores chegam: quantos objetos de rua das cenas de setor têm
// o colisor separado no núcleo ("<nome>_colisor"), quantos estão com o colisor PRÓPRIO e o do núcleo desligado (consertado) e quantos
// continuam DUPLICADOS (os dois ligados). Foto do jogador olhando o objeto mais perto.
// Saída: production/qa/evidence/pedidos_2026-11-23/p03_bancos/areas/
using UnityEngine; using System.Collections; using System.Text; using System.Collections.Generic; using System.Linq; using System.Reflection;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/areas/";
  // nome do ponto, x, z
  static readonly (string n, float x, float z)[] PONTOS = {
    ("alameda_bancos", 727f, 372f), ("palco_bosque_bancos", 650f, 410f), ("postes_rua", 725f, 225f), ("madeira_bancos", 325f, 275f), ("banco_praca", 525f, 275f), ("pista_praca", 672f, 72f) };
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(P); System.IO.File.Delete(P + "pronto.txt");
    jogo.StartCoroutine(Tudo(jogo)); return "conferência de áreas iniciada";
  }
  static IEnumerator Tudo(PipaVerse.Jogo jogo) {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    var rel = new StringBuilder($"P03 conferência por áreas {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    var j = PipaVerse.Jogador.Atual; var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(jogo) as PipaVerse.CameraRig;
    var tipo = System.Type.GetType("PipaVerse.GTA4.ColisorDoSetorNoObjeto, Assembly-CSharp");
    int totOk = 0, totDup = 0;
    foreach (var pt in PONTOS) {
      float y = Physics.Raycast(new Vector3(pt.x, 80f, pt.z), Vector3.down, out var h0, 200f, ~0, QueryTriggerInteraction.Ignore) ? h0.point.y : 2f;
      j.Teleportar(new Vector3(pt.x, y + 1.2f, pt.z)); yield return new WaitForSeconds(16f);
      // fantasmas do núcleo por nome
      var fant = new Dictionary<string, List<Collider>>();
      foreach (var m in Object.FindObjectsByType<PipaVerse.Mundo.ColisorSetor>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
        if (!m.name.EndsWith("_colisor")) continue; var n = m.name.Substring(0, m.name.Length - 8);
        if (!fant.TryGetValue(n, out var l)) fant[n] = l = new List<Collider>(); l.AddRange(m.GetComponents<Collider>());
      }
      int ok = 0, dup = 0; GameObject maisPerto = null; float dMin = 1e9f; var exDup = new List<string>();
      foreach (var o in Object.FindObjectsByType<PipaVerse.GTA4.ObjetoDeRua>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
        if (!o.gameObject.scene.name.StartsWith("Perto_") || !fant.TryGetValue(o.name, out var fs)) continue;
        var f = fs.FirstOrDefault(c => c != null && (c.transform.position - o.transform.position).sqrMagnitude < 0.0025f);
        if (f == null) continue;
        bool proprio = tipo != null && o.GetComponent(tipo) != null && o.GetComponents<Collider>().Any(c => c.enabled && !c.isTrigger);
        if (proprio && !f.enabled) ok++; else { dup++; if (exDup.Count < 6) exDup.Add(o.name); }
        float d = Vector3.Distance(o.transform.position, j.transform.position); if (d < dMin) { dMin = d; maisPerto = o.gameObject; }
      }
      totOk += ok; totDup += dup;
      rel.AppendLine($"[{pt.n}] ({pt.x};{pt.z}): objetos de rua com colisor no núcleo carregados = {ok + dup}; consertados (colisor próprio, núcleo desligado) = {ok}; DUPLICADOS = {dup} {string.Join(",", exDup)}");
      if (maisPerto != null) {
        var bt = maisPerto.transform; var alvo = bt.position + Vector3.up * 0.6f;
        j.Teleportar(alvo + bt.forward * 3.5f + Vector3.up * 0.6f); yield return new WaitForSeconds(3f);
        var d = alvo - j.transform.position; rig.yaw = Mathf.Atan2(d.x, -d.z); rig.pitch = 0.25f; rig.distancia = 3.5f;
        yield return new WaitForSeconds(1.5f); yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + pt.n + "_" + maisPerto.name + ".png", t.EncodeToPNG()); Object.Destroy(t);
        rel.AppendLine($"  foto: {maisPerto.name} a {dMin:0.0} m do ponto");
      }
    }
    rel.AppendLine($"TOTAL: consertados {totOk}; duplicados {totDup}; ColisorDoSetorNoObjeto.Assumidos = {(tipo != null ? tipo.GetProperty("Assumidos").GetValue(null) : "-")}");
    System.IO.File.WriteAllText(P + "areas.txt", rel.ToString()); System.IO.File.WriteAllText(P + "pronto.txt", "ok");
  }
}
