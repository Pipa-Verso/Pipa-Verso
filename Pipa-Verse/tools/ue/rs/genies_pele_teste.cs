// Compara as texturas da pele (MegaSkin) do vivo x cópia offline e testa _Tattoos com a textura transparente
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var sb = new StringBuilder();
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.Raiz != null && a.GetComponent<PipaVerse.Jogo>() != null);
  var vivo = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.sharedMesh && x.sharedMesh.blendShapeCount > 0);
  var copia = GameObject.Find("Comparar_Genies_Offline").GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.sharedMesh && x.sharedMesh.blendShapeCount > 0);
  for (int i = 0; i < copia.sharedMaterials.Length; i++) {
    var mc = copia.sharedMaterials[i]; var mv = vivo.sharedMaterials[i];
    if (!mc || !mc.shader.name.Contains("MegaSkin")) continue;
    foreach (var p in mc.shader.name.Length > 0 ? Enumerable.Range(0, mc.shader.GetPropertyCount()).Where(k => mc.shader.GetPropertyType(k) == UnityEngine.Rendering.ShaderPropertyType.Texture).Select(k => mc.shader.GetPropertyName(k)) : null) {
      var tc = mc.GetTexture(p); var tv = mv.GetTexture(p);
      if ((tc ? tc.name : "null") != (tv ? tv.name : "null")) sb.Append($"[{i}] {p}: copia={(tc ? tc.name : "null")} vivo={(tv ? tv.name + " " + tv.GetType().Name : "null")} padrao={mc.shader.GetPropertyTextureDefaultName(mc.shader.FindPropertyIndex(p))}\n");
    }
    var sh = mc.shader; for (int k = 0; k < sh.GetPropertyCount(); k++) { var n = sh.GetPropertyName(k); var t = sh.GetPropertyType(k);
      if ((t == UnityEngine.Rendering.ShaderPropertyType.Float || t == UnityEngine.Rendering.ShaderPropertyType.Range) && Mathf.Abs(mc.GetFloat(n) - mv.GetFloat(n)) > 1e-4f) sb.Append($"[{i}] f {n}: copia={mc.GetFloat(n)} vivo={mv.GetFloat(n)}\n");
      if (t == UnityEngine.Rendering.ShaderPropertyType.Color && mc.GetColor(n) != mv.GetColor(n)) sb.Append($"[{i}] cor {n}: copia={mc.GetColor(n)} vivo={mv.GetColor(n)}\n"); }
    mc.SetTexture("_Tattoos", Texture2D.blackTexture);   // teste: preto transparente (0,0,0,0)
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/genies_pele.txt", sb.ToString());
  return sb.Length == 0 ? "sem diferenças" : sb.ToString();
} }
