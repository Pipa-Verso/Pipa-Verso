// 18/11/2026 (T14): vai a cada loja no mapa (Reelo Wear, Reelo Pipas, barbearia) e lista o que o PecasDaSala ligou; foto de dentro
using System.Collections; using System.IO; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/t14_casa_guarda_roupa";
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo"; j.StartCoroutine(Co(j)); return "ok"; }
  static IEnumerator Co(PipaVerse.Jogo j) {
    var F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
    var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
    var dlg = (PipaVerse.Demo.Dialogo)T.GetField("dialogo", F).GetValue(j);
    if (dlg != null && dlg.Ativo) dlg.Cancelar();
    if (T.GetField("interiorAtual", F).GetValue(j) as string == "casa") { T.GetMethod("SairInterior", F).Invoke(j, null); yield return new WaitForSecondsRealtime(4f); }
    var sb = new StringBuilder(); var raiz = GameObject.Find("Interiores");
    foreach (var id in new[] { "roupas", "pipas", "barbearia" })
    {
      var sala = raiz.transform.Find("Interior_" + id); var cx = PipaVerse.Mundo.PecasDaSala.CaixaDoPiso(sala);
      if (!cx.HasValue) { sb.AppendLine($"{id}: sem caixa do piso"); continue; }
      var porta = sala.Find("porta");
      var dentro = cx.Value.center; dentro.y = cx.Value.max.y + 0.05f;
      jog.Teleportar(dentro); if (porta != null) jog.Virar(PipaVerse.Tri.YawDe(porta.forward));
      yield return new WaitForSecondsRealtime(6f);
      var l = PipaVerse.Mundo.PecasDaSala.Ligadas(sala);
      sb.Append($"{id}: sala ligada={sala.gameObject.activeInHierarchy} caixa {cx.Value.min:F1}…{cx.Value.max:F1} | {l.Count} peças ligadas: ");
      foreach (var t in l) if (t != null) sb.Append($"{t.name}@{t.position:F2}[{t.gameObject.scene.name}] ");
      sb.AppendLine();
      yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot($"{PASTA}/loja_{id}.png"); yield return new WaitForSecondsRealtime(1f);
    }
    // cadeira da barbearia: o modelo T22 gira junto
    var mI = T.GetMethod("AcharCadeira", F); var mP = T.GetMethod("PorCadeira", F);
    if (mI != null && mP != null)
    {
      T.GetField("cenaPonto", F)?.SetValue(j, raiz.transform.Find("Interior_barbearia/cena"));
      bool ok = (bool)mI.Invoke(j, null);
      var giro = T.GetField("cadeiraGiro", F).GetValue(j) as Transform;
      mP.Invoke(j, new object[] { 180f + 45f });
      var mod = T.GetField("cadeiraModelo", F).GetValue(j) as Transform;
      sb.AppendLine($"cadeira: achou={ok} giro yaw={(giro != null ? giro.eulerAngles.y.ToString("F1") : "-")} modelo={(mod != null ? mod.name + " ativo=" + mod.gameObject.activeInHierarchy + " yaw=" + mod.eulerAngles.y.ToString("F1") + " pos=" + mod.position.ToString("F2") : "NÃO")}");
      yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot($"{PASTA}/loja_barbearia_cadeira_girada.png"); yield return new WaitForSecondsRealtime(1f);
      mP.Invoke(j, new object[] { 180f });
      sb.AppendLine($"cadeira de volta: modelo yaw={(mod != null ? mod.eulerAngles.y.ToString("F1") + " pos=" + mod.position.ToString("F2") : "-")}");
    }
    File.WriteAllText(PASTA + "/lojas.txt", sb.ToString());
  } }
