// P05 (23/11/2026): grava a ReeloCity.unity depois do p05_aplicar.cs (e do p02_aplicar.cs, na geração única). Fora do Play, com a trava.
// Confere antes: cena carregada é a fonte e não estamos em Play. Escreve o md5 novo em tools/pedidos_2026-11-23/p05_postes_fios/gravado.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var c = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity");
    if (!c.IsValid() || !c.isLoaded) return "ERRO: ReeloCity.unity (fonte) não está aberta";
    if (!EditorSceneManager.SaveScene(c)) return "ERRO: não gravou";
    var md5 = System.BitConverter.ToString(System.Security.Cryptography.MD5.Create().ComputeHash(System.IO.File.ReadAllBytes("Assets/PipaVerse/Cenas/ReeloCity.unity"))).Replace("-", "").ToLower();
    var r = $"gravada {System.DateTime.Now:dd/MM HH:mm:ss} md5 {md5}";
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/gravado.txt", r); return r;
  }
}
