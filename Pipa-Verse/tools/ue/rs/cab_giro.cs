// Giro das mechas: normal de cada vértice do cabelo no referencial da cabeça vs pose de ligação, jogador chutando.
// modo (cabelo_modo.txt): "fis" (física ligada) | "semfis" (estruturas desligadas + recolocadas). Foto no meio de um chute.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script { static string modo; static SkinnedMeshRenderer smr; static Transform head; static int[] idx; static Vector3[] n0; static List<float> med = new List<float>(), p90 = new List<float>(), mx = new List<float>(); static Mesh baked; static PipaVerse.Golpes gol; static double t0, ult; static bool foto; static List<Behaviour> est;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim();
    var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
    head = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head);
    smr = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.sharedMaterials.Any(m => m != null && m.shader.name.Contains("MegaHair")));
    int sub = System.Array.FindIndex(smr.sharedMaterials, m => m != null && m.shader.name.Contains("MegaHair"));
    idx = smr.sharedMesh.GetTriangles(sub).Distinct().ToArray(); int hb = System.Array.IndexOf(smr.bones, head); var bind = smr.sharedMesh.bindposes[hb]; var ns = smr.sharedMesh.normals;
    n0 = idx.Select(i => bind.MultiplyVector(ns[i]).normalized).ToArray();
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Genies.Components.Dynamics.DynamicsStructure")).First(t => t != null);
    est = av.Raiz.GetComponentsInChildren(tipo, true).Cast<Behaviour>().ToList();
    var reset = tipo.GetMethod("ResetParticlesToHomeTransforms", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, System.Type.EmptyTypes, null);
    foreach (var b in est) { b.enabled = modo.StartsWith("fis"); reset.Invoke(b, null); }
    gol = Object.FindFirstObjectByType<PipaVerse.Golpes>(); Time.timeScale = 1f;
    med.Clear(); p90.Clear(); mx.Clear(); baked = new Mesh(); t0 = EditorApplication.timeSinceStartup; ult = -9; foto = false;
    EditorApplication.update -= T; EditorApplication.update += T; return $"modo {modo}: {est.Count} estruturas de física, {idx.Length} vértices"; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0;
    if (t - ult > 0.9 && !modo.EndsWith("parado")) { ult = t; gol?.Chutar(); }
    smr.BakeMesh(baked, true); var bn = baked.normals; var l2w = smr.transform.localToWorldMatrix; var w2h = head.worldToLocalMatrix;
    float s = 0, m = 0; int vir = 0; for (int k = 0; k < idx.Length; k++) { var n = w2h.MultiplyVector(l2w.MultiplyVector(bn[idx[k]])).normalized; float a = Vector3.Angle(n, n0[k]); s += a; if (a > m) m = a; if (a > 60) vir++; }
    med.Add(s / idx.Length); mx.Add(m); p90.Add(100f * vir / idx.Length);
    if (!foto && t > 2.3) { foto = true; ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/giro_{modo}.png", 2); }
    if (t < 4.5) return; EditorApplication.update -= T;
    foreach (var b in est) if (b) b.enabled = true;   // devolve a física
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", $"{modo}: giro médio {med.Average():F1}°, pior {mx.Max():F0}°, vértices girados >60°: média {p90.Average():F1}% / pior quadro {p90.Max():F1}% ({med.Count} quadros)"); } }
