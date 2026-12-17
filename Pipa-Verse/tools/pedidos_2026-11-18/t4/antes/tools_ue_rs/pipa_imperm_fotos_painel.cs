using UnityEngine; using System.Reflection; using System.Collections; using System.Linq; using System.Text;
// 18/10/2026 (só o painel da loja): em Play (depois de rodas_entrar.cs), fotos de conferência das pipas impermeáveis: painel da Reelo Pipas com as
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
    foreach (var f in System.IO.Directory.GetFiles(D)) if (System.IO.Path.GetFileName(f).StartsWith("0") && (f.Contains("01_") || f.Contains("02_")) || f.EndsWith("pronto.txt")) System.IO.File.Delete(f);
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
      System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
      System.IO.File.WriteAllText(D + "pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "fotos iniciadas";
  }
}
