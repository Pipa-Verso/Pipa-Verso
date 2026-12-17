using UnityEngine; using System.Reflection; using System.Collections; using System.Linq; using System.Text;
// 18/10/2026: em Play (depois de rodas_entrar.cs), fotos de conferência das pipas impermeáveis: painel da Reelo Pipas com as
// de plástico e tecido expostas, menu da loja com os ícones, e a pipa equipada voando (plástico e tecido). Mexe no estado SÓ em
// memória (save copiado antes e devolvido depois). Grava em tools/ue/fotos_pipa_impermeavel.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  public static string Run() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem jogo";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    string D = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_pipa_impermeavel/"; System.IO.Directory.CreateDirectory(D);
    foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    var rel = new StringBuilder();
    var rig = G(jogo, "rig");
    IEnumerator Foto(string nome) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Olhar(Vector3 pos, Vector3 alvo, float pitch, float dist, float s) {
      float y = pos.y; foreach (var h in Physics.RaycastAll(new Vector3(pos.x, pos.y + 2.5f, pos.z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore)) if (!h.collider.isTrigger) { y = h.point.y; break; }
      j.Teleportar(new Vector3(pos.x, y + 0.1f, pos.z)); var fr = new Vector3(alvo.x - pos.x, 0, alvo.z - pos.z).normalized;
      j.Virar(PipaVerse.Tri.YawDe(fr));
      for (float t = 0; t < s; t += Time.deltaTime) { rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(fr.x, -fr.z)); rig.GetType().GetField("pitch").SetValue(rig, pitch);
        var fd = rig.GetType().GetField("distancia"); if (fd != null) fd.SetValue(rig, dist); yield return null; } }
    IEnumerator Rot() {
      yield return Esperar(2f);
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
      var estado = (PipaVerse.Demo.EstadoDemo)G(jogo, "estado");
      // ---------------- painel da Reelo Pipas (dentro da loja, olhando a parede das pipas em x = 29,72)
      var gr = GameObject.Find("PF_Shop_ReeloPipas")?.transform.Find("Pipas_Realistas");
      if (gr) foreach (Transform t in gr) { var d = t.GetComponent<PipaVerse.PipaDecorativa>(); if (d.material != PipaVerse.MaterialPipa.Papel) rel.AppendLine($"exposta {t.name}: {d.material} filhos={t.childCount}"); }
      yield return Olhar(new Vector3(27.4f, 0.2f, 53.1f), new Vector3(29.7f, 1.8f, 53.1f), 0.12f, 1.6f, 2.5f); yield return Foto("01_loja_painel");
      yield return Olhar(new Vector3(28.3f, 0.2f, 53.6f), new Vector3(29.7f, 2.1f, 53.4f), 0.22f, 1.2f, 2f); yield return Foto("02_loja_painel_perto");
      // ---------------- menu da loja: ícones das pipas de plástico e de tecido
      var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
      estado.reeloCoins = Mathf.Max(estado.reeloCoins, 5000);
      inv.Abrir("pipas"); yield return Esperar(1f);
      var plast = PipaVerse.Demo.Catalogo.De("pipa_plastico_vermelho"); var tec = PipaVerse.Demo.Catalogo.De("pipa_tecido_bicolor");
      M(inv, "Selecionar", plast); yield return Esperar(0.3f);
      var rolar = (UnityEngine.UI.ScrollRect)G(inv, "rolar"); rolar.verticalNormalizedPosition = 0f; yield return Esperar(20f);   // ícones renderizam um por vez
      yield return Foto("03_menu_loja_plastico");
      M(inv, "Selecionar", tec); yield return Esperar(0.3f); rolar.verticalNormalizedPosition = 0f; yield return Esperar(2f);
      yield return Foto("04_menu_loja_tecido");
      inv.Fechar(); yield return Esperar(0.5f);
      // ---------------- pipa equipada voando: plástico e tecido (equipa só em memória)
      var eq = estado.equip; var p = PipaVerse.Demo.Equip.PipaEquipada(eq);
      var pipa = (PipaVerse.Pipa)G(jogo, "pipa");
      Vector3 praca = (Vector3)G(jogo, "praca");
      foreach (var (sk, nome) in new[] { ("pipa_plastico_azul", "05_voando_plastico_azul"), ("pipa_tecido_bicolor", "06_voando_tecido_bicolor") }) {
        if (p == null) { rel.AppendLine("sem pipa equipada"); break; }
        p.skin = sk; p.material = PipaVerse.Demo.Catalogo.De(sk).material; M(jogo, "AplicarPipaEquipada");
        rel.AppendLine($"{sk}: ItemEq.material={p.material} Impermeavel={p.Impermeavel} pipa.MaterialAtual={pipa.MaterialAtual}");
        j.Teleportar(praca + Vector3.up * 0.3f); yield return Esperar(1.5f);
        pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f);
        pipa.Lancar(j.PosicaoMao()); S(jogo, "empinando", true);
        for (int tent = 0; tent < 3; tent++) {   // se a rajada derrubar, relança (como o jogador faria)
          if (pipa.state != PipaVerse.EstadoPipa.Voando) { pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f); pipa.Lancar(j.PosicaoMao()); S(jogo, "empinando", true); }
          for (int k = 0; k < 3 && pipa.state == PipaVerse.EstadoPipa.Voando; k++) { PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(0.4f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.2f); }
          yield return Esperar(1f);
          if (pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() > 5f) break; }
        // câmera do jogo olhando para a pipa
        var dir = (pipa.position - j.transform.position); var dh = new Vector3(dir.x, 0, dir.z).normalized;
        for (float t = 0; t < 1.2f; t += Time.deltaTime) { rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(dh.x, -dh.z)); rig.GetType().GetField("pitch").SetValue(rig, Mathf.Clamp(Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * 0.75f, 0.05f, 0.9f)); yield return null; }
        yield return Foto(nome);
        var vela = pipa.position; string mats = "";
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name == "Vela" && (r.bounds.center - vela).sqrMagnitude < 4f) mats += r.sharedMaterial?.name + ";";
        rel.AppendLine($"   estado {pipa.state} linha {pipa.lineLength:F1} m altura {pipa.AlturaAcimaDaMao():F1} m materiais da vela: {mats}");
        pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(1f);
      }
      System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
      System.IO.File.WriteAllText(D + "pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "fotos iniciadas";
  }
}
