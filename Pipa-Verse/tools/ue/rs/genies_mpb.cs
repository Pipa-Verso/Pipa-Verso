// O que o Genies põe no MaterialPropertyBlock do renderer (por parte) e não fica no material
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.Raiz != null && a.GetComponent<PipaVerse.Jogo>() != null);
  var r = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.sharedMesh && x.sharedMesh.blendShapeCount > 0);
  var sb = new StringBuilder(); sb.Append("temMPB=" + r.HasPropertyBlock() + "\n");
  var mpb = new MaterialPropertyBlock();
  for (int i = 0; i < r.sharedMaterials.Length; i++) {
    var m = r.sharedMaterials[i]; if (!m) continue; r.GetPropertyBlock(mpb, i);
    sb.Append($"[{i}] {m.name} ({m.shader.name}) vazio={mpb.isEmpty}\n");
    if (mpb.isEmpty) continue;
    var sh = m.shader;
    for (int k = 0; k < sh.GetPropertyCount(); k++) { var n = sh.GetPropertyName(k); var t = sh.GetPropertyType(k);
      if (t == UnityEngine.Rendering.ShaderPropertyType.Color && mpb.HasColor(n)) sb.Append($"   cor {n}={mpb.GetColor(n)} (mat {m.GetColor(n)})\n");
      else if (t == UnityEngine.Rendering.ShaderPropertyType.Vector && mpb.HasVector(n)) sb.Append($"   vec {n}={mpb.GetVector(n)}\n");
      else if ((t == UnityEngine.Rendering.ShaderPropertyType.Float || t == UnityEngine.Rendering.ShaderPropertyType.Range) && mpb.HasFloat(n)) sb.Append($"   f {n}={mpb.GetFloat(n)} (mat {m.GetFloat(n)})\n");
      else if (t == UnityEngine.Rendering.ShaderPropertyType.Texture && mpb.HasTexture(n)) { var tx = mpb.GetTexture(n); sb.Append($"   tex {n}={(tx ? tx.name + " " + tx.GetType().Name : "null")}\n"); } }
  }
  // e no material: cores da pele
  foreach (var m in r.sharedMaterials.Where(x => x && x.shader.name.Contains("MegaSkin")).Take(1)) {
    var sh = m.shader; for (int k = 0; k < sh.GetPropertyCount(); k++) if (sh.GetPropertyType(k) == UnityEngine.Rendering.ShaderPropertyType.Color) sb.Append($"   pele mat {sh.GetPropertyName(k)}={m.GetColor(sh.GetPropertyName(k))}\n"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/genies_mpb.txt", sb.ToString());
  return "ok";
} }
