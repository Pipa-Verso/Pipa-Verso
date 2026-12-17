// Fase 1d do SDK próprio: tipos de corpo (9 presets) e os 27 traços (AvatarFeatureStat -1/+1) viram ajustes de ossos no
// catálogo local. Também mede se mexem em vértices. Avatar de teste em y=-500. Saída em tools/ue/catalogo_corpos.txt
using UnityEngine; using UnityEditor; using System; using System.Linq; using System.Text; using System.Collections.Generic; using Cysharp.Threading.Tasks; using Genies.Sdk; using PipaVerse.AvatarProprio;
public static class Script {
  const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/ue/catalogo_corpos.txt";
  const string Semente = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\"],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
  static StringBuilder sb;
  public static string Run() { if (!Application.isPlaying) return "fora"; sb = new StringBuilder(); Rodar().Forget(); return "iniciado"; }
  static void L(string s) { sb.Append(DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); System.IO.File.WriteAllText(Saida, sb.ToString()); }
  static SkinnedMeshRenderer Smr(ManagedAvatar a) => a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).OrderByDescending(r => r.sharedMesh.vertexCount).First();
  static Dictionary<string, (Vector3 p, Vector3 s)> Ossos(ManagedAvatar a) { var d = new Dictionary<string, (Vector3, Vector3)>(); foreach (var t in a.Root.GetComponentsInChildren<Transform>(true)) d[t.name] = (t.localPosition, t.localScale); return d; }
  static List<AjusteOsso> Dif(Dictionary<string, (Vector3 p, Vector3 s)> r, Dictionary<string, (Vector3 p, Vector3 s)> x, bool escalaFinal) {
    var l = new List<AjusteOsso>();
    foreach (var kv in x) if (r.TryGetValue(kv.Key, out var o)) {
      var dp = kv.Value.p - o.p; var ds = kv.Value.s - o.s;
      if (dp.sqrMagnitude > 1e-10f || ds.sqrMagnitude > 1e-8f) l.Add(new AjusteOsso { osso = kv.Key, posicao = dp, escala = escalaFinal ? kv.Value.s : ds });
    }
    return l;
  }
  static int Verts(Vector3[] a, Vector3[] b) { if (a.Length != b.Length) return -1; int n = 0; for (int i = 0; i < a.Length; i++) if ((a[i] - b[i]).sqrMagnitude > 1e-10f) n++; return n; }
  static async UniTask Esperar(float s) { float t = 0; while (t < s) { await UniTask.Yield(); t += Time.unscaledDeltaTime; } }
  static List<string> Ids(ManagedAvatar a) { try { return Newtonsoft.Json.Linq.JObject.Parse(a.GetDefinition())["equippedAssetIds"].Select(x => (string)x).ToList(); } catch { return new List<string>(); } }

  static async UniTaskVoid Rodar() {
    ManagedAvatar a = null;
    try {
      var cat = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
      a = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = Semente, AvatarName = "TesteCorpos", TargetLods = new[] { AvatarLods.High } });
      a.Root.transform.position = new Vector3(0, -500, 0);
      await Esperar(6);
      var repouso = Ossos(a); var v0 = Smr(a).sharedMesh.vertices; var ids0 = Ids(a);
      L($"repouso: {repouso.Count} transforms, {v0.Length} verts");
      bool soTracos = System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/ue/so_tracos.txt");
      if (!soTracos) cat.corpos.Clear();
      if (!soTracos) foreach (GenderType g in new[] { GenderType.Male, GenderType.Female, GenderType.Androgynous })
        foreach (BodySize s in new[] { BodySize.Skinny, BodySize.Medium, BodySize.Heavy }) {
          await AvatarSdk.SetAvatarBodyTypeAsync(a, g, s); await Esperar(4);
          var o = Ossos(a); var v = Smr(a).sharedMesh.vertices; var ids = Ids(a);
          var p = new PresetCorpo { genero = g.ToString(), tamanho = s.ToString(), basePeca = string.Join(";", ids.Except(ids0)), ossos = Dif(repouso, o, true) };
          cat.corpos.Add(p);
          L($"corpo {g} {s}: {p.ossos.Count} ossos, vértices mudados={Verts(v0, v)}, peças a mais=[{p.basePeca}]");
        }
      // volta ao repouso (feminino médio é o padrão do Genies?) e mede os traços
      await AvatarSdk.SetAvatarBodyTypeAsync(a, GenderType.Female, BodySize.Medium); await Esperar(4);
      var r2 = Ossos(a); var v2 = Smr(a).sharedMesh.vertices;
      cat.atributos.Clear();
      foreach (AvatarFeatureStat st in Enum.GetValues(typeof(AvatarFeatureStat))) {
        var at = new AtributoCorpo { id = st.ToString(), nome = st.ToString() };
        r2 = Ossos(a); v2 = Smr(a).sharedMesh.vertices;   // pose logo antes deste traço (sem resíduo do anterior)
        foreach (var val in new[] { -1f, 1f }) {
          await AvatarSdk.ModifyAvatarFeatureStatsAsync(a, new Dictionary<AvatarFeatureStat, float> { [st] = val }); await Esperar(1.2f);
          var o = Ossos(a); var v = Smr(a).sharedMesh.vertices;
          var d = Dif(r2, o, false); if (val < 0) at.menos = d; else at.mais = d;
          if (val > 0) L($"traço {st}: -1→{at.menos.Count} ossos, +1→{d.Count} ossos, vértices mudados(+1)={Verts(v2, v)}");
        }
        await AvatarSdk.ModifyAvatarFeatureStatsAsync(a, new Dictionary<AvatarFeatureStat, float> { [st] = 0f }); await Esperar(0.6f);
        cat.atributos.Add(at);
      }
      EditorUtility.SetDirty(cat); AssetDatabase.SaveAssets();
      L("FIM");
    } catch (Exception e) { L("ERRO " + e); }
    finally { try { a?.Dispose(); } catch { } }
  }
}
