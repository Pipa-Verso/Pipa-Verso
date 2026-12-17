using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems; using System.Collections.Generic; using System.Reflection; using Newtonsoft.Json.Linq;
// T10 (21/10/2026): zoom do mapa grande (M). Monta o mapa completo NUM CANVAS TEMPORÁRIO em modo de edição (fora do Play, nada é
// salvo na cena: tudo HideAndDontSave e apagado no fim), renderiza para PNG e mede. ARG = antes | depois
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T10_zoom_mapa/provas/";
  static Camera uiCam; static RenderTexture rt;
  static string Foto(string nome) {
    Canvas.ForceUpdateCanvases(); uiCam.Render();
    RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = null;
    var f = PASTA + nome + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); Object.DestroyImmediate(t); return f;
  }
  public static string Run() {
    string modo = "depois";
    if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
    System.IO.Directory.CreateDirectory(PASTA);
    var log = new System.Text.StringBuilder();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (jogo == null) return "sem Jogo na cena";
    var raiz = new GameObject("t10_tmp"); raiz.hideFlags = HideFlags.HideAndDontSave; PipaVerse.UI.FotoAerea foto = null;
    try {
      // ---- foto aérea igual à do jogo (Jogo.cs:162)
      foto = new PipaVerse.UI.FotoAerea(-1030, 235, -330, 615, 4096, raiz.transform);
      var camF = (Camera)typeof(PipaVerse.UI.FotoAerea).GetField("cam", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(foto);
      foto.Capturar(); camF.Render(); foto.Update(); foto.Update();
      log.AppendLine($"foto pronta={foto.pronta} {foto.largura}x{foto.altura}");
      // ---- canvas como o HUD (HudUI.cs:52), mas em ScreenSpaceCamera para dar para renderizar em PNG
      rt = new RenderTexture(1920, 1080, 24); rt.Create();
      var cgo = new GameObject("cam_ui"); cgo.hideFlags = HideFlags.HideAndDontSave; cgo.transform.position = new Vector3(0, -5000, 0);
      uiCam = cgo.AddComponent<Camera>(); uiCam.orthographic = true; uiCam.nearClipPlane = 0.1f; uiCam.farClipPlane = 10f; uiCam.clearFlags = CameraClearFlags.SolidColor; uiCam.backgroundColor = new Color(0.25f, 0.3f, 0.25f); uiCam.targetTexture = rt;
      var go = new GameObject("HUD_t10", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 5;
      go.transform.SetParent(raiz.transform, false);
      var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = uiCam; canvas.planeDistance = 1f;
      var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
      typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(sc, null);
      // ---- lugares e ícones como o Jogo (Jogo.cs:163-168)
      var m = JObject.Parse(jogo.GetType().GetField("manifesto", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(jogo) is TextAsset ta ? ta.text : "{}");
      var pois = new List<PipaVerse.UI.GpsMapa.Poi>();
      foreach (JObject p in (JArray)m["pontos"]["pois"]) pois.Add(new PipaVerse.UI.GpsMapa.Poi { id = (string)p["id"], nome = (string)p["name"], tipo = (string)p["tipo"], pos = new Vector3(-(float)p["pos"][0], (float)p["pos"][1], (float)p["pos"][2]) });
      var sprites = new Dictionary<string, Sprite>(); foreach (var t in jogo.icones) if (t != null) sprites[t.name] = PipaVerse.UI.UIUtil.SpriteDe(t);
      var gps = raiz.AddComponent<PipaVerse.UI.GpsMapa>();
      gps.Configurar(canvas, foto, pois, (x, z) => 0f, sprites);
      var jogador = new Vector3(-9f, 0f, 282f);   // jogador na praça da Laje Nova
      var est = new PipaVerse.UI.GpsMapa.Estado { player = jogador, yaw = 0f };
      gps.Abrir(true); gps.Atualizar(est);
      var T = typeof(PipaVerse.UI.GpsMapa);
      var fullImg = (RectTransform)T.GetField("fullImg", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
      var clique = fullImg.GetComponent<PipaVerse.UI.CliqueMapa>();
      log.AppendLine($"lugares {pois.Count}; mapa {fullImg.rect.width:F0}x{fullImg.rect.height:F0} (unid. do canvas, escala {canvas.scaleFactor:F2})");
      log.AppendLine("foto: " + Foto(modo + "_1_mapa_aberto"));
      var tZoom = T.GetProperty("Zoom");
      Vector2 Tela(Vector3 mundo) {   // posição na tela (px) de um ponto do mundo, pelo próprio mapa
        var r = fullImg.rect; var px = foto.ParaPixel(mundo);
        var loc = new Vector2(px.x * r.width / foto.largura - r.width / 2f, r.height / 2f - px.y * r.height / foto.altura);
        return RectTransformUtility.WorldToScreenPoint(uiCam, fullImg.TransformPoint(loc));
      }
      PointerEventData Ev(Vector2 pos, Vector2 delta, Vector2 rolar) => new PointerEventData(null) { position = pos, delta = delta, scrollDelta = rolar };
      var alvo = new Vector3(771f, 0f, -40f);   // Praça do Vento (centro, Bairros em GpsMapa.cs)
      var s0 = Tela(alvo);
      // roda do mouse sobre a Praça do Vento: 5 cliques para frente, PELO MESMO CAMINHO do jogo (IScrollHandler da foto)
      var onScroll = typeof(PipaVerse.UI.CliqueMapa).GetMethod("OnScroll");
      if (onScroll == null || tZoom == null) { log.AppendLine("ANTES: GpsMapa/CliqueMapa não têm zoom (sem OnScroll, sem Zoom) — a roda do mouse não faz nada no mapa."); return log.ToString(); }
      for (int i = 0; i < 5; i++) onScroll.Invoke(clique, new object[] { Ev(s0, Vector2.zero, new Vector2(0, 1)) });
      gps.Atualizar(est);
      var s1 = Tela(alvo);
      log.AppendLine($"5 cliques da roda sobre a Praça do Vento: zoom {(float)tZoom.GetValue(gps):F2}x; a praça estava em {s0} px e ficou em {s1} px (desvio {Vector2.Distance(s0, s1):F1} px: o zoom é centrado no cursor)");
      log.AppendLine($"mapa agora {fullImg.rect.width:F0}x{fullImg.rect.height:F0}");
      var marcas = (RectTransform)T.GetField("fullMarks", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
      var ic = marcas.GetChild(0) as RectTransform; float lado = ic.sizeDelta.x * canvas.scaleFactor;
      log.AppendLine($"ícone dos lugares: {ic.sizeDelta.x:F0} unid. = {lado:F0} px na tela 1920x1080 (igual no zoom 1x)");
      log.AppendLine("foto: " + Foto(modo + "_2_zoom_praca_do_vento"));
      // arrastar: 300 px para a esquerda e 150 para cima (botão esquerdo segurado) — pelo IDragHandler da foto
      var down = typeof(PipaVerse.UI.CliqueMapa).GetMethod("OnPointerDown"); var bd = typeof(PipaVerse.UI.CliqueMapa).GetMethod("OnBeginDrag"); var dr = typeof(PipaVerse.UI.CliqueMapa).GetMethod("OnDrag");
      var pos = s1; down.Invoke(clique, new object[] { Ev(pos, Vector2.zero, Vector2.zero) }); bd.Invoke(clique, new object[] { Ev(pos, Vector2.zero, Vector2.zero) });
      for (int i = 0; i < 10; i++) { var d = new Vector2(-30, 15); pos += d; dr.Invoke(clique, new object[] { Ev(pos, d, Vector2.zero) }); }
      var s2 = Tela(alvo);
      log.AppendLine($"arrastou (-300,+150) px: a praça foi de {s1} para {s2} (andou {s2 - s1})");
      // clique depois de arrastar NÃO marca ponto
      int wp0 = gps.waypoints.Count; clique.OnPointerClick(Ev(pos, Vector2.zero, Vector2.zero));
      log.AppendLine($"soltar o arrasto não marcou ponto: pontos {wp0} -> {gps.waypoints.Count}");
      gps.Atualizar(est);
      log.AppendLine("foto: " + Foto(modo + "_3_arrastado"));
      // limite: arrasta muito para fora e dá zoom máximo no canto — a foto nunca sai da moldura
      var mold = (RectTransform)fullImg.parent;
      down.Invoke(clique, new object[] { Ev(pos, Vector2.zero, Vector2.zero) }); bd.Invoke(clique, new object[] { Ev(pos, Vector2.zero, Vector2.zero) });
      for (int i = 0; i < 40; i++) { var d = new Vector2(200, -200); pos += d; dr.Invoke(clique, new object[] { Ev(pos, d, Vector2.zero) }); }
      for (int i = 0; i < 30; i++) onScroll.Invoke(clique, new object[] { Ev(RectTransformUtility.WorldToScreenPoint(uiCam, mold.TransformPoint(mold.rect.min)) + new Vector2(5, 5), Vector2.zero, new Vector2(0, 1)) });
      gps.Atualizar(est);
      var cI = new Vector3[4]; var cM = new Vector3[4]; fullImg.GetWorldCorners(cI); mold.GetWorldCorners(cM);
      float folga = Mathf.Min(cM[0].x - cI[0].x, cM[0].y - cI[0].y, cI[2].x - cM[2].x, cI[2].y - cM[2].y);
      log.AppendLine($"arrastou 8000 px para fora + 30 cliques no canto: zoom {(float)tZoom.GetValue(gps):F2}x (máx.), menor folga foto×moldura {folga:F4} (≥ 0 = a foto cobre a moldura inteira, nunca aparece vazio)");
      log.AppendLine("foto: " + Foto(modo + "_4_limite_canto_zoom_max"));
      for (int i = 0; i < 40; i++) onScroll.Invoke(clique, new object[] { Ev(s0, Vector2.zero, new Vector2(0, -1)) });
      gps.Atualizar(est);
      fullImg.GetWorldCorners(cI);
      log.AppendLine($"40 cliques para trás: zoom {(float)tZoom.GetValue(gps):F2}x (mín.), foto {fullImg.rect.width:F0}x{fullImg.rect.height:F0}, centro desloc. {fullImg.anchoredPosition}");
      // +/− e controle: o mesmo método do teclado/gatilhos (ZoomContinuo) por 1 s
      var zc = T.GetMethod("ZoomContinuo", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
      for (int i = 0; i < 60; i++) zc.Invoke(gps, new object[] { 1f, 1f / 60f });
      log.AppendLine($"tecla + segurada 1 s: zoom {(float)tZoom.GetValue(gps):F2}x");
      for (int i = 0; i < 30; i++) zc.Invoke(gps, new object[] { -1f, 1f / 60f });
      log.AppendLine($"tecla − segurada 0,5 s: zoom {(float)tZoom.GetValue(gps):F2}x");
      gps.Atualizar(est);
      log.AppendLine("foto: " + Foto(modo + "_5_teclado"));
      // minimapa intacto
      var mini = (RectTransform)T.GetField("mini", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
      log.AppendLine($"minimapa: {mini.sizeDelta} âncora {mini.anchorMin} (inalterado)");
    } catch (System.Exception e) { log.AppendLine("EXCEÇÃO " + e); }
    finally {
      if (uiCam != null) { uiCam.targetTexture = null; Object.DestroyImmediate(uiCam.gameObject); }
      if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
      if (foto != null && foto.textura != null) { foto.textura.Release(); Object.DestroyImmediate(foto.textura); }
      Object.DestroyImmediate(raiz);
    }
    return log.ToString();
  }
}
