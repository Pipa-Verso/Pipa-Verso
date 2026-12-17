using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems; using System.Collections.Generic; using System.Reflection; using Newtonsoft.Json.Linq;
// T10 2a tentativa (21/10/2026): zoom do mapa grande testado em cima do GpsMapa.cs ATUAL. A roda passa pelo caminho real:
// InputSystemUIInputModule (scrollDeltaPerTick padrao = 6, a mesma conta do OnScrollCallback) -> ExecuteEvents.ExecuteHierarchy
// (scrollHandler) -> CliqueMapa.OnScroll, com EventSystem.current.currentInputModule = modulo real. Nada fica salvo (HideAndDontSave).
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T10_zoom_mapa/provas2/";
  static Camera uiCam; static RenderTexture rt;
  static string Foto(string nome) {
    Canvas.ForceUpdateCanvases(); uiCam.Render();
    RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = null;
    var f = PASTA + nome + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); Object.DestroyImmediate(t); return f;
  }
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
    if (UnityEditor.EditorApplication.isCompiling) return "ERRO: compilando";
    System.IO.Directory.CreateDirectory(PASTA);
    var log = new System.Text.StringBuilder();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (jogo == null) return "sem Jogo na cena";
    var raiz = new GameObject("t10_tmp"); raiz.hideFlags = HideFlags.HideAndDontSave; PipaVerse.UI.FotoAerea foto = null;
    List<EventSystem> lista = null; EventSystem esTmp = null;
    try {
      foto = new PipaVerse.UI.FotoAerea(-1030, 235, -330, 615, 4096, raiz.transform);
      var camF = (Camera)typeof(PipaVerse.UI.FotoAerea).GetField("cam", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(foto);
      foto.Capturar(); camF.Render(); foto.Update(); foto.Update();
      log.AppendLine($"foto pronta={foto.pronta} {foto.largura}x{foto.altura}");
      // EventSystem + modulo REAL do Input System, como o HudUI.cs:64 cria (padrao, sem mudar scrollDeltaPerTick)
      var esGo = new GameObject("es_t10", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule)); esGo.hideFlags = HideFlags.HideAndDontSave; esGo.transform.SetParent(raiz.transform, false);
      var es = esGo.GetComponent<EventSystem>(); var mod = esGo.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
      lista = (List<EventSystem>)typeof(EventSystem).GetField("m_EventSystems", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
      lista.Insert(0, es); esTmp = es;   // fora do Play o OnEnable não registra: põe na frente da lista (EventSystem.current = es)
      typeof(EventSystem).GetField("m_CurrentInputModule", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(es, mod);   // ActivateModule exige Play
      var tIS = typeof(UnityEngine.InputSystem.InputSystem);
      var pWheel = tIS.GetProperty("scrollWheelDeltaPerTick", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
      float rodaCrua = pWheel != null ? (float)pWheel.GetValue(null) : 1f;
      log.AppendLine($"modulo atual = {(EventSystem.current.currentInputModule != null ? EventSystem.current.currentInputModule.GetType().Name : "null")}; scrollDeltaPerTick = {mod.scrollDeltaPerTick}; delta cru por clique (InputSystem.scrollWheelDeltaPerTick) = {rodaCrua}");
      rt = new RenderTexture(1920, 1080, 24); rt.Create();
      var cgo = new GameObject("cam_ui"); cgo.hideFlags = HideFlags.HideAndDontSave; cgo.transform.position = new Vector3(0, -5000, 0);
      uiCam = cgo.AddComponent<Camera>(); uiCam.orthographic = true; uiCam.nearClipPlane = 0.1f; uiCam.farClipPlane = 10f; uiCam.clearFlags = CameraClearFlags.SolidColor; uiCam.backgroundColor = new Color(0.25f, 0.3f, 0.25f); uiCam.targetTexture = rt;
      var go = new GameObject("HUD_t10", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 5;
      go.transform.SetParent(raiz.transform, false);
      var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = uiCam; canvas.planeDistance = 1f;
      var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
      typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(sc, null);
      var m = JObject.Parse(jogo.GetType().GetField("manifesto", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(jogo) is TextAsset ta ? ta.text : "{}");
      var pois = new List<PipaVerse.UI.GpsMapa.Poi>();
      foreach (JObject p in (JArray)m["pontos"]["pois"]) pois.Add(new PipaVerse.UI.GpsMapa.Poi { id = (string)p["id"], nome = (string)p["name"], tipo = (string)p["tipo"], pos = new Vector3(-(float)p["pos"][0], (float)p["pos"][1], (float)p["pos"][2]) });
      var sprites = new Dictionary<string, Sprite>(); foreach (var t in jogo.icones) if (t != null) sprites[t.name] = PipaVerse.UI.UIUtil.SpriteDe(t);
      var gps = raiz.AddComponent<PipaVerse.UI.GpsMapa>();
      gps.Configurar(canvas, foto, pois, (x, z) => 0f, sprites);
      var jogador = new Vector3(-9f, 0f, 282f);
      var est = new PipaVerse.UI.GpsMapa.Estado { player = jogador, yaw = 0f };
      log.AppendLine($"MapaAberto antes de abrir = {PipaVerse.UI.GpsMapa.MapaAberto}");
      gps.Abrir(true); gps.Atualizar(est);
      log.AppendLine($"MapaAberto depois de abrir = {PipaVerse.UI.GpsMapa.MapaAberto} (EntradaLuta zera golpes e trava LT enquanto true)");
      var T = typeof(PipaVerse.UI.GpsMapa);
      var fullImg = (RectTransform)T.GetField("fullImg", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
      var marcas = (RectTransform)T.GetField("fullMarks", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
      var fullRota = (PipaVerse.UI.LinhaUI)T.GetField("fullRota", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
      var clique = fullImg.GetComponent<PipaVerse.UI.CliqueMapa>();
      System.Func<Vector3, Vector2> Tela = (mundo) => {
        var r = fullImg.rect; var px = foto.ParaPixel(mundo);
        var loc = new Vector2(px.x * r.width / foto.largura - r.width / 2f, r.height / 2f - px.y * r.height / foto.altura);
        return RectTransformUtility.WorldToScreenPoint(uiCam, fullImg.TransformPoint(loc));
      };
      // rota laranja + ponto marcado: Praca do Vento
      var alvo = new Vector3(735f, 0f, -75f);   // ponto na Praça do Vento, fora do rótulo do bairro
      gps.waypoints.Clear(); gps.waypoints.Add(alvo); T.GetMethod("RotaMudou", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(gps, null);
      gps.Atualizar(est);
      log.AppendLine($"rota: {fullRota.pontos.Count} pontos na linha laranja, espessura {fullRota.espessura} unid. (= {fullRota.espessura * canvas.scaleFactor:F1} px)");
      log.AppendLine("foto: " + Foto("v2_1_rota_zoom1x"));
      var tZoom = T.GetProperty("Zoom");
      System.Func<float> Z = () => (float)tZoom.GetValue(gps);
      var s0 = Tela(alvo);
      // roda REAL: um clique = delta cru; o modulo converte como no OnScrollCallback e despacha por ExecuteHierarchy
      System.Action<Vector2, float> Roda = (pos, cliques) => {
        var ev = new PointerEventData(es) { position = pos, scrollDelta = (new Vector2(0, cliques * rodaCrua) / rodaCrua) * mod.scrollDeltaPerTick, pointerEnter = fullImg.gameObject };
        var alvoH = ExecuteEvents.GetEventHandler<IScrollHandler>(ev.pointerEnter);
        ExecuteEvents.ExecuteHierarchy(alvoH, ev, ExecuteEvents.scrollHandler);
      };
      var linha = new System.Text.StringBuilder("zoom por clique da roda (scrollDelta.y = " + mod.scrollDeltaPerTick + " por clique, como chega no jogo): ");
      for (int i = 1; i <= 7; i++) { Roda(Tela(alvo), 1f); linha.Append($"{i}->{Z():F3}x  "); }
      log.AppendLine(linha.ToString());
      gps.Atualizar(est);
      var s1 = Tela(alvo);
      log.AppendLine($"a Praca do Vento estava em {s0} px e com zoom {Z():F2}x esta em {s1} px (desvio {Vector2.Distance(s0, s1):F1} px)");
      var wp = (RectTransform)marcas.GetChild(0);
      var wpTela = RectTransformUtility.WorldToScreenPoint(uiCam, wp.position);
      log.AppendLine($"marcador do ponto: na tela {wpTela} px; ponto do mundo {s1} px; erro {Vector2.Distance(wpTela, s1):F1} px; tamanho {wp.sizeDelta.x:F0} unid. = {wp.sizeDelta.x * canvas.scaleFactor:F0} px");
      log.AppendLine($"rota com zoom: {fullRota.pontos.Count} pontos, espessura {fullRota.espessura} unid. (= {fullRota.espessura * canvas.scaleFactor:F1} px), escala relativa {fullRota.rectTransform.lossyScale.x / fullImg.parent.lossyScale.x:F3}");
      var ic = (RectTransform)marcas.GetChild(1); log.AppendLine($"icone de lugar: {ic.sizeDelta.x:F0} unid. = {ic.sizeDelta.x * canvas.scaleFactor:F0} px");
      log.AppendLine("foto: " + Foto("v2_2_rota_zoom_7cliques"));
      for (int i = 0; i < 3; i++) Roda(Tela(alvo), -1f);
      log.AppendLine($"3 cliques para tras: {Z():F3}x (esperado {Mathf.Pow(1.25f, 4):F3})");
      float z0 = Z(); Roda(Tela(alvo), 0.5f); log.AppendLine($"meio clique (touchpad): {z0:F3} -> {Z():F3} (x{Z() / z0:F3}, esperado x{Mathf.Sqrt(1.25f):F3})");
      var down = typeof(PipaVerse.UI.CliqueMapa).GetMethod("OnPointerDown"); var bd = typeof(PipaVerse.UI.CliqueMapa).GetMethod("OnBeginDrag"); var dr = typeof(PipaVerse.UI.CliqueMapa).GetMethod("OnDrag");
      System.Func<Vector2, Vector2, PointerEventData> Ev = (pos, delta) => new PointerEventData(es) { position = pos, delta = delta };
      var pos2 = Tela(alvo); var a0 = pos2; down.Invoke(clique, new object[] { Ev(pos2, Vector2.zero) }); bd.Invoke(clique, new object[] { Ev(pos2, Vector2.zero) });
      for (int i = 0; i < 10; i++) { var d = new Vector2(-30, 15); pos2 += d; dr.Invoke(clique, new object[] { Ev(pos2, d) }); }
      int wp0 = gps.waypoints.Count; clique.OnPointerClick(Ev(pos2, Vector2.zero));
      gps.Atualizar(est);
      log.AppendLine($"arrastou (-300,+150) px: praca foi de {a0} para {Tela(alvo)}; soltar nao marcou ponto ({wp0}->{gps.waypoints.Count})");
      wpTela = RectTransformUtility.WorldToScreenPoint(uiCam, ((RectTransform)marcas.GetChild(0)).position);
      log.AppendLine($"depois do arrasto: marcador em {wpTela}, ponto em {Tela(alvo)} (erro {Vector2.Distance(wpTela, Tela(alvo)):F1} px)");
      log.AppendLine("foto: " + Foto("v2_3_arrastado_com_rota"));
      var mold = (RectTransform)fullImg.parent;
      down.Invoke(clique, new object[] { Ev(pos2, Vector2.zero) }); bd.Invoke(clique, new object[] { Ev(pos2, Vector2.zero) });
      for (int i = 0; i < 40; i++) { var d = new Vector2(200, -200); pos2 += d; dr.Invoke(clique, new object[] { Ev(pos2, d) }); }
      var canto = RectTransformUtility.WorldToScreenPoint(uiCam, mold.TransformPoint(mold.rect.min)) + new Vector2(5, 5);
      for (int i = 0; i < 30; i++) Roda(canto, 1f);
      gps.Atualizar(est);
      var cI = new Vector3[4]; var cM = new Vector3[4]; fullImg.GetWorldCorners(cI); mold.GetWorldCorners(cM);
      float folga = Mathf.Min(cM[0].x - cI[0].x, cM[0].y - cI[0].y, cI[2].x - cM[2].x, cI[2].y - cM[2].y);
      log.AppendLine($"arrasto de 8000 px para fora + 30 cliques no canto: zoom {Z():F2}x, menor folga foto x moldura {folga:F4} (>=0 = nunca aparece vazio)");
      log.AppendLine("foto: " + Foto("v2_4_limite_canto"));
      for (int i = 0; i < 40; i++) Roda(Tela(alvo), -1f);
      gps.Atualizar(est);
      log.AppendLine($"40 cliques para tras: zoom {Z():F2}x, foto {fullImg.rect.width:F0}x{fullImg.rect.height:F0}, desloc {fullImg.anchoredPosition}");
      var zc = T.GetMethod("ZoomContinuo");
      for (int i = 0; i < 60; i++) zc.Invoke(gps, new object[] { 1f, 1f / 60f });
      log.AppendLine($"tecla + / RT segurado 1 s: {Z():F2}x");
      for (int i = 0; i < 30; i++) zc.Invoke(gps, new object[] { -1f, 1f / 60f });
      log.AppendLine($"tecla - / LT segurado 0,5 s: {Z():F2}x");
      gps.Atualizar(est);
      log.AppendLine("foto: " + Foto("v2_5_teclado_rota"));
      var mini = (RectTransform)T.GetField("mini", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
      gps.Abrir(false);
      log.AppendLine($"fechou: MapaAberto = {PipaVerse.UI.GpsMapa.MapaAberto}; minimapa {mini.sizeDelta} ancora {mini.anchorMin} ativo={mini.gameObject.activeInHierarchy}");
      gps.Atualizar(est); gps.Atualizar(est);
      log.AppendLine("foto: " + Foto("v2_6_minimapa"));
    } catch (System.Exception e) { log.AppendLine("EXCECAO " + e); }
    finally {
      if (lista != null && esTmp != null) lista.Remove(esTmp);
      if (uiCam != null) { uiCam.targetTexture = null; Object.DestroyImmediate(uiCam.gameObject); }
      if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
      if (foto != null && foto.textura != null) { foto.textura.Release(); Object.DestroyImmediate(foto.textura); }
      Object.DestroyImmediate(raiz);
    }
    return log.ToString();
  }
}
