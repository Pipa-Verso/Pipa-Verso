// 28/10/2026: diagnóstico — a malha com pele da cauda segue os ossos movidos pela CaudaFisica?
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb = new StringBuilder(); var ps = EditorSceneManager.NewPreviewScene();
    try {
      var g = PipaVerse.Pipa.ConstruirMalha(Color.white, modeloRef: "Leao"); EditorSceneManager.MoveGameObjectToScene(g, ps);
      foreach (var smr in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
        sb.AppendLine($"SMR {smr.name} pai={smr.transform.parent.name} bones={smr.bones.Length} root={(smr.rootBone ? smr.rootBone.name : "-")} mesh={smr.sharedMesh.name} v={smr.sharedMesh.vertexCount} bindposes={smr.sharedMesh.bindposes.Length} pesos={smr.sharedMesh.GetAllBoneWeights().Length} ativo={smr.gameObject.activeInHierarchy} enabled={smr.enabled}");
        sb.AppendLine("  ossos: " + string.Join(",", smr.bones.Take(6).Select(b => b ? b.name + "#" + b.GetInstanceID() : "null")));
      }
      var fis = PipaVerse.PipasModelos.Fisica(g);
      var smr0 = g.GetComponentsInChildren<SkinnedMeshRenderer>(true).First();
      var m0 = new Mesh(); smr0.BakeMesh(m0); var v0 = m0.vertices;
      var vento = new PipaVerse.Vento { velocidade = 7f, direcao = 90f };
      for (int i = 0; i < 240; i++) { vento.Update(1f / 60f); fis.vento = vento; fis.Avancar(1f / 60f, true); }
      var m1 = new Mesh(); smr0.BakeMesh(m1); var v1 = m1.vertices;
      float mx = 0; for (int i = 0; i < v0.Length; i++) mx = Mathf.Max(mx, (v1[i] - v0[i]).magnitude);
      sb.AppendLine($"BakeMesh: maior deslocamento de vértice {mx:0.000} (unidades locais)");
      var b0 = smr0.bones[1]; sb.AppendLine($"osso {b0.name} pos {b0.position} | transform com o mesmo nome movido pela física: " +
        string.Join(" ", g.GetComponentsInChildren<Transform>(true).Where(t => t.name == b0.name).Select(t => t.GetInstanceID() + "@" + t.position)));
    } finally { EditorSceneManager.ClosePreviewScene(ps); }
    return sb.ToString();
  }
}
