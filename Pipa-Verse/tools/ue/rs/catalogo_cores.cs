// Engenharia reversa das cores: ficha com uma cor ÚNICA por chave (unified-skin, gear-hairBase...) e busca nos materiais qual
// propriedade de shader recebeu cada uma. Resultado em tools/ue/catalogo_cores.txt
using UnityEngine; using System; using System.Linq; using System.Text; using System.Collections.Generic; using Cysharp.Threading.Tasks; using Genies.Sdk;
public static class Script {
  const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/ue/catalogo_cores.txt";
  static readonly string[] Chaves = { "unified-skin", "unified-freckles", "unified-blushAll", "unified-lipstickAll", "unified-eyeshadowAll", "unified-faceGemsAll",
    "unified-leftEyeIrisCenter", "unified-leftEyeIrisMain", "unified-leftEyePupil", "unified-leftEyeRing", "unified-leftEyeSclera",
    "unified-rightEyeIrisCenter", "unified-rightEyeIrisMain", "unified-rightEyePupil", "unified-rightEyeRing", "unified-rightEyeSclera",
    "gear-hairBase", "gear-hairR", "gear-hairG", "gear-hairB", "gear-eyebrowsBase", "gear-eyebrowsR", "gear-eyebrowsG", "gear-eyebrowsB",
    "gear-eyelashesBase", "gear-eyelashesR", "gear-eyelashesG", "gear-eyelashesB", "gear-facialHairBase", "gear-facialHairR", "gear-facialHairG", "gear-facialHairB" };
  public static string Run() { if (!Application.isPlaying) return "fora"; Rodar().Forget(); return "iniciado"; }
  static Color Unica(int i) => new Color(0.01f + i * 0.029f, 0.5f - i * 0.011f, 0.03f + (i % 7) * 0.13f, 1f);
  static async UniTaskVoid Rodar() {
    var sb = new StringBuilder(); ManagedAvatar a = null;
    try {
      var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
      var cabelo = cat.entradas.FirstOrDefault(e => e.tipo == PipaVerse.AvatarProprio.TipoPeca.Cabelo)?.id;
      var barbas = await AvatarSdk.GetDefaultHairAssets(HairType.FacialHair);
      var cores = string.Join(",", Chaves.Select((k, i) => { var c = Unica(i); var ci = System.Globalization.CultureInfo.InvariantCulture; return $"\"{k}\":{{\"r\":{c.r.ToString("F4", ci)},\"g\":{c.g.ToString("F4", ci)},\"b\":{c.b.ToString("F4", ci)},\"a\":1.0}}"; }));
      var ids = new List<string> { "AvatarBase/recmDqoKYpEG1TQV", "AvatarEyes/recmDYzqDfy87Fwx" }; if (cabelo != null) ids.Add(cabelo);
      var ficha = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[" + string.Join(",", ids.Select(x => "\"" + x + "\"")) + "],\"colors\":{" + cores + "},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
      a = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = ficha, AvatarName = "TesteCores", TargetLods = new[] { AvatarLods.High } });
      a.Root.transform.position = new Vector3(0, -500, 0);
      if (barbas != null && barbas.Count > 0) await AvatarSdk.EquipHairAsync(a, barbas[0]);
      float t = 0; while (t < 12) { await UniTask.Yield(); t += Time.unscaledDeltaTime; }
      // a barba entrou depois: aplica as cores dela de novo
      for (int i = 0; i < Chaves.Length; i++) if (Chaves[i].StartsWith("gear-facialHair")) { }
      var r = a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(x => x.sharedMesh ? x.sharedMesh.vertexCount : 0).First();
      var achadas = new HashSet<int>();
      foreach (var m in r.sharedMaterials) {
        if (!m) continue; var sh = m.shader;
        for (int k = 0; k < sh.GetPropertyCount(); k++) {
          var n = sh.GetPropertyName(k); var tp = sh.GetPropertyType(k);
          if (tp != UnityEngine.Rendering.ShaderPropertyType.Color && tp != UnityEngine.Rendering.ShaderPropertyType.Vector) continue;
          var v = m.GetVector(n);
          for (int i = 0; i < Chaves.Length; i++) {
            var c = Unica(i); Color lin = c.linear;
            bool igual(Color x) => Mathf.Abs(v.x - x.r) < 0.004f && Mathf.Abs(v.y - x.g) < 0.004f && Mathf.Abs(v.z - x.b) < 0.004f;
            if (igual(c) || igual(lin)) { sb.Append($"{Chaves[i]} -> {sh.name.Replace("Shader Graphs/", "")}.{n} {(igual(c) ? "(gamma)" : "(linear)")}\n"); achadas.Add(i); }
          }
        }
      }
      sb.Append("sem par: " + string.Join(", ", Enumerable.Range(0, Chaves.Length).Where(i => !achadas.Contains(i)).Select(i => Chaves[i])) + "\n");
      sb.Append("definição devolvida: " + a.GetDefinition() + "\n");
    } catch (Exception e) { sb.Append("ERRO " + e + "\n"); }
    finally { try { a?.Dispose(); } catch { } sb.Append("FIM\n"); System.IO.File.WriteAllText(Saida, sb.ToString()); }
  }
}
