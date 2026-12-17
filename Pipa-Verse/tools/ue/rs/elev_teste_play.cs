using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
// Em Play (09/10): testa o elevador de uma torre do Centro de ponta a ponta, com fotos e números. Saída: tools/ue/fotos_elevador
public static class Script { public static string Run() {
    string TORRE = "T3";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var el = Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsSortMode.None).FirstOrDefault(e => e.torre == TORRE); if (el == null) return "sem elevador " + TORRE;
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_elevador/"; System.IO.Directory.CreateDirectory(F);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    var sb = new StringBuilder();
    void Salvar() => System.IO.File.WriteAllText(F + "log.txt", sb.ToString());
    IEnumerator Olhar(Vector3 dir, float pitch, float t = 1.2f) {
        dir.y = 0; dir.Normalize();
        for (float k = 0; k < t; k += Time.deltaTime) { rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(dir.x, -dir.z)); rig.GetType().GetField("pitch").SetValue(rig, pitch); yield return null; }
    }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Rot() {
        for (float t = 0; t < 120f; t += 0.5f) {
            bool carregando = false; foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (c.GetType().Name == "TelaCarregando" && c.GetType().GetProperty("Aberta") is var pa && pa != null && (bool)pa.GetValue(c)) carregando = true;
            if (!carregando) break; yield return new WaitForSeconds(0.5f); }
        yield return new WaitForSeconds(1f);
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
        int escCentro = PipaVerse.EscadasMao.Todas.Count(e => e.Pe.x > 220 && e.Pe.x < 540 && e.Pe.z > 200 && e.Pe.z < 540);
        sb.AppendLine($"escadas de agarrar no Centro (jogo): {escCentro}; total {PipaVerse.EscadasMao.Todas.Count()}");
        var dirEntrar = el.terreo.chamar - el.entrada; dirEntrar.y = 0; dirEntrar.Normalize();
        // 1) calçada em frente: a porta de vidro abre sozinha
        j.Teleportar(el.entrada - dirEntrar * 6f + Vector3.up * 0.3f); yield return Olhar(dirEntrar, -0.05f, 1.5f);
        yield return Foto("1_fachada_longe");
        j.Teleportar(el.entrada - dirEntrar * 2.2f + Vector3.up * 0.3f); yield return Olhar(dirEntrar, -0.05f, 1.6f);
        sb.AppendLine($"porta de vidro perto: folha0 giro {Quaternion.Angle(el.vidro[0].rot0, el.vidro[0].folha.rotation):F0}°"); yield return Foto("2_porta_vidro_aberta");
        // 2) recepção: anda até a botoeira e chama
        j.Teleportar(el.terreo.chamar + Vector3.up * 0.3f); yield return Olhar(dirEntrar, -0.05f, 1.2f);
        yield return Foto("3_recepcao_elevador_fechado");
        var chamar = typeof(PipaVerse.Centro.ElevadorTorre).GetMethod("Chamar", BindingFlags.Instance | BindingFlags.NonPublic);
        chamar.Invoke(el, new object[] { el.terreo }); yield return new WaitForSeconds(2.3f);
        sb.AppendLine($"chamou: portas t={el.terreo.t:F2}"); yield return Foto("4_elevador_aberto");
        // 3) entra na cabine e sobe
        j.Teleportar(el.terreo.centro + Vector3.up * 0.3f); yield return new WaitForSeconds(0.6f);
        yield return Olhar(-dirEntrar, -0.05f, 1.0f); yield return Foto("5_dentro_da_cabine");
        sb.AppendLine($"na cabine: interativo da cabine ativo={el.terreo.cabine.ativo}");
        var viajar = typeof(PipaVerse.Centro.ElevadorTorre).GetMethod("Viajar", BindingFlags.Instance | BindingFlags.NonPublic);
        float t0 = Time.time; viajar.Invoke(el, new object[] { el.terreo });
        yield return new WaitForSeconds(1.2f); yield return Foto("6_portas_fechando");
        while (el.topo.t < 1f && Time.time - t0 < 15f) yield return null;
        sb.AppendLine($"viagem: {Time.time - t0:F1} s; jogador em {j.Posicao} (cabine do topo {el.topo.centro}); dist {Vector3.Distance(j.Posicao, el.topo.centro):F2} m");
        yield return Olhar(el.topo.frente, -0.05f, 1.0f); yield return Foto("7_topo_portas_abertas");
        // 4) sai para o telhado
        j.Teleportar(el.topo.centro + el.topo.frente * 3.0f + Vector3.up * 0.3f); yield return new WaitForSeconds(0.8f);
        sb.AppendLine($"no telhado: {j.Posicao} chão sob o pé: {(Physics.Raycast(j.Posicao + Vector3.up, Vector3.down, out var h, 3f) ? h.collider.name + "@" + h.point.y.ToString("F2") : "nada")}");
        yield return Olhar(-el.topo.frente, -0.08f, 1.2f); yield return Foto("8_telhado_casa_maquinas");
        yield return new WaitForSeconds(6f);
        sb.AppendLine($"topo fechou sozinho depois de sair: t={el.topo.t:F2}");
        if (hud) hud.EsconderInicio = false;
        sb.AppendLine("FIM"); Salvar();
    }
    if (System.IO.File.Exists(F + "log.txt")) System.IO.File.Delete(F + "log.txt");
    j.StartCoroutine(Rot()); return "teste do elevador iniciado";
} }
