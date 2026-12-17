using UnityEngine; using System.Linq; using System.Text;
// Raio-x de um avatar Genies carregado: renderers, malhas, blendshapes, ossos, materiais, shaders e texturas
public static class Script { public static string Run() {
  var sb = new StringBuilder(); sb.Append("play=" + Application.isPlaying + "\n");
  if (!Application.isPlaying) return sb.ToString();
  var avs = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None);
  sb.Append("avatares=" + avs.Length + " prontos=" + avs.Count(a => a.Raiz != null) + "\n");
  var av = avs.FirstOrDefault(a => a.Raiz != null && a.GetComponentInParent<PipaVerse.Morador>() == null) ?? avs.FirstOrDefault(a => a.Raiz != null);
  if (av == null) return sb.ToString();
  var raiz = av.Raiz; sb.Append("raiz=" + raiz.name + " filhos=" + raiz.childCount + "\n");
  foreach (Transform c in raiz) sb.Append("  filho " + c.name + " comps=" + string.Join(",", c.GetComponents<Component>().Select(x => x.GetType().Name)) + "\n");
  var an = raiz.GetComponentInChildren<Animator>(true);
  sb.Append("animator=" + (an ? an.name + " avatar=" + (an.avatar ? an.avatar.name + " human=" + an.avatar.isHuman : "null") : "null") + "\n");
  foreach (var r in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
    var m = r.sharedMesh;
    sb.Append($"SMR {r.name} go={r.gameObject.activeInHierarchy} mesh={(m ? m.name : "null")} verts={(m ? m.vertexCount : 0)} sub={(m ? m.subMeshCount : 0)} bs={(m ? m.blendShapeCount : 0)} ossos={r.bones.Length} raizOsso={(r.rootBone ? r.rootBone.name : "-")} legivel={(m ? m.isReadable : false)}\n");
    if (m && m.blendShapeCount > 0) sb.Append("   bs: " + string.Join(",", Enumerable.Range(0, Mathf.Min(m.blendShapeCount, 40)).Select(i => m.GetBlendShapeName(i) + "=" + r.GetBlendShapeWeight(i).ToString("0"))) + "\n");
    foreach (var mat in r.sharedMaterials) {
      if (!mat) { sb.Append("   mat null\n"); continue; }
      sb.Append($"   mat {mat.name} shader={mat.shader.name} kw={string.Join(" ", mat.shaderKeywords)}\n");
      foreach (var p in mat.GetTexturePropertyNames()) { var t = mat.GetTexture(p); if (t) sb.Append($"     tex {p} {t.GetType().Name} {t.width}x{t.height} {(t is Texture2D t2 ? t2.format.ToString() : "")} nome={t.name}\n"); }
      var sh = mat.shader; for (int i = 0; i < sh.GetPropertyCount(); i++) { var tp = sh.GetPropertyType(i); var n = sh.GetPropertyName(i);
        if (tp == UnityEngine.Rendering.ShaderPropertyType.Color) sb.Append($"     cor {n}={mat.GetColor(n)}\n");
        else if (tp == UnityEngine.Rendering.ShaderPropertyType.Float || tp == UnityEngine.Rendering.ShaderPropertyType.Range) { var f = mat.GetFloat(n); if (f != 0) sb.Append($"     f {n}={f}\n"); } }
    }
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/genies_raiox.txt", sb.ToString());
  return "ok " + sb.Length;
} }
