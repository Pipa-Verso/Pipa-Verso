// i05b (30/11/2026, decisão do Eduardo: "Apagar os estacionados") — APAGA da cena fonte Assets/PipaVerse/Cenas/ReeloCity.unity todo
// carro estacionado salvo nela: os GameObjects cujo nome começa com "carro_" e cujo pai não é outro "carro_" (hoje 6, todos filhos de
// ModelosCenario: carro_voyage, carro_caminhao, carro_onibus, carro_suv, carro_fusca, carro_chevette — lido do YAML em 30/11).
// Tirar = apagar: DestroyImmediate, nada de SetActive(false). Prefabs: nenhum .prefab do projeto tem "carro_" (grep 30/11).
// Os Perto_-2_1/-1_1/0_1/1_1 (Gerado/Cidade/Setores) têm cópias desses 6: somem ao REGERAR OS SETORES depois deste script.
//
// Rodar FORA do Play, com tools/.trava_unity/dono.txt contendo "i05", pelo tools/rs.sh (que não passa argumento: o modo é a constante
// MODO; i05_apagar_cena.cs = "conferir"; i05_apagar_cena_aplicar.cs e i05_desfazer_cena.cs são cópias com MODO trocado):
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i05_carros_calcada/i05_apagar_cena.cs" 900           (só lista)
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i05_carros_calcada/i05_apagar_cena_aplicar.cs" 900   (apaga e salva)
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i05_carros_calcada/i05_desfazer_cena.cs" 900         (volta a cena)
// aplicar: copia ReeloCity.unity e .meta para tools/pedidos_2026-11-29/i05_carros_calcada/antes_cena/ (com md5) ANTES de mexer; recusa se
//   a cena aberta tem alteração não salva (de outra sessão) ou se a trava não é desta tarefa.
// desfazer: abre uma cena vazia (solta a ReeloCity), confere o md5 da cópia, devolve o arquivo e reimporta; recusa se a cena atual
//   mudou depois do aplicar (md5 diferente do gravado) — tudo ou nada.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO;
public static class Script {
  const string MODO = "desfazer";
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PROJ = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i05_carros_calcada/";
  const string ANTES = DIR + "antes_cena/";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";

  static string Md5(string p) {
    using (var m = System.Security.Cryptography.MD5.Create()) using (var f = File.OpenRead(p))
      return string.Concat(m.ComputeHash(f).Select(b => b.ToString("x2")));
  }

  /// <summary>Carros estacionados salvos na cena: nome "carro_*" e pai que não é "carro_*" (as peças de dentro vão junto).</summary>
  static List<GameObject> Carros(Scene s) {
    var l = new List<GameObject>();
    foreach (var r in s.GetRootGameObjects())
      foreach (var t in r.GetComponentsInChildren<Transform>(true))
        if (t.name.StartsWith("carro_") && (t.parent == null || !t.parent.name.StartsWith("carro_"))) l.Add(t.gameObject);
    return l;
  }

  static string Caminho(Transform t) { var n = t.name; while (t.parent != null) { t = t.parent; n = t.name + "/" + n; } return n; }

  static string Fim(StringBuilder sb) { var r = sb.ToString(); File.WriteAllText(DIR + "cena_" + MODO + ".txt", r); return r.Length > 1800 ? r.Substring(0, 1800) : r; }

  public static string Run() {
    var sb = new StringBuilder($"i05b apagar estacionados da cena, modo={MODO} {System.DateTime.Now:dd/MM HH:mm}\n");
    if (EditorApplication.isPlaying) return "ERRO: em Play — nada feito";
    if (MODO != "conferir") {
      var dono = File.Exists(TRAVA) ? File.ReadAllText(TRAVA) : null;
      if (dono == null || !dono.ToLowerInvariant().Contains("i05")) return "RECUSADO: sem a trava do Unity desta tarefa (" + (dono == null ? "não existe" : dono.Trim()) + ") — nada feito";
    }
    var arq = PROJ + CENA;
    if (MODO == "desfazer") {
      var reg = ANTES + "md5.txt";
      if (!File.Exists(reg)) return "RECUSADO: nada a desfazer (sem " + reg + ")";
      var lin = File.ReadAllLines(reg); string mAntes = lin[0].Trim(), mDepois = lin[1].Trim();
      var mAgora = Md5(arq);
      if (mAgora == mAntes) { sb.Append("a cena já está como antes (md5 " + mAntes + ")\n"); return Fim(sb); }
      if (mAgora != mDepois) return "RECUSADO: a ReeloCity.unity mudou depois do aplicar (md5 " + mAgora + ", gravado " + mDepois + ") — nada feito";
      if (Md5(ANTES + "ReeloCity.unity") != mAntes) return "RECUSADO: a cópia de antes não confere — nada feito";
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: há cena aberta com alteração não salva — nada feito";
      EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);   // solta a ReeloCity antes de trocar o arquivo
      File.Copy(ANTES + "ReeloCity.unity", arq, true);
      File.Copy(ANTES + "ReeloCity.unity.meta", arq + ".meta", true);
      AssetDatabase.ImportAsset(CENA, ImportAssetOptions.ForceUpdate);
      sb.Append("cena devolvida: md5 " + Md5(arq) + " (antes " + mAntes + "); regerar os setores para os carros voltarem às Perto_*\n");
      return Fim(sb);
    }
    // conferir / aplicar: abre a cena fonte se não estiver aberta
    var cena = SceneManager.GetSceneByPath(CENA);
    if (!cena.IsValid() || !cena.isLoaded) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: há cena aberta com alteração não salva — nada feito";
      cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Single);
    } else if (cena.isDirty) return "RECUSADO: a ReeloCity aberta tem alteração não salva (outra sessão?) — nada feito";
    var carros = Carros(cena);
    sb.Append($"carros estacionados salvos na cena: {carros.Count}\n");
    foreach (var g in carros) sb.Append($"  {Caminho(g.transform)}  em {g.transform.position:F2}  ({g.GetComponentsInChildren<Transform>(true).Length} objetos)\n");
    if (MODO != "aplicar") { sb.Append("(conferir: nada gravado)\n"); return Fim(sb); }
    if (carros.Count == 0) { sb.Append("nada a apagar\n"); return Fim(sb); }
    Directory.CreateDirectory(ANTES);
    var mAnt = Md5(arq);
    File.Copy(arq, ANTES + "ReeloCity.unity", true); File.Copy(arq + ".meta", ANTES + "ReeloCity.unity.meta", true);
    if (Md5(ANTES + "ReeloCity.unity") != mAnt) return "ERRO: a cópia de antes não confere — nada apagado";
    foreach (var g in carros) Object.DestroyImmediate(g);
    EditorSceneManager.MarkSceneDirty(cena);
    if (!EditorSceneManager.SaveScene(cena)) return "ERRO: SaveScene falhou (a cópia de antes está em " + ANTES + ")";
    var mDep = Md5(arq);
    File.WriteAllLines(ANTES + "md5.txt", new[] { mAnt, mDep });
    sb.Append($"APAGADOS {carros.Count}; cena salva: md5 {mAnt} -> {mDep}; cópia de antes em {ANTES}\n");
    sb.Append($"sobrou na cena: {Carros(cena).Count} (tem de ser 0). AGORA: regerar os setores (os Perto_-2_1/-1_1/0_1/1_1 ainda têm as cópias)\n");
    return Fim(sb);
  }
}
