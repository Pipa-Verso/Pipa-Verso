// 24/11 21:40 (P01 V2): confere, no Play, se a pista de skate veio da cena de setor (Perto_13_1 e vizinhas) com malha e colisores.
// Só lê. Devolve: cena de cada peça da Pista_skate, se tem MeshFilter com malha e quantos colisores ativos.
using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
  var sb = new StringBuilder(); int pecas = 0, semCol = 0;
  foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) {
    if (t.name != "Pista_skate" || !t.gameObject.scene.IsValid() || !t.gameObject.activeInHierarchy) continue;
    sb.Append("[" + t.gameObject.scene.name + "] ");
    foreach (Transform c in t) { pecas++; var mf = c.GetComponent<MeshFilter>(); int nc = 0; foreach (var col in c.GetComponentsInChildren<Collider>()) if (col.enabled) nc++; if (nc == 0) semCol++;
      sb.Append(c.name + (mf && mf.sharedMesh ? "" : "(SEM MALHA)") + ":" + nc + "c "); }
  }
  return $"pecas={pecas} semColisor={semCol} | {sb}";
} }
