// Mede o giro das mechas de um morador durante um gesto (pose calculada) — modo em tools/ue/cabelo_modo.txt: gesto | parado
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static int n; static float somaA, maxA; static Component[] ps; static FieldInfo fR; static string nome, modo;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim();
    var t = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).First(x => x.Name == "DynamicsParticle");
    fR = t.GetField("LocalHomeRotation");
    var g = Object.FindObjectsByType<PipaVerse.GestosNpc>(FindObjectsSortMode.None).Where(x => x.GetComponent<PipaVerse.Avatares.AvatarJogador>() is var a && a != null && a.Pronto && a.alturaAlvo > 1.5f && a.Raiz.GetComponentsInChildren(t, true).Length > 3).OrderBy(x => x.name).First();
    nome = g.name; var raiz = g.GetComponent<PipaVerse.Avatares.AvatarJogador>().Raiz;
    ps = raiz.GetComponentsInChildren(t, true).Where(c => c.transform.parent != null).ToArray();
    g.GetComponent<PipaVerse.NavegacaoNpc>()?.Pausar(true);
    if (modo == "gesto") g.Tocar(PipaVerse.GestosNpc.Gesto.Celular, 20f); else g.Parar();
    n = 0; somaA = maxA = 0; EditorApplication.update -= T; EditorApplication.update += T;
    return $"{nome}: {ps.Length} mechas, modo {modo}"; }
  static void T() { if (++n < 60) return;
    foreach (var c in ps) { var a = Quaternion.Angle(c.transform.localRotation, (Quaternion)fR.GetValue(c)); somaA += a; if (a > maxA) maxA = a; }
    if (n < 120) return; EditorApplication.update -= T;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", $"{nome} {modo}: giro médio {somaA / (60 * Mathf.Max(1, ps.Length)):F1}° máx {maxA:F1}°"); } }
