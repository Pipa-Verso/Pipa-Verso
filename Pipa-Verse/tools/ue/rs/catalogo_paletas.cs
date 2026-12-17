// Paletas padrão do Genies (pele, cabelo, barba, sobrancelha, cílios, olhos): aplica cada opção num avatar de teste e lê na
// ficha QUAIS chaves de cor ela muda e com que valor. Saída: tools/ue/catalogo_paletas.json (+ .txt de progresso)
using UnityEngine; using System; using System.Linq; using System.Text; using System.Collections.Generic; using Cysharp.Threading.Tasks; using Genies.Sdk;
using Newtonsoft.Json.Linq;
public static class Script {
  const string Pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/";
  const string Semente = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\"],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
  static StringBuilder sb; static bool SoOlhos = true;   // só refaz a paleta dos olhos (as outras já estão no catálogo)
  public static string Run() { if (!Application.isPlaying) return "fora"; sb = new StringBuilder(); Rodar().Forget(); return "iniciado"; }
  static void L(string s) { sb.Append(DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); System.IO.File.WriteAllText(Pasta + "catalogo_paletas.txt", sb.ToString()); }
  static Dictionary<string, Color> Cores(ManagedAvatar a) {
    var d = new Dictionary<string, Color>();
    var o = JObject.Parse(a.GetDefinition());
    if (o["colors"] is JObject cs) foreach (var kv in cs) d[kv.Key] = new Color((float)kv.Value["r"], (float)kv.Value["g"], (float)kv.Value["b"], (float?)kv.Value["a"] ?? 1f);
    return d;
  }
  static JArray C(Color c) => new JArray(c.r, c.g, c.b, c.a);
  static async UniTask Esperar(float s) { float t = 0; while (t < s) { await UniTask.Yield(); t += Time.unscaledDeltaTime; } }
  static async UniTaskVoid Rodar() {
    ManagedAvatar a = null; var saida = new JArray();
    try {
      a = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = Semente, AvatarName = "TestePaletas", TargetLods = new[] { AvatarLods.Low } });
      a.Root.transform.position = new Vector3(6, -500, 0);
      await Esperar(5);
      var cab = await AvatarSdk.GetDefaultHairAssets(HairType.Hair); if (cab?.Count > 0) await AvatarSdk.EquipHairAsync(a, cab[0]);
      var bar = await AvatarSdk.GetDefaultHairAssets(HairType.FacialHair); if (bar?.Count > 0) await AvatarSdk.EquipHairAsync(a, bar[0]);
      await Esperar(4);
      foreach (var tipo in SoOlhos ? new[] { ColorType.Eyes } : new[] { ColorType.Skin, ColorType.Hair, ColorType.FacialHair, ColorType.Eyebrow, ColorType.Eyelash, ColorType.Eyes }) {
        var lista = await AvatarSdk.GetDefaultColorsAsync(tipo);
        var opcoes = new JArray();
        foreach (var c in lista ?? new List<IAvatarColor>()) {
          var antes = Cores(a);
          await AvatarSdk.SetColorAsync(a, c); await Esperar(0.15f);
          var depois = Cores(a);
          var chaves = new JObject();
          foreach (var kv in depois) if (!antes.TryGetValue(kv.Key, out var v) || v != kv.Value) chaves[kv.Key] = C(kv.Value);
          if (tipo == ColorType.Eyes) {
            // a cor do olho não vai para a ficha: lê nos materiais dos olhos (esquerdo = x < 0, como no extrator)
            await Esperar(0.6f);
            var r = a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(x => x.sharedMesh).OrderByDescending(x => x.sharedMesh.vertexCount).First();
            var m = r.sharedMesh; var vs = m.vertices;
            for (int i = 0; i < m.subMeshCount && i < r.sharedMaterials.Length; i++) {
              var mat = r.sharedMaterials[i]; if (!mat || !mat.shader.name.Contains("MegaEyes")) continue;
              var tri = m.GetTriangles(i); float cx = 0; foreach (var k in tri) cx += vs[k].x; cx /= Mathf.Max(1, tri.Length);
              var lado = cx < 0 ? "left" : "right";
              foreach (var (prop, nome) in new[] { ("_IrisMainColor", "IrisMain"), ("_IrisCenterColor", "IrisCenter"), ("_PupilColor", "Pupil"), ("_RingColor", "Ring"), ("_ScleraColor", "Sclera") })
                if (mat.HasProperty(prop)) chaves[$"unified-{lado}Eye{nome}"] = C(mat.GetColor(prop));
            }
          }
          // aplicar a mesma cor 2x não muda nada: guarda as chaves já conhecidas do tipo com o valor atual
          if (chaves.Count == 0 && opcoes.Count > 0) foreach (var p in ((JObject)opcoes.Last["chaves"]).Properties()) if (depois.TryGetValue(p.Name, out var v2)) chaves[p.Name] = C(v2);
          Color amostra = Color.gray;
          var hex = c switch { SkinColor s => s.Hexes, HairColor s => s.Hexes, EyeColor s => s.Hexes, EyeBrowsColor s => s.Hexes, EyeLashColor s => s.Hexes, FacialHairColor s => s.Hexes, _ => null };
          if (hex != null && hex.Length > 0) amostra = hex[0];
          opcoes.Add(new JObject { ["amostra"] = C(amostra), ["chaves"] = chaves });
        }
        saida.Add(new JObject { ["tipo"] = tipo.ToString(), ["opcoes"] = opcoes });
        L($"{tipo}: {opcoes.Count} opções; chaves da 1ª: {(opcoes.Count > 0 ? string.Join(",", ((JObject)opcoes[0]["chaves"]).Properties().Select(p => p.Name)) : "-")}");
      }
      System.IO.File.WriteAllText(Pasta + (SoOlhos ? "catalogo_paletas_olhos.json" : "catalogo_paletas.json"), saida.ToString());
      L("FIM");
    } catch (Exception e) { L("ERRO " + e); }
    finally { try { a?.Dispose(); } catch { } }
  }
}
