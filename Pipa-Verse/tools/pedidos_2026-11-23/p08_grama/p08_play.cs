// P08 (23/11/2026, grama bugada): comandos no Play (adaptado do t24g_play.cs). @ARG@:
//   ir X Z                  -> leva o jogador ao ponto (Jogo.ConferirPor); os setores em volta carregam
//   set px py pz tx ty tz   -> câmera fixa em p olhando t (só nesta prova; o jogo não muda)
//   foto NOME               -> 1 quadro em production/qa/evidence/pedidos_2026-11-23/p08_grama/NOME.png
//   chao X Z                -> raio de cima em (X,Z): objeto, cena, material, shader (suportado?), texturas (nome, tamanho,
//                              formato, mip carregado), _Smoothness/_BaseColor e se é cópia "_molhado" da chuva
//   mats                    -> todos os materiais de chão/grama carregados agora: shader, suportado, texturas nulas/presentes
//   perfil N                -> Horizonte.Nivel = N (0 = Baixa: corte 115 m, névoa até 108 m — a da máquina fraca). Só a propriedade
//                              estática por reflexão: NÃO mexe em QualitySettings, no asset URP nem em ProjectSettings. Some ao sair do Play.
//   pronto                  -> fecha diálogo aberto (Dialogo.Avancar, sem disparar nada) e diz se a tela "Carregando Reelo City" ainda está na tela
//   hora H                  -> CicloDiaNoite.DefinirHora(H) (só neste Play de teste; nunca no Play do Eduardo)
//   nevoa                   -> modo, início, fim e cor da névoa agora + Horizonte.Nivel/Corte
//   fim                     -> câmera volta ao jogador
using UnityEngine; using UnityEngine.Rendering; using System.Globalization; using System.Linq; using System.Reflection; using System.Text;
public static class Script {
  const string CHAVE = "p08_cam_cb";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p08_grama/";
  static string Cam(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }
  static void Callback(System.Action<ScriptableRenderContext, Camera> cb) {
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (velho != null) RenderPipelineManager.beginCameraRendering -= velho;
    System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jg != null) typeof(PipaVerse.Jogo).GetField("revisaoFotos", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(jg, cb != null);
    foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (cv.name == "Menus") cv.enabled = cb == null;
    if (cb != null) RenderPipelineManager.beginCameraRendering += cb;
  }
  static string Mat(Material m) {
    if (m == null) return "null";
    var sb = new StringBuilder();
    sb.Append($"{m.name} shader={m.shader.name} suportado={m.shader.isSupported} pass={m.passCount}");
    foreach (var p in new[] { "_Smoothness", "_Suavidade", "_Metallic", "_EnvironmentReflections" }) if (m.HasProperty(p)) sb.Append($" {p}={m.GetFloat(p):F2}");
    if (m.HasProperty("_BaseColor")) sb.Append($" _BaseColor={m.GetColor("_BaseColor")}");
    foreach (var n in m.GetTexturePropertyNames()) {
      if (n.StartsWith("unity_")) continue; var t = m.GetTexture(n);
      if (t == null) { sb.Append($" [{n}=NULO]"); continue; }
      var t2 = t as Texture2D;
      sb.Append($" [{n}={t.name} {t.width}x{t.height}" + (t2 != null ? $" {t2.format} mipCarregado={t2.loadedMipmapLevel}/{t2.mipmapCount} stream={t2.streamingMipmaps}" : "") + "]");
    }
    return sb.ToString();
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "@ARG@".Split(' '); float F(int i) => float.Parse(a[i], CultureInfo.InvariantCulture);
    if (a[0] == "fim") { Callback(null); return "câmera devolvida"; }
    if (a[0] == "perfil") {
      var pr = typeof(PipaVerse.Mundo.Horizonte).GetProperty("Nivel", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
      pr.GetSetMethod(true).Invoke(null, new object[] { (int)F(1) });
      return $"Horizonte.Nivel={PipaVerse.Mundo.Horizonte.Nivel} corte={PipaVerse.Mundo.Horizonte.Corte:F0}";
    }
    if (a[0] == "pronto") {
      var dl = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); bool dlg = false;
      if (dl != null) { var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", BindingFlags.NonPublic | BindingFlags.Instance); for (int i = 0; i < 10 && dl.Ativo; i++) av.Invoke(dl, null); dlg = dl.Ativo; }
      // 25/11 12:10: a 1ª versão olhava "algum Canvas ligado embaixo do TelaCarregando" e dava sempre True (o Canvas é o do HUD).
      // A tela de verdade é o objeto "carregando" (TelaCarregando.Configurar: UIUtil.Vazio(canvas, "carregando")), que some com
      // SetActive(false) no fim (TelaCarregando.cs:125). Carregando = esse objeto ativo.
      bool carregando = Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Any(t => t.name == "carregando" && t.gameObject.activeInHierarchy);
      return $"carregando={carregando} dialogo={dlg}";
    }
    if (a[0] == "hora") { PipaVerse.CicloDiaNoite.DefinirHora(F(1)); return $"hora {F(1):F2}"; }
    if (a[0] == "nevoa") return $"fog={RenderSettings.fog} modo={RenderSettings.fogMode} ini={RenderSettings.fogStartDistance:F1} fim={RenderSettings.fogEndDistance:F1} cor={RenderSettings.fogColor} | Horizonte.Nivel={PipaVerse.Mundo.Horizonte.Nivel} corte={PipaVerse.Mundo.Horizonte.Corte:F0} | qualidade={QualitySettings.names[QualitySettings.GetQualityLevel()]}";
    if (a[0] == "foto") { System.IO.Directory.CreateDirectory(PASTA); bool[] f = { false };
      UnityEngine.Events.UnityAction cb = null; cb = () => { if (f[0]) { Application.onBeforeRender -= cb; return; } ScreenCapture.CaptureScreenshot(PASTA + a[1] + ".png"); f[0] = true; };
      Application.onBeforeRender += cb; return "foto " + a[1]; }
    if (a[0] == "set") { var pos = new Vector3(F(1), F(2), F(3)); var rot = Quaternion.LookRotation(new Vector3(F(4), F(5), F(6)) - pos);
      Callback((ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); }); return "vista fixa " + pos; }
    if (a[0] == "chao") { var sb = new StringBuilder(); var o = new Vector3(F(1), 200f, F(2));
      foreach (var h in Physics.RaycastAll(o, Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(3)) {
        var r = h.collider.GetComponent<Renderer>() ?? h.collider.GetComponentInParent<Renderer>();
        sb.Append($"| y={h.point.y:F2} col={Cam(h.collider.transform)} [{h.collider.gameObject.scene.name}] ");
        if (r != null) foreach (var m in r.sharedMaterials) sb.Append(" MAT{" + Mat(m) + "}");
      }
      // renderers visíveis cuja caixa cobre o ponto (o chão pode estar num objeto sem colisor)
      foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
        var b = r.bounds; if (!r.enabled || b.size.y > 6f || b.min.x > o.x || b.max.x < o.x || b.min.z > o.z || b.max.z < o.z) continue;
        var nm = string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null")).ToLower();
        if (!(nm.Contains("piso") || nm.Contains("gram") || nm.Contains("terr") || nm.Contains("chao"))) continue;
        sb.Append($"|| R {Cam(r.transform)} y={b.center.y:F2} mats={nm}");
      }
      return sb.Length > 0 ? sb.ToString() : "nada"; }
    if (a[0] == "mats") { var vistos = new System.Collections.Generic.HashSet<Material>(); var sb = new StringBuilder();
      foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) foreach (var m in r.sharedMaterials) {
        if (m == null || !vistos.Add(m)) continue; var n = (m.name + " " + m.shader.name).ToLower();
        if (n.Contains("gram") || n.Contains("terr") || n.Contains("chao") || n.Contains("capim") || n.Contains("ln_piso") || n.Contains("campo")) sb.Append("\n" + Mat(m));
      }
      return sb.ToString(); }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    if (a[0] == "ir") { var r = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(j, new object[] { new Vector3(F(1), float.NaN, F(2)) }); return "jogador em " + r; }
    return "comando? " + a[0];
  }
}
