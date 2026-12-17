// 06/11/2026 agente NN (copia do II_colisao.cs) — EM PLAY: colisão das frentes de pedra antes/depois de passar os "Box" para o objeto "Colisores".
// II_objetos/colisao_arg.txt = "gravar" (antes: grava a caixa no mundo de cada Box em frentes_boxes.txt e confere),
// "conferir" (lê o arquivo e testa se cada caixa continua ocupada por um colisor) ou "andar <rotulo>" (põe o jogador a 2,5 m
// de 4 caixas e anda 3 s na direção delas pelo controle do jogo: tem que parar ANTES da caixa). Resultado em medicoes/.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Text;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/NN_malhas/";
  static readonly CultureInfo ci = CultureInfo.InvariantCulture;
  static List<Bounds> Ler() => System.IO.File.ReadAllLines(DIR + "frentes_boxes.txt").Where(l => l.Length > 0).Select(l => { var a = l.Split(' ').Select(x => float.Parse(x, ci)).ToArray(); return new Bounds(new Vector3(a[0], a[1], a[2]), new Vector3(a[3], a[4], a[5])); }).ToList();
  static string Conferir(List<Bounds> bs) {
    int ok = 0; var falha = new List<int>();
    for (int i = 0; i < bs.Count; i++) {
      var hits = Physics.OverlapBox(bs[i].center, bs[i].extents * 0.45f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
      if (hits.Any(h => h is BoxCollider && (h.name == "Colisores" || h.name == "Box"))) ok++; else falha.Add(i);
    }
    return $"caixas ocupadas por colisor: {ok}/{bs.Count}" + (falha.Count > 0 ? " faltando: " + string.Join(",", falha.Take(20)) : "");
  }
  static List<(Vector3 ini, Vector3 dir, Bounds b)> testes; static int k; static double t0; static string rotulo; static StringBuilder res;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var arg = System.IO.File.ReadAllText(DIR + "colisao_arg.txt").Trim().Split(' ');
    System.IO.Directory.CreateDirectory(DIR + "medicoes");
    if (arg[0] == "gravar") {
      var fr = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_FrentesPedra"); if (!fr) return "sem frentes";
      var bs = fr.GetComponentsInChildren<BoxCollider>(true).Where(b => b.name == "Box" && b.transform.parent && b.transform.parent.name == "Colisores").Select(b => b.bounds).ToList();
      System.IO.File.WriteAllLines(DIR + "frentes_boxes.txt", bs.Select(b => string.Join(" ", new[] { b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z }.Select(x => x.ToString("R", ci)))));
      var r = "gravadas " + bs.Count + " | " + Conferir(bs); System.IO.File.WriteAllText(DIR + "medicoes/colisao_antes.txt", r); return r;
    }
    if (arg[0] == "conferir") { var r = Conferir(Ler()); System.IO.File.WriteAllText(DIR + "medicoes/colisao_" + (arg.Length > 1 ? arg[1] : "depois") + ".txt", r); return r; }
    // andar: 4 caixas baixas e largas (muretas), lado livre
    rotulo = arg.Length > 1 ? arg[1] : "x"; res = new StringBuilder();
    var lista = Ler(); testes = new List<(Vector3, Vector3, Bounds)>();
    foreach (var b in lista.OrderByDescending(b => Mathf.Max(b.size.x, b.size.z)).ThenBy(b => b.center.x)) {
      if (b.size.y < 0.5f || b.size.y > 4f) continue;
      bool eixoX = b.size.x < b.size.z;   // anda pelo lado mais fino
      foreach (var s in new[] { 1f, -1f }) {
        var dir = eixoX ? new Vector3(-s, 0, 0) : new Vector3(0, 0, -s);
        var ini = b.center - dir * ((eixoX ? b.extents.x : b.extents.z) + 2.5f);
        if (!Physics.Raycast(ini + Vector3.up * 3f, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore)) continue;
        ini.y = h.point.y + 0.05f;
        if (Mathf.Abs(ini.y - b.min.y) > 0.6f) continue;
        if (Physics.CheckCapsule(ini + Vector3.up * 0.4f, ini + Vector3.up * 1.6f, 0.35f, ~0, QueryTriggerInteraction.Ignore)) continue;
        testes.Add((ini, dir, b)); break;
      }
      if (testes.Count >= 4) break;
    }
    k = -1; Proximo(); EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "andando em " + testes.Count + " caixas";
  }
  static void Proximo() {
    k++; PipaVerse.Jogo.DirTeste = null;
    if (k >= testes.Count) { EditorApplication.update -= Passo; System.IO.File.WriteAllText(DIR + "medicoes/colisao_andar_" + rotulo + ".txt", res.ToString()); return; }
    var j = PipaVerse.Jogador.Atual; j.Teleportar(testes[k].ini); j.transform.rotation = Quaternion.LookRotation(testes[k].dir);
    t0 = EditorApplication.timeSinceStartup;
  }
  static void Passo() {
    if (!EditorApplication.isPlaying) { EditorApplication.update -= Passo; return; }
    double t = EditorApplication.timeSinceStartup - t0; var tt = testes[k];
    if (t > 0.6 && t < 3.6) PipaVerse.Jogo.DirTeste = tt.dir;
    if (t < 3.8) return;
    var p = PipaVerse.Jogador.Atual.transform.position; var bb = tt.b; bb.Expand(new Vector3(0.05f, 10f, 0.05f));
    float frente = Vector3.Dot(p - tt.b.center, tt.dir), meia = Mathf.Abs(Vector3.Dot(tt.b.extents, tt.dir));
    bool atravessou = bb.Contains(p) || frente > -meia;
    res.AppendLine($"caixa {tt.b.center.ToString("F2")} tam {tt.b.size.ToString("F2")}: andou {Vector3.Distance(p, tt.ini):F2} m, parou a {(-frente - meia):F2} m da face -> {(atravessou ? "ATRAVESSOU" : "BARRADO")}");
    Proximo();
  }
}
