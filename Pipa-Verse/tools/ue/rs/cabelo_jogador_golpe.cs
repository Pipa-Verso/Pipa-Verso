// Erro VISÍVEL do cabelo do JOGADOR (vértice vs cabeça, pose de ligação) chutando a cada 0,9 s; modo "com" (correção ligada) | "sem".
// Foto no meio de um chute.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script { static int n; static string modo; static SkinnedMeshRenderer smr; static Transform head; static int[] idx; static Vector3[] ref0; static List<float> med = new List<float>(), mx = new List<float>(); static Mesh baked; static PipaVerse.Golpes gol; static double t0, ultimo; static bool foto;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim();
    var cap = Object.FindFirstObjectByType<PipaVerse.CabeloAposPose>(); if (cap != null) cap.enabled = modo == "com";
    var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
    head = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head);
    smr = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.sharedMaterials.Any(m => m != null && m.shader.name.Contains("Hair")));
    int sub = System.Array.FindIndex(smr.sharedMaterials, m => m != null && m.shader.name.Contains("Hair"));
    idx = smr.sharedMesh.GetTriangles(sub).Distinct().ToArray(); int hb = System.Array.IndexOf(smr.bones, head); var bind = smr.sharedMesh.bindposes[hb]; var vs = smr.sharedMesh.vertices;
    ref0 = idx.Select(i => bind.MultiplyPoint3x4(vs[i])).ToArray();
    gol = Object.FindFirstObjectByType<PipaVerse.Golpes>();
    n = 0; med.Clear(); mx.Clear(); baked = new Mesh(); t0 = EditorApplication.timeSinceStartup; ultimo = -9; foto = false;
    EditorApplication.update -= T; EditorApplication.update += T;
    return $"modo {modo}, {idx.Length} vértices, golpes {(gol != null)}"; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0;
    if (t - ultimo > 0.9) { ultimo = t; gol?.Chutar(); }
    smr.BakeMesh(baked, true); var bv = baked.vertices; var l2w = smr.transform.localToWorldMatrix; var w2h = head.worldToLocalMatrix;
    float s = 0, m = 0; for (int k = 0; k < idx.Length; k++) { var d = (w2h.MultiplyPoint3x4(l2w.MultiplyPoint3x4(bv[idx[k]])) - ref0[k]).magnitude * head.lossyScale.x; s += d; if (d > m) m = d; }
    med.Add(s / idx.Length); mx.Add(m);
    if (!foto && t > 2.3) { foto = true; ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/golpe_cabelo_{modo}.png", 2); }
    if (t < 4.5) return; EditorApplication.update -= T;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", $"jogador chutando, correção {modo}: média {med.Average() * 100:F2} cm, pior {mx.Max() * 100:F2} cm ({med.Count} quadros)"); } }
