// PP (06/11/2026): fotos do quarto do Prólogo em Play com a câmera DO JOGO (nenhuma câmera temporária, nenhuma RenderTexture).
// ARG: cidade_ini  → (fluxo antigo, quarto dentro da cidade) chama IniciarPrologo
//      <rotulo>    → fotos e estado do render no quarto do adulto, depois troca para o quarto da criança e repete.
// As vistas fixas põem a câmera do jogo no lugar só durante o render daquele quadro (beginCameraRendering) e devolvem no
// endCameraRendering — a lógica do jogo não vê. A interface (canvas) some só enquanto as fotos são tiradas.
using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
using System.Reflection; using System.Collections.Generic; using System.Text; using System.Linq;
public static class Script {
  const string ARG = "cidade_ini"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static string DIR;
  struct Vista { public string nome; public bool jogo; public Vector3 p, alvo; }
  static List<Vista> vistas = new List<Vista>(); static int k, quadro0, ultimo; static Vista? atual; static Vector3 camP; static Quaternion camR; static bool mexeu;
  static StringBuilder log = new StringBuilder(); static List<CanvasGroup> grupos = new List<CanvasGroup>(); static int fase; static PipaVerse.Jogo jogo;

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (jogo == null) return "sem Jogo";
    if (ARG == "cidade_ini") { typeof(PipaVerse.Jogo).GetMethod("IniciarPrologo", F).Invoke(jogo, null); typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(jogo, true); return "prólogo iniciado (cena " + jogo.gameObject.scene.name + ")"; }
    DIR = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/quarto-2026-11-06/" + ARG + "/"; System.IO.Directory.CreateDirectory(DIR);
    log.Clear(); fase = 0; Preparar("adulto");
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    RenderPipelineManager.beginCameraRendering -= Antes; RenderPipelineManager.beginCameraRendering += Antes;
    RenderPipelineManager.endCameraRendering -= Depois; RenderPipelineManager.endCameraRendering += Depois;
    return "fotos começando em " + DIR;
  }

  static Transform Sala(string id) { var r = GameObject.Find("Interiores"); return r != null ? r.transform.Find("Interior_prologo_" + id) : null; }
    static Renderer R(Transform s, string n) { foreach (var r in s.GetComponentsInChildren<Renderer>(true)) if (r.name == n) return r; return null; }

  static void Preparar(string id) {
    vistas.Clear(); k = 0; quadro0 = Time.frameCount + 20; ultimo = -1;
    var s = Sala(id); var ent = s.Find("entrada"); var O = ent.position + Vector3.up * 1.95f;
    vistas.Add(new Vista { nome = id + "_00_camera_do_jogo", jogo = true });
    int n = 1;
    // da entrada (dentro do cômodo, onde o jogador nasce): 8 direções, um pouco para baixo
    for (int g = 0; g < 360; g += 45) { var d = Quaternion.Euler(0, g, 0) * ent.forward; d.y = 0; d.Normalize();
      vistas.Add(new Vista { nome = $"{id}_{n++:00}_entrada_{g:000}", p = O, alvo = O + d * 2f + Vector3.down * 0.55f }); }
    string[] perto = id == "adulto" ? new[] { "Object_3", "Object_74", "Foto_Equipe", "Caixa_Fundo", "carretel_v3_linha.001", "Celular_Notificacao" } : new[] { "Espelho", "GuardaRoupa", "Caderno_Capa", "Parede_Porta" };
    foreach (var nm in perto) { var r = R(s, nm); if (r == null) { log.AppendLine("sem " + nm); continue; }
      var a = r.bounds.center; var d = O - a; d.y = 0; if (d.sqrMagnitude < 0.01f) d = ent.forward; d.Normalize();
      float dist = Mathf.Clamp(r.bounds.size.magnitude * 1.6f, 0.55f, 1.3f);
      vistas.Add(new Vista { nome = $"{id}_{n++:00}_perto_{nm.Replace('.', '_')}", p = a + d * dist + Vector3.up * Mathf.Min(0.45f, dist * 0.5f), alvo = a }); }
    Estado(id);
  }

  static void Estado(string id) {
    var cam = Camera.main; var sb = log;
    sb.AppendLine($"=== {id} cena={jogo.gameObject.scene.name} t={Time.time:F1} hora={PipaVerse.CicloDiaNoite.Hora:F2}");
    sb.AppendLine($"amb {RenderSettings.ambientMode} ceu={RenderSettings.ambientSkyColor} meio={RenderSettings.ambientEquatorColor} chao={RenderSettings.ambientGroundColor} int={RenderSettings.ambientIntensity:F3} sh0={RenderSettings.ambientProbe[0, 0]:F4},{RenderSettings.ambientProbe[1, 0]:F4},{RenderSettings.ambientProbe[2, 0]:F4}");
    sb.AppendLine($"refl int={RenderSettings.reflectionIntensity:F3} modo={RenderSettings.defaultReflectionMode} sky={(RenderSettings.skybox ? RenderSettings.skybox.name : "-")} fog={RenderSettings.fog} {RenderSettings.fogMode} {RenderSettings.fogColor} {RenderSettings.fogStartDistance:F1}-{RenderSettings.fogEndDistance:F1}");
    var sol = RenderSettings.sun; sb.AppendLine($"sol={(sol ? sol.name + " ligado=" + sol.isActiveAndEnabled + " int=" + sol.intensity.ToString("F3") + " cor=" + sol.color : "-")}");
    if (cam != null) { var d = cam.GetUniversalAdditionalCameraData();
      sb.AppendLine($"cam {cam.name} fov={cam.fieldOfView:F1} near={cam.nearClipPlane:F3} far={cam.farClipPlane:F2} clear={cam.clearFlags} fundo={cam.backgroundColor} hdr={cam.allowHDR} msaa={cam.allowMSAA} aa={d.antialiasing}/{d.antialiasingQuality} pos={d.renderPostProcessing} sombras={d.renderShadows} comps={string.Join(",", cam.GetComponents<Component>().Select(x => x.GetType().Name))}"); }
    foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) { if (!v.isActiveAndEnabled) continue; var pr = v.HasInstantiatedProfile() ? v.profile : v.sharedProfile; if (pr == null) continue;
      sb.Append($"volume {v.name} global={v.isGlobal} peso={v.weight:F2} prio={v.priority}:");
      foreach (var comp in pr.components) { if (!comp.active) continue; sb.Append(" [" + comp.GetType().Name);
        foreach (var p in comp.parameters) if (p.overrideState) { var val = p.GetType().GetProperty("value")?.GetValue(p); sb.Append($" {val}"); } sb.Append("]"); }
      sb.AppendLine(); }
    var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
    if (urp != null) sb.AppendLine($"urp {urp.name} escala={urp.renderScale:F2} sombra={urp.shadowDistance:F0} cascatas={urp.shadowCascadeCount} msaa={urp.msaaSampleCount} hdr={urp.supportsHDR} qualidade={QualitySettings.names[QualitySettings.GetQualityLevel()]}");
    var luzes = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.isActiveAndEnabled).ToArray();
    sb.AppendLine($"luzes ativas {luzes.Length}: " + string.Join("; ", luzes.Take(20).Select(l => $"{l.name} {l.type} {l.intensity:F2} {l.range:F1}")));
    var sons = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(a => a.isPlaying).ToArray();
    sb.AppendLine($"sons tocando {sons.Length}: " + string.Join("; ", sons.Take(25).Select(a => $"{a.name}({(a.clip ? a.clip.name : "-")} v={a.volume:F2} 3d={a.spatialBlend:F1})")));
    var s = Sala(id); if (s != null) sb.AppendLine($"sala {s.name} ativa={s.gameObject.activeInHierarchy} renderers ligados={s.GetComponentsInChildren<Renderer>().Count(r => r.enabled)}");
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); sb.AppendLine($"jogador {jog.Posicao:F2} comps={string.Join(",", jog.GetComponents<Component>().Select(x => x.GetType().Name))}");
  }

  static void Antes(ScriptableRenderContext c, Camera cam) {
    if (cam != Camera.main || atual == null || atual.Value.jogo) return;
    camP = cam.transform.position; camR = cam.transform.rotation; mexeu = true;
    var v = atual.Value; cam.transform.SetPositionAndRotation(v.p, Quaternion.LookRotation(v.alvo - v.p, Vector3.up));
  }
  static void Depois(ScriptableRenderContext c, Camera cam) { if (mexeu && cam == Camera.main) { cam.transform.SetPositionAndRotation(camP, camR); mexeu = false; } }

  static void Interface(bool mostrar) {
    // um CanvasGroup com alfa 0 em cada canvas raiz (o jogo religa o canvas da HUD todo quadro; o grupo ele não mexe)
    if (!mostrar) { grupos.Clear(); foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (cv.isRootCanvas && cv.GetComponent<CanvasGroup>() == null) { var g = cv.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0f; grupos.Add(g); } }
    else { foreach (var g in grupos) if (g != null) Object.Destroy(g); grupos.Clear(); }
  }

  static void Tick() {
    int f = Time.frameCount; if (f == ultimo) return; ultimo = f;
    if (f < quadro0) return;
    if (f == quadro0) { Interface(false); return; }
    int i = (f - quadro0 - 1) / 4, sub = (f - quadro0 - 1) % 4;
    if (i < vistas.Count) {
      atual = vistas[i];
      if (sub == 2) ScreenCapture.CaptureScreenshot(DIR + vistas[i].nome + ".png");
      return;
    }
    atual = null; Interface(true);
    if (fase == 0) {
      fase = 1;
      try { typeof(PipaVerse.Jogo).GetMethod("EntrarSalaPrologo", F).Invoke(jogo, new object[] { "prologo_crianca" }); } catch (System.Exception e) { log.AppendLine("ERRO troca: " + e); }
      Preparar("crianca"); return;
    }
    EditorApplication.update -= Tick; RenderPipelineManager.beginCameraRendering -= Antes; RenderPipelineManager.endCameraRendering -= Depois;
    System.IO.File.WriteAllText(DIR + "estado_render.txt", log.ToString());
  }
}
