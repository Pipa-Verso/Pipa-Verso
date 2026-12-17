// T12b (26/11/2026) — fios das redes ANTIGAS (Laje Nova) e das rampas/viadutos da RE na regra do T12 (t02_t12_fios/t12_regra.py).
// Eduardo: "Os fios dos postes estão passando por dentro das ruas ... tu conectou postes que não precisava conectar."
// Roda FORA do Play pelo tools/rs.sh, DEPOIS do t02_t12_fios/t12_aplicar.cs (as listas não se cruzam; a ordem inversa também funciona):
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t12b_fios_mapa/t12b_aplicar.cs" 600
// Modo: arquivo t12b_modo.txt nesta pasta ("medir" = só confere o casamento e grava t12b_medir.txt; "aplicar" = apaga e grava).
// Sem o arquivo = medir. "aplicar" exige tools/.trava_unity/dono.txt com "T12" e a ReeloCity sem mudança por gravar.
// Lista: t12b_plano_unity.txt (t12b_plano.py), linhas "O|nome|motivo":
//   Fios_LN_* / Ramal_LN_*  objetos da cena em ReeloCityBairros/Bairro_LajeNova (apaga o objeto com os filhos);
//   Fios_RE_a_b             filho da instância do RE_Fiacao.glb em ReeloCityBairros/RedeEletrica (com _1/_2 e versões ".NNN");
//                           o Unity grava em m_RemovedGameObjects da instância (como o t12_aplicar.cs); o .glb não muda.
// Antes de apagar: cópia da cena em antes/ReeloCity_antes_T12b_<md5>.unity (t12b_desfazer.cs volta).
// Depois: regerar os setores do editor e Resources/obstaculos_pipa.bytes (ver PROVA.txt).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t12b_fios_mapa/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string modo = File.Exists(DIR + "t12b_modo.txt") ? File.ReadAllText(DIR + "t12b_modo.txt").Trim() : "medir";
    bool ap = modo == "aplicar";
    var sb = new StringBuilder($"T12b modo={modo} {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    if (ap && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).Contains("T12"))) return "RECUSADO: trava sem T12";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: há cena aberta com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (ap && cena.isDirty) return "RECUSADO: a ReeloCity aberta tem mudança por gravar (a cópia de antes não seria a cena de agora)";
    var ln = GameObject.Find("ReeloCityBairros/Bairro_LajeNova"); var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
    if (ln == null || rede == null) return "ERRO: ReeloCityBairros/Bairro_LajeNova ou ReeloCityBairros/RedeEletrica não achado";
    // índice por nome: LN = filhos diretos de Bairro_LajeNova; RE = qualquer descendente de RedeEletrica (nome sem o sufixo ".NNN")
    var idx = new Dictionary<string, List<GameObject>>();
    foreach (Transform t in ln.transform) Add(idx, t.name, t.gameObject);
    var rxV = new Regex(@"^(Fios_RE_\d{4}_\d{4})(\.\d+)?$");
    foreach (var t in rede.GetComponentsInChildren<Transform>(true)) { var m = rxV.Match(t.name); if (m.Success) Add(idx, m.Groups[1].Value, t.gameObject); }
    var apagar = new List<GameObject>(); int achados = 0, faltam = 0;
    foreach (var l in File.ReadAllLines(DIR + "t12b_plano_unity.txt")) {
      var c = l.Split('|'); if (c.Length < 3 || c[0] != "O") continue;
      if (!idx.TryGetValue(c[1], out var gs)) { faltam++; sb.Append($"  não achado: {c[1]}\n"); continue; }
      achados++;
      if (gs.Count > 1) sb.Append($"  {gs.Count} objetos com o nome {c[1]}: apago todos\n");
      foreach (var g in gs) { apagar.Add(g); sb.Append($"  {(ap ? "apaga" : "apagaria")} {Caminho(g.transform)} ({g.GetComponentsInChildren<Renderer>(true).Length} renderizadores) :: {c[2]}\n"); }
    }
    sb.Append($"casados {achados} (faltam {faltam}); objetos a apagar {apagar.Count}\n");
    if (ap) {
      if (apagar.Count == 0) return sb.Append("nada a apagar (já aplicado?)\n").ToString();
      string dst = Path.GetFullPath(FONTE), m0 = Md5(dst); Directory.CreateDirectory(DIR + "antes");
      var copia = DIR + "antes/ReeloCity_antes_T12b_" + m0 + ".unity"; if (!File.Exists(copia)) File.Copy(dst, copia);
      if (Md5(copia) != m0) return "ERRO: cópia de antes com md5 diferente; nada apagado";
      File.WriteAllText(DIR + "antes/t12b_md5_antes.txt", m0 + "\n");
      int ok = 0, falhou = 0;
      foreach (var g in apagar) { if (g == null) continue; try { Undo.DestroyObjectImmediate(g); ok++; } catch (System.Exception e) { falhou++; sb.Append($"  FALHOU apagar {g.name}: {e.Message}\n"); } }
      EditorSceneManager.MarkSceneDirty(cena); bool gravou = EditorSceneManager.SaveScene(cena);
      sb.Append($"APLICADO: apagados {ok}, falharam {falhou}; cena gravada {gravou}; md5 antes {m0} depois {Md5(dst)}; cópia {copia}\n");
      sb.Append("PRÓXIMO: regerar os setores do editor (o12f_gerar_cidade.cs) e Resources/obstaculos_pipa.bytes (ver PROVA.txt).\n");
    }
    File.WriteAllText(DIR + "t12b_" + modo + ".txt", sb.ToString());
    return sb.ToString();
  }
  static void Add(Dictionary<string, List<GameObject>> d, string k, GameObject g) { if (!d.TryGetValue(k, out var l)) d[k] = l = new List<GameObject>(); l.Add(g); }
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
}
