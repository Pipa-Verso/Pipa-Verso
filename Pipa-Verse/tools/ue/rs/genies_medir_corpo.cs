// Engenharia reversa: o que muda na malha/ossos quando o Genies troca o tipo de corpo e quando veste uma peça.
// Avatar de teste escondido em y=-500 (não mexe no jogador). Resultado em tools/ue/genies_medir_corpo.txt
using UnityEngine; using System; using System.Linq; using System.Text; using System.Collections.Generic; using Cysharp.Threading.Tasks; using Genies.Sdk;
public static class Script {
  const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/ue/genies_medir_corpo.txt";
  const string Semente = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\"],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
  static StringBuilder sb;
  public static string Run() { if (!Application.isPlaying) return "fora"; sb = new StringBuilder(); Rodar().Forget(); return "iniciado"; }
  static void Gravar(string s) { sb.Append(s + "\n"); System.IO.File.WriteAllText(Saida, sb.ToString()); }

  class Foto { public Mesh malha; public Vector3[] v; public int[] tri; public Dictionary<string, (Vector3 p, Quaternion r, Vector3 s)> ossos = new Dictionary<string, (Vector3, Quaternion, Vector3)>(); public string[] mats; public Matrix4x4[] bind; }
  static SkinnedMeshRenderer Smr(ManagedAvatar a) => a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
  static Foto Tirar(ManagedAvatar a) {
    var r = Smr(a); var f = new Foto { malha = r.sharedMesh, v = r.sharedMesh.vertices, mats = r.sharedMaterials.Select(m => m ? m.shader.name.Replace("Shader Graphs/", "") : "-").ToArray(), bind = r.sharedMesh.bindposes };
    var tris = new List<int>(); for (int i = 0; i < r.sharedMesh.subMeshCount; i++) tris.Add(r.sharedMesh.GetIndexCount(i) / 3 is var n ? (int)n : 0); f.tri = tris.ToArray();
    foreach (var b in r.bones) if (b) f.ossos[b.name] = (b.localPosition, b.localRotation, b.localScale);
    return f;
  }
  static string Comparar(Foto a, Foto b) {
    var s = new StringBuilder();
    s.Append($"  mesma malha (objeto)={(a.malha == b.malha)} verts {a.v.Length}->{b.v.Length}\n");
    s.Append($"  partes: {string.Join(",", a.mats.Select((m, i) => m + ":" + a.tri[i]))}\n       -> {string.Join(",", b.mats.Select((m, i) => m + ":" + b.tri[i]))}\n");
    if (a.v.Length == b.v.Length) { float max = 0; int mudou = 0; for (int i = 0; i < a.v.Length; i++) { var d = (a.v[i] - b.v[i]).magnitude; if (d > 1e-5f) mudou++; max = Mathf.Max(max, d); } s.Append($"  vértices mudados={mudou} desloc.max={max * 100:F2} cm\n"); }
    int bindMud = 0; if (a.bind.Length == b.bind.Length) for (int i = 0; i < a.bind.Length; i++) if (a.bind[i] != b.bind[i]) bindMud++; s.Append($"  bindposes mudados={bindMud}/{a.bind.Length}\n");
    var difs = new List<string>();
    foreach (var kv in a.ossos) if (b.ossos.TryGetValue(kv.Key, out var o)) {
      var dp = (kv.Value.p - o.p).magnitude; var ds = (kv.Value.s - o.s).magnitude; var dr = Quaternion.Angle(kv.Value.r, o.r);
      if (dp > 1e-4f || ds > 1e-4f) difs.Add($"{kv.Key}: pos {dp * 100:F2}cm escala {kv.Value.s.ToString("F3")}->{o.s.ToString("F3")}");
    }
    s.Append($"  ossos com pos/escala mudada={difs.Count}/{a.ossos.Count}\n"); foreach (var d in difs.Take(25)) s.Append("    " + d + "\n");
    return s.ToString();
  }
  static async UniTask Esperar(float s) { float t = 0; while (t < s) { await UniTask.Yield(); t += Time.unscaledDeltaTime; } }

  static async UniTaskVoid Rodar() {
    ManagedAvatar a = null;
    try {
      Gravar("inicio " + DateTime.Now.ToString("HH:mm:ss") + " logado=" + AvatarSdk.IsLoggedIn);
      a = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = Semente, AvatarName = "TesteMedida", TargetLods = new[] { AvatarLods.High } });
      a.Root.transform.position = new Vector3(0, -500, 0);
      float t = 0; while ((Smr(a) == null || Smr(a).sharedMesh.vertexCount < 50) && t < 60) { await UniTask.Yield(); t += Time.unscaledDeltaTime; }
      await Esperar(2);
      var f0 = Tirar(a); Gravar($"base carregada: verts={f0.v.Length} ossos={f0.ossos.Count} blendshapes={f0.malha.blendShapeCount}");
      Gravar("blendshapes: " + string.Join(",", Enumerable.Range(0, f0.malha.blendShapeCount).Select(i => f0.malha.GetBlendShapeName(i))));
      await AvatarSdk.SetAvatarBodyTypeAsync(a, GenderType.Male, BodySize.Heavy); await Esperar(3);
      var f1 = Tirar(a); Gravar("== corpo masculino PESADO:\n" + Comparar(f0, f1));
      await AvatarSdk.SetAvatarBodyTypeAsync(a, GenderType.Female, BodySize.Medium); await Esperar(3);
      var f2 = Tirar(a); Gravar("== corpo feminino MÉDIO (vs pesado):\n" + Comparar(f1, f2));
      var camisas = await AvatarSdk.GetDefaultWearablesByCategoryAsync(WearablesCategory.Shirt);
      var c = camisas.FirstOrDefault(); Gravar("camisa: " + c?.Name + " " + c?.AssetId);
      await AvatarSdk.EquipWearableAsync(a, c); await Esperar(4);
      var f3 = Tirar(a); Gravar("== vestiu camisa:\n" + Comparar(f2, f3));
      var calcas = await AvatarSdk.GetDefaultWearablesByCategoryAsync(WearablesCategory.Pants);
      await AvatarSdk.EquipWearableAsync(a, calcas.First()); await Esperar(4);
      var f4 = Tirar(a); Gravar("== vestiu calça " + calcas.First().Name + ":\n" + Comparar(f3, f4));
      await AvatarSdk.SetAvatarBodyTypeAsync(a, GenderType.Male, BodySize.Skinny); await Esperar(3);
      var f5 = Tirar(a); Gravar("== vestido, corpo masculino MAGRO:\n" + Comparar(f4, f5));
      Gravar("FIM");
    } catch (Exception e) { Gravar("ERRO " + e); }
    finally { try { a?.Dispose(); } catch { } }
  }
}
