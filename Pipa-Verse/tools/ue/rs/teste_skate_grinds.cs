// 19/10/2026 — Teste em Play dos 10 grinds/slides ASSADOS no flatbar da pista da Vila (Grind_rail_flatbar), depois das correções
// (encaixe em 0,1 s, QuedaBicicleta parado no grind, contato na malha no jogo). Cada um começa igual e sem depender de sorte: vida
// cheia, montado ao lado do trilho e posto no ar 6 cm acima do começo dele, 4 m/s ao longo dele, com o grind armado → o próprio
// TentarGrind encaixa. Mede quadro a quadro: grindando, gS, gV, folga malha×perfil do trilho (mm, depois do ajuste) e vida.
// Mais 1 entrada natural (ollie chegando em diagonal) no 50-50. Fotos de lado em tools/ue/fotos_skate_grinds. Save não muda.
using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j.GetComponent<PipaVerse.Skate>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var meu = (PipaVerse.Skateboard)typeof(PipaVerse.Jogo).GetField("meuSkate", F).GetValue(jogo);
    string P = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_skate_grinds/"; System.IO.Directory.CreateDirectory(P);
    foreach (var f in System.IO.Directory.GetFiles(P)) System.IO.File.Delete(f);
    string atual = null; PipaVerse.Skate.ManobraNaVaga = i => atual;
    var rel = new StringBuilder(); var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo);
    var trilho = GameObject.Find("Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_rail_flatbar").transform;
    var T = typeof(PipaVerse.Skate);
    void Set(string n, object v) => T.GetField(n, F).SetValue(sk, v);
    object Get(string n) => T.GetField(n, F).GetValue(sk);
    void Mover(Vector3 p) => T.GetMethod("MoverJogador", F).Invoke(sk, new object[] { p });
    void Vida() => typeof(PipaVerse.Jogo).GetField("vida", F).SetValue(jogo, PipaVerse.Jogo.VIDA_MAX);
    float VidaAgora() => jogo.Vida;
    void Camera(Vector3 alvo, Vector3 de) { var d = alvo - de; rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(d.x, -d.z)); rig.GetType().GetField("pitch").SetValue(rig, -0.12f); }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + n + ".png", t.EncodeToPNG()); Object.Destroy(t); }
    // linha do trilho igual à do Skate.Trilhos()
    var bc = trilho.GetComponent<BoxCollider>(); var c0 = trilho.TransformPoint(bc.center); var meio = trilho.forward * (bc.size.z * trilho.lossyScale.z * 0.5f);
    Vector3 A = c0 - meio, B = c0 + meio, dir = (B - A).normalized, lado = Vector3.Cross(Vector3.up, dir).normalized;
    rel.AppendLine($"centro das rodas no skate (local): {meu.CentroRodas.x * 1000:0.0}, {meu.CentroRodas.z * 1000:0.0} mm | origem acima do chão das rodas {meu.AlturaOrigem * 1000:0.0} mm");
    rel.AppendLine($"trilho {A} → {B} ({(B - A).magnitude:0.00} m) | malha do skate legível: {meu.GetComponentsInChildren<MeshFilter>().Length > 0 && meu.GetComponentInChildren<MeshFilter>().sharedMesh.isReadable}");
    IEnumerator Montar(Vector3 p, Vector3 frente) {
      if (sk.Ativo) sk.Desmontar(); yield return null;
      meu.Estacionar(p, PipaVerse.Tri.YawDe(frente)); j.Teleportar(p + Vector3.Cross(Vector3.up, frente).normalized * -0.6f); yield return new WaitForSeconds(0.5f);
      sk.AlternarMontar(true); yield return new WaitForSeconds(0.6f);
    }
    IEnumerator Grind(string id, bool natural) {
      atual = id; Vida(); string nome = natural ? id + "_natural" : id;
      var log = new StringBuilder(); log.AppendLine("t;grindando;gS;gV;folga_mm;contato_mm;lado_mm;peca;vida;anim");
      if (natural) {
        // chega em diagonal (20°) pelo chão, 3,5 m antes do começo, e dá o ollie com o grind armado na hora certa (perto do trilho)
        var d20 = Quaternion.AngleAxis(20f, Vector3.up) * dir; var p = A + dir * 0.6f - d20 * 3.5f; p.y = 0f;
        if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var hc, 4f, ~0, QueryTriggerInteraction.Ignore)) p.y = hc.point.y;
        yield return Montar(p, d20); float t1 = Time.time;
        while (Time.time - t1 < 1.5f) {
          Set("v", 4f); var pc = j.transform.position; var q = A + dir * Vector3.Dot(pc - A, dir);
          float dh = Vector3.Distance(new Vector3(pc.x, 0f, pc.z), new Vector3(q.x, 0f, q.z));
          if (dh < 1.0f) { sk.vaga = 0; break; }
          yield return null;
        }
      } else {
        yield return Montar(A - lado * 0.8f, dir);
        Set("yaw", PipaVerse.Tri.YawDe(dir)); Set("v", 4f); Set("vy", -0.3f); Set("noAr", true); Set("grindArmado", id); Set("tArmado", 0f);
        Mover(A + dir * 0.6f + Vector3.up * (meu.AlturaShape + 0.06f));
      }
      float t0 = Time.time, tg = 0f; bool entrou = false; Vector3 ini = Vector3.zero, fim = Vector3.zero; int fotos = 0;
      bool despejou = false; float fmin = 9f, fmax = -9f, lmax = 0f; int nf = 0; var pecas = new HashSet<string>(); float vida0 = VidaAgora();
      while (Time.time - t0 < 3.5f) {
        yield return new WaitForEndOfFrame();
        bool g = sk.Grindando;
        if (g && !entrou) { entrou = true; ini = j.transform.position; }
        float folga = g ? sk.MedirContatoGrind() : float.NaN;
        log.AppendLine($"{Time.time - t0:0.000};{g};{Get("gS"):0.000};{Get("gV"):0.00};{folga * 1000:0.00};{sk.ContatoGrind * 1000:0.00};{(float)Get("gLat") * 1000:0.0};{sk.ContatoPeca};{VidaAgora():0};{Get("anim")}");
        if (g) {
          tg += Time.deltaTime; fim = j.transform.position;
          if (!float.IsNaN(folga)) { fmin = Mathf.Min(fmin, folga); fmax = Mathf.Max(fmax, folga); nf++; pecas.Add(sk.ContatoPeca); lmax = Mathf.Max(lmax, Mathf.Abs((float)Get("gLat"))); }
          if (!despejou && tg > 0.5f) {
            despejou = true; T.GetMethod("JuntarMalha", F).Invoke(sk, null);
            var wy = (List<Vector2>)Get("malhaWy"); var dn = (List<string>)Get("malhaDono"); var pf = (float[])Get("perfil");
            var sb = new StringBuilder(); sb.AppendLine("w_mm;y_mm;peca"); for (int k = 0; k < wy.Count; k += 4) sb.AppendLine($"{wy[k].x * 1000:0.0};{wy[k].y * 1000:0.0};{dn[k]}");
            if (pf != null) { sb.AppendLine("perfil"); for (int k = 0; k < pf.Length; k++) sb.AppendLine($"{(-0.08f + k * 0.0025f) * 1000:0.0};{pf[k] * 1000:0.0};trilho"); }
            sb.AppendLine("pecas (centro da caixa: ao longo do trilho; de lado; altura acima da linha, mm)");
            var pt0 = A + dir * Vector3.Dot(meu.transform.position - A, dir);
            foreach (var r in meu.GetComponentsInChildren<Renderer>()) { var c = r.bounds.center - pt0; sb.AppendLine($"{r.name};{Vector3.Dot(c, dir) * 1000:0};{Vector3.Dot(c, lado) * 1000:0};{c.y * 1000:0};tam {r.bounds.size * 1000}"); }
            { // pontas reais do shape (malha do Skating_Board) ao longo do skate, em relação à origem e ao ponto do trilho
              var sr = meu.GetComponentInChildren<SkinnedMeshRenderer>(); var mt = new Mesh(); sr.BakeMesh(mt, false); var M = Matrix4x4.TRS(sr.transform.position, sr.transform.rotation, Vector3.one);
              float zmin = 9f, zmax = -9f, xmin = 9f, xmax = -9f; var o = meu.transform.position; var fw = meu.transform.forward; var rt = meu.transform.right;
              foreach (var v0 in mt.vertices) { var v = M.MultiplyPoint3x4(v0); float z = Vector3.Dot(v - o, fw), x = Vector3.Dot(v - o, rt); zmin = Mathf.Min(zmin, z); zmax = Mathf.Max(zmax, z); xmin = Mathf.Min(xmin, x); xmax = Mathf.Max(xmax, x); }
              var pr = A + dir * Vector3.Dot(o - A, dir); float zt = Vector3.Dot(pr - o, fw), xt = Vector3.Dot(pr - o, rt);
              sb.AppendLine($"shape na origem do skate: comprimento {zmin * 1000:0}..{zmax * 1000:0} mm, largura {xmin * 1000:0}..{xmax * 1000:0} mm | linha do trilho em z {zt * 1000:0} x {xt * 1000:0} mm | rodas centro {meu.CentroRodas * 1000}");
            }
            sb.AppendLine($"shape frente·trilho {Vector3.Dot(meu.transform.forward, dir):0.00} frente·lado {Vector3.Dot(meu.transform.forward, lado):0.00} cima.y {meu.transform.up.y:0.00} | yaw corpo {(float)Get("yaw") * Mathf.Rad2Deg:0} trilho {PipaVerse.Tri.YawDe(dir) * Mathf.Rad2Deg:0} | gLat {(float)Get("gLat") * 1000:0} mm");
            System.IO.File.WriteAllText(P + nome + "_malha.csv", sb.ToString());
          }
          if (fotos < 3 && tg > 0.25f + fotos * 0.25f) { var de = fotos == 0 ? -lado : fotos == 1 ? -dir : (-lado - dir).normalized; Camera(meu.transform.position, meu.transform.position + de * 1.6f); yield return null; yield return Foto($"{nome}_{fotos}"); fotos++; }
        } else if (entrou) break;
      }
      System.IO.File.WriteAllText(P + nome + "_quadros.csv", log.ToString());
      string fo = nf > 0 ? $"folga malha×trilho {fmin * 1000:0.0}..{fmax * 1000:0.0} mm em {nf} quadros" : "sem medida de folga";
      rel.AppendLine($"{nome}: entrou={entrou} deslizou {Vector3.Distance(ini, fim):0.00} m em {tg:0.00} s | {fo} | encosta: {string.Join(",", pecas)} | de lado até {lmax * 1000:0} mm | vida {vida0:0}→{VidaAgora():0} | fotos {fotos}");
    }
    var fDist = rig.GetType().GetField("distancia"); float dist0 = (float)fDist.GetValue(rig);
    IEnumerator Tudo() {
      yield return new WaitForSeconds(1f); 
      foreach (var id in new[] { "grind_50_50", "grind_5_0", "nosegrind", "smith", "feeble", "crooked", "boardslide", "lipslide", "tailslide", "darkslide" }) yield return Grind(id, false);
      yield return Grind("grind_50_50", true);
      if (sk.Ativo) sk.Desmontar(); fDist.SetValue(rig, dist0);
      System.IO.File.WriteAllText(P + "relatorio.txt", rel.ToString()); System.IO.File.WriteAllText(P + "pronto.txt", "ok");
    }
    j.StartCoroutine(Tudo()); return "teste iniciado";
  }
}
