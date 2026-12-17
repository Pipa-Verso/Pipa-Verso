// T06/T07 (26/11/2026) — APAGA da cena fonte ReeloCity o chão que está por cima do chão de verdade na praça (T07, faixa que pisca):
//   ReeloCityBairros/Bairro_Praca/Passeio_do_campao  (anel de concreto a y = 0,12 m em cima do Praca_piso a y = 0,10 m, 1.862 de 1.864 m²
//   sobrepostos — prova em PROVA.txt). Lei: tirar = APAGAR o objeto (DestroyImmediate), nada de trocar material ou esconder.
// Rodar com o editor ABERTO, fora do Play, com tools/.trava_unity/dono.txt contendo "T06":
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06_t07_chao_duplo/t06_aplicar.cs" 300
// Antes de mexer: copia ReeloCity.unity para antes/ReeloCity_antes_t06.unity (cópia de segurança) e confere que o Praca_piso existe,
// está ativo e tem MeshCollider (o chão de baixo continua andável). Desfazer: t06_desfazer.cs (recria o objeto com os mesmos dados).
// A malha do Centro (submalha azul duplicada das calçadas) NÃO é feita aqui: é o aplicar.py (editor FECHADO).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO;
public static class Script {
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06_t07_chao_duplo/";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const string ALVO = "ReeloCityBairros/Bairro_Praca/Passeio_do_campao";
  const string ORIGINAL = "ReeloCityBairros/Bairro_Praca/Praca_piso";

  static string Log(string s) { try { File.AppendAllText(DIR + "t06_aplicar_log.txt", System.DateTime.Now.ToString("dd/MM HH:mm:ss ") + s + "\n"); } catch { } return s; }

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
    var ativa = EditorSceneManager.GetActiveScene();
    for (int i = 0; i < EditorSceneManager.sceneCount; i++)
      if (EditorSceneManager.GetSceneAt(i).isDirty) return Log("RECUSADO: há cena aberta com alteração não salva (" + EditorSceneManager.GetSceneAt(i).path + ")");
    Directory.CreateDirectory(DIR + "antes");
    string copia = DIR + "antes/ReeloCity_antes_t06.unity";
    File.Copy(Path.GetFullPath(CENA), copia, true);
    string md5Antes;
    using (var h = System.Security.Cryptography.MD5.Create()) using (var f = File.OpenRead(copia))
      md5Antes = System.BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
    Log("cópia " + copia + " md5 " + md5Antes);
    var cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Single);
    var alvo = Achar(cena, ALVO);
    if (alvo == null) return Log("NADA A FAZER: " + ALVO + " não existe (já apagado?)");
    var orig = Achar(cena, ORIGINAL);
    if (orig == null || !orig.activeInHierarchy || orig.GetComponent<MeshCollider>() == null || orig.GetComponent<MeshRenderer>() == null)
      return Log("RECUSADO: o chão original " + ORIGINAL + " não está ativo com MeshRenderer+MeshCollider — não apago o de cima");
    var mf = alvo.GetComponent<MeshFilter>();
    string malha = mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "?";
    Object.DestroyImmediate(alvo);
    EditorSceneManager.MarkSceneDirty(cena);
    bool salvo = EditorSceneManager.SaveScene(cena);
    return Log("APLICADO: apagado " + ALVO + " (malha " + malha + "); cena salva=" + salvo + "; cópia de antes: " + copia +
               ". Regerar os setores do editor para o jogo compilado.");
  }
}
