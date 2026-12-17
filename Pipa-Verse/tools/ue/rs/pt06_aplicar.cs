// Pedido 06/12/2026 19:13 (Eduardo: "tira todos os postes também e os fios de luz ... pode tirar todos os postes, sem exceção").
// APLICADOR, fora do Play. Modo em tools/pedidos_2026-12-06/postes_todos/pt06_modo.txt: "medir" (só lista) ou "aplicar".
// Apaga (o objeto inteiro: LEI "tirar = apagar") da fonte ReeloCity.unity:
//   todo objeto com tipo do censo (pt06_censo.cs: ENERGIA, LUZ, ORNAMENTAL, FIOS, RAMAIS, ENFEITES, PECAS);
//   a linha de transmissão inteira (RE_Linha_Transmissao: 4 torres + cabos 138 kV + esferas de sinalização nos cabos);
//   os fios de fachada das casas da Laje Nova (LOD#_CF_Fio, tirados também dos LODGroup das casas);
//   o toco de ramal Casa_G131_Eletroduto_Ramal (o gerador de obstáculos da pipa o tratava como fio);
//   a Sacola_Fio do Cap. 1 só se o pedaço de fio dela estiver preso na rede (ponta a <= 3 m de poste/fio que sai) — senão fica;
//   os grupos que ficam vazios (RE_Postes, RE_Fiacao, RE_Ramais, RE_Tenis, RE_Rabiolas, Vila_Fiacao...).
// Instância de prefab (glb): se tudo o que desenha debaixo da raiz sai, sai a raiz; senão apaga o filho (override de remoção) ou,
// se o Unity recusar, desempacota a raiz e apaga.
// NÃO mexe: poste de barbeiro (T22_Poste_*), varal do Cap. 1 (Varal_Vento), Bandeirola_Fio (cordinha de 15 cm da bandeira na vara),
// subestação (RE_Subestacao), semáforos.
// Cópia da cena antes em postes_todos/antes/; relatório em pt06_<modo>.txt; malhas .asset/.glb usadas pelo que saiu em pt06_assets.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
public static class Script {
  const string R = "D:/Pipa Verse/Pipa-Verse/";
  const string DIR = R + "tools/pedidos_2026-12-06/postes_todos/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  static string C(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static readonly Regex I11 = new Regex("PosteGLB|LIB_Poste_rua|^Postes");
  static readonly Regex MALHA = new Regex(@"poste|(^|[^a-z])fio|fios|cabo|cable|wire|ramal", RegexOptions.IgnoreCase);
  static readonly HashSet<string> GRUPOS = new HashSet<string> { "RE_Postes", "RE_Fiacao", "RE_Ramais", "RE_Tenis", "RE_Rabiolas", "RE_Descidas", "Vila_Fiacao" };

  static bool Mantem(Transform t) { for (var p = t; p != null; p = p.parent) { var n = p.name; if (n.StartsWith("T22_Poste") || n == "Varal_Vento" || n.StartsWith("Bandeirola_") || n == "RE_Subestacao" || n.StartsWith("Semaforo")) return true; } return false; }

