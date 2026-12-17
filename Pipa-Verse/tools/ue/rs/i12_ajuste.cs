// Item 12 (11/11/2026), 2ª passada FORA do Play: no teste do Play a Reelo Wear e a Barbearia ainda barravam o jogador na porta.
//  a) MeshCollider da fachada que ainda usa a malha COM as folhas (a troca só valia quando o colisor tinha a mesma malha do
//     MeshFilter): passa a usar a malha sem folhas do MeshFilter (i12_*_sem_folhas);
//  b) colisor de cada folha aberta só no vidro+perfil (sem o puxador, que fica para o vão): na Barbearia o vão entre os colisores
//     era 0,62 m e o jogador (cápsula 0,64 m) não passava; agora ~0,77 m.
// Modo em tools/ue/i12_modo.txt: "simular" ou "aplicar". Salva a cena só se ela não tinha mudança de outro.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: em Play";
    var cena = EditorSceneManager.GetActiveScene(); if (cena.isDirty) return "ABORTADO: cena suja";
    bool aplicar = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/i12_modo.txt").Trim() == "aplicar";
    var sb = new StringBuilder();
    foreach (var raizNome in new[] { "PF_Shop_ReeloPipas", "PF_Shop_ReeloWear", "PF_Shop_BarbeariaDaQuebrada" }) {
      var raiz = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t => t.gameObject.scene == cena && t.name == raizNome);
      if (raiz == null) { sb.AppendLine(raizNome + ": não achada"); continue; }
      foreach (var mc in raiz.GetComponentsInChildren<MeshCollider>(true)) {
        var mf = mc.GetComponent<MeshFilter>();
        sb.AppendLine($"{raizNome}/{mc.name}: colisor={(mc.sharedMesh ? mc.sharedMesh.name : "-")} filtro={(mf && mf.sharedMesh ? mf.sharedMesh.name : "-")}");
        if (mf && mf.sharedMesh && mf.sharedMesh.name.EndsWith("_sem_folhas") && mc.sharedMesh != mf.sharedMesh) {
          sb.AppendLine("   -> colisor passa para " + mf.sharedMesh.name);
          if (aplicar) { Undo.RecordObject(mc, "i12"); mc.sharedMesh = mf.sharedMesh; EditorUtility.SetDirty(mc); }
        }
      }
      foreach (var k in new[] { 0, 1 }) {
        var f = raiz.Find($"Porta_Folha_{k}_aberta"); if (f == null) continue;
        var bc = f.GetComponent<BoxCollider>();
        var c = bc.center; var s = bc.size;
        float z0 = -0.025f, z1 = 0.025f;   // vidro e perfil (±0,02 do eixo da folha); o puxador fica de fora
        sb.AppendLine($"   folha{k}: caixa z {c.z - s.z / 2:F3}..{c.z + s.z / 2:F3} -> {z0}..{z1}");
        if (aplicar) { Undo.RecordObject(bc, "i12"); bc.center = new Vector3(c.x, c.y, (z0 + z1) / 2f); bc.size = new Vector3(s.x, s.y, z1 - z0); EditorUtility.SetDirty(bc); }
      }
    }
    if (aplicar) { EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); sb.AppendLine("cena salva"); }
    return sb.ToString();
  }
}
