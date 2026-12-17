// 04/12/2026 (Eduardo: "troque todas as rabiolas de tudo onde as de laço aparecem"): PROVA em Play já aberto (não grava nada, não troca
// o save). ARG (@ARG@):
//   lancar        — mundo livre; a pipa do jogador sobe (Lancar + empinando)
//   censo         — todo renderer ATIVO nas cenas: algum com cara de laço/tira/sacolinha fora de uma RabiolaFitas? + rabiolas de cada pipa
//   olhar:jog|npc|fio|N — câmera do JOGO (yaw/pitch/fov do rig, nada de câmera nova) na rabiola da pipa do jogador / da criança mais
//                   perto com pipa no ar / onde ficavam as rabiolas dos fios / na N-ésima criança com pipa no ar
//   ir:fio        — jogador perto do Rabiola_Vila_07 (as rabiolas dos fios saíram: SemRamais)
//   foto:NOME     — print da tela do jogo em tools/laco_fitas_04-12/prints/NOME.png
//   fim           — fov 60
using UnityEngine; using System.Reflection; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) { for (var t = o?.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void Olhar(PipaVerse.Jogo j, Vector3 foco, float meia) {
    var cam = Camera.main; var rig = G(j, "rig"); var dv = foco - cam.transform.position;
    rig.GetType().GetField("yaw", F).SetValue(rig, Mathf.Atan2(dv.x, -dv.z));
    rig.GetType().GetField("pitch", F).SetValue(rig, Mathf.Asin(Mathf.Clamp(dv.normalized.y, -1f, 1f)));
    cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(meia / dv.magnitude) * Mathf.Rad2Deg, 3f, 60f);
  }
  static Vector3 MeioRabiola(PipaVerse.Pipa k) {
    var rab = G(k, "rabiola"); var pts = (Vector3[])G(rab, "points"); int n = (int)G(rab, "n");
    return pts != null && n > 2 ? pts[n / 3] : k.position;
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var jog = (PipaVerse.Jogador)G(j, "jogador"); var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = mis.pipaJogador;
    var lista = ((System.Collections.IEnumerable)G(mis, "praca_"))?.Cast<object>().ToList() ?? new List<object>();
    var kites = lista.Select(e => (k: (PipaVerse.Pipa)G(e, "kite"), nome: (string)G(e, "nome"))).Where(x => x.k != null).ToList();
    var sb = new StringBuilder();
    if (ARG == "lancar") {
      PipaVerse.Demo.EstadoDemo.SemGravar = true;
      if (mis.fase != PipaVerse.Demo.Missao.Fase.Livre) mis.IniciarLivre();
      if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar();
      if (p.state == PipaVerse.EstadoPipa.Guardada) { p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); }
      return $"pipa do jogador {p.state} linha {p.lineLength:0} m";
    }
    if (ARG == "censo") {
      var re = new Regex("(la[cç]o|sacol|tira|rabiola)", RegexOptions.IgnoreCase);
      var tFitas = typeof(PipaVerse.RabiolaFitas);
      int ativos = 0, dentroFitas = 0; var suspeitos = new Dictionary<string, int>();
      foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
        if (!r.enabled || !r.gameObject.activeInHierarchy) continue; ativos++;
        if (r.GetComponentInParent(tFitas) != null) { dentroFitas++; continue; }
        if (r is LineRenderer) continue;   // fio da corrente (Rabiola) — linha, não laço
        var mf = r.GetComponent<MeshFilter>(); string mn = mf && mf.sharedMesh ? mf.sharedMesh.name : (r is SkinnedMeshRenderer s && s.sharedMesh ? s.sharedMesh.name : "");
        string mats = string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name));
        if (!re.IsMatch(r.name) && !re.IsMatch(mn) && !re.IsMatch(mats)) continue;
        var t = r.transform; string cam = t.name; for (int d = 0; d < 3 && t.parent; d++) { t = t.parent; cam = t.name + "/" + cam; }
        string k = Regex.Replace(cam + " | " + mn + " | " + mats, "[0-9]+", "#");
        suspeitos[k] = suspeitos.TryGetValue(k, out var c) ? c + 1 : 1;
      }
      sb.Append($"renderers ativos {ativos}; dentro de RabiolaFitas {dentroFitas}; suspeitos {suspeitos.Values.Sum()}\n");
      foreach (var kv in suspeitos.OrderByDescending(x => x.Value).Take(25)) sb.Append($"  {kv.Value}x {kv.Key}\n");
      int comF = 0, semF = 0, cauda = 0, caudaF = 0; var sem = new List<string>();
      foreach (var x in kites.Select(x => x.k).Append(p)) {
        if (x == null || !x.InWorld) continue;
        var rab = G(x, "rabiola"); var cf = x.ModeloAtual != null ? null : (object)null;
        bool f = rab != null && (bool)rab.GetType().GetProperty("ComFitas").GetValue(rab);
        var rabGo = rab != null ? ((LineRenderer)G(rab, "obj"))?.gameObject : null; bool ativa = rabGo != null && rabGo.activeInHierarchy;
        if (ativa) { if (f) comF++; else { semF++; sem.Add(x.ModeloAtual); } }
      }
      foreach (var c2 in Object.FindObjectsByType<PipaVerse.CaudaFisica>(FindObjectsSortMode.None)) {
        if (!c2.isActiveAndEnabled) continue; cauda++; if (c2.ComFitas) caudaF++;
      }
      sb.Append($"rabiolas com física ativas: {comF} com fitas, {semF} sem fitas {string.Join(",", sem.Take(8))}; caudas de pipa-modelo ativas {cauda} (com fitas {caudaF}, as outras são fitas/rabo/biruta do modelo)\n");
      var rf = Object.FindObjectsByType<PipaVerse.RabiolaFitas>(FindObjectsSortMode.None);
      sb.Append($"RabiolaFitas no mundo: {rf.Length} (ativas {rf.Count(z => z.isActiveAndEnabled)}); SemRamais enfeites desligados: {PipaVerse.Mundo.SemRamais.Enfeites}");
      return sb.ToString();
    }
    if (ARG.StartsWith("olhar:")) {
      var q = ARG.Substring(6);
      if (q == "jog") { if (!p.InWorld) return "pipa do jogador fora do mundo"; Olhar(j, Vector3.Lerp(p.position, MeioRabiola(p), 0.6f), 3.2f); return $"olhando a pipa do jogador ({p.state}) a {Vector3.Distance(Camera.main.transform.position, p.position):0} m fov {Camera.main.fieldOfView:0.0}"; }
      if (q == "fio") { var t = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(z => z.name == "Rabiola_Vila_07" && z.gameObject.scene.IsValid()); if (t == null) return "sem Rabiola_Vila_07"; Olhar(j, t.position, 6f); return $"olhando onde ficava Rabiola_Vila_07 (ativo={t.gameObject.activeInHierarchy}) a {Vector3.Distance(Camera.main.transform.position, t.position):0} m"; }
      var no_ar = kites.Where(x => x.k.InWorld && x.k.Active && x.k.lineLength > 10f).OrderBy(x => Vector3.Distance(x.k.position, Camera.main.transform.position)).ToList();
      if (no_ar.Count == 0) return "nenhuma criança com pipa no ar";
      int i = q == "npc" ? 0 : Mathf.Clamp(int.Parse(q), 0, no_ar.Count - 1); var kk = no_ar[i].k;
      Olhar(j, Vector3.Lerp(kk.position, MeioRabiola(kk), 0.6f), 3.2f);
      return $"olhando {no_ar[i].nome} ({kk.ModeloAtual}) a {Vector3.Distance(Camera.main.transform.position, kk.position):0} m; {no_ar.Count} no ar";
    }
    if (ARG == "ir:fio") { var t = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(z => z.name == "Rabiola_Vila_07" && z.gameObject.scene.IsValid()); if (t == null) return "sem Rabiola_Vila_07";
      var alvo = t.position + new Vector3(6f, 0f, 6f); if (Physics.Raycast(alvo + Vector3.up * 40f, Vector3.down, out var h, 80f, PipaVerse.Tri.MascaraCenario)) alvo = h.point + Vector3.up * 0.05f;
      if (p.InWorld) p.Sumir(); jog.Teleportar(alvo); return $"jogador em {alvo} perto de {t.position}"; }
    if (ARG.StartsWith("foto:")) { var f = "D:/Pipa Verse/Pipa-Verse/tools/laco_fitas_04-12/prints/" + ARG.Substring(5) + ".png"; ScreenCapture.CaptureScreenshot(f); return "print " + f; }
    if (ARG == "fim") { if (Camera.main) Camera.main.fieldOfView = 60f; return "fov 60"; }
    return "ARG?";
  }
}
