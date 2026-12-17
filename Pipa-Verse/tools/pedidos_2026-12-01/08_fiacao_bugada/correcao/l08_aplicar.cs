// L08 (02/12/2026) — item 8 do lote 01/12 "fiação bugada" (fios soltos no céu / fio pendurado do poste até o nada). Autorizado (02/12).
// Roda FORA do Play pelo tools/rs.sh, editor aberto, com a cena fonte:
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/08_fiacao_bugada/correcao/l08_aplicar.cs" 600
// Modo: l08_modo.txt nesta pasta ("medir" = só lista, não mexe; "aplicar" = muda e grava). Sem o arquivo = medir.
// "aplicar" exige tools/.trava_unity/dono.txt com "L08" e a ReeloCity sem mudança por gravar. Cópia antes: antes/ReeloCity_antes_L08_<md5>.unity.
// A) ANALISE 6.1 — poste RE completo em todo LOD: o t07q (29/10) montou o LODGroup de cada Poste_RE_* só com os FILHOS; o fuste de
//    concreto (MeshRenderer do próprio Poste_RE_NNNN, submalha 0 do glTF) ficou fora → grupo de 4,35/6,70 m em vez de ~9,3 m e, no anel
//    MÉDIO (que copia só o último LOD), uma cruzeta solta no ar com os fios. Aqui: o renderizador do próprio poste entra no LOD0 e no
//    último LOD; RecalculateBounds. Por padrão de nome (todos os Poste_RE_* com LODGroup em ReeloCityBairros/RedeEletrica), sem lista fixa:
//    vale para os postes que o item 02 deixar.
// B) ANALISE 6.3 — ramais que chegam no nada: apaga os Ramal_RE_NNNN da lista l08_ramais_apagar.txt (decidida FORA do Unity, pela malha
//    lida do disco: ramais_malha.py). Filho da instância do RE_Ramais.glb apagado na cena fonte (m_RemovedGameObjects), como o T12.
// Depois (fora deste script): obstaculos_pipa.bytes (p05_obstaculos_gerar.cs), combinado com o item 02 pela trava travas/obstaculos_pipa.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/08_fiacao_bugada/correcao/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
  static bool NoLod(LOD[] L, Renderer r) { foreach (var l in L) foreach (var x in l.renderers) if (x == r) return true; return false; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string modo = File.Exists(DIR + "l08_modo.txt") ? File.ReadAllText(DIR + "l08_modo.txt").Trim() : "medir";
    bool ap = modo == "aplicar";
    var sb = new StringBuilder($"L08 modo={modo} {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    if (ap && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).Contains("L08"))) return "RECUSADO: trava sem L08";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: há cena aberta com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (ap && cena.isDirty) return "RECUSADO: a ReeloCity aberta tem mudança por gravar";
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
    if (rede == null) return "ERRO: ReeloCityBairros/RedeEletrica não achado";
    // ---------- A) postes
    var rxP = new Regex(@"^Poste_RE_\d{4}");
    var grupos = rede.GetComponentsInChildren<LODGroup>(true).Where(g => rxP.IsMatch(g.gameObject.name)).ToList();
    int fora = 0, semMr = 0, ok = 0; float t0min = 99, t0max = 0, t1min = 99, t1max = 0; var corrigir = new List<(LODGroup, MeshRenderer)>();
    foreach (var lg in grupos) {
      var mr = lg.GetComponent<MeshRenderer>(); var mf = lg.GetComponent<MeshFilter>();
      if (mr == null || mf == null || mf.sharedMesh == null) { semMr++; continue; }
      var L = lg.GetLODs(); t0min = Mathf.Min(t0min, lg.size); t0max = Mathf.Max(t0max, lg.size);
      if (NoLod(L, mr)) { ok++; continue; }
      fora++; corrigir.Add((lg, mr));
    }
    sb.Append($"A) postes RE com LODGroup: {grupos.Count}; fuste fora do LOD: {fora}; já certos: {ok}; sem renderizador próprio: {semMr}; tamanho do grupo antes {t0min:F2}..{t0max:F2} m\n");
    // ---------- B) ramais
    var rxR = new Regex(@"^Ramal_RE_(\d{4})(\.\d+)?$");
    var ramais = new Dictionary<string, List<GameObject>>();
    var rr = rede.transform.Find("RE_Ramais");
    if (rr == null) return "ERRO: RE_Ramais não achado";
    foreach (Transform t in rr) { var m = rxR.Match(t.name); if (!m.Success) continue; var k = m.Groups[1].Value; if (!ramais.ContainsKey(k)) ramais[k] = new List<GameObject>(); ramais[k].Add(t.gameObject); }
    var lista = File.Exists(DIR + "l08_ramais_apagar.txt") ? File.ReadAllLines(DIR + "l08_ramais_apagar.txt").Select(l => l.Split('|')[0].Trim()).Where(l => Regex.IsMatch(l, @"^\d{4}$")).ToList() : new List<string>();
    var apagar = new List<GameObject>(); int falta = 0;
    foreach (var k in lista) { if (!ramais.TryGetValue(k, out var gs)) { falta++; sb.Append($"  ramal não achado: Ramal_RE_{k}\n"); continue; } apagar.AddRange(gs); }
    sb.Append($"B) ramais RE na cena: {ramais.Count}; na lista: {lista.Count}; achados {lista.Count - falta}; objetos a apagar {apagar.Count}\n");
    if (ap) {
      if (falta > 0) return sb + "RECUSADO: ramal da lista não achado (a cena mudou depois do cálculo — refazer ramais_malha.py)";
      string dst = Path.GetFullPath(FONTE), m0 = Md5(dst); Directory.CreateDirectory(DIR + "antes");
      var copia = DIR + "antes/ReeloCity_antes_L08_" + m0 + ".unity"; if (!File.Exists(copia)) File.Copy(dst, copia);
      foreach (var (lg, mr) in corrigir) {
        Undo.RecordObject(lg, "L08");
        var L = lg.GetLODs();
        L[0].renderers = L[0].renderers.Concat(new Renderer[] { mr }).ToArray();
        if (L.Length > 1) L[L.Length - 1].renderers = L[L.Length - 1].renderers.Concat(new Renderer[] { mr }).ToArray();
        lg.SetLODs(L); lg.RecalculateBounds();
        PrefabUtility.RecordPrefabInstancePropertyModifications(lg);
        t1min = Mathf.Min(t1min, lg.size); t1max = Mathf.Max(t1max, lg.size);
      }
      int apag = 0, falhou = 0;
      foreach (var g in apagar) { if (g == null) continue; try { Undo.DestroyObjectImmediate(g); apag++; } catch (System.Exception e) { falhou++; sb.Append($"  FALHOU apagar {g.name}: {e.Message}\n"); } }
      EditorSceneManager.MarkSceneDirty(cena); bool gravou = EditorSceneManager.SaveScene(cena);
      sb.Append($"APLICADO: postes corrigidos {corrigir.Count} (tamanho do grupo depois {t1min:F2}..{t1max:F2} m); ramais apagados {apag}, falharam {falhou}; cena gravada {gravou}; md5 antes {m0} depois {Md5(dst)}; cópia {copia}\n");
    }
    File.WriteAllText(DIR + "l08_" + modo + ".txt", sb.ToString());
    return sb.ToString();
  }
}
