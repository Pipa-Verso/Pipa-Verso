// T12 (26/11/2026) — fios dos postes passando por dentro das ruas / postes ligados sem precisar. Roda FORA do Play pelo tools/rs.sh:
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t02_t12_fios/t12_aplicar.cs" 600
// Modo: arquivo t12_modo.txt nesta pasta ("medir" = só confere o casamento, não mexe; "aplicar" = apaga e grava). Sem o arquivo = medir.
// Exige tools/.trava_unity/dono.txt com "T02" e a cena FONTE Assets/PipaVerse/Cenas/ReeloCity.unity sem mudança por gravar.
// O que faz (lista t12_plano_unity.txt, calculada por t12_plano.py com a regra nova de t12_regra.py):
//   V|a|b  apaga o vão Fios_RE_a_b (filho da instância do RE_Fiacao.glb em ReeloCityBairros/RedeEletrica) com os filhos _1/_2;
//   R|i    apaga o ramal Ramal_RE_i (filho da instância do RE_Ramais.glb), com o filho _1.
// Os filhos da instância do .glb são apagados NA CENA FONTE (o Unity grava em m_RemovedGameObjects da instância, como já há hoje
// para esses dois .glb); o .glb não muda. Antes de apagar: cópia da cena em antes/ReeloCity_antes_T12_<md5>.unity (t12_desfazer.cs volta).
// Os 14 ramais religáveis (t12_ramais.json) NÃO entram: precisariam de malha nova.
// Depois: regerar os setores do editor (a build já regera a partir da ReeloCity — lei de 26/11) e os obstáculos da pipa.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t02_t12_fios/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string modo = File.Exists(DIR + "t12_modo.txt") ? File.ReadAllText(DIR + "t12_modo.txt").Trim() : "medir";
    bool ap = modo == "aplicar";
    var sb = new StringBuilder($"T12 modo={modo} {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    if (ap && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).Contains("T02"))) return "RECUSADO: trava sem T02";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: há cena aberta com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (ap && cena.isDirty) return "RECUSADO: a ReeloCity aberta tem mudança por gravar (a cópia de antes não seria a cena de agora)";
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
    if (rede == null) return "ERRO: ReeloCityBairros/RedeEletrica não achado";
    var rxV = new Regex(@"^Fios_RE_(\d{4})_(\d{4})(\.\d+)?$"); var rxR = new Regex(@"^Ramal_RE_(\d{4})(\.\d+)?$");
    var vaos = new Dictionary<string, List<GameObject>>(); var ramais = new Dictionary<string, List<GameObject>>();
    foreach (var t in rede.GetComponentsInChildren<Transform>(true)) {
      var m = rxV.Match(t.name); if (m.Success) { var k = m.Groups[1].Value + "_" + m.Groups[2].Value; if (!vaos.ContainsKey(k)) vaos[k] = new List<GameObject>(); vaos[k].Add(t.gameObject); continue; }
      var r = rxR.Match(t.name); if (r.Success) { var k = r.Groups[1].Value; if (!ramais.ContainsKey(k)) ramais[k] = new List<GameObject>(); ramais[k].Add(t.gameObject); }
    }
    sb.Append($"na cena: {vaos.Count} vãos Fios_RE, {ramais.Count} ramais Ramal_RE\n");
    var apagar = new List<GameObject>(); int faltaV = 0, faltaR = 0, dupl = 0, nV = 0, nR = 0;
    foreach (var l in File.ReadAllLines(DIR + "t12_plano_unity.txt")) {
      var c = l.Split('|'); if (c.Length < 2) continue;
      List<GameObject> gs = null;
      if (c[0] == "V") { var k = c[1] + "_" + c[2]; if (!vaos.TryGetValue(k, out gs) && !vaos.TryGetValue(c[2] + "_" + c[1], out gs)) { faltaV++; sb.Append($"  não achado: Fios_RE_{k}\n"); continue; } nV++; }
      else if (c[0] == "R") { if (!ramais.TryGetValue(c[1], out gs)) { faltaR++; sb.Append($"  não achado: Ramal_RE_{c[1]}\n"); continue; } nR++; }
      else continue;
      if (gs.Count > 1) { dupl++; sb.Append($"  {gs.Count} objetos com o nome de {l.Split('|')[0]}|{c[1]}: apago todos\n"); }
      foreach (var g in gs) { apagar.Add(g); sb.Append($"  {(ap ? "apaga" : "apagaria")} {Caminho(g.transform)} ({g.GetComponentsInChildren<Renderer>(true).Length} renderizadores) :: {c.Last()}\n"); }
    }
    sb.Append($"casados: vãos {nV} (faltam {faltaV}), ramais {nR} (faltam {faltaR}); nomes repetidos {dupl}; objetos a apagar {apagar.Count}\n");
    if (ap) {
      string dst = Path.GetFullPath(FONTE), m0 = Md5(dst); Directory.CreateDirectory(DIR + "antes");
      var copia = DIR + "antes/ReeloCity_antes_T12_" + m0 + ".unity"; if (!File.Exists(copia)) File.Copy(dst, copia);
      File.WriteAllText(DIR + "antes/t12_md5_antes.txt", m0 + "\n");
      int ok = 0, falhou = 0;
      foreach (var g in apagar) { if (g == null) continue; try { Undo.DestroyObjectImmediate(g); ok++; } catch (System.Exception e) { falhou++; sb.Append($"  FALHOU apagar {g.name}: {e.Message}\n"); } }
      EditorSceneManager.MarkSceneDirty(cena); bool gravou = EditorSceneManager.SaveScene(cena);
      sb.Append($"APLICADO: apagados {ok}, falharam {falhou}; cena gravada {gravou}; md5 antes {m0} depois {Md5(dst)}; cópia {copia}\n");
      sb.Append("PRÓXIMO: regerar os setores do editor (o12f_gerar_cidade.cs) e os obstáculos da pipa (obstaculos_disco.py do P05).\n");
    }
    File.WriteAllText(DIR + "t12_" + modo + ".txt", sb.ToString());
    return sb.ToString();
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
}
