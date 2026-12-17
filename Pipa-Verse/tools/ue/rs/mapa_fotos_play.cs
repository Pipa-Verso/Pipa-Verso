using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Linq;
// Em Play (08/10): mapa novo (ícones de todos os lugares, lista, rota pelas ruas). Fotos + medidas em tools/ue/fotos_mapa_rota
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_ui_final/"; System.IO.Directory.CreateDirectory(F);
    var log = new System.Text.StringBuilder();
    IEnumerator Foto(string n) { yield return new WaitForSeconds(0.8f); yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Rot() {
        for (float t = 0; t < 120f; t += 0.5f) {
            bool carregando = false; foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (c.GetType().Name == "TelaCarregando" && c.isActiveAndEnabled && c.GetType().GetProperty("Aberta") is var pa && pa != null && (bool)pa.GetValue(c)) carregando = true;
            if (!carregando) break; yield return new WaitForSeconds(0.5f); }
        yield return new WaitForSeconds(2f);
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); hud.EsconderInicio = true;
        var gps = Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>();
        var pois = (List<PipaVerse.UI.GpsMapa.Poi>)typeof(PipaVerse.UI.GpsMapa).GetField("pois", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
        var cam = (List<Vector2>)typeof(PipaVerse.UI.GpsMapa).GetField("caminho", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
        var ic = (Dictionary<string, Sprite>)typeof(PipaVerse.UI.GpsMapa).GetField("icones", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
        log.AppendLine($"lugares {pois.Count}; sem ícone: {string.Join(",", pois.Where(p => !ic.ContainsKey(p.id)).Select(p => p.id))}; jogador {j.Posicao}");
        var antes = gps.waypoints.ToList(); gps.Limpar();
        gps.Abrir(true); yield return Foto("1_mapa_lugares");
        foreach (var id in new[] { "arena", "parque", "lago", "barbearia" }) {
            var p = pois.First(x => x.id == id);
            var sw = System.Diagnostics.Stopwatch.StartNew(); gps.IrPara(p); yield return null; yield return null; sw.Stop();
            float comp = 0; for (int i = 1; i < cam.Count; i++) comp += Vector2.Distance(cam[i - 1], cam[i]);
            float reta = new Vector2(p.pos.x - j.Posicao.x, p.pos.z - j.Posicao.z).magnitude;
            log.AppendLine($"rota até {p.nome}: {cam.Count} pontos, {comp:F0} m (reta {reta:F0} m), {sw.ElapsedMilliseconds} ms (2 quadros)");
            log.AppendLine("   " + string.Join(" ", cam.Select(q => $"({q.x:F0},{q.y:F0})")));
            yield return Foto("2_rota_" + id);
        }
        gps.Abrir(false); gps.IrPara(pois.First(x => x.id == "arena")); yield return new WaitForSeconds(0.5f);
        yield return Foto("3_minimapa_rota_arena");
        gps.Limpar(); foreach (var w in antes) gps.waypoints.Add(w);
        // criação de personagem sem Genies (reserva), no visual novo
        var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        var cr = jd ? (PipaVerse.Demo.CriacaoPersonagem)typeof(PipaVerse.Jogo).GetField("criacao", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jd) : null;
        if (cr != null) { cr.Mostrar(true, 0); yield return new WaitForSeconds(1.5f); yield return Foto("4_criacao_reserva"); cr.Mostrar(false); }
        hud.EsconderInicio = false;
        System.IO.File.WriteAllText(F + "log.txt", log.ToString()); System.IO.File.WriteAllText(F + "pronto.txt", "ok");
    }
    if (System.IO.File.Exists(F + "pronto.txt")) System.IO.File.Delete(F + "pronto.txt");
    j.StartCoroutine(Rot()); return "fotos do mapa iniciadas";
} }
