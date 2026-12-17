// 09/12/2026: a queda de alto (sem tecla) continua abrindo o planador sozinha
using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-09/pulo_duplo/play/queda.txt";
  static Jogador jog; static Planador pl; static float t0; static Vector3 p0; static bool abriu; static EditorApplication.CallbackFunction cb;
  public static string Run() { jog = Object.FindFirstObjectByType<Jogador>(); pl = jog.GetComponent<Planador>(); t0 = Time.time; abriu = false;
    var cc = jog.GetComponent<CharacterController>(); p0 = jog.transform.position; cc.enabled = false; jog.transform.position = p0 + Vector3.up * 12f; cc.enabled = true;
    System.IO.File.WriteAllText(ARQ, $"solto a 12 m sem tecla\n"); Jogo.DirTeste = Vector3.zero; Jogo.PularSegurandoTeste = false;
    if (cb != null) EditorApplication.update -= cb; cb = () => { float t = Time.time - t0;
      if (pl.Ativo && !abriu) { abriu = true; System.IO.File.AppendAllText(ARQ, $"{t:0.00} planador ABRIU sozinho a {jog.transform.position.y - p0.y:0.0} m\n"); }
      if (t > 6f || (abriu && !pl.Ativo)) { System.IO.File.AppendAllText(ARQ, $"{t:0.00} fim abriu={abriu}\n"); Jogo.DirTeste = null; Jogo.PularSegurandoTeste = null; EditorApplication.update -= cb; cb = null; } };
    EditorApplication.update += cb; return "ok"; } }
