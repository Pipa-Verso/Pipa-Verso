// 21/10/2026 — T02 (girar o carretel): SÓ DEPOIS DO "APROVADO" do Eduardo. Rodar fora do Play:
//   bash tools/rs.sh so_play.cs 50   (play=False)   →   cp para tools/ue/rs/ e   bash tools/rs.sh t02_aplicar_carretel_cena.cs 180
// Pré-requisito (passo 3 do LEIA_PASSOS.txt): carretel_v3.glb copiado para Assets/PipaVerse/Cenario/Prologo/ e
// carretel_na_mao_quadros.json + pose_girar_carretel.json em Assets/PipaVerse/Resources/.
// Faz, numa chamada só, terminando em SaveScene:
//  1) troca o carretel do chão do quarto do adulto (Carretel_Aba, Carretel_Linha, Carretel_Riscado — APAGADOS, LEI
//     "substituído = apagado") pelo MESMO modelo da animação (Carretel_v3), no mesmo centro, deitado, girado como no quadro 0
//     da animação para quem fica de frente para a caixa (−Z) — assim o carretel não "pula" quando a mão o pega;
//  2) põe um CapsuleCollider do tamanho do carretel (Ø116 × 90 mm), como o antigo tinha collider;
//  3) confere: aba de cima acima da de baixo (não está de cabeça para baixo), centro a 45 mm do chão, base encostada no chão.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text;
public static class Script {
  [System.Serializable] class Dados { public int quadros; public float[] q; public float car_f, car_r; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: em Play";
    var sb = new StringBuilder();
    const string GLB = "Assets/PipaVerse/Cenario/Prologo/carretel_v3.glb";
    AssetDatabase.ImportAsset(GLB, ImportAssetOptions.ForceUpdate);
    var pref = AssetDatabase.LoadAssetAtPath<GameObject>(GLB);
    if (pref == null) return "ERRO: " + GLB + " não importou";
    var ta = Resources.Load<TextAsset>("carretel_na_mao_quadros");
    if (ta == null) return "ERRO: falta Resources/carretel_na_mao_quadros.json";
    var d = JsonUtility.FromJson<Dados>(ta.text);
    var sala = GameObject.Find("Interiores")?.transform.Find("Interior_prologo_adulto");
    if (sala == null) return "ERRO: sem Interiores/Interior_prologo_adulto";
    if (sala.Find("Carretel_v3") != null) return "já aplicado (Carretel_v3 existe)";
    // centro do carretel antigo (as 3 peças) e chão
    Bounds b = new Bounds(); bool tem = false; var velhos = new System.Collections.Generic.List<GameObject>();
    foreach (var r in sala.GetComponentsInChildren<Renderer>(true))
      if (r.name == "Carretel_Aba" || r.name == "Carretel_Linha" || r.name == "Carretel_Riscado") {
        if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); velhos.Add(r.gameObject); }
    if (!tem) return "ERRO: carretel antigo não achado";
    float chao = b.min.y;
    // quadro 0 da animação: rotação do carretel relativa aos pés (eixos do Unity); os pés olham para −Z (yaw π)
    var rot = Quaternion.Euler(0f, -180f, 0f);
    var q0 = new Quaternion(d.q[3], d.q[4], d.q[5], d.q[6]);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(pref, sala);
    go.name = "Carretel_v3";
    go.transform.SetPositionAndRotation(new Vector3(b.center.x, chao + 0.045f, b.center.z), rot * q0);
    var cap = go.AddComponent<CapsuleCollider>(); cap.direction = 1; cap.radius = 0.058f; cap.height = 0.09f; cap.center = Vector3.zero;
    // conferência
    Transform cima = null, baixo = null;
    foreach (var t in go.GetComponentsInChildren<Transform>(true)) { if (t.name.Contains("aba_cima")) cima = t; if (t.name.Contains("aba_baixo")) baixo = t; }
    var rc = cima != null ? cima.GetComponent<Renderer>() : null; var rb = baixo != null ? baixo.GetComponent<Renderer>() : null;
    if (rc == null || rb == null) { Object.DestroyImmediate(go); return "ERRO: abas não achadas no glb (nada foi gravado)"; }
    float dy = rc.bounds.center.y - rb.bounds.center.y; Bounds bn = rc.bounds; bn.Encapsulate(rb.bounds);
    sb.Append($"aba de cima {dy * 1000f:0.0} mm acima da de baixo (esperado +78); base {(bn.min.y - chao) * 1000f:0.0} mm do chão; ");
    sb.Append($"diâmetro {bn.size.x * 1000f:0}×{bn.size.z * 1000f:0} mm (esperado 116); centro {go.transform.position.ToString("F3")}; ");
    if (dy < 0.07f || Mathf.Abs(bn.min.y - chao) > 0.003f) { Object.DestroyImmediate(go); return "ERRO na orientação, nada gravado: " + sb; }
    int apagados = 0, desligados = 0;
    foreach (var v in velhos) {
      try { Object.DestroyImmediate(v); apagados++; }
      catch (System.Exception) { v.SetActive(false); desligados++; }   // filho de prefab do .glb do quarto: o Unity não deixa apagar
    }
    sb.Append($"carretel antigo: {apagados} apagados, {desligados} desligados (dentro do prefab do quarto); ");
    var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena);
    bool ok = EditorSceneManager.SaveScene(cena);
    return sb.Append("cena salva=" + ok).ToString();
  }
}
