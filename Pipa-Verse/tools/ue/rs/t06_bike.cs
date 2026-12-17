// 06/12 teste item 6 (sem gravar): monta na bike mais perto e mede a mochila × roupa parado e pedalando (log [T06e])
using UnityEngine; using System.Linq; using System.Collections; using System.Collections.Generic; using PipaVerse;
public static class Script {
  static string Medir() { var bag = Jogador.Atual.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("roupa_genies_mochila"));
    return bag == null ? "sem mochila" : PipaVerse.Demo.MochilaSobreRoupa.Medir(bag.gameObject, bag.parent); }
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var jog = Jogador.Atual; var ped = jog.GetComponent<Pedalar>(); Bicicleta b = null; float melhor = float.MaxValue;
    foreach (var x in Bicicleta.Todos) { if (x == null || x.Montada) continue; float d = Vector3.Distance(x.transform.position, jog.Posicao); if (d < melhor) { melhor = d; b = x; } }
    if (b == null || ped == null) return "sem bike";
    jog.StartCoroutine(Seq(jog, ped, b)); return $"bike a {melhor:0} m; parado: " + Medir();
  }
  static IEnumerator Seq(Jogador jog, Pedalar ped, Bicicleta b) {
    jog.Teleportar(b.transform.position - b.transform.right * 1.0f + Vector3.up * 0.3f); yield return new WaitForSeconds(1f);
    bool ok = ped.AlternarMontar(true); yield return new WaitForSeconds(2.5f);
    Debug.Log($"[T06e] montou={ok} ativo={ped.Ativo} bike parada: " + Medir());
    Jogo.DirTeste = b.transform.forward; Jogo.CorrerTeste = true;
    for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(0.7f); Debug.Log($"[T06e] pedalando {i}: " + Medir()); }
    Jogo.DirTeste = null; Jogo.CorrerTeste = false; yield return new WaitForSeconds(1f);
    if (ped.Ativo) ped.AlternarMontar(true); Debug.Log("[T06e] fim");
  }
}
