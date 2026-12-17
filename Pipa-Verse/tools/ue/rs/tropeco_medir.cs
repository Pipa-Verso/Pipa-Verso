// 18/10/2026: mede, durante o tropeço da 2.4 (em Play), a menor distância no chão entre o jogador e os ossos do Digo,
// e por onde o quadril dele anda; no fim lista as cores dos papéis da pipa que voa. Resultado em tropeco_medir.txt.
using System.Linq; using System.Reflection; using UnityEngine; using UnityEditor;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static PipaVerse.Demo.PersonagemMovel d; static PipaVerse.Jogador jog; static Transform[] ossos; static double t0 = -1, tIni; static float menor; static int amostra = -1; static string log;
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/corre/tropeco_medir.txt";
  const string NL = "\n";
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    d = ((PipaVerse.Demo.Missao)j.GetType().GetField("missao", F).GetValue(j)).digo; jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", F).GetValue(j);
    var nomes = new[] { "Hips", "Spine2", "Head", "LeftHand", "RightHand", "LeftFoot", "RightFoot", "LeftLeg", "RightLeg" };
    ossos = d.GetComponentsInChildren<Transform>().Where(t => nomes.Contains(t.name)).ToArray();
    t0 = -1; tIni = EditorApplication.timeSinceStartup; menor = 99f; amostra = -1; log = ""; EditorApplication.update -= T; EditorApplication.update += T; return "medindo (" + ossos.Length + " ossos)"; }
  static void T() {
    if (EditorApplication.timeSinceStartup - tIni > 90) { EditorApplication.update -= T; return; }
    if (t0 < 0) { if (!d.travaAnim) return; t0 = EditorApplication.timeSinceStartup; log += "inicio raiz=" + d.transform.position.ToString("F2") + " frente=" + d.transform.forward.ToString("F2") + " jogador=" + jog.Posicao.ToString("F2") + NL; }
    var dt = EditorApplication.timeSinceStartup - t0; var p = jog.Posicao; p.y = 0;
    if (dt > 4.0) { var pe = d.GetComponent<PipaVerse.Personagem>(); log += "    fino t=" + dt.ToString("F3") + " anim=" + pe.Animacao + " tempo=" + pe.Tempo.ToString("F3") + " trava=" + d.travaAnim + " raiz=" + d.transform.position.ToString("F2") + " quadril=" + ossos.First(o => o.name == "Hips").position.ToString("F2") + NL; }
    if ((int)(dt * 5) != amostra) { amostra = (int)(dt * 5); var hh = ossos.First(o => o.name == "Hips").position; var cab = ossos.First(o => o.name == "Head").position;
      log += "  amostra t=" + dt.ToString("F1") + " jogador=" + jog.Posicao.ToString("F2") + " raizDigo=" + d.transform.position.ToString("F2") + " quadril=" + hh.ToString("F2") + " cabeca=" + cab.ToString("F2") + NL; }
    foreach (var o in ossos) { var q = o.position; q.y = 0; var dd = Vector3.Distance(p, q); if (dd < menor) { menor = dd; log += "t=" + dt.ToString("F2") + " " + o.name + " a " + dd.ToString("F2") + " m do jogador" + NL; } }
    if (!d.travaAnim) { var h = ossos.First(o => o.name == "Hips").position;
      log += "fim t=" + dt.ToString("F2") + " raiz=" + d.transform.position.ToString("F2") + " quadril=" + h.ToString("F2") + " menor=" + menor.ToString("F2") + NL;
      var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var pp = (PipaVerse.Pipa)j.GetType().GetField("pipa", F).GetValue(j); log += "pipa em " + pp.position.ToString("F2") + NL;
      foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && Vector3.Distance(r.bounds.center, pp.position) < 1.5f))
        if (r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseColor")) log += "  " + r.name + ": " + r.sharedMaterial.name + " " + r.sharedMaterial.GetColor("_BaseColor") + NL;
      System.IO.File.WriteAllText(SAIDA, log); EditorApplication.update -= T; } }
}
