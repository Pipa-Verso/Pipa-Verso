using UnityEngine; using System.Text;
// T14 v3: teste (só memória, nada salvo): a cápsula do jogador atravessa malha de UMA face por trás? e de face DUPLA?
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var O = new Vector3(5000, 500, 5000);
  foreach (int modo in new[] { 0, 1, 2 }) { // 0 = face para -z (jogador vem de -z: frente), 1 = face para +z (vem por trás), 2 = dupla
    var m = new Mesh(); var v = new[] { new Vector3(-3, 0, 0), new Vector3(3, 0, 0), new Vector3(3, 4, 0), new Vector3(-3, 4, 0) };
    int[] fr = { 0, 2, 1, 0, 3, 2 }; int[] tr = { 0, 1, 2, 0, 2, 3 };
    m.vertices = v; m.triangles = modo == 0 ? tr : modo == 1 ? fr : new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
    var chao = GameObject.CreatePrimitive(PrimitiveType.Cube); chao.hideFlags = HideFlags.HideAndDontSave; chao.transform.position = O + new Vector3(0, -0.5f, 0); chao.transform.localScale = new Vector3(20, 1, 20);
    var w = new GameObject("t14_parede"); w.hideFlags = HideFlags.HideAndDontSave; w.transform.position = O; var mc = w.AddComponent<MeshCollider>(); mc.sharedMesh = m;
    var go = new GameObject("t14_cc"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    go.transform.position = O + new Vector3(0, 0.02f, -2); Physics.SyncTransforms();
    for (int s = 0; s < 40; s++) cc.Move(new Vector3(0, -0.2f, 0.22f));
    bool hb = Physics.queriesHitBackfaces;
    sb.Append($"modo{modo}: z_final={(go.transform.position - O).z:F2} tris_cozidos={mc.sharedMesh.triangles.Length / 3}; ");
    Object.DestroyImmediate(go); Object.DestroyImmediate(w); Object.DestroyImmediate(chao); Physics.SyncTransforms();
  }
  return sb.ToString();
}}
