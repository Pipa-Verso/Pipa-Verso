// Quanto as mechas (DynamicsParticle) do jogador se afastam da pose de repouso (LocalHome*), média/máx em ~60 quadros.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static int n; static float somaA, maxA, somaP, maxP; static Component[] ps; static FieldInfo fR, fP;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var t = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).First(x => x.Name == "DynamicsParticle");
    fR = t.GetField("LocalHomeRotation"); fP = t.GetField("LocalHomePosition");
    ps = Object.FindObjectsByType(t, FindObjectsSortMode.None).Cast<Component>().Where(c => c.transform.root.name == "Jogador" && c.transform.parent != null).ToArray();
    n = 0; somaA = maxA = somaP = maxP = 0; EditorApplication.update -= T; EditorApplication.update += T;
    return $"{ps.Length} partículas do jogador; medindo"; }
  static void T() {
    foreach (var c in ps) { var a = Quaternion.Angle(c.transform.localRotation, (Quaternion)fR.GetValue(c)); var d = (c.transform.localPosition - (Vector3)fP.GetValue(c)).magnitude; somaA += a; somaP += d; if (a > maxA) maxA = a; if (d > maxP) maxP = d; }
    if (++n < 60) return; EditorApplication.update -= T; int m = n * Mathf.Max(1, ps.Length);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", $"timeScale {Time.timeScale} | giro médio {somaA / m:F1}° máx {maxA:F1}° | deslocamento médio {somaP / m * 100:F2} cm máx {maxP * 100:F2} cm"); } }
