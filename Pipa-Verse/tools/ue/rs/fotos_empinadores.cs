// [17/10/2026] Fotos do jogador empinando junto com a molecada (Missao: Praça do Vento, Pracinha da Vila, Arena, Laje Nova e os soltos
// nas ruas). Câmera: callback de beginCameraRendering põe a Camera.main no ponto da foto só na hora de renderizar (sem câmera nova,
// LEI de 05/10); "fim" tira o callback e a câmera volta ao jogador.
// Modo (@ARG@): "estado" | "ir N" (teleporta ao lado da fileira N e solta a pipa, dando linha) | "linha 0/1" | "cam N" | "foto NOME" | "fim".
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.AI; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string CHAVE = "fotos_empinadores_cb";
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static readonly (string nome, Vector3 c, float raio)[] Lugares = {
    ("Praca_do_Vento", new Vector3(775f, 0.4f, 36f), 50f), ("Pracinha_da_Vila", new Vector3(-26f, 6f, -26f), 40f),
    ("Arena", new Vector3(371f, 0f, 49f), 50f), ("Laje_Nova", new Vector3(-33.5f, 0.3f, 233f), 50f),
    ("Rua_Vila", new Vector3(0f, 0f, -50f), 170f), ("Rua_Laje_Nova", new Vector3(-10f, 0f, 323f), 160f), ("Rua_Praca", new Vector3(771f, 0f, 40f), 190f) };
  static object F(object o, string n) => o.GetType().GetField(n, BF).GetValue(o);
  static List<Transform> Criancas(int n) {
    var todos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name.StartsWith("Empinador_")).Select(p => p.transform).ToList();
    var (_, c, r) = Lugares[n];
    var perto = todos.Where(t => Flat(t.position - c).magnitude < r).ToList();
    if (n < 4) return perto;
    // soltos: os que estão longe (> 32 m) dos 4 lugares de empinar
    return perto.Where(t => Enumerable.Range(0, 4).All(k => Flat(t.position - Lugares[k].c).magnitude > Lugares[k].raio)).ToList();
  }
  static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
  static Vector3 Vento(PipaVerse.Jogo j) => ((PipaVerse.Vento)F(j, "vento")).DirecaoBase();
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var jog = (PipaVerse.Jogador)F(j, "jogador"); var pipa = (PipaVerse.Pipa)F(j, "pipa");
    var w = Vento(j); var lado = new Vector3(-w.z, 0, w.x);
    if (arg == "estado") {
      var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
      var s = $"fase={(m != null ? m.fase.ToString() : "-")} jogador={jog.Posicao} pipa={pipa.state} linha={pipa.lineLength:F0} vento={w}";
      for (int n = 0; n < Lugares.Length; n++) {
        var cs = Criancas(n);
        int genies = cs.Count(t => t.GetComponent("AvatarJogador") != null);
        int noAr = 0;
        s += $" | {Lugares[n].nome}: {cs.Count} crianças, {genies} com Genies";
      }
      var ciclo = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(x => x.GetType().Name == "CicloDiaNoite");
      if (ciclo != null) { var hf = ciclo.GetType().GetField("hora", BF) ?? ciclo.GetType().GetField("horaAtual", BF); s += $" | hora={(hf != null ? hf.GetValue(ciclo) : "?")}"; }
      return s;
    }
    if (arg.StartsWith("hora")) { PipaVerse.CicloDiaNoite.DefinirHora(float.Parse(arg.Substring(5), System.Globalization.CultureInfo.InvariantCulture)); return $"hora={PipaVerse.CicloDiaNoite.Hora:F1} noite={PipaVerse.CicloDiaNoite.Noite:F2}"; }
    var m7 = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
    var digoT = m7 != null && m7.digoP != null ? m7.digoP.transform : null;
    var digoKite = m7 != null ? (PipaVerse.Pipa)F(m7, "digoKite") : null;
    if (arg == "digo") return $"digo={(digoT ? digoT.position.ToString() : "-")} pipa do Digo={(digoKite != null ? digoKite.state + " linha " + digoKite.lineLength.ToString("F0") + " em " + digoKite.position : "nenhuma")} | jogador={jog.Posicao}";
    if (arg.StartsWith("linha")) { PipaVerse.Jogo.SoltarTeste = arg.EndsWith("1") ? true : (bool?)null; return "soltar=" + PipaVerse.Jogo.SoltarTeste; }
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (arg.StartsWith("cam") || arg == "fim") { if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
    var hud = F(j, "hud"); var esc = hud.GetType().GetField("EsconderInicio", BF);
    if (arg == "fim") { PipaVerse.Jogo.SoltarTeste = null; PipaVerse.Jogo.PilotoTeste = false; pipa.canBeCut = true; esc.SetValue(hud, false); typeof(PipaVerse.Jogo).GetField("everLocked", BF).SetValue(j, false); if (pipa.Active) pipa.Guardar(); typeof(PipaVerse.Jogo).GetField("empinando", BF).SetValue(j, false); return "callback tirado; câmera volta ao jogador; piloto desligado"; }
    if (arg.StartsWith("foto")) {
      var p = System.IO.Path.GetFullPath("../tools/fotos_empinadores/" + arg.Substring(5) + ".png");
      System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)); ScreenCapture.CaptureScreenshot(p); return "foto " + p;
    }
    var partes = arg.Split(' '); int k = int.Parse(partes[1]); int pular = partes.Length > 2 ? int.Parse(partes[2]) : 0;
    string nomeL = k == 7 ? "Digo" : Lugares[k].nome;
    var crs = k == 7 ? new List<Transform> { digoT } : Criancas(k); if (crs.Count == 0 || crs[0] == null) return "ninguém em " + nomeL;
    if (arg.StartsWith("ir")) {
      // criança de referência: no lugar, a do meio da fileira; na rua, a mais perto do centro do bairro
      var media = crs.Aggregate(Vector3.zero, (a, t) => a + t.position) / crs.Count;
      // ao lado de uma criança do meio da fileira, num ponto com o caminho da pipa livre (a favor do vento, subindo)
      Transform ref0 = null; var alvo = Vector3.zero; bool achou = false;
      foreach (var t in crs.OrderBy(t => (t.position - media).sqrMagnitude).Skip(pular)) {
        foreach (var dl in new[] { 2.2f, -2.2f, 3.5f, -3.5f }) {
          var c = t.position + lado * dl;
          if (!NavMesh.SamplePosition(c, out var hit, 2f, NavMesh.AllAreas)) continue;
          var m0 = hit.position + Vector3.up * 1.4f; var ate = w * 20f + Vector3.up * 14f;
          if (Physics.Raycast(m0, ate.normalized, ate.magnitude, ~0, QueryTriggerInteraction.Ignore)) continue;
          ref0 = t; alvo = hit.position; achou = true; break;
        }
        if (achou) break;
      }
      if (!achou) return "sem ponto livre ao lado das crianças em " + nomeL;
      if (pipa.Active) pipa.Guardar();
      jog.Teleportar(alvo);
      typeof(PipaVerse.Jogo).GetField("empinando", BF).SetValue(j, false);
      var mao = (Vector3)jog.GetType().GetMethod("PosicaoMao", BF).Invoke(jog, null);
      pipa.canBeCut = false;   // só durante as fotos: na Praça do Vento o Digo corta a linha em segundos (o "fim" devolve)
      pipa.Lancar(mao);
      typeof(PipaVerse.Jogo).GetField("empinando", BF).SetValue(j, true);
      PipaVerse.Jogo.SoltarTeste = null; PipaVerse.Jogo.AlvoPilotoTeste = null; PipaVerse.Jogo.PilotoTeste = true;   // a IA dos empinadores segura a pipa no alto
      return $"{nomeL}: jogador em {alvo} ao lado de {ref0.name}; {crs.Count} crianças; pipa {pipa.state}";
    }
    // cam: atrás do jogador, um pouco para o lado e acima, olhando para onde as pipas voam (a favor do vento e para cima)
    // foco: o jogador; com o Digo (7), o meio dos dois; "camsodigo" = só o Digo e a pipa dele
    bool soDigo = arg.StartsWith("camsodigo");
    var pj = k != 7 ? jog.Posicao : soDigo ? digoT.position : (jog.Posicao + digoT.position) * 0.5f; var peito = pj + Vector3.up * 1.2f;
    var pipaFoco = k == 7 && digoKite != null && (soDigo || !pipa.Active) ? digoKite : pipa;
    var alvoPipa = k == 7 && digoKite != null && pipa.Active && !soDigo ? (pipa.position + digoKite.position) * 0.5f : pipaFoco.position;
    // primeiro ponto (atrás, de lado, acima) com a vista livre até o jogador e até a pipa dele
    var pos = Vector3.zero; bool livre = false; string motivo = "";
    var longe = new[] { (20f, 8f, 9f), (20f, -8f, 9f), (16f, 0f, 7f), (14f, 10f, 6f), (14f, -10f, 6f) };
    var alto = new[] { (7f, 3f, 11f), (7f, -3f, 11f), (9f, 0f, 13f), (5f, 5f, 9f), (5f, -5f, 9f) };
    var bemPerto = new[] { (4.5f, 2.2f, 1.9f), (4.5f, -2.2f, 1.9f), (5.5f, 3f, 2.3f), (5.5f, -3f, 2.3f) };
    var perto = new[] { (10f, 4f, 3.6f), (10f, -4f, 3.6f), (9f, 5f, 3.2f), (9f, -5f, 3.2f), (7f, 3f, 2.5f), (7f, -3f, 2.5f), (6f, 0f, 2.2f), (11f, 7f, 5f), (11f, -7f, 5f), (4.5f, 2f, 1.8f), (4.5f, -2f, 1.8f) };
    foreach (var (tras, lat, alt) in (arg.StartsWith("camlonge") ? longe.Concat(perto) : arg.StartsWith("camalto") ? alto.Concat(perto) : arg.Contains("perto") ? bemPerto.Concat(perto) : perto)) {
      var c = pj - w * tras + lado * lat + Vector3.up * alt;
      if (Physics.CheckSphere(c, 0.4f, ~0, QueryTriggerInteraction.Ignore)) { motivo += $" ({tras},{lat}) dentro;"; continue; }
      if (Physics.Linecast(c, peito, out var h1, ~0, QueryTriggerInteraction.Ignore) && (h1.point - peito).magnitude > 0.8f) { motivo += $" ({tras},{lat}) jogador tapado por {h1.collider.name};"; continue; }
      if (pipaFoco.Active && Physics.Linecast(c, alvoPipa, out var h2, ~0, QueryTriggerInteraction.Ignore)) { motivo += $" ({tras},{lat}) pipa tapada por {h2.collider.name};"; continue; }
      if (pular-- > 0) { motivo += $" ({tras},{lat}) pulado;"; continue; }
      pos = c; livre = true; break;
    }
    if (!livre) pos = pj - w * 5f + Vector3.up * 2.5f;
    var olhar = Vector3.Lerp(peito, pipaFoco.Active ? alvoPipa : pj + w * 16f + Vector3.up * 10f, arg.StartsWith("camlonge") ? 0.45f : arg.StartsWith("camalto") ? 0.5f : 0.2f);
    esc.SetValue(hud, true); typeof(PipaVerse.Jogo).GetField("everLocked", BF).SetValue(j, true);   // sem o cartão "Clique para jogar"
    var rot = Quaternion.LookRotation(olhar - pos);
    System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); };
    RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    int noAr2 = crs.Count(t => true);
    return $"cam {nomeL} {motivo} pos={pos} olhar={olhar} pipa jogador={pipa.state} alt={pipa.AlturaAcimaDaMao():F1} linha={pipa.lineLength:F0}";
  }
}
