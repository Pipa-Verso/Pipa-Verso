// 24/11/2026 (T26 b19) — COLISOR NAS GUARNIÇÕES DE JANELA. As Guarnicao_*_janela são criadas sem colisor (tools/ue/rs/r3_guarn_todas.cs:96)
// e saltam da parede: a pipa só "via" a parede atrás e a fita/laço entrava na guarnição (G107: 114 mm; G35: 29 mm, Play de 24/11).
// Rodar FORA do Play, na nossa vez (com a trava do Unity em nome de T26 ou RODADA):
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19/t26_guarnicoes_colisor.cs" 600           (só conta)
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19/t26_guarnicoes_colisor_aplicar.cs" 600   (grava)
// O rs.sh não passa argumento: o modo é a constante MODO (este arquivo = "conferir"; o _aplicar.cs é a cópia com "aplicar").
// "aplicar": em cada cena aberta e em cada cena "Perto_*" do projeto (aberta por cima, UMA de cada vez, e fechada em seguida), põe em
// cada Guarnicao_*_janela sem colisor um MeshCollider com a malha do LOD2 (a moldura de verdade: o vão da janela fica aberto);
// camada = a da parede atrás dela (raio da frente para a parede; senão a do objeto Casa_<casa>_Paredes*; senão fica a que tinha).
// Salva a cena que mudou. Escreve quantas ganharam em b19/t26_guarnicoes_colisor_saida.txt.
// "aplicar caixa" (só registrado, NÃO é o escolhido): BoxCollider com os bounds do LOD0 — cobre também o vão da janela.
// Para o colisor nascer junto em gerações futuras: tools/ue/rs/r3_guarn_todas.cs, logo depois de "lg.RecalculateBounds();" (linha
// do LODGroup, ~:100) — NÃO editado agora.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  /// <summary>O tools/rs.sh NÃO passa argumento ao script (só arquivo e tempo): o modo é esta constante. Este arquivo = "conferir" (só
  /// conta). O t26_guarnicoes_colisor_aplicar.cs é a cópia dele com "aplicar" (MeshCollider com a malha do LOD2: decisão de 24/11, o
  /// vão da janela fica aberto). "aplicar caixa" = BoxCollider (cobre o vão: a pipa apoiaria no ar na frente do vidro) — só registrado.</summary>
  const string MODO = "conferir";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19/t26_guarnicoes_colisor_saida.txt";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";

  /// <summary>Camada da parede atrás da guarnição: 1º colisor (que não é dela) num raio de 0,8 m na frente até 0,8 m atrás.</summary>
  static int CamadaDaParede(Transform t, Bounds mundo, Scene cena, out string como) {
    var o = mundo.center + t.forward * 0.8f;
    foreach (var h in Physics.RaycastAll(o, -t.forward, 1.6f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance)) {
      if (h.collider.transform.IsChildOf(t)) continue;
      como = "raio:" + h.collider.name; return h.collider.gameObject.layer;
    }
    var partes = t.name.Split('_'); string casa = partes.Length > 1 ? partes[1] : "";
    foreach (var raiz in cena.GetRootGameObjects())
      foreach (var c in raiz.GetComponentsInChildren<Collider>(true))
        if (c.name.StartsWith("Casa_" + casa + "_Paredes") || c.name.StartsWith("Casa_" + casa + "_Tijolo")) { como = "nome:" + c.name; return c.gameObject.layer; }
    como = "mantida"; return t.gameObject.layer;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: dentro do Play — rodar fora do Play";
    var args = MODO.Split(' '); bool aplicar = args.Contains("aplicar"), malha = !args.Contains("caixa");
    if (aplicar) {
      string dono = System.IO.File.Exists(TRAVA) ? System.IO.File.ReadAllText(TRAVA) : null;
      if (dono == null || !(dono.Contains("T26") || dono.Contains("RODADA"))) return "RECUSADO: aplicar sem a trava do Unity em nome de T26/RODADA (" + (dono == null ? "sem trava" : dono.Trim()) + "). Nada gravado.";
    }
    var sb = new System.Text.StringBuilder();
    var abertas = new HashSet<string>(); for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.isLoaded && !string.IsNullOrEmpty(s.path)) abertas.Add(s.path); }
    var caminhos = new List<string>(abertas);
    foreach (var g in AssetDatabase.FindAssets("t:Scene Perto_")) { var p = AssetDatabase.GUIDToAssetPath(g); if (System.IO.Path.GetFileName(p).StartsWith("Perto_") && !caminhos.Contains(p)) caminhos.Add(p); }
    int total = 0, ja = 0, ganhou = 0, semMalha = 0, salvas = 0, semParede = 0;
    try {
      foreach (var caminho in caminhos) {
        bool eraAberta = abertas.Contains(caminho);
        var cena = eraAberta ? SceneManager.GetSceneByPath(caminho) : EditorSceneManager.OpenScene(caminho, OpenSceneMode.Additive);
        Physics.SyncTransforms();
        int g0 = ganhou, t0 = total;
        foreach (var raiz in cena.GetRootGameObjects())
          foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
            if (!t.name.StartsWith("Guarnicao_") || !t.name.EndsWith("_janela")) continue;
            total++;
            if (t.GetComponentInChildren<Collider>(true) != null) { ja++; continue; }
            var lod0 = t.Find("LOD0"); var mf = lod0 != null ? lod0.GetComponent<MeshFilter>() : t.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null) { semMalha++; sb.AppendLine("  SEM MALHA LOD0: " + caminho + " / " + t.name); continue; }
            ganhou++;
            if (!aplicar) continue;
            // bounds da malha do LOD0 no espaço da guarnição (8 cantos) e no mundo
            var mb = mf.sharedMesh.bounds; var M = t.worldToLocalMatrix * mf.transform.localToWorldMatrix; var W = mf.transform.localToWorldMatrix;
            var bl = new Bounds(M.MultiplyPoint3x4(mb.center), Vector3.zero); var bw = new Bounds(W.MultiplyPoint3x4(mb.center), Vector3.zero);
            for (int q = 0; q < 8; q++) {
              var c = mb.center + Vector3.Scale(mb.extents, new Vector3((q & 1) == 0 ? -1f : 1f, (q & 2) == 0 ? -1f : 1f, (q & 4) == 0 ? -1f : 1f));
              bl.Encapsulate(M.MultiplyPoint3x4(c)); bw.Encapsulate(W.MultiplyPoint3x4(c));
            }
            int camada = CamadaDaParede(t, bw, cena, out string como); if (como == "mantida") semParede++;
            if (malha) {
              var l2 = t.Find("LOD2"); var mf2 = l2 != null ? l2.GetComponent<MeshFilter>() : null; if (mf2 == null || mf2.sharedMesh == null) mf2 = mf;
              var mc = mf2.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf2.sharedMesh; mf2.gameObject.layer = camada;
            } else {
              var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = bl.center; bc.size = bl.size; t.gameObject.layer = camada;
            }
          }
        if (total > t0) sb.AppendLine($"  {caminho}: guarnições de janela {total - t0}, sem colisor {ganhou - g0}");
        if (aplicar && ganhou > g0) { EditorSceneManager.MarkSceneDirty(cena); if (EditorSceneManager.SaveScene(cena)) salvas++; else sb.AppendLine("  NÃO SALVOU: " + caminho); }
        if (!eraAberta) EditorSceneManager.CloseScene(cena, true);
      }
    } catch (System.Exception ex) { sb.AppendLine("ERRO: " + ex); }
    string res = $"{(aplicar ? "APLICADO" : "SÓ CONTAGEM (nada gravado)")} [{(malha ? "MeshCollider LOD2" : "BoxCollider")}]: cenas vistas {caminhos.Count}; guarnições de janela {total}; já tinham colisor {ja}; {(aplicar ? "GANHARAM colisor" : "ganhariam colisor")} {ganhou}; sem malha LOD0 {semMalha}; camada mantida por não achar a parede {semParede}; cenas salvas {salvas}";
    System.IO.File.WriteAllText(SAIDA, res + System.Environment.NewLine + sb);
    return res;
  }
}
