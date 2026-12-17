// Pedido 06/12/2026 19:13 (Eduardo: "tira todos os postes também e os fios de luz ... pode tirar todos os postes, sem exceção").
// CENSO, só leitura, fora do Play. Abre a ReeloCity (fonte) se preciso e grava tools/pedidos_2026-12-06/postes_todos/<rotulo>.txt
// (rotulo em pt06_censo_rotulo.txt: censo_antes / censo_depois) + <rotulo>_lista.tsv (todos os objetos achados, um por linha).
// Tipos (raiz da subárvore; filhos de um objeto já contado não contam de novo):
//   ENERGIA   Poste_RE_*, PosteRE_*, PosteEnergia_*, Poste_## da Vila (pai Vila_Rua), Poste_## / Poste_rua_### do item 11 (filho de RE_*)
//   LUZ       os outros Poste*/poste*/Praca_redonda_poste*/OF_poste* (praça, alameda, bosque, contorno, palco, Praça redonda, Vila "Liso"...)
//   ORNAMENTAL malha fundida Postes_ornamentais* (Laje Nova)
//   GRUPO     raízes de postes (RE_Postes, Postes_*) que sobrarem vazias também contam (para sair)
//   FIOS      Fios_*, Fio_*, Fiacao*, RE_Fiacao, Cabo_* (objeto)
//   RAMAIS    Ramal_*, Descida_*
//   ENFEITES  Rabiola_*, Tenis_* pendurados (fora de loja/inventário: só dentro da cena da cidade)
//   PECAS     Isolador*, Transformador*, Luminaria*/LuzLED soltos (fora de um poste)
//   MATERIAL  renderizador de OUTRO objeto com submalha de material Cabo_* / CF_Fio* / Poste* (malha fundida com fio/poste)
//   PALAVRA   qualquer outro nome com poste/post/pole/fio/cabo/cable/wire/ramal/descida/isolador/transformador/luminaria/fiacao (para revisar)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/postes_todos/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static readonly Regex PALAVRA = new Regex(@"poste|(^|[^a-z])post([^a-z]|$)|pole|(^|[^a-z])fio|fios|fiacao|fiação|cabo|cable|wire|ramal|descida|isolador|transformador|luminaria|luminária", RegexOptions.IgnoreCase);
  static readonly Regex MAT = new Regex(@"^(Cabo_|CF_Fio|Fio_|Fios_|Poste|poste)", RegexOptions.None);

  public static string Tipo(Transform t) {
    string n = t.name; string pai = t.parent ? t.parent.name : "";
    if (n.StartsWith("Poste_RE_") || n.StartsWith("PosteRE_") || n.StartsWith("PosteEnergia_")) return "ENERGIA";
    if (Regex.IsMatch(n, @"^Poste_\d+") && pai == "Vila_Rua") return "ENERGIA";
    if (n.StartsWith("Postes_ornamentais")) return "ORNAMENTAL";
    if (n.StartsWith("Poste") || n.StartsWith("poste") || n.StartsWith("Praca_redonda_poste") || n.StartsWith("OF_poste")) {
      // ex-luz do item 11 viraram energia: ficam sob RE_* (RedeEletrica)
      for (var p = t.parent; p != null; p = p.parent) if (p.name == "RedeEletrica" || p.name.StartsWith("RE_Postes")) return "ENERGIA";
      if (n.StartsWith("Postes")) return "GRUPO";
      return "LUZ";
    }
    if (n == "RE_Postes" || n == "RE_Fiacao" || n == "RE_Ramais" || n == "RE_Rabiolas" || n == "RE_Descidas") return "GRUPO";
    if (n.StartsWith("Fios_") || n.StartsWith("Fio_") || n.StartsWith("Fiacao") || n.StartsWith("Cabo_") || n.StartsWith("Cabos_")) return "FIOS";
    if (n.StartsWith("Ramal_") || n.StartsWith("Descida_") || n.StartsWith("Ramais")) return "RAMAIS";
    if (n.StartsWith("Rabiola_") || n.StartsWith("Tenis_")) return "ENFEITES";
    if (n.StartsWith("Isolador") || n.StartsWith("isolador") || n.StartsWith("Transformador") || n.StartsWith("Luminaria") || n == "LuzLED") return "PECAS";
    return null;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "RECUSADO: .PARAR_MEMORIA";
    string rot = File.Exists(DIR + "pt06_censo_rotulo.txt") ? File.ReadAllText(DIR + "pt06_censo_rotulo.txt").Trim() : "censo";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena aberta com mudança por gravar";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    var cont = new SortedDictionary<string, int>(); var sub = new SortedDictionary<string, int>();
    var lista = new StringBuilder("tipo\tcaminho\tativo\tprefab\tmalhas\n");
    var pal = new SortedDictionary<string, int>(); var palEx = new Dictionary<string, string>();
    var mats = new StringBuilder(); int nMat = 0; var lodRefs = 0;
    var pilha = new Stack<Transform>(); foreach (var r in cena.GetRootGameObjects()) pilha.Push(r.transform);
    int nT = 0;
    while (pilha.Count > 0) {
      var t = pilha.Pop(); nT++;
      var tipo = Tipo(t);
      if (tipo != null && tipo != "GRUPO") {
        cont[tipo] = cont.TryGetValue(tipo, out var c) ? c + 1 : 1;
        string fam = Regex.Replace(t.name, @"[\d_. ()]+$", ""); fam = Regex.Replace(fam, @"_\d.*$", "_#");
        var k = tipo + " " + fam; sub[k] = sub.TryGetValue(k, out var s) ? s + 1 : 1;
        var ms = string.Join(",", t.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh).Select(f => f.sharedMesh.name).Distinct().Take(4));
        lista.Append($"{tipo}\t{Caminho(t)}\t{t.gameObject.activeInHierarchy}\t{PrefabUtility.IsPartOfPrefabInstance(t.gameObject)}\t{ms}\n");
        continue;   // filhos fazem parte dele
      }
      if (tipo == "GRUPO") { var k = "GRUPO " + t.name; sub[k] = sub.TryGetValue(k, out var s) ? s + 1 : 1; lista.Append($"GRUPO\t{Caminho(t)}\t{t.gameObject.activeInHierarchy}\t\t{t.childCount} filhos\n"); }
      else if (PALAVRA.IsMatch(t.name)) {
        string fam = Regex.Replace(t.name, @"\d+", "#");
        pal[fam] = pal.TryGetValue(fam, out var c) ? c + 1 : 1; if (!palEx.ContainsKey(fam)) palEx[fam] = Caminho(t);
      }
      // malha fundida: renderizador de objeto sem tipo com submalha de material de fio/poste
      if (tipo == null) {
        var mr = t.GetComponent<MeshRenderer>();
        if (mr != null) {
          var sm = mr.sharedMaterials; var hit = new List<string>();
          for (int i = 0; i < sm.Length; i++) if (sm[i] != null && MAT.IsMatch(sm[i].name)) hit.Add(i + ":" + sm[i].name);
          if (hit.Count > 0) { nMat++; var mf = t.GetComponent<MeshFilter>(); mats.Append($"  MATERIAL {Caminho(t)} | submalhas {sm.Length} | {string.Join(" ", hit)} | malha {(mf && mf.sharedMesh ? mf.sharedMesh.name + " " + AssetDatabase.GetAssetPath(mf.sharedMesh) : "")}\n"); }
        }
        var lg = t.GetComponent<LODGroup>();
        if (lg != null) foreach (var l in lg.GetLODs()) foreach (var r in l.renderers) if (r != null && Tipo(r.transform) != null && r.transform.IsChildOf(t) == false) lodRefs++;
      }
      for (int i = 0; i < t.childCount; i++) pilha.Push(t.GetChild(i));
    }
    // ornamentais: quantos postes visíveis na malha fundida (pedaços ligados com altura > 2 m) — só informativo
    var sb = new StringBuilder();
    sb.Append($"PT06 CENSO ({rot}) {System.DateTime.Now:dd/MM HH:mm:ss} cena {cena.path} | transforms {nT}\n");
    sb.Append("POR TIPO (objetos-raiz; os filhos vão junto):\n");
    foreach (var kv in cont) sb.Append($"  {kv.Key}: {kv.Value}\n");
    int tot = cont.Values.Sum(); sb.Append($"  TOTAL: {tot}\n");
    sb.Append($"MALHAS DE OUTROS OBJETOS COM SUBMALHA DE FIO/POSTE (material Cabo_/CF_Fio/Fio_/Poste): {nMat}\n").Append(mats);
    sb.Append($"LODGroup citando renderizador de fio/poste de fora dele: {lodRefs}\n");
    sb.Append("POR FAMÍLIA DE NOME:\n"); foreach (var kv in sub) sb.Append($"  {kv.Key}: {kv.Value}\n");
    sb.Append($"OUTROS NOMES COM PALAVRA-CHAVE (poste/post/pole/fio/cabo/cable/wire/ramal/descida/isolador/transformador/luminaria/fiacao), para revisar: {pal.Values.Sum()}\n");
    foreach (var kv in pal) sb.Append($"  {kv.Value}x {kv.Key}   ex.: {palEx[kv.Key]}\n");
    File.WriteAllText(DIR + rot + ".txt", sb.ToString()); File.WriteAllText(DIR + rot + "_lista.tsv", lista.ToString());
    return $"{rot}: " + string.Join(", ", cont.Select(kv => kv.Key + " " + kv.Value)) + $"; total {tot}; materiais {nMat}; palavra {pal.Values.Sum()}";
  }
}
