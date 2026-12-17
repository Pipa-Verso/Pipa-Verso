// Erro VISÍVEL do cabelo: cada vértice do cabelo (BakeMesh) no referencial da CABEÇA, comparado com o mesmo vértice na pose de
// ligação (bindpose) no referencial da cabeça. Mede num morador com mechas: modo (tools/ue/cabelo_modo.txt) "parado" | "gesto".
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { static int n; static string modo, nome; static SkinnedMeshRenderer smr; static Transform head; static int[] idx; static Vector3[] ref0; static List<float> medias = new List<float>(), maximos = new List<float>(); static Mesh baked;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim();
    var tp = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).First(x => x.Name == "DynamicsParticle");
    var g = Object.FindObjectsByType<PipaVerse.GestosNpc>(FindObjectsSortMode.None).Where(x => x.GetComponent<PipaVerse.Avatares.AvatarJogador>() is var a && a != null && a.Pronto && a.alturaAlvo > 1.5f && a.Raiz.GetComponentsInChildren(tp, true).Length > 3).OrderBy(x => x.name).First();
    var av = g.GetComponent<PipaVerse.Avatares.AvatarJogador>(); nome = g.name; head = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head);
    smr = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.sharedMaterials.Any(m => m != null && m.shader.name.Contains("Hair")));
    int sub = System.Array.FindIndex(smr.sharedMaterials, m => m != null && m.shader.name.Contains("Hair"));
    idx = smr.sharedMesh.GetTriangles(sub).Distinct().ToArray();
    int hb = System.Array.IndexOf(smr.bones, head); var bind = smr.sharedMesh.bindposes[hb]; var vs = smr.sharedMesh.vertices;
    ref0 = idx.Select(i => bind.MultiplyPoint3x4(vs[i])).ToArray();     // vértice no espaço do osso Head na pose de ligação
    g.GetComponent<PipaVerse.NavegacaoNpc>()?.Pausar(true);
    if (modo.StartsWith("gesto")) g.Tocar(PipaVerse.GestosNpc.Gesto.Celular, 20f); else g.Parar();
    var cap = Object.FindFirstObjectByType<PipaVerse.CabeloAposPose>(); if (cap != null) cap.enabled = !modo.Contains("semvigia");
    var ts = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).First(x => x.Name == "DynamicsStructure");
    var reset = ts.GetMethod("ResetParticlesToHomeTransforms", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, System.Type.EmptyTypes, null);
    foreach (var c in av.Raiz.GetComponentsInChildren(ts, true)) { var b2 = (Behaviour)c; if (modo.Contains("semdin")) { reset.Invoke(c, null); b2.enabled = false; } else b2.enabled = true; }
    n = 0; medias.Clear(); maximos.Clear(); baked = new Mesh(); EditorApplication.update -= T; EditorApplication.update += T;
    return $"{nome}: {idx.Length} vértices de cabelo, modo {modo}"; }
  static void T() { if (++n < 45) return;
    smr.BakeMesh(baked, true); var bv = baked.vertices; var l2w = smr.transform.localToWorldMatrix; var w2h = head.worldToLocalMatrix;
    float soma = 0, mx = 0; for (int k = 0; k < idx.Length; k++) { var p = w2h.MultiplyPoint3x4(l2w.MultiplyPoint3x4(bv[idx[k]])); var d = (p - ref0[k]).magnitude * head.lossyScale.x; soma += d; if (d > mx) mx = d; }
    medias.Add(soma / idx.Length); maximos.Add(mx);
    if (n < 105) return; EditorApplication.update -= T;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", $"{nome} {modo}: vértice do cabelo fora do lugar (em relação à cabeça) média {medias.Average() * 100:F2} cm, pior {maximos.Max() * 100:F2} cm"); } }
