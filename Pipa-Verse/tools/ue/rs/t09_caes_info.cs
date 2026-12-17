// t09 (12/11/2026): em Play, lista TODOS os cães (CaoDeRua = kit Bublisher; Demo.Cachorro = cachorro_animado) e o material de cada um
using UnityEngine; using System.Text; using System.Collections.Generic; using System.Linq;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var sb = new StringBuilder(); var vistos = new HashSet<Material>();
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogo>(); Vector3 pj = Camera.main ? Camera.main.transform.position : Vector3.zero;
    var lista = new List<Transform>();
    foreach (var c in Object.FindObjectsByType<PipaVerse.CaoDeRua>(FindObjectsSortMode.None)) lista.Add(c.transform);
    foreach (var c in Object.FindObjectsByType<PipaVerse.CaoDoDono>(FindObjectsSortMode.None)) lista.Add(c.transform);
    foreach (var c in Object.FindObjectsByType<PipaVerse.Demo.Cachorro>(FindObjectsSortMode.None)) lista.Add(c.transform);
    sb.Append($"caes={lista.Count} cam={pj}\n");
    foreach (var t in lista.OrderBy(x => Vector3.Distance(x.position, pj))) {
      var rs = t.GetComponentsInChildren<Renderer>(true);
      sb.Append($"{t.name} pos={t.position.ToString("F1")} d={Vector3.Distance(t.position,pj):F0} ativo={t.gameObject.activeInHierarchy} rends={rs.Length}");
      foreach (var r in rs) { var mpb = r.HasPropertyBlock(); foreach (var m in r.sharedMaterials) { sb.Append($" [{r.name} mpb={mpb} {(m? m.name+"#"+m.GetInstanceID():"null")}]"); if (m) vistos.Add(m); } }
      sb.Append("\n");
    }
    sb.Append("-- materiais\n");
    foreach (var m in vistos) {
      sb.Append($"{m.name}#{m.GetInstanceID()} shader={m.shader.name} sup={m.shader.isSupported} kw=[{string.Join(",", m.shaderKeywords)}]\n");
      foreach (var n in m.GetTexturePropertyNames()) { var tx = m.GetTexture(n); if (tx != null) { var t2 = tx as Texture2D; sb.Append($"   {n}={tx.name} {tx.width}x{tx.height} fmt={(t2? t2.format.ToString():"?")} mips={(t2? t2.mipmapCount:0)} streaming={(t2? t2.streamingMipmaps:false)} carregado={(t2? t2.loadedMipmapLevel:-1)}\n"); } }
      foreach (var n in new[]{"metallicFactor","roughnessFactor","_Metallic","_Smoothness","_GlossMapScale","_WorkflowMode","_SmoothnessTextureChannel","_EnvironmentReflections","_SpecularHighlights"}) if (m.HasProperty(n)) sb.Append($"   {n}={m.GetFloat(n)}");
      foreach (var n in new[]{"_BaseColor","baseColorFactor"}) if (m.HasProperty(n)) sb.Append($"   {n}={m.GetColor(n)}");
      sb.Append("\n");
    }
    return sb.ToString();
  }
}
