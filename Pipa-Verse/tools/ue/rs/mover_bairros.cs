// [07/10/2026] Malha viária aprovada: move os bairros para a posição nova da planta (Laje Nova +33 z; Centro +31 x +28 z;
// Praça +35 x −111 z; Parque +42 x −85 z) junto com o que está em coordenadas de mundo e pertence a eles (Rampas da Laje
// Nova, escadas de agarrar da raiz EscadasMao) e DESLIGA (não apaga) as ligações antigas entre bairros (Rua_*, árvores e
// postes delas). Idempotente: grava a marca "MovidoMalha0710" num objeto vazio e não move de novo.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var cidade = GameObject.Find("ReeloCityBairros"); if (!cidade) return "ERRO: sem ReeloCityBairros";
    if (cidade.transform.Find("MovidoMalha0710")) return "já movido antes (marca MovidoMalha0710 existe) — nada feito";
    var B = new (string raiz, float x0, float x1, float z0, float z1, Vector3 d)[] {
        ("Bairro_LajeNova", -180, 160, 175, 406, new Vector3(0, 0, 33)), ("Bairro_Centro", 172, 508, 180, 506, new Vector3(31, 0, 28)),
        ("Bairro_Praca", 547, 925, 23, 279, new Vector3(35, 0, -111)), ("Bairro_Parque", 540, 932, 293, 585, new Vector3(42, 0, -85)) };
    var log = new System.Text.StringBuilder();
    foreach (var b in B) {
        var t = cidade.transform.Find(b.raiz); if (!t) { log.Append($"{b.raiz} NÃO ACHADO; "); continue; }
        Undo.RecordObject(t, "mover"); t.position += b.d; log.Append($"{b.raiz} -> {t.position}; ");
    }
    var rampas = cidade.transform.Find("Rampas_LajeNova"); if (rampas) { rampas.position += new Vector3(0, 0, 33); log.Append("Rampas_LajeNova +33z; "); }
    // escadas de agarrar (malha em coordenadas de mundo, objeto na origem): pelo centro dos renderers
    var esc = GameObject.Find("EscadasMao"); int nEsc = 0;
    if (esc) foreach (Transform e in esc.transform) {
        var rs = e.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
        var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); var c = bb.center;
        foreach (var b in B) if (c.x >= b.x0 && c.x <= b.x1 && c.z >= b.z0 && c.z <= b.z1) { e.position += b.d; nEsc++; break; }
    }
    log.Append($"EscadasMao movidas: {nEsc}; ");
    // ligações antigas entre bairros: desligar
    int nOff = 0;
    foreach (Transform c in cidade.transform)
        if (c.name.StartsWith("Rua_") || c.name.StartsWith("Arvore_Rua_") || c.name.StartsWith("Poste_Rua_")) { c.gameObject.SetActive(false); nOff++; }
    log.Append($"ligações antigas desligadas: {nOff}; ");
    var nav = GameObject.Find("Navegacao_PracaVento"); if (nav) { nav.transform.position += new Vector3(35, 0, -111); log.Append("Navegacao_PracaVento movida; "); }
    var marca = new GameObject("MovidoMalha0710"); marca.transform.SetParent(cidade.transform, false); marca.SetActive(false);
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cidade.scene);
    return log.ToString();
} }
