// ITEM 13 (lote 02/12/2026) — postes em volta da Arena: duas fileiras quase no mesmo lugar.
// Eduardo: "tem esse monte de poste tem uma porrada de poste em volta da arena poste com luz e dai tem mais um monte quase no
// mesmo lugar virado pra rua nao tem nada ver isso". Aprovado: apagar a fileira repetida e deixar uma só, com os fios certos.
// Na calçada interna do anel (lado do estádio) há a fileira de postes de ENERGIA da rede RE (Poste_RE_0604..0631 + 0748..0752,
// todos com vão de fio e luminária LuzLED) e, ao lado, a fileira de postes de LUZ Bairro_Arena/Mobiliario/Poste_39..79 (gerador
// tools/arena/fase5_paisagismo.py, bloco "calçada interna"). Fica a RE (fio = pipa enrosca, lei fios-sempre-aéreos); APAGA os 33
// postes de luz da calçada interna. A calçada externa (Poste_00..38, uma fileira só) não muda. Nenhum fio muda.
// Roda FORA do Play pelo tools/rs.sh:  bash tools/rs.sh "<este arquivo>" 300
// Modo: item13_modo.txt ("medir" padrão / "aplicar"). "aplicar" exige tools/.trava_unity/dono.txt com "item13", a ReeloCity sem
// mudança por gravar e zero problema. Grava só a cena fonte (cópia antes em antes/ReeloCity_antes_item13_<md5>.unity).
// Conferência contra regressão: item13_conferir.cs (reprova se algum desses postes voltar ou se um poste RE do anel perder fio/luz).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/13_postes_arena/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  /// <summary>Postes de luz da calçada interna do anel da Arena (lidos da cena do disco, planta_arena_ruas.png).</summary>
  public static readonly string[] LUZ_SAI = {
    "Poste_39", "Poste_41", "Poste_44", "Poste_45", "Poste_46", "Poste_47", "Poste_48", "Poste_49", "Poste_50", "Poste_51", "Poste_53",
    "Poste_54", "Poste_55", "Poste_56", "Poste_57", "Poste_58", "Poste_59", "Poste_61", "Poste_63", "Poste_64", "Poste_65", "Poste_66",
    "Poste_67", "Poste_68", "Poste_70", "Poste_71", "Poste_72", "Poste_74", "Poste_75", "Poste_76", "Poste_77", "Poste_78", "Poste_79" };
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "RECUSADO: .PARAR_MEMORIA";
    string modo = File.Exists(DIR + "item13_modo.txt") ? File.ReadAllText(DIR + "item13_modo.txt").Trim() : "medir";
    bool ap = modo == "aplicar";
    var sb = new StringBuilder($"ITEM13 modo={modo} {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    if (ap && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).ToLowerInvariant().Contains("item13"))) return "RECUSADO: trava sem item13";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena aberta com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (ap && cena.isDirty) return "RECUSADO: a ReeloCity aberta tem mudança por gravar";
    var mob = GameObject.Find("ReeloCityBairros/Bairro_Arena/Mobiliario"); var postesRE = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Postes");
    var fiacao = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Fiacao");
    if (mob == null || postesRE == null || fiacao == null) return "ERRO: Bairro_Arena/Mobiliario, RE_Postes ou RE_Fiacao não achado";
    int prob = 0; void Prob(string s) { prob++; sb.Append("  PROBLEMA: " + s + "\n"); }
    var re = postesRE.transform.Cast<Transform>().Where(t => t.gameObject.activeInHierarchy && System.Text.RegularExpressions.Regex.IsMatch(t.name, @"^Poste_RE_\d{4}$")).ToList();
    var apagar = new List<GameObject>();
    foreach (var n in LUZ_SAI) {
      var achou = mob.transform.Cast<Transform>().Where(t => t.name == n).ToList();
      if (achou.Count != 1) { Prob($"{n}: achados {achou.Count} (precisa 1)"); continue; }
      var t = achou[0];
      if (t.childCount > 0) Prob($"{n}: tem {t.childCount} filho(s)");
      if (!t.gameObject.activeInHierarchy) Prob($"{n}: desligado");
      var perto = re.OrderBy(r => Vector2.Distance(new Vector2(r.position.x, r.position.z), new Vector2(t.position.x, t.position.z))).First();
      float d = Vector2.Distance(new Vector2(perto.position.x, perto.position.z), new Vector2(t.position.x, t.position.z));
      if (d > 18f) Prob($"{n}: poste RE mais perto a {d:F1} m (> 18 m: não é a fileira colada)");
      sb.Append($"  sai {n} ({t.position.x:F1}; {t.position.z:F1}) — RE mais perto {perto.name} a {d:F1} m\n");
      apagar.Add(t.gameObject);
    }
    int luzAntes = mob.transform.Cast<Transform>().Count(t => t.name.StartsWith("Poste_"));
    sb.Append($"ANTES: postes de luz em Mobiliario {luzAntes}; Poste_RE ativos {re.Count}; vãos em RE_Fiacao {fiacao.transform.childCount}\nproblemas {prob}\n");
    if (!ap || prob > 0) {
      if (ap) sb.Append("RECUSADO: há problemas; nada gravado\n");
      File.WriteAllText(DIR + "item13_" + modo + ".txt", sb.ToString()); return sb.ToString();
    }
    string dst = Path.GetFullPath(FONTE), m0 = Md5(dst); Directory.CreateDirectory(DIR + "antes");
    var copia = DIR + "antes/ReeloCity_antes_item13_" + m0 + ".unity"; if (!File.Exists(copia)) File.Copy(dst, copia);
    if (Md5(copia) != m0) return "ERRO: cópia de antes com md5 diferente; nada gravado";
    try {
      int ok = 0; foreach (var g in apagar) { Object.DestroyImmediate(g); ok++; }
      int luzDepois = mob.transform.Cast<Transform>().Count(t => t.name.StartsWith("Poste_"));
      EditorSceneManager.MarkSceneDirty(cena); bool gravou = EditorSceneManager.SaveScene(cena);
      sb.Append($"APLICADO: {ok} postes de luz apagados; postes de luz em Mobiliario {luzAntes} -> {luzDepois}; Poste_RE e vãos não mexidos; cena gravada {gravou}; md5 antes {m0} depois {Md5(dst)}; cópia {copia}\n");
    } catch (System.Exception e) {
      EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
      sb.Append("FALHOU, cena NÃO gravada (reaberta do disco): " + e.Message + "\n");
    }
    File.WriteAllText(DIR + "item13_" + modo + ".txt", sb.ToString());
    return sb.ToString();
  }
}
