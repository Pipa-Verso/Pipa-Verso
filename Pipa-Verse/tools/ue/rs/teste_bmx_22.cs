using UnityEngine; using UnityEngine.Rendering; using System.Reflection; using System.Collections; using System.Linq; using System.Text;
// 18/10/2026: teste em Play das 22 manobras BMX aprovadas (ManobraBmx/Pedalar). Monta a BMX na rua reta da Vila e, para cada
// manobra, volta ao começo, pedala a 4,5 m/s e faz a manobra: de laço segurando 1,6 s, de uma vez até acabar. Mede se começou,
// se acabou, a distância bike–jogador, a altura da bike sobre o chão e NaN; 2 fotos de lado por manobra (callback da câmera,
// sem câmera nova). Saída: tools/ue/fotos_bmx22/ (relatorio.txt, pronto.txt). Estado só em memória; o save é copiado fora.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  static Vector3? camPos; static Vector3 camAlvo;
  static void AntesDeRenderizar(ScriptableRenderContext ctx, Camera c) {
    if (!camPos.HasValue || c != Camera.main) return;
    c.transform.position = camPos.Value; c.transform.rotation = Quaternion.LookRotation(camAlvo - camPos.Value, Vector3.up);
  }
  static readonly string[] IDS = { "manual", "nose_manual", "endo", "track_stand", "hop_180", "hop_360", "one_hander", "one_footer",
    "wheelie_andando", "fakie", "half_cab", "no_footer", "tabletop", "hop_barspin", "double_barspin", "truckdriver", "backflip",
    "hang_five", "hitchhiker", "peg_wheelie", "seat_grab", "superman_seat_grab" };
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var ped = j.GetComponent<PipaVerse.Pedalar>();
    string D = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bmx22/"; System.IO.Directory.CreateDirectory(D);
    foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    RenderPipelineManager.beginCameraRendering -= AntesDeRenderizar; RenderPipelineManager.beginCameraRendering += AntesDeRenderizar;
    Application.runInBackground = true;
    var rel = new StringBuilder();
    IEnumerator Foto(string nome, PipaVerse.Bicicleta b) {
      var dir = b.transform.right; dir.y = 0f; dir.Normalize(); var fr = PipaVerse.Tri.Frente((float)G(ped, "yaw"));
      camPos = b.transform.position + dir * 3.4f + fr * 0.6f + Vector3.up * 1.0f; camAlvo = b.transform.position + Vector3.up * 0.75f;
      yield return null; yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
      System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); camPos = null;
    }
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Rot() {
      yield return Esperar(2f);
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
      var bike = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(x => !x.Montada).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (bike == null) { rel.AppendLine("sem BMX"); yield break; }
      bike.Estacionar(new Vector3(6.0f, 0.05f, 64.65f), PipaVerse.Tri.YawDe(Vector3.left));   // rua reta da Vila, virada para −x
      j.Teleportar(bike.transform.position - bike.transform.forward * 0.3f + Vector3.forward * 0.5f); j.facing = PipaVerse.Tri.YawDe(Vector3.left);
      yield return Esperar(0.5f);
      rel.AppendLine($"montar -> {ped.AlternarMontar(true)}"); yield return Esperar(2.5f);
      var inicio = j.transform.position; float yaw0 = (float)G(ped, "yaw");
      int n = 0;
      foreach (var id in IDS) {
        n++;
        var c = PipaVerse.ManobraBmx.De(id);
        if (c == null) { rel.AppendLine($"{id}: SEM ARQUIVO (Resources/BMX)"); continue; }
        if (!ped.Ativo) {   // desmontou (diagnóstico): monta de novo onde está
          rel.AppendLine($"   (desmontado antes de {id}: timeScale {Time.timeScale}, pos {j.transform.position:F2}) remontando");
          var b2 = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(x => !x.Montada).OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
          if (b2 != null) { b2.Estacionar(new Vector3(6.0f, 0.05f, 64.65f), PipaVerse.Tri.YawDe(Vector3.left)); j.Teleportar(b2.transform.position - b2.transform.forward * 0.3f + Vector3.forward * 0.5f); yield return Esperar(0.5f); ped.AlternarMontar(true); yield return Esperar(2.5f); }
        }
        M(ped, "MoverJogador", inicio); S(ped, "yaw", yaw0); S(ped, "v", 0f);
        PipaVerse.Pedalar.FrenteTeste = 1f; yield return Esperar(1.8f);           // pedala até ~4,5 m/s
        rel.AppendLine($"   {id}: timeScale {Time.timeScale} ativo {ped.Ativo} fase {G(ped, "fase")} congelado {j.congelado}");
        float vIni = (float)G(ped, "v"), distMax = 0f, hMax = -9f, hMin = 9f; bool comecou = false, nan = false; int fotos = 0; float t = 0f;
        if (c.laco) PipaVerse.Pedalar.ManobraSeguradaTeste = id; else ped.PedirManobra(id);
        float dur = c.laco ? 1.6f : c.quadros / c.fps + 0.5f;
        while (t < dur) {
          var b = ped.Bike; if (b == null) break;
          if (ped.ManobraAtual == id) comecou = true;
          var p = b.transform.position; if (float.IsNaN(p.x) || float.IsNaN(p.y)) nan = true;
          distMax = Mathf.Max(distMax, Vector3.Distance(p, j.transform.position));
          float h = p.y - j.transform.position.y; hMax = Mathf.Max(hMax, h); hMin = Mathf.Min(hMin, h);
          float prog = c.laco ? t / dur : ped.ProgressoManobra;
          if (comecou && fotos < 2 && prog >= (fotos == 0 ? 0.35f : 0.65f) && ped.ManobraAtual == id) { yield return Foto($"{n:00}_{id}_{fotos + 1}", b); fotos++; }
          if (!c.laco && comecou && ped.ManobraAtual == null) break;
          t += Time.deltaTime; yield return null;
        }
        PipaVerse.Pedalar.ManobraSeguradaTeste = null; yield return Esperar(0.4f);
        bool acabou = ped.ManobraAtual == null;
        rel.AppendLine($"{id}: {(comecou ? "COMEÇOU" : "NÃO COMEÇOU")} {(acabou ? "e acabou" : "PRESA")} | v entrada {vIni:0.0} m/s | bike–jogador máx {distMax:0.00} m | bike sobre o chão {hMin:0.00}…{hMax:0.00} m | {(nan ? "NaN!" : "sem NaN")} | {t:0.0} s | fotos {fotos}");
      }
      PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.ManobraSeguradaTeste = null;
      RenderPipelineManager.beginCameraRendering -= AntesDeRenderizar;
      System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
      System.IO.File.WriteAllText(D + "pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "teste das 22 iniciado";
  }
}
