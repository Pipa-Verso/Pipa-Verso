// 25/11/2026 (P01 V4): conferência do Play antes de medir — só lê. Devolve os itens separados, para a rodada esperar a pista e só
// depois cobrar o resto:  PISTA=ok|ausente|incompleta:<peças sem colisor>  CHAO=<colisor sob o jogador>|nenhum  JOGADOR=sim|nao
// SKATE=sim|nao  PEDALAR=sim|nao  CENA=<cena da pista>  PECAS=<n>
using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  if (!EditorApplication.isPlaying) return "FORA_DO_PLAY";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  string jog = j != null ? "sim" : "nao", sk = j != null && j.GetComponent<PipaVerse.Skate>() != null ? "sim" : "nao", pd = j != null && j.GetComponent<PipaVerse.Pedalar>() != null ? "sim" : "nao";
  int pecas = 0, semCol = 0; string cena = "-"; var faltam = new StringBuilder();
  foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) {
    if (t.name != "Pista_skate" || !t.gameObject.scene.IsValid() || !t.gameObject.activeInHierarchy) continue;
    cena = t.gameObject.scene.name;
    foreach (Transform c in t) { pecas++; int nc = 0; foreach (var col in c.GetComponentsInChildren<Collider>()) if (col.enabled) nc++; if (nc == 0) { semCol++; faltam.Append(c.name + ","); } }
  }
  string pista = pecas == 0 ? "ausente" : semCol > 0 ? "incompleta:" + faltam : pecas < 10 ? "incompleta:so" + pecas + "pecas" : "ok";
  string chao = "nenhum";
  if (j != null) {
    float melhor = float.MaxValue;
    foreach (var h in Physics.RaycastAll(j.transform.position + Vector3.up * 1.5f, Vector3.down, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
      if (h.collider.GetComponentInParent<PipaVerse.Jogador>() == null && h.distance < melhor) { melhor = h.distance; chao = h.collider.name; }
  }
  // 25/11 ~13:00: quem congela o jogador (o save está no Cap. 1: diálogo "O cachorro pegou o mandado", missão "Alcance o cachorro")
  string cong = j != null && j.congelado ? "sim" : "nao";
  var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); string dl = dlg != null && dlg.Ativo ? "sim" : "nao";
  string porque = $"dialogo={dl},emCena={PipaVerse.Historia.MotorHistoria.EmCena},emMissao={PipaVerse.Historia.MotorHistoria.EmMissao}";
  var tc = Object.FindFirstObjectByType<PipaVerse.Demo.TelaCarregando>(); string carga = tc != null && tc.Aberta ? "aberta" : "fechada";   // 25/11: a foto da funbox rolando saiu com a tela de carregamento
  return $"PISTA={pista} CHAO={chao} JOGADOR={jog} SKATE={sk} PEDALAR={pd} CONGELADO={cong} POR={porque} CARGA={carga} CENA={cena} PECAS={pecas}";
} }
