// Exporta a malha do cabelo do jogador (submalha com material de cabelo do SkinnedMeshRenderer "Default"):
// 1) DEFORMADA no jogo (BakeMesh) e 2) ORIGINAL (bind pose), ambas no referencial da cabeça (osso Head) — OBJ em tools/cabelo/.
using UnityEngine; using System.Linq; using System.Text; using System.IO;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
  var smr = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Default");
  var mats = smr.sharedMaterials; int sub = System.Array.FindIndex(mats, m => m != null && m.shader.name.Contains("Hair"));
  if (sub < 0) return "sem submalha de cabelo";
  var head = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head);
  var baked = new Mesh(); smr.BakeMesh(baked, true);
  var bi = System.Array.IndexOf(smr.bones, head); var bind = smr.sharedMesh.bindposes;
  string Grava(Vector3[] vs, int[] tri, System.Func<Vector3, Vector3> T, string nome) {
    var used = tri.Distinct().ToArray(); var map = new System.Collections.Generic.Dictionary<int, int>(); var sb = new StringBuilder();
    for (int k = 0; k < used.Length; k++) { map[used[k]] = k + 1; var p = T(vs[used[k]]); sb.AppendLine($"v {-p.x:F5} {p.y:F5} {p.z:F5}"); }
    for (int k = 0; k < tri.Length; k += 3) sb.AppendLine($"f {map[tri[k]]} {map[tri[k + 2]]} {map[tri[k + 1]]}");
    File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/cabelo/" + nome + ".obj", sb.ToString());
    return $"{nome}: {used.Length} vért, {tri.Length / 3} tri";
  }
  var tri = smr.sharedMesh.GetTriangles(sub);
  var l2w = smr.transform.localToWorldMatrix; var w2h = head.worldToLocalMatrix;
  string a = Grava(baked.vertices, tri, v => w2h.MultiplyPoint3x4(l2w.MultiplyPoint3x4(v)) , "cabelo_jogo");
  // bind pose: vértice em espaço da malha → espaço do osso Head no repouso (bindpose[Head]) 
  string b = bi >= 0 ? Grava(smr.sharedMesh.vertices, tri, v => bind[bi].MultiplyPoint3x4(v), "cabelo_original") : "Head não está nos ossos";
  // pesos: quantos vértices do cabelo seguem ossos de mecha (Dyn)
  var bw = smr.sharedMesh.boneWeights; int dyn = 0; foreach (var i in tri.Distinct()) { var w = bw[i]; if (smr.bones[w.boneIndex0] != null && smr.bones[w.boneIndex0].name.Contains("Dyn")) dyn++; }
  return a + " | " + b + $" | vértices presos a ossos de mecha: {dyn} | material {mats[sub].name}"; } }
