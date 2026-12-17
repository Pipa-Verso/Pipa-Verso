using UnityEngine; using System.Reflection; using System.Text; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var av = typeof(PipaVerse.Jogo).GetField("avatarJogador", F)?.GetValue(j) as Component;
  var raiz = av.GetType().GetProperty("Raiz")?.GetValue(av) as Transform; var sb = new StringBuilder();
  foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).Take(4)) {
    var b = smr.bones; var hip = b.FirstOrDefault(x => x != null && x.name.Contains("Hips")) ?? smr.rootBone;
    sb.Append($"{smr.name}: root={(smr.rootBone?smr.rootBone.name+smr.rootBone.position.ToString("F1"):"null")} hips={(hip?hip.position.ToString("F1"):"?")} bonesNull={b.Count(x=>x==null)} mesh={(smr.sharedMesh?smr.sharedMesh.vertexCount:0)} mats={string.Join(",",smr.sharedMaterials.Select(m=>m?m.shader.name:"null"))} upd={smr.updateWhenOffscreen} | ");
  }
  var an = raiz.GetComponentInChildren<Animator>(); if (an) sb.Append($"anim={an.name} en={an.enabled} head={(an.isHuman?an.GetBoneTransform(HumanBodyBones.Head).position.ToString("F2"):"?")} ");
  var bake = new Mesh(); var s0 = raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)[0]; s0.BakeMesh(bake, true); var bb = bake.bounds; sb.Append($" bake0 local c={bb.center.ToString("F2")} s={bb.size.ToString("F2")} t={s0.transform.position.ToString("F1")} sc={s0.transform.lossyScale.ToString("F3")}");
  return sb.ToString(); } }
