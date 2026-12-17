// 20/10/2026 T4 (roupas uma por cima da outra na Reelo Wear). ARG:
//  entrar        — leva o jogador à porta da Reelo Wear e entra (EntrarInterior("roupas"))
//  painel        — abre o painel da loja dentro da sala (AbrirLoja("roupas") → provador)
//  contar        — conta as peças vestidas no avatar por vaga (escreve em tools/agentes_20-10/T4/contagem.txt)
//  seq NOME      — sequência: prova/compra/equipa peças de cima e de baixo, conta e tira print a cada passo (assíncrono;
//                  log em tools/agentes_20-10/T4/seq_NOME.txt, prints em historia/cap2/missao/fotos/t4_NOME_k.png)
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T4/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/";
  static object G(object o, string n) => o.GetType().GetField(n, F)?.GetValue(o) ?? o.GetType().GetProperty(n, F)?.GetValue(o);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  static PipaVerse.Jogo J => Object.FindFirstObjectByType<PipaVerse.Jogo>();

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    System.IO.Directory.CreateDirectory(DIR);
    var j = J;
    if (ARG == "entrar") { var jog = (PipaVerse.Jogador)G(j, "jogador");
      var it = PipaVerse.Demo.Interativo.Todos.FirstOrDefault(i => i != null && i.name.Contains("loja_roupas")); if (it == null) return "sem interativo loja_roupas";
      var alvo = it.transform.position + Vector3.back * 1.5f; if (Physics.Raycast(alvo + Vector3.up * 3f, Vector3.down, out var h, 10f)) alvo.y = h.point.y + 0.05f; jog.Teleportar(alvo);
      M(j, "EntrarInterior", "roupas"); return "entrando na Reelo Wear"; }
    if (ARG == "painel") { M(j, "AbrirLoja", "roupas"); return "painel aberto; cenaLoja=" + G(j, "cenaLoja") + " interior=" + G(j, "interiorAtual"); }
    if (ARG == "contar") { var c = Contar("contar"); System.IO.File.WriteAllText(DIR + "contagem.txt", c); return c.Replace("\n", " || ").Replace("\"", "'"); }
    if (ARG.StartsWith("seq ")) { nome = ARG.Substring(4); Montar(); passo = 0; proximo = (double)Time.time + 0.2; log.Clear();
      EditorApplication.update -= Tick; EditorApplication.update += Tick; return "sequência " + nome + " com " + passos.Count + " passos"; }
    return "ARG?";
  }

  // ---------------------------------------------------------------- sequência
  static bool capturado; static string nome; static int passo; static double proximo; static readonly StringBuilder log = new StringBuilder();
  static readonly List<(string desc, System.Action acao, double espera, bool contar)> passos = new List<(string, System.Action, double, bool)>();
  static PipaVerse.Demo.Catalogo.Item Item(string id) => PipaVerse.Demo.Catalogo.De(id);
  static void Selecionar(string id) { var inv = G(J, "inventario"); M(inv, "Selecionar", Item(id)); }
  static void Clicar(string id) { var inv = G(J, "inventario"); M(inv, "Clicar", Item(id)); }

  static void Montar() {
    passos.Clear();
    var roupas = PipaVerse.Demo.Catalogo.Itens.Where(i => i.tipo == "roupa").ToList();
    var cima = roupas.Where(i => i.parte == "cima").Select(i => i.id).ToList();
    var baixo = roupas.Where(i => i.parte == "baixo").Select(i => i.id).ToList();
    var inteira = roupas.Where(i => i.parte == "inteira").Select(i => i.id).ToList();
    passos.Add(("inicio", () => { }, 0.3, true));
    // provar (só prévia) 2 de cima e 2 de baixo, uma a uma
    foreach (var id in cima.Take(2).Concat(baixo.Take(2)).ToList()) passos.Add(("provar " + id, () => Selecionar(id), 2.6, true));
    // comprar/equipar 2 de cima e 2 de baixo em sequência
    foreach (var id in new[] { cima.ElementAtOrDefault(0), baixo.ElementAtOrDefault(0), cima.ElementAtOrDefault(1), baixo.ElementAtOrDefault(1) }.Where(x => x != null).ToList())
      passos.Add(("selecionar+equipar " + id, () => { Selecionar(id); Clicar(id); }, 2.8, true));
    // cliques rápidos (0,15 s) em 3 peças de cima seguidas
    var rap = cima.Skip(2).Take(3).ToList(); if (rap.Count < 3) rap = cima.Take(3).ToList();
    for (int k = 0; k < rap.Count; k++) { var id = rap[k]; passos.Add(("provar rapido " + id, () => Selecionar(id), k == rap.Count - 1 ? 3.5 : 0.15, k == rap.Count - 1)); }
    if (inteira.Count > 0) { var v = inteira[0]; passos.Add(("provar vestido " + v, () => Selecionar(v), 2.8, true)); }
    if (baixo.Count > 2) { var b = baixo[2]; passos.Add(("provar baixo " + b, () => Selecionar(b), 2.8, true)); }
    passos.Add(("fechar painel (LimparPrevia)", () => { M(J, "EncerrarCenaLoja"); }, 2.0, true));
  }

  static void Tick() {
    if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    if ((double)Time.time < proximo) return;
    if (passo > 0 && passos[passo - 1].contar && !capturado) {
      var c = Contar(passos[passo - 1].desc);
      log.AppendLine($"## passo {passo} — {passos[passo - 1].desc}\n{c}");
      ScreenCapture.CaptureScreenshot(FOTOS + $"t4_{nome}_{passo:D2}.png");
      System.IO.File.WriteAllText(DIR + $"seq_{nome}.txt", log.ToString());
      if (!capturado) { capturado = true; proximo = (double)Time.time + 0.4; return; }   // o print sai no fim do quadro: ação só depois
    }
    capturado = false;
    if (passo >= passos.Count) { EditorApplication.update -= Tick; log.AppendLine("FIM"); System.IO.File.WriteAllText(DIR + $"seq_{nome}.txt", log.ToString()); return; }
    var p = passos[passo];
    try { p.acao(); } catch (System.Exception e) { log.AppendLine($"ERRO {p.desc}: {(e.InnerException ?? e).Message}"); }
    // logo depois da ação, no MESMO quadro: o que está ligado (pega duplicata que só some no fim do quadro)
    if (p.contar) log.AppendLine($"   (mesmo quadro após '{p.desc}': {Resumo()})");
    proximo = (double)Time.time + p.espera; passo++;
  }

  // ---------------------------------------------------------------- contagem
  static string Resumo() { var r = Medir(); return $"cima={r.cima} baixo={r.baixo} lojaObjs={r.lojaObjs} orfaos={r.orfaos}"; }

  struct Med { public int cima, baixo, lojaObjs, orfaos; public string txt; }

  static Med Medir() {
    var j = J; var av = G(j, "avatarJogador"); var raiz = (Transform)G(av, "Raiz"); var mont = (PipaVerse.AvatarProprio.AvatarMontado)G(av, "Montado");
    var defs = j.roupasGenies.Where(d => d != null && d.modelo != null).ToList();
    var sb = new StringBuilder(); var med = new Med();
    var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
    // peças do catálogo próprio: nome do asset → (id, categoria)
    var porNome = new Dictionary<string, (string id, string cat)>();
    foreach (var id in mont.pecas) { var p = cat.Peca(id); var e = cat.Entrada(id); if (p != null && e != null && e.tipo == PipaVerse.AvatarProprio.TipoPeca.Roupa) porNome[p.name] = (id, e.categoria); }
    var vagasCat = new Dictionary<string, HashSet<string>>(); var vagasLoja = new Dictionary<string, HashSet<string>>();
    void Add(Dictionary<string, HashSet<string>> d, string v, string x) { if (!d.TryGetValue(v, out var s)) d[v] = s = new HashSet<string>(); s.Add(x); }
    foreach (var r in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
      bool vis = r.enabled && r.gameObject.activeInHierarchy; if (!vis) continue;
      var lojaPai = r.transform.parent != null && r.transform.parent.name.StartsWith("roupa_genies_") ? r.transform.parent : null;
      if (lojaPai != null) {
        var d = defs.FirstOrDefault(x => lojaPai.name == "roupa_genies_" + x.modelo.name);
        if (d == null) continue; // mochila
        var v = d.parte == "inteira" ? "inteira" : d.parte; Add(vagasLoja, v, d.id + "#" + lojaPai.GetInstanceID());
        continue;
      }
      var nomeGo = r.gameObject.name; int us = nomeGo.LastIndexOf('_'); var base0 = us > 0 ? nomeGo.Substring(0, us) : nomeGo;
      if (porNome.TryGetValue(base0, out var pc)) Add(vagasCat, PipaVerse.AvatarProprio.AvatarMontado.Vaga(pc.cat), pc.cat + ":" + pc.id.Split('/').Last());
    }
    int N(Dictionary<string, HashSet<string>> d, string v) => d.TryGetValue(v, out var s) ? s.Count : 0;
    med.cima = N(vagasCat, "cima") + N(vagasLoja, "cima") + N(vagasCat, "inteira") + N(vagasLoja, "inteira");
    med.baixo = N(vagasCat, "baixo") + N(vagasLoja, "baixo") + N(vagasCat, "inteira") + N(vagasLoja, "inteira");
    // objetos de roupa da loja na cena inteira (órfãos = fora da raiz do avatar ou desligados à espera do Destroy)
    var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("roupa_genies_roupa") || defs.Any(d => t.name == "roupa_genies_" + d.modelo.name)).ToList();
    med.lojaObjs = todos.Count(t => t.gameObject.activeInHierarchy);
    med.orfaos = todos.Count(t => !t.IsChildOf(raiz) || !t.gameObject.activeInHierarchy);
    string L(Dictionary<string, HashSet<string>> d) => string.Join("; ", d.Select(kv => kv.Key + "=[" + string.Join(",", kv.Value) + "]"));
    var e2 = (PipaVerse.Demo.EstadoDemo)G(j, "estado");
    sb.AppendLine($"VAGA cima={med.cima} baixo={med.baixo} | catálogo: {L(vagasCat)} | loja: {L(vagasLoja)}");
    sb.AppendLine($"roupaCimaObj={Nm(G(j, "roupaCimaObj"))} roupaBaixoObj={Nm(G(j, "roupaBaixoObj"))} | previaCima={G(j, "previaCima") ?? "null"} previaBaixo={G(j, "previaBaixo") ?? "null"} | equipado cima={e2.roupaCima} baixo={e2.roupaBaixo}");
    sb.Append($"objetos roupa_genies na cena: {todos.Count} (ativos {med.lojaObjs}, órfãos/desligados {med.orfaos}: {string.Join(",", todos.Where(t => !t.IsChildOf(raiz) || !t.gameObject.activeInHierarchy).Select(t => t.name))}) | ficha: {string.Join(",", mont.pecas.Where(id => cat.Entrada(id)?.tipo == PipaVerse.AvatarProprio.TipoPeca.Roupa).Select(id => cat.Entrada(id).categoria + ":" + id.Split('/').Last()))}");
    int tRoupaBase = 0, tPele = 0; var partesRB = new List<string>();
    foreach (var r in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(false)) { if (!r.enabled || !r.name.StartsWith("AvatarBase") || r.sharedMesh == null) continue; mont.papeis.TryGetValue(r, out var pp);
      int nt = r.sharedMesh.triangles.Length / 3; if (pp == "roupa") { tRoupaBase += nt; partesRB.Add(r.name.Substring(r.name.LastIndexOf('_')) + ":" + nt); } else if (pp == "pele") tPele += nt; }
    sb.Append($" || CORPO BASE visível: roupa de baixo (regata/cueca) {tRoupaBase} triângulos [{string.Join(",", partesRB)}] | pele {tPele} triângulos");
    med.txt = sb.ToString(); return med;
  }
  static string Nm(object o) => o is GameObject g && g != null ? g.name + (g.activeSelf ? "" : "(off)") : "null";
  static string Contar(string rot) => Medir().txt;
}
