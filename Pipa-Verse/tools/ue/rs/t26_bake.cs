// T26 (23/11): BakeMesh(false) × localToWorldMatrix está certo? Mede, numa pipa-modelo nova, a distância de cada vértice ao osso de
// maior peso nas duas contas (sem escala e com escala) e a escala do SkinnedMeshRenderer.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var vento = typeof(PipaVerse.Jogo).GetField("vento", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(jogo) as PipaVerse.Vento;
    var k = new PipaVerse.Pipa(vento, Color.white) { owner = "t26_bake", canCutLines = false, canBeCut = false, colideObstaculos = false };
    k.TrocarModeloRef("Plastico_azul_laranja");
    k.Lancar(new Vector3(0f, 50f, 0f));
    var sb = new System.Text.StringBuilder();
    var km = typeof(PipaVerse.Pipa).GetField("kiteMesh", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(k) as Transform;
    km.gameObject.SetActive(true);
    var cf = km.GetComponentInChildren<PipaVerse.CaudaFisica>(true);
    if (cf != null) cf.Avancar(0.0001f, true);
    var vs = new List<Vector3>();
    foreach (var smr in km.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
      var bw = smr.sharedMesh != null && smr.sharedMesh.isReadable ? smr.sharedMesh.boneWeights : null;
      var m = new Mesh();
      float[] mx = new float[3];
      for (int modo = 0; modo < 3; modo++) {
        if (modo == 0) smr.BakeMesh(m, false); else if (modo == 1) smr.BakeMesh(m, true); else smr.BakeMesh(m, false);
        m.GetVertices(vs);
        Matrix4x4 M = modo == 2 ? Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one) : smr.transform.localToWorldMatrix;
        if (modo == 1) M = smr.transform.localToWorldMatrix;
        for (int i = 0; i < vs.Count && bw != null; i += 3) { var v = M.MultiplyPoint3x4(vs[i]); mx[modo] = Mathf.Max(mx[modo], Vector3.Distance(v, smr.bones[bw[i].boneIndex0].position)); }
      }
      Object.Destroy(m);
      sb.Append($"{smr.name}: escala {smr.transform.lossyScale.x:0.000} local {smr.transform.localScale.x:0.000}; máx vértice→osso: Bake(false)×L2W {mx[0]:0.00} m, Bake(true)×L2W {mx[1]:0.00} m, Bake(false)×TRS(sem escala) {mx[2]:0.00} m | ");
    }
    k.Destruir();
    return sb.ToString();
  }
}
