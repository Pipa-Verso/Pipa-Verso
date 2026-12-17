using UnityEngine; using System.Reflection; using System.Collections;
// 19/10/2026: cada submalha do shape do skate do jogador numa cor chapada (0 vermelho, 1 verde, 2 azul; rodas cinza) e fotos de
// 4 lados com a câmera de ícones da vitrine (camada própria, em memória). Saída: tools/ue/fotos_detalhe_lojas/diag_sub_*.png
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
    var vit = (PipaVerse.Demo.VitrinePrevia)G(inv, "vitrine");
    var cam = (Camera)G(vit, "camIcone"); var palco = (Vector3)vit.GetType().GetField("PalcoIcone", F).GetValue(null);
    var orig = GameObject.Find(PipaVerse.Jogo.NOME_SKATE_JOGADOR);
    var g = Object.Instantiate(orig); foreach (var b in g.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(b);
    foreach (var c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
    var lit = Shader.Find("Universal Render Pipeline/Unlit");
    string info = "";
    foreach (var r in g.GetComponentsInChildren<Renderer>(true)) {
      r.gameObject.layer = 13; var t = r.transform; while (t != null) { t.gameObject.layer = 13; t = t.parent; }
      var mats = new Material[r.sharedMaterials.Length];
      for (int i = 0; i < mats.Length; i++) { mats[i] = new Material(lit); mats[i].SetColor("_BaseColor", r.name.StartsWith("Wheels") ? Color.gray : i == 0 ? Color.red : i == 1 ? Color.green : Color.blue); }
      r.sharedMaterials = mats; r.SetPropertyBlock(null);
      if (r.name.StartsWith("Skating_Board")) { var smr = r as SkinnedMeshRenderer; var m = smr ? smr.sharedMesh : null; info = m ? $"{m.name}: {m.subMeshCount} sub, tri {m.GetTriangles(0).Length / 3}/{(m.subMeshCount > 1 ? m.GetTriangles(1).Length / 3 : 0)}/{(m.subMeshCount > 2 ? m.GetTriangles(2).Length / 3 : 0)}" : "não skinned"; }
    }
    foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 13;
    g.transform.SetPositionAndRotation(palco, Quaternion.identity);
    var rs = g.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
    g.transform.position += palco - bb.center;
    string D = "D:/Pipa Verse/Pipa-Verse/tools/ue/diag_skate/"; System.IO.Directory.CreateDirectory(D);
    var rt = new RenderTexture(400, 400, 24); float dist = bb.extents.magnitude * 3.2f;
    foreach (var (nome, dir) in new[] { ("cima", Vector3.up), ("baixo", Vector3.down), ("lado", Vector3.right), ("frente", Vector3.forward) }) {
      cam.transform.position = palco + dir * dist + (dir == Vector3.up || dir == Vector3.down ? Vector3.forward * 0.01f : Vector3.zero);
      cam.transform.LookAt(palco);
      cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
      RenderTexture.active = rt; var tx = new Texture2D(400, 400); tx.ReadPixels(new Rect(0, 0, 400, 400), 0, 0); tx.Apply(); RenderTexture.active = null;
      System.IO.File.WriteAllBytes(D + "diag_sub_" + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
    }
    Object.Destroy(g); rt.Release();
    return info + $" | up do original {orig.transform.up}";
  }
}
