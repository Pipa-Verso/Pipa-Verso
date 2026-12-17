// T11_icones_mapa (21/10/2026): foto em MODO DE EDIÇÃO dos ícones do mapa grande, do minimapa e da lista de lugares,
// desenhados pelo PRÓPRIO código do GpsMapa (Marca / MontarLista por reflexão) sobre a foto aérea da cena.
// Câmeras temporárias, objetos temporários (DontSave) apagados no fim; NÃO grava a cena. ARG = antes|depois
using UnityEngine; using UnityEditor; using UnityEngine.UI;
using System.Collections.Generic; using System.Reflection;
using Newtonsoft.Json.Linq;
using PipaVerse; using PipaVerse.UI;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T11_icones_mapa/provas/";
  static void Salvar(Camera c, int w, int h, string f) {
    var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
    c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG());
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  static void SemSalvar(GameObject g) { foreach (var tr in g.GetComponentsInChildren<Transform>(true)) tr.gameObject.hideFlags = HideFlags.DontSave; }
  public static string Run() {
    string fase = "@ARG@"; string saida = "";
    var lixo = new List<Object>();
    try {
      var jogo = Object.FindFirstObjectByType<Jogo>();
      var m = JObject.Parse(jogo.manifesto.text); var pontos = (JObject)m["pontos"];
      var pois = new List<GpsMapa.Poi>();
      foreach (JObject p in (JArray)pontos["pois"]) { var a = (JArray)p["pos"]; pois.Add(new GpsMapa.Poi { id = (string)p["id"], nome = (string)p["name"], tipo = (string)p["tipo"], pos = new Vector3(-(float)a[0], (float)a[1], (float)a[2]) }); }
      var icones = new Dictionary<string, Sprite>();
      foreach (var t in jogo.icones) if (t != null) icones[t.name] = UIUtil.SpriteDe(t);
      foreach (var t in Resources.LoadAll<Texture2D>("IconesMapa")) if (!icones.ContainsKey(t.name)) icones[t.name] = UIUtil.SpriteDe(t);
      // ---- foto aérea (mesma câmera do FotoAerea: x0 -1030..235, z -330..615), 2048 px
      float x0 = -1030, x1 = 235, z0 = -330, z1 = 615; int W = 2048; float esc = W / (x1 - x0); int H = Mathf.RoundToInt((z1 - z0) * esc);
      var gc = new GameObject("t11_cam_foto"); lixo.Add(gc); gc.hideFlags = HideFlags.HideAndDontSave; var cf = gc.AddComponent<Camera>();
      cf.orthographic = true; cf.orthographicSize = (z1 - z0) / 2f; cf.aspect = (x1 - x0) / (z1 - z0); cf.nearClipPlane = 1; cf.farClipPlane = 700;
      gc.transform.position = new Vector3(-(x0 + x1) / 2f, 400f, (z0 + z1) / 2f); gc.transform.rotation = Quaternion.Euler(90, 180, 0);
      cf.cullingMask = Tri.MascaraCenario & ~(1 << Tri.CamadaPanorama) & ~(1 << 5); cf.clearFlags = CameraClearFlags.SolidColor; cf.backgroundColor = Pv.Trilho;
      bool nev = RenderSettings.fog; RenderSettings.fog = false;
      var rtf = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; rtf.Create(); lixo.Add(rtf);
      cf.targetTexture = rtf; cf.Render(); cf.targetTexture = null; RenderSettings.fog = nev;
      var foto = new Texture2D(W, H, TextureFormat.RGB24, false); lixo.Add(foto);
      RenderTexture.active = rtf; foto.ReadPixels(new Rect(0, 0, W, H), 0, 0); foto.Apply(); RenderTexture.active = null;
      System.Func<Vector3, Vector2> pix = p => new Vector2((-p.x - x0) * esc, (p.z - z0) * esc);   // origem em cima à esquerda

      // ---- canvas temporário (camada UI) + câmera
      var gu = new GameObject("t11_cam_ui"); lixo.Add(gu); gu.hideFlags = HideFlags.HideAndDontSave; var cu = gu.AddComponent<Camera>();
      cu.orthographic = true; cu.cullingMask = 1 << 5; cu.clearFlags = CameraClearFlags.SolidColor; cu.backgroundColor = Pv.Papel;
      gu.transform.position = new Vector3(0, -5000, 0);
      var gcan = new GameObject("t11_canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); lixo.Add(gcan); gcan.layer = 5;
      var can = gcan.GetComponent<Canvas>(); can.renderMode = RenderMode.ScreenSpaceCamera; can.worldCamera = cu; can.planeDistance = 10;
      var sc = gcan.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; sc.scaleFactor = 2f;
      var gg = new GameObject("t11_gps"); lixo.Add(gg); var gps = gg.AddComponent<GpsMapa>();
      var BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
      typeof(GpsMapa).GetField("pois", BF).SetValue(gps, pois);
      typeof(GpsMapa).GetField("icones", BF).SetValue(gps, icones);
      var marca = typeof(GpsMapa).GetMethod("Marca", BF);
      var montarLista = typeof(GpsMapa).GetMethod("MontarLista", BF);
      System.Func<GpsMapa.Poi, string> cor = q => q.tipo;

      // ======== 1) MAPA GRANDE: 1380 x (proporção da foto), ícones tamanho 26 (DesenharCompleto)
      float FW = 1380f, FH = FW * H / W;
      int RW = 2760, RH = Mathf.RoundToInt(FH * 2);
      var full = new GameObject("full", typeof(RectTransform), typeof(RawImage)); full.transform.SetParent(gcan.transform, false);
      var fr = (RectTransform)full.transform; fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.5f); fr.sizeDelta = new Vector2(FW, FH);
      full.GetComponent<RawImage>().texture = foto;
      var pool = new List<RectTransform>(); int usados = 0;
      var corTipo = typeof(GpsMapa).GetMethod("CorTipo", BindingFlags.Static | BindingFlags.NonPublic);
      foreach (var q in pois) {
        Sprite sp; icones.TryGetValue(q.id, out sp);
        var r = (RectTransform)marca.Invoke(gps, new object[] { pool, fr, usados++, sp, (Color)corTipo.Invoke(null, new object[] { q.tipo }), 26f, "", 0f, true, q.id });
        var pp = pix(q.pos); r.anchoredPosition = new Vector2(pp.x * FW / W - FW / 2f, FH / 2f - pp.y * FH / H);
      }
      SemSalvar(gcan); Canvas.ForceUpdateCanvases();
      cu.orthographicSize = FH / 2f * 2f; // não usado pelo ScreenSpaceCamera, mas mantém o recorte coerente
      var f1 = PASTA + fase + "_mapa_grande.png"; Salvar(cu, RW, RH, f1); saida += f1 + "  (" + pois.Count + " ícones)\n";
      Object.DestroyImmediate(full);

      // ======== 2) MINIMAPA: quadro 168 x 168, 2,1 px/m, ícones tamanho 17 (DesenharMini), centro na Vila e no Centro
      foreach (var (nome, centro) in new (string, Vector3)[] { ("vila", Vector3.zero), ("centro", Vector3.zero) }) {
        Vector3 c0 = centro;
        // centro do minimapa = média dos lugares do bairro com mais ícones (Vila: tipo pessoa/loja; Centro: id com 'centro')
        int n = 0; Vector3 s = Vector3.zero;
        foreach (var q in pois) { bool ok = nome == "vila" ? q.tipo == "pessoa" : q.id == "centro"; if (ok) { s += q.pos; n++; } }
        if (n > 0) c0 = s / n;
        var mini = new GameObject("mini", typeof(RectTransform), typeof(Image), typeof(Mask)); mini.transform.SetParent(gcan.transform, false);
        var mr = (RectTransform)mini.transform; mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 0.5f); mr.sizeDelta = new Vector2(168, 168);
        var mimg = mini.GetComponent<Image>(); mimg.sprite = UIUtil.Circulo(); mini.GetComponent<Mask>().showMaskGraphic = true;
        float k = 2.1f / esc;
        var fotoMini = new GameObject("foto", typeof(RectTransform), typeof(RawImage)); fotoMini.transform.SetParent(mr, false);
        var fm = (RectTransform)fotoMini.transform; fm.anchorMin = fm.anchorMax = new Vector2(0.5f, 0.5f); fm.sizeDelta = new Vector2(W * k, H * k);
        fotoMini.GetComponent<RawImage>().texture = foto;
        var pc = pix(c0); fm.anchoredPosition = new Vector2(-(pc.x - W / 2f) * k, (pc.y - H / 2f) * k);
        var marks = new GameObject("marks", typeof(RectTransform)); marks.transform.SetParent(mr, false);
        var mk = (RectTransform)marks.transform; mk.anchorMin = mk.anchorMax = new Vector2(0.5f, 0.5f); mk.sizeDelta = Vector2.zero;
        var pool2 = new List<RectTransform>(); int u2 = 0, vis = 0;
        foreach (var q in pois) {
          var d = new Vector2(-(q.pos.x - c0.x), -(q.pos.z - c0.z)) * 2.1f; // norte (−z) para cima, leste (−x da Unity) à direita
          var pq = pix(q.pos); d = new Vector2((pq.x - pc.x) * k, -(pq.y - pc.y) * k);
          if (d.magnitude > 168 / 2f - 10) continue;
          Sprite sp; icones.TryGetValue(q.id, out sp);
          var r = (RectTransform)marca.Invoke(gps, new object[] { pool2, mk, u2++, sp, (Color)corTipo.Invoke(null, new object[] { q.tipo }), 17f, "", 0f, true, q.id });
          r.anchoredPosition = d; vis++;
        }
        SemSalvar(gcan); Canvas.ForceUpdateCanvases();
        var f2 = PASTA + fase + "_minimapa_" + nome + ".png"; Salvar(cu, 400, 400, f2); saida += f2 + "  (" + vis + " ícones)\n";
        Object.DestroyImmediate(mini);
      }

      // ======== 3) LISTA DE LUGARES do mapa grande (MontarLista), painel 270 x 760
      var painel = new GameObject("painel", typeof(RectTransform)); painel.transform.SetParent(gcan.transform, false);
      var pr = (RectTransform)painel.transform; pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f); pr.sizeDelta = new Vector2(270, 760);
      montarLista.Invoke(gps, new object[] { pr });
      SemSalvar(gcan); Canvas.ForceUpdateCanvases();
      var f3 = PASTA + fase + "_lista.png"; Salvar(cu, 540, 1520, f3); saida += f3 + "\n";
    } catch (System.Exception e) { saida += "ERRO " + e; }
    finally { foreach (var o in lixo) if (o != null) Object.DestroyImmediate(o); }
    return saida;
  }
}
