// T06b (26/11/2026) — chão azul: troca o ÚNICO material do renderer ReeloCityBairros/MalhaViaria/Lotes_predios_removidos
//   (malha Lotes_predios_removidos_T1.asset, 162 triângulos de calçada em lotes de prédio removido, y 0,146 sobre o Asfalto_base)
//   de Rua_Calcada_Centro (Concrete014, o "chão azul") para Rua_Calcada (Concrete026, a calçada de verdade das ruas da cidade).
//   É o único caso do T06b que não dá para resolver na malha (1 submalha só); o resto é o aplicar.py (editor FECHADO).
// Rodar com o editor ABERTO, fora do Play, com tools/.trava_unity/dono.txt contendo "T06":
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06b_chao_azul/t06b_aplicar.cs" 300
// Antes: copia ReeloCity.unity para antes/ReeloCity_antes_t06b.unity e grava o md5 em t06b_log.txt. Desfazer: t06b_desfazer.cs.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO;
public static class Script {
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06b_chao_azul/";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const string ALVO = "ReeloCityBairros/MalhaViaria/Lotes_predios_removidos";
  const string AZUL = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Calcada_Centro.mat";
  const string NOVO = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Calcada.mat";

  static string Log(string s) { try { File.AppendAllText(DIR + "t06b_log.txt", System.DateTime.Now.ToString("dd/MM HH:mm:ss ") + s + "\n"); } catch { } return s; }

  static GameObject Achar(UnityEngine.SceneManagement.Scene cena, string caminho) {
    var partes = caminho.Split('/');
    foreach (var raiz in cena.GetRootGameObjects()) {
      if (raiz.name != partes[0]) continue;
      Transform t = raiz.transform; bool ok = true;
      for (int i = 1; i < partes.Length && ok; i++) { t = t.Find(partes[i]); ok = t != null; }
      if (ok) return t.gameObject;
    }
    return null;
  }

  /// <summary>Ponto de entrada do rs.sh.</summary>
  public static string Run() {
    if (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).Contains("T06")) return Log("RECUSADO: dono.txt da trava não contém T06");
    if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("RECUSADO: editor em Play");
    for (int i = 0; i < EditorSceneManager.sceneCount; i++)
      if (EditorSceneManager.GetSceneAt(i).isDirty) return Log("RECUSADO: há cena aberta com alteração não salva (" + EditorSceneManager.GetSceneAt(i).path + ")");
    var azul = AssetDatabase.LoadAssetAtPath<Material>(AZUL); var novo = AssetDatabase.LoadAssetAtPath<Material>(NOVO);
    if (azul == null || novo == null) return Log("RECUSADO: material não encontrado (" + (azul == null ? AZUL : NOVO) + ")");
    Directory.CreateDirectory(DIR + "antes");
    string copia = DIR + "antes/ReeloCity_antes_t06b.unity";
    File.Copy(Path.GetFullPath(CENA), copia, true);
    string md5;
    using (var h = System.Security.Cryptography.MD5.Create()) using (var f = File.OpenRead(copia))
      md5 = System.BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
    Log("cópia " + copia + " md5 " + md5);
    var cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Single);
    var alvo = Achar(cena, ALVO);
    if (alvo == null) return Log("RECUSADO: " + ALVO + " não existe");
    var mr = alvo.GetComponent<MeshRenderer>();
    if (mr == null) return Log("RECUSADO: " + ALVO + " sem MeshRenderer");
    var mats = mr.sharedMaterials;
    int trocados = 0;
    for (int i = 0; i < mats.Length; i++) if (mats[i] == azul) { mats[i] = novo; trocados++; }
    if (trocados == 0) return Log("NADA A FAZER: " + ALVO + " já não usa " + azul.name);
    Undo.RecordObject(mr, "T06b chão azul");
    mr.sharedMaterials = mats;
    EditorUtility.SetDirty(mr);
    EditorSceneManager.MarkSceneDirty(cena);
    bool salvo = EditorSceneManager.SaveScene(cena);
    return Log("APLICADO: " + ALVO + " " + trocados + " slot(s) " + azul.name + " -> " + novo.name + "; cena salva=" + salvo +
               ". Regerar os setores do editor para o jogo compilado.");
  }
}
