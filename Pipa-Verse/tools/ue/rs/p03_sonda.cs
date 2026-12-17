// 23/11/2026 (P03 bancos quebrados): sonda no Play por setores. Modo em @MODO@:
//   "estado"  — vai à pista da Praça, descreve cada banco perto (malha, cena, colisores, fantasma "_colisor" do núcleo, corpo,
//               objetos de outra coisa dentro do volume do banco) e tira fotos de perto e como o jogador vê;
//   "bater"   — repete o estado e depois bate no banco @ALVO@ com o impulso de um skatista (70+4 kg a 8 m/s, o que o
//               SensorImpactoMundo entregaria) — usa o de um carro a 6 m/s (o que solta e quebra o banco), fotografa 0,3 / 1,5 / 4 / 12 s depois e descreve o que sobrou;
//   "ronda"   — passa pelos bancos da lista @ALVO@ (separados por |, nome exato) só fotografando de perto e de longe.
// Saída: production/qa/evidence/pedidos_2026-11-23/p03_bancos/@PASTA@/ (sonda.txt, fotos, pronto.txt)
using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Collections.Generic; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/@PASTA@/";
  const string MODO = "@MODO@", ALVO = "@ALVO@";
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(P); System.IO.File.Delete(P + "pronto.txt");
    jogo.StartCoroutine(Tudo(jogo)); return "sonda P03 " + MODO + " iniciada";
  }
  static string V(Vector3 v) => $"({v.x:0.00};{v.y:0.00};{v.z:0.00})";
  static IEnumerator Tudo(PipaVerse.Jogo jogo) {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    var rel = new StringBuilder();
    try { rel.AppendLine($"P03 sonda {MODO} {System.DateTime.Now:dd/MM HH:mm:ss} alvo={ALVO}"); } catch { }
    var j = PipaVerse.Jogador.Atual; var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo) as PipaVerse.CameraRig;
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + n + ".png", t.EncodeToPNG()); Object.Destroy(t); }
    void Olhar(Vector3 alvo, float pitch, float dist) { var d = alvo - j.transform.position; rig.yaw = Mathf.Atan2(d.x, -d.z); rig.pitch = pitch; rig.distancia = dist; }
    float Chao(Vector3 p) => Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
    IEnumerator Ir(Vector3 p, float espera) {
      if (Vector3.Distance(j.transform.position, p) > 2f) { j.Teleportar(new Vector3(p.x, p.y + 1.2f, p.z)); yield return new WaitForSeconds(espera); }
    }
    // ---------- descrição de um banco
    string Descrever(GameObject b) {
      var sb = new StringBuilder();
      var t = b.transform; var mf = b.GetComponent<MeshFilter>(); var mr = b.GetComponent<MeshRenderer>();
      sb.Append($"{b.name} cena={b.scene.name} ativo={b.activeInHierarchy} pos={V(t.position)} rot={V(t.eulerAngles)}");
      if (mf != null) sb.Append($" malha={(mf.sharedMesh != null ? mf.sharedMesh.name + "/" + mf.sharedMesh.vertexCount + "v" : "null")}");
      if (mr != null) sb.Append($" render={mr.enabled} forceOff={mr.forceRenderingOff} lote={mr.isPartOfStaticBatch} limites={V(mr.bounds.center)}±{V(mr.bounds.extents)}");
      foreach (var c in b.GetComponentsInChildren<Collider>(true)) sb.Append($" col[{c.GetType().Name} {(c.enabled ? "on" : "off")}{(c.isTrigger ? " gatilho" : "")}{(c is MeshCollider mc ? " convexo=" + mc.convex : "")}]");
      var rb = b.GetComponent<Rigidbody>(); if (rb != null) sb.Append($" corpo[cin={rb.isKinematic} v={rb.linearVelocity.magnitude:0.00}]");
      var od = b.GetComponent<PipaVerse.GTA4.ObjetoDeRua>(); if (od != null) sb.Append($" ObjetoDeRua[solto={od.Solto}]");
      var oq = b.GetComponent<PipaVerse.GTA4.ObjetoQuebravel>(); if (oq != null) sb.Append($" Quebravel[quebrado={oq.Quebrado}]");
      return sb.ToString();
    }
    List<GameObject> Bancos(Vector3 c, float raio) {
      var l = new List<GameObject>();
      foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
        var g = mr.gameObject; var n = g.name;
        if (!(n.StartsWith("Banco") || n.StartsWith("banco"))) continue;
        if (n.EndsWith("_colisor")) continue;
        if (Vector3.Distance(g.transform.position, c) < raio) l.Add(g);
      }
      return l.OrderBy(g => g.name).ToList();
    }
    void Fantasmas(Vector3 c, float raio) {
      foreach (var col in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
        if (!col.name.EndsWith("_colisor") || !col.name.StartsWith("Banco")) continue;
        if (Vector3.Distance(col.transform.position, c) > raio) continue;
        rel.AppendLine($"  FANTASMA {col.name} cena={col.gameObject.scene.name} {col.GetType().Name} on={col.enabled && col.gameObject.activeInHierarchy} pos={V(col.transform.position)} rot={V(col.transform.eulerAngles)} limites={V(col.bounds.center)}±{V(col.bounds.extents)}");
      }
    }
    void Intrusos(GameObject b) {
      // renderizadores visíveis de OUTRA coisa dentro do volume do banco (pedaços, cópia média, duplicata)
      var mr0 = b.GetComponent<MeshRenderer>(); if (mr0 == null) return;
      var caixa = mr0.bounds; caixa.Expand(0.1f); int n = 0;
      foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
        if (r == mr0 || !r.enabled || r.forceRenderingOff || r.transform.IsChildOf(b.transform)) continue;
        if (r is SkinnedMeshRenderer) continue;
        if (!caixa.Intersects(r.bounds)) continue;
        var sz = r.bounds.size; if (sz.x > 20f || sz.z > 20f) continue;   // chão
        rel.AppendLine($"    dentro do volume: {r.name} cena={r.gameObject.scene.name} pai={(r.transform.parent != null ? r.transform.parent.name : "-")} limites={V(r.bounds.center)}±{V(r.bounds.extents)}");
        n++;
      }
      if (n == 0) rel.AppendLine("    dentro do volume: nada além do próprio banco");
    }
    // ---------- ida
    var centro = new Vector3(672f, 0.1f, 66f);
    float yc = Chao(centro); if (float.IsNaN(yc)) yc = 0.1f;
    if (PipaVerse.Skate.FrenteTeste != null) PipaVerse.Skate.FrenteTeste = null;
    yield return Ir(new Vector3(672f, yc, 76f), 25f);
    for (int k = 0; k < 20 && Bancos(centro, 30f).Count == 0; k++) yield return new WaitForSeconds(2f);
    var lista = Bancos(centro, 30f);
    rel.AppendLine($"bancos a 30 m de {V(centro)}: {lista.Count}");
    foreach (var b in lista) { rel.AppendLine("  " + Descrever(b)); Intrusos(b); }
    Fantasmas(centro, 30f);
    rel.AppendLine($"pedaços vivos (GerentePedacos): {PipaVerse.GTA4.GerentePedacos.Vivos}");
    { var tc = System.Type.GetType("PipaVerse.GTA4.ColisorDoSetorNoObjeto, Assembly-CSharp"); rel.AppendLine("objetos que assumiram o colisor do núcleo (ColisorDoSetorNoObjeto.Assumidos): " + (tc != null ? tc.GetProperty("Assumidos").GetValue(null).ToString() : "componente não existe (antes do conserto)")); }
    // fotos: como o jogador vê (câmera padrão, atrás do jogador olhando os bancos) e de perto de cada banco
    Olhar(new Vector3(676f, 0.5f, 69f), 0.28f, 5.5f); yield return new WaitForSeconds(1.5f); yield return Foto("00_jogador_ve_bancos_pista");
    if (MODO == "ronda") {
      foreach (var nome in ALVO.Split('|')) {
        var b = Bancos(centro, 400f).FirstOrDefault(g => g.name == nome && g.activeInHierarchy);
        if (b == null) { rel.AppendLine($"[{nome}] não achado/ativo"); continue; }
        var bt = b.transform; var frente = bt.forward;   // o assento olha para +z local
        yield return Ir(bt.position + frente * 3.2f, 12f);
        Olhar(bt.position + Vector3.up * 0.4f, 0.35f, 2.6f); yield return new WaitForSeconds(1.2f); yield return Foto($"{nome}_perto");
        Olhar(bt.position + Vector3.up * 0.4f, 0.12f, 5.5f); yield return new WaitForSeconds(1.2f); yield return Foto($"{nome}_jogador");
        rel.AppendLine("  " + Descrever(b)); Intrusos(b);
      }
    }
    foreach (var b in lista) {
      if (!b.activeInHierarchy) continue;
      var bt = b.transform; var frente = bt.forward;
      yield return Ir(bt.position + frente * 3.2f, 3f);
      Olhar(bt.position + Vector3.up * 0.4f, 0.35f, 2.6f); yield return new WaitForSeconds(1.2f); yield return Foto($"01_perto_{b.name}");
    }
    if (MODO == "bater") {
      string alvoNome = ALVO.Split('@')[0]; float impPedido = ALVO.Contains("@") ? float.Parse(ALVO.Split('@')[1], System.Globalization.CultureInfo.InvariantCulture) : -1f;
      var b = lista.FirstOrDefault(g => g.name == alvoNome);
      if (b == null) rel.AppendLine($"ALVO {ALVO} não achado");
      else {
        var bt = b.transform; var lado = bt.right;
        yield return Ir(bt.position + bt.forward * 3.5f + lado * 1.5f, 4f);
        Olhar(bt.position + Vector3.up * 0.4f, 0.3f, 4f); yield return new WaitForSeconds(1f); yield return Foto("10_antes");
        var col = b.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.enabled && !c.isTrigger);
        rel.AppendLine($"\nBATIDA em {b.name}: colisor do próprio banco = {(col != null ? col.GetType().Name : "NENHUM")}");
        if (col != null) {
          float imp = impPedido > 0f ? impPedido : PipaVerse.GTA4.ImpactoMundo.ImpulsoChoque(1200f, 120f, 6f, 0.3f);   // carro a 6 m/s (SensorImpactoMundo: massa 1200, e 0,3)
          var ponto = col.ClosestPoint(bt.position + bt.forward * 1f + Vector3.up * 0.4f);
          PipaVerse.GTA4.ImpactoMundo.Aplicar(col, imp, ponto, -bt.forward, j.gameObject);
          rel.AppendLine($"  impulso {imp:0} N·s no ponto {V(ponto)}");
        }
        foreach (var (tq, nm) in new[] { (0.3f, "11_0s3"), (1.2f, "12_1s5"), (2.5f, "13_4s"), (8f, "14_12s") }) {
          yield return new WaitForSeconds(tq); yield return Foto(nm);
          rel.AppendLine($"  t={nm}: " + (b != null ? Descrever(b) : "banco destruído") + $" | pedaços vivos {PipaVerse.GTA4.GerentePedacos.Vivos}");
        }
        if (b != null) Intrusos(b);
        if (bt != null) {
          var bp = bt.position;
          foreach (var dx in new[] { -0.6f, 0f, 0.6f }) {
            var o = bp + bt.right * dx + Vector3.up * 2.5f;
            if (Physics.Raycast(o, Vector3.down, out var hh, 4f, ~0, QueryTriggerInteraction.Ignore))
              rel.AppendLine($"  raio de cima em x{dx:+0.0;-0.0;0} m do banco: bate em {hh.collider.name} (cena {hh.collider.gameObject.scene.name}) a y={hh.point.y:0.00} (chão ~{bp.y:0.00})");
          }
        }
        Fantasmas(bt != null ? bt.position : centro, 3f);
        foreach (var pd in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
          if (pd.transform.parent != null && pd.transform.parent.name == "GTA4_Pedacos")
            rel.AppendLine($"    pedaço {pd.name} pos={V(pd.position)} v={pd.linearVelocity.magnitude:0.00} dormindo={pd.IsSleeping()}");
      }
    }
    System.IO.File.WriteAllText(P + "sonda.txt", rel.ToString());
    System.IO.File.WriteAllText(P + "pronto.txt", "ok");
  }
}
