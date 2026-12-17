// T16 19/11/2026 (cópia adaptada do o12h_medir): árvores de longe. ARG = "<rotulo>;<modos>;<tomadas>". modos: lista com "antigo" (desenho de
// antes do o12h: cheia até 160 m) e/ou "leve" (o jogo hoje). Foto: <nome>_<rotulo>_<modo>.png em production/qa/evidence/pedidos_2026-11-19/t16_arvores/play/.
// Original: 12–13/11/2026 o12h (Play, save de teste): mede e fotografa ANTES x DEPOIS das árvores/plantas leves no mesmo ponto e na mesma sessão.
// ARG: tomadas separadas por '|', cada uma "nome,px,pz,tx,tz,altAlvo". Para cada tomada: teleporta o jogador para (px,pz), câmera do
// jogo em 1ª pessoa olhando (tx, chão+altAlvo, tz), hora 12h; espera os setores (32 s), acerta o chão de novo e espera mais 4 s;
// depois liga o modo antigo (FlorestaReelo.ModoAntigo e PlantasInstanciadas.ModoAntigo = true, o desenho de antes do o12h), espera
// 2,5 s, mede 2,5 s e tira a foto; desliga (leve) e repete. Fecha o "Bem-vindo de volta" antes de cada foto.
// Medidas: tempo de quadro (média/p95), UnityStats (tris, batches, setPass, shadowCasters) e os contadores da floresta e das plantas.
// Saída: tools/agentes_2026-11-12/o12h/fotos/<nome>_antes|_depois.png e medidas.txt (acrescenta). Sem câmera extra, sem RenderTexture.
using UnityEngine; using UnityEditor; using System.Collections; using System.Reflection;
public static class Script {
  const BindingFlags T = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var partes = "depois;antigo,leve;S_30m,570,-137,600,-178,5|S_80m,520,-137,600,-178,5|S_150m,450,-137,600,-178,5|S_250m,350,-137,600,-178,6|E_30m,1000,390,1030,420,5|E_80m,1000,340,1030,420,5|E_150m,1000,270,1030,420,6|E_250m,1000,170,1030,420,8|M_moitas_perto,-262,200,-276,212,0.6".Split(';'); string rotulo = partes[0]; var modos = partes[1].Split(','); var tomadas = partes[2].Split('|');
    string dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-19/t16_arvores/play/"; System.IO.Directory.CreateDirectory(dir);
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", T);
    System.IO.File.WriteAllText(dir + "andamento.txt", "inicio " + System.DateTime.Now + "\n");
    void FecharMenu() {
      var mn = typeof(PipaVerse.Jogo).GetField("menu", T)?.GetValue(j) as PipaVerse.Demo.MenuInicial;
      if (mn != null && mn.Aberto) (typeof(PipaVerse.Demo.MenuInicial).GetField("aoVoltar", T)?.GetValue(mn) as System.Action)?.Invoke(); }
    // chão: o ponto mais alto que não é colisor de tronco da floresta
    float Chao(float x, float z) {
      float best = float.NaN;
      foreach (var hh in Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore)) {
        var tr = hh.collider.transform; if (tr.parent != null && tr.parent.name.StartsWith("FlorestaColisores")) continue;
        if (float.IsNaN(best) || hh.point.y > best) best = hh.point.y; }
      return float.IsNaN(best) ? 0f : best; }
    // o cartão "Clique para jogar" (editor sem foco) cobre o meio da foto: some só no quadro da foto (a HUD repõe no próximo Update)
    void EsconderCartao() {
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
      var st = hud != null ? typeof(PipaVerse.UI.HudUI).GetField("start", T)?.GetValue(hud) as Component : null;
      if (st != null) st.gameObject.SetActive(false); }
    void Olhar(Vector3 alvo) { FecharMenu(); mi.Invoke(j, new object[] { alvo, false, 0f }); }
    IEnumerator R() {
      foreach (var tom in tomadas) {
        var a = tom.Split(','); string nome = a[0]; float F(int i) => float.Parse(a[i], ci);
        PipaVerse.FlorestaReelo.ModoAntigo = false; PipaVerse.PlantasInstanciadas.ModoAntigo = false;
        jog.Teleportar(new Vector3(F(1), Chao(F(1), F(2)) + 0.05f, F(2)));
        var alvo = new Vector3(F(3), Chao(F(3), F(4)) + F(5), F(4));
        PipaVerse.CicloDiaNoite.DefinirHora(12f);
        for (float t = 0; t < 32f; t += Time.unscaledDeltaTime) { Olhar(alvo); yield return null; }
        jog.Teleportar(new Vector3(F(1), Chao(F(1), F(2)) + 0.05f, F(2)));
        alvo = new Vector3(F(3), Chao(F(3), F(4)) + F(5), F(4));
        PipaVerse.CicloDiaNoite.DefinirHora(12f);
        for (float t = 0; t < 4f; t += Time.unscaledDeltaTime) { Olhar(alvo); yield return null; }
        foreach (var modo in modos) { bool antigo = modo == "antigo";
          PipaVerse.FlorestaReelo.ModoAntigo = antigo; PipaVerse.PlantasInstanciadas.ModoAntigo = antigo;
          for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime) { Olhar(alvo); yield return null; }
          int n = 0; float soma = 0; var dts = new System.Collections.Generic.List<float>();
          long tri = 0, bat = 0, sp = 0, sc = 0, fT = 0, fS = 0, pT = 0, pS = 0; long fc = 0, fd = 0, fk = 0, pd = 0;
          for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime) {
            Olhar(alvo);
            yield return null;
            n++; soma += Time.unscaledDeltaTime; dts.Add(Time.unscaledDeltaTime);
            tri += UnityStats.triangles; bat += UnityStats.batches; sp += UnityStats.setPassCalls; sc += UnityStats.shadowCasters;
            fT += PipaVerse.FlorestaReelo.UltTriangulos; fS += PipaVerse.FlorestaReelo.UltTriangulosSombra;
            fc += PipaVerse.FlorestaReelo.UltCheias; fd += PipaVerse.FlorestaReelo.UltDecimadas; fk += PipaVerse.FlorestaReelo.UltCartoes;
            pT += PipaVerse.PlantasInstanciadas.UltTriangulos; pS += PipaVerse.PlantasInstanciadas.UltTriangulosSombra; pd += PipaVerse.PlantasInstanciadas.UltDesenhadasJogo;
          }
          dts.Sort(); int N = Mathf.Max(1, n);
          var cam = Camera.main; var cp = cam != null ? cam.transform.position : Vector3.zero;
          string tag = rotulo + "_" + modo;
          string txt = $"{nome}_{tag} cam=({cp.x:F0},{cp.y:F0},{cp.z:F0}) alvo=({alvo.x:F0},{alvo.y:F0},{alvo.z:F0}) | quadro medio={soma / N * 1000:F1} ms p95={(dts.Count > 0 ? dts[(int)(dts.Count * 0.95f)] * 1000 : 0):F1} ms (n={n}) | " +
            $"UnityStats tris={tri / N} batches={bat / N} setPass={sp / N} shadowCasters={sc / N} | " +
            $"floresta tris={fT / N} (sombra {fS / N}) cheias={fc / N} decimadas={fd / N} cartoes={fk / N} | plantas tris={pT / N} (sombra {pS / N}) desenhadas={pd / N}\n";
          Olhar(alvo); yield return null;
          EsconderCartao();
          yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
          System.IO.File.WriteAllBytes(dir + nome + "_" + tag + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
          System.IO.File.AppendAllText(dir + "medidas.txt", txt);
          System.IO.File.AppendAllText(dir + "andamento.txt", nome + "_" + tag + " ok\n");
        }
      }
      PipaVerse.FlorestaReelo.ModoAntigo = false; PipaVerse.PlantasInstanciadas.ModoAntigo = false;
      typeof(PipaVerse.Jogo).GetMethod("ConferirFim", T)?.Invoke(j, null);
      System.IO.File.AppendAllText(dir + "andamento.txt", "fim\n");
    }
    j.StartCoroutine(R()); return $"indo {tomadas.Length} tomadas";
  }
}