  static string Tipo(Transform t) {
    string n = t.name; string pai = t.parent ? t.parent.name : "";
    if (n.StartsWith("Poste_RE_") || n.StartsWith("PosteRE_") || n.StartsWith("PosteEnergia_")) return "ENERGIA";
    if (n.StartsWith("Postes_ornamentais")) return "ORNAMENTAL";
    if (n.StartsWith("Poste") || n.StartsWith("poste") || n.StartsWith("Praca_redonda_poste") || n.StartsWith("OF_poste")) {
      if (Regex.IsMatch(n, @"^Poste_(rua_)?\d+")) { var mf = t.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh && I11.IsMatch(mf.sharedMesh.name)) return pai == "Vila_Rua" ? "ENERGIA_VILA" : "ENERGIA_I11"; }
      return n.StartsWith("Postes") ? "GRUPO" : "LUZ";
    }
    if (GRUPOS.Contains(n)) return "GRUPO";
    if (n == "RE_Linha_Transmissao") return "LINHA_TRANSMISSAO";
    if (n.StartsWith("Fios_") || n.StartsWith("Fio_") || n.StartsWith("Fiacao") || n.StartsWith("Cabo_") || n.StartsWith("Cabos_")) return "FIOS";
    if (Regex.IsMatch(n, @"^LOD\d+_CF_Fio")) return "FIOS_FACHADA";
    if (n.StartsWith("Ramal_") || n.StartsWith("Descida_") || n.StartsWith("Ramais") || n == "Casa_G131_Eletroduto_Ramal") return "RAMAIS";
    if (n.StartsWith("Rabiola_") || n.StartsWith("Tenis_")) return "ENFEITES";
    if (n.StartsWith("Isolador") || n.StartsWith("isolador") || n.StartsWith("Transformador") || n.StartsWith("Luminaria") || n == "LuzLED") return "PECAS";
    return null;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (File.Exists(R + "tools/.PARAR_MEMORIA")) return "RECUSADO: .PARAR_MEMORIA";
    string modo = File.Exists(DIR + "pt06_modo.txt") ? File.ReadAllText(DIR + "pt06_modo.txt").Trim() : "medir";
    bool aplicar = modo == "aplicar";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena aberta com mudança por gravar";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (cena.isDirty) return "RECUSADO: a fonte já está suja";
    var sb = new StringBuilder($"PT06 APLICADOR modo {modo} {System.DateTime.Now:dd/MM HH:mm:ss} {cena.path}\n");
    // ---- 1. alvos
    var alvos = new List<Transform>(); var porTipo = new SortedDictionary<string, int>();
    var pilha = new Stack<Transform>(); foreach (var r in cena.GetRootGameObjects()) pilha.Push(r.transform);
    while (pilha.Count > 0) {
      var t = pilha.Pop();
      if (Mantem(t)) continue;
      var tp = Tipo(t);
      if (tp != null) { alvos.Add(t); if (tp != "GRUPO") porTipo[tp] = porTipo.TryGetValue(tp, out var c) ? c + 1 : 1; continue; }
      for (int i = 0; i < t.childCount; i++) pilha.Push(t.GetChild(i));
    }
    // Sacola_Fio do Cap. 1: presa na rede?
    var sac = GameObject.Find("ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Sacola_Fio");
    if (sac != null) {
      var tr = sac.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name.Contains("Trecho"));
      float melhor = float.MaxValue; string quem = "";
      if (tr && tr.sharedMesh) {
        var vs = tr.sharedMesh.vertices.Select(v => tr.transform.TransformPoint(v)).ToArray();
        var a = vs.OrderBy(v => v.x).First(); var b = vs.OrderBy(v => v.x).Last();
        foreach (var t in alvos) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) {
          var bb = r.bounds; float d = Mathf.Min(Mathf.Sqrt(bb.SqrDistance(a)), Mathf.Sqrt(bb.SqrDistance(b)));
          if (d < melhor) { melhor = d; quem = C(r.transform); }
        }
      }
      bool presa = melhor <= 3f;
      sb.Append($"Sacola_Fio (Cap. 1): ponta do fio a {melhor:F2} m de {quem} -> {(presa ? "PRESA NA REDE: sai" : "fica (não está na rede)")}\n");
      if (presa) { alvos.Add(sac.transform); porTipo["ENFEITES"] = porTipo.TryGetValue("ENFEITES", out var c) ? c + 1 : 1; }
    }
    var setAlvo = new HashSet<Transform>(alvos);
    bool DentroDeAlvo(Transform t) { for (var p = t; p != null; p = p.parent) if (setAlvo.Contains(p)) return true; return false; }
    // ---- 2. instâncias de prefab: raiz inteira sai se tudo o que desenha é alvo
    var raizes = alvos.Where(t => PrefabUtility.IsPartOfPrefabInstance(t.gameObject)).Select(t => PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject)).Where(g => g != null).Distinct().ToList();
    int raizInteira = 0;
    foreach (var g in raizes) {
      if (setAlvo.Contains(g.transform)) continue;
      var rs = g.GetComponentsInChildren<Renderer>(true);
      if (rs.Length > 0 && rs.All(r => DentroDeAlvo(r.transform)) && (GRUPOS.Contains(g.name) || g.name.StartsWith("RE_"))) { setAlvo.Add(g.transform); alvos.Add(g.transform); raizInteira++; sb.Append($"  raiz de prefab inteira: {C(g.transform)}\n"); }
    }
    // grupos que ficam vazios
    var topo = alvos.Where(t => { for (var p = t.parent; p != null; p = p.parent) if (setAlvo.Contains(p)) return false; return true; }).Distinct().ToList();
    // ---- 3. malhas usadas (para apagar os .asset/.glb que só servem a isto)
    var assets = new SortedDictionary<string, int>();
    foreach (var t in topo) foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) { var p = AssetDatabase.GetAssetPath(mf.sharedMesh); if (!string.IsNullOrEmpty(p)) assets[p] = assets.TryGetValue(p, out var c) ? c + 1 : 1; }
    // ---- 4. suspeitos: malha com nome de poste/fio em objeto que fica
    var susp = new List<string>();
    foreach (var r in cena.GetRootGameObjects()) foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true)) {
      if (!mf.sharedMesh || DentroDeAlvo(mf.transform) || Mantem(mf.transform)) continue;
      if (MALHA.IsMatch(mf.sharedMesh.name)) susp.Add($"{C(mf.transform)} malha {mf.sharedMesh.name}");
    }
    // ---- 5. LODGroups que citam renderizador que sai
    var lods = new List<(LODGroup lg, LOD[] novos, int tirados)>();
    foreach (var r in cena.GetRootGameObjects()) foreach (var lg in r.GetComponentsInChildren<LODGroup>(true)) {
      if (DentroDeAlvo(lg.transform)) continue;
      var ls = lg.GetLODs(); int tir = 0;
      for (int i = 0; i < ls.Length; i++) { var keep = ls[i].renderers.Where(x => x != null && !DentroDeAlvo(x.transform)).ToArray(); tir += ls[i].renderers.Length - keep.Length; ls[i].renderers = keep; }
      if (tir > 0) lods.Add((lg, ls, tir));
    }
    sb.Append("ALVOS POR TIPO (objetos-raiz, filhos vão junto):\n"); foreach (var kv in porTipo) sb.Append($"  {kv.Key}: {kv.Value}\n");
    sb.Append($"  total alvos {alvos.Count} (com grupos/raízes), a apagar no topo {topo.Count}, raízes de prefab inteiras {raizInteira}\n");
    sb.Append($"LODGroups a corrigir: {lods.Count} ({lods.Sum(x => x.tirados)} renderizadores tirados); LODGroup que ficaria sem nada: {lods.Count(x => x.novos.All(l => l.renderers.Length == 0))}\n");
    sb.Append($"MALHAS (assets) usadas pelo que sai: {assets.Count}\n");
    sb.Append($"SUSPEITOS (malha com nome de poste/fio em objeto que fica): {susp.Count}\n"); foreach (var s in susp.Take(200)) sb.Append("  " + s + "\n");
    File.WriteAllText(DIR + "pt06_assets.txt", string.Join("\n", assets.Select(kv => kv.Key + "\t" + kv.Value)) + "\n");
    File.WriteAllText(DIR + "pt06_topo.txt", string.Join("\n", topo.Select(C)) + "\n");
    if (!aplicar) { File.WriteAllText(DIR + "pt06_medir.txt", sb.ToString()); return $"medir: topo {topo.Count}, lods {lods.Count}, assets {assets.Count}, suspeitos {susp.Count}; " + string.Join(", ", porTipo.Select(kv => kv.Key + " " + kv.Value)); }
    // ---- 6. aplicar
    var copia = DIR + "antes/ReeloCity_antes_postes_todos_" + System.DateTime.Now.ToString("HHmmss") + ".unity";
    File.Copy(R + "PipaVerse-Unity63/" + FONTE, copia, true);
    sb.Append($"cópia da cena: {copia}\n");
    foreach (var x in lods) x.lg.SetLODs(x.novos);
    var pais = new HashSet<Transform>(); int apag = 0, removidosPrefab = 0, desemp = 0; var falhas = new List<string>();
    foreach (var t in topo) {
      if (t == null) continue;
      if (t.parent) pais.Add(t.parent);
      var go = t.gameObject; string nome = C(t);
      try {
        if (!PrefabUtility.IsPartOfPrefabInstance(go) || PrefabUtility.IsOutermostPrefabInstanceRoot(go)) { Object.DestroyImmediate(go); apag++; continue; }
        try { Undo.DestroyObjectImmediate(go); if (go == null) { removidosPrefab++; apag++; continue; } } catch (System.Exception) { }
        var raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
        PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction); desemp++;
        Object.DestroyImmediate(go); apag++;
      } catch (System.Exception e) { falhas.Add(nome + ": " + e.Message); }
    }
    // pais que ficaram vazios (só Transform, sem filhos) sobem apagando
    int vazios = 0; var fila = new Queue<Transform>(pais.Where(p => p != null));
    while (fila.Count > 0) {
      var p = fila.Dequeue(); if (p == null || p.childCount > 0) continue;
      if (p.GetComponents<Component>().Length > 1) continue;
      if (p.parent == null) continue;
      var pp = p.parent; Object.DestroyImmediate(p.gameObject); vazios++; fila.Enqueue(pp);
    }
    sb.Append($"APLICADO: apagados {apag} (filhos de prefab removidos por override {removidosPrefab}, raízes desempacotadas {desemp}), pais vazios apagados {vazios}, LODGroups corrigidos {lods.Count}, falhas {falhas.Count}\n");
    foreach (var f in falhas) sb.Append("  FALHA " + f + "\n");
    EditorSceneManager.MarkSceneDirty(cena);
    bool ok = EditorSceneManager.SaveScene(cena);
    sb.Append($"cena gravada: {ok}\n");
    File.WriteAllText(DIR + "pt06_aplicar.txt", sb.ToString());
    return $"aplicar: apagados {apag}, override {removidosPrefab}, desempacotadas {desemp}, vazios {vazios}, lods {lods.Count}, falhas {falhas.Count}, gravada {ok}";
  }
}
