// A roupa muda de forma no corpo masculino? Veste a camisa de teste na base masculina e compara com a extraída da feminina.
using UnityEngine; using UnityEditor; using System; using System.Linq; using System.Text; using System.Collections.Generic; using Cysharp.Threading.Tasks; using Genies.Sdk; using PipaVerse.AvatarProprio;
public static class Script {
  const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/ue/catalogo_masc.txt";
  const string Masc = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\",\"AvatarBase/recmdZ4c4ENEO817\",\"WardrobeGear/38bf15e57b41d8d9\"],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
  public static string Run() { if (!Application.isPlaying) return "fora"; Rodar().Forget(); return "iniciado"; }
  static async UniTaskVoid Rodar() {
    var sb = new StringBuilder(); ManagedAvatar a = null;
    try {
      a = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = Masc, AvatarName = "TesteMasc", TargetLods = new[] { AvatarLods.High } });
      a.Root.transform.position = new Vector3(0, -500, 0);
      float t = 0; while (t < 10) { await UniTask.Yield(); t += Time.unscaledDeltaTime; }
      var r = a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(x => x.sharedMesh ? x.sharedMesh.vertexCount : 0).First();
      var m = r.sharedMesh; var v = m.vertices;
      var peca = CatalogoAvatar.Instancia.Peca("WardrobeGear/38bf15e57b41d8d9");
      var fem = peca.partes[0].malha.vertices;
      var fset = new HashSet<Vector3Int>(fem.Select(x => new Vector3Int(Mathf.RoundToInt(x.x * 20000), Mathf.RoundToInt(x.y * 20000), Mathf.RoundToInt(x.z * 20000))));
      sb.Append($"masc: {v.Length} verts, {m.subMeshCount} partes; camisa feminina {fem.Length} verts\n");
      for (int i = 0; i < m.subMeshCount; i++) {
        var mat = r.sharedMaterials[i]; var tri = m.GetTriangles(i); var idx = tri.Distinct().ToArray();
        int iguais = idx.Count(k => fset.Contains(new Vector3Int(Mathf.RoundToInt(v[k].x * 20000), Mathf.RoundToInt(v[k].y * 20000), Mathf.RoundToInt(v[k].z * 20000))));
        // menor distância média aos vértices da camisa feminina (amostra)
        float soma = 0; int n = 0; foreach (var k in idx.Where((_, j) => j % 25 == 0)) { float best = 1e9f; foreach (var f in fem) best = Mathf.Min(best, (f - v[k]).sqrMagnitude); soma += Mathf.Sqrt(best); n++; }
        sb.Append($"[{i}] {(mat ? mat.name + " " + mat.shader.name : "-")} verts={idx.Length} iguais_à_feminina={iguais} dist.média={soma / Mathf.Max(1, n) * 100:F2}cm\n");
      }
    } catch (Exception e) { sb.Append("ERRO " + e + "\n"); }
    finally { try { a?.Dispose(); } catch { } sb.Append("FIM\n"); System.IO.File.WriteAllText(Saida, sb.ToString()); }
  }
}
