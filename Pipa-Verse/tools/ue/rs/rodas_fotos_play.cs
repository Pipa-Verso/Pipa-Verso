using UnityEngine; using System.Reflection; using System.Collections; using System.Linq; using System.Text;
// 17/10/2026 (lojas_rodas): em Play, conferência das 6 lojas e 3 pistas — fotos do jogo (de fora, de dentro pela porta, pistas)
// e números: marcadores no mapa/GPS, balcões "comprar", porta automática abrindo com o jogador perto. Grava em tools/ue/fotos_rodas.
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_rodas/"; System.IO.Directory.CreateDirectory(F);
    foreach (var f in System.IO.Directory.GetFiles(F)) System.IO.File.Delete(f);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    var pontos = GameObject.Find("Pontos").transform;
    IEnumerator Foto(string nome, Vector3 de, Vector3 olhar, float pitch) {
        float y = de.y + 30f; float chao = -99f; foreach (var h in Physics.RaycastAll(new Vector3(de.x, y, de.z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore)) if (h.point.y < de.y + 2.5f) chao = Mathf.Max(chao, h.point.y);
        j.Teleportar(new Vector3(de.x, (chao > -90f ? chao : de.y) + 0.3f, de.z));
        var f = olhar - de; f.y = 0; f.Normalize(); j.facing = PipaVerse.Tri.YawDe(f); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
        for (float t = 0; t < 1.8f; t += Time.deltaTime) { rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(f.x, -f.z)); rig.GetType().GetField("pitch").SetValue(rig, pitch); yield return null; }
        yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
        yield return new WaitForSeconds(0.2f);
    }
    IEnumerator Rot() {
        var rel = new StringBuilder();
        // entrada feita por rodas_entrar.cs (menu fechado, carregamento escondido, sem mexer no save)
        yield return new WaitForSeconds(3f);
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
        // ---- números: mapa/GPS e balcões
        var gps = Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>();
        var pois = gps ? (System.Collections.IList)typeof(PipaVerse.UI.GpsMapa).GetField("pois", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps) : null;
        int marcados = 0; if (pois != null) foreach (var p in pois) { var id = (string)p.GetType().GetField("id").GetValue(p); if (id.StartsWith("loja_bikes_") || id.StartsWith("loja_skate_") || id.StartsWith("pista_skate_")) { marcados++; rel.AppendLine("mapa: " + id + " = " + p.GetType().GetField("nome").GetValue(p)); } }
        rel.AppendLine($"marcadores no mapa: {marcados}/9");
        var balcoes = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("interativo_comprar_loja_")).Select(t => t.name).ToArray();
        rel.AppendLine($"balcões 'comprar': {balcoes.Length}/6 " + string.Join(", ", balcoes));
        // ---- lojas: de fora, porta, de dentro
        foreach (Transform m in pontos) {
            if (!m.name.StartsWith("loja_")) continue;
            yield return Foto(m.name + "_rua", m.TransformPoint(new Vector3(0f, 0f, 8.5f)), m.TransformPoint(new Vector3(0f, 2.6f, 0f)), -0.10f);
            yield return Foto(m.name + "_porta", m.TransformPoint(new Vector3(0.4f, 0f, 1.2f)), m.TransformPoint(new Vector3(0f, 1.2f, -3f)), -0.04f);
            var porta = Object.FindObjectsByType<PipaVerse.PortaAutomatica>(FindObjectsSortMode.None).OrderBy(p => (p.transform.position - m.position).sqrMagnitude).First();
            rel.AppendLine($"{m.name}: porta aberta {(porta.folhaEsq ? porta.folhaEsq.localPosition.x : 0f):F2} / {(porta.folhaDir ? porta.folhaDir.localPosition.x : 0f):F2} m (jogador na porta)");
            yield return Foto(m.name + "_dentro", m.TransformPoint(new Vector3(0f, 0f, -0.9f)), m.TransformPoint(new Vector3(0f, 1.2f, -3.7f)), -0.06f);
            var pj = j.transform.position; rel.AppendLine($"   dentro: jogador em y {pj.y:F2} (piso da loja {m.position.y:F2})");
        }
        foreach (Transform m in pontos) {
            if (!m.name.StartsWith("pista_")) continue;
            yield return Foto(m.name + "_canto", m.TransformPoint(new Vector3(-18f, 0f, -13f)), m.position, -0.12f);
            yield return Foto(m.name + "_meio", m.TransformPoint(new Vector3(6f, 0f, 3f)), m.TransformPoint(new Vector3(-13f, 0.6f, 0f)), -0.05f);
        }
        System.IO.File.WriteAllText(F + "relatorio.txt", rel.ToString());
        System.IO.File.WriteAllText(F + "pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "conferência iniciada";
} }
