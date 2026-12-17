using UnityEngine; using System.Collections;
// Em Play (08/10): fotos da UI nova no visual Pipaverso (HUD, ajuda, aviso, diálogo, bag, loja, mapa). Saída: tools/ue/fotos_ui_v3
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_ui_v3/"; System.IO.Directory.CreateDirectory(F);
    IEnumerator Foto(string n) { yield return new WaitForSeconds(0.6f); yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Rot() {
        for (float t = 0; t < 120f; t += 0.5f) {
            bool carregando = false; foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (c.GetType().Name == "TelaCarregando" && c.isActiveAndEnabled && c.GetType().GetProperty("Aberta") is var pa && pa != null && (bool)pa.GetValue(c)) carregando = true;
            if (!carregando) break; yield return new WaitForSeconds(0.5f); }
        yield return new WaitForSeconds(1.5f);
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); hud.EsconderInicio = true;
        var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); var inv = Object.FindFirstObjectByType<PipaVerse.Demo.Inventario>(); var gps = Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>();
        hud.Objetivo("Vá até a Praça do Vento e solte a pipa"); hud.Dica("Siga a rota laranja no minimapa · M abre o mapa"); hud.Prompt("E  entrar na Reelo Pipas");
        yield return Foto("1_hud");
        hud.Prompt(""); hud.AlternarAjuda(); hud.Toast("Cortou!", "bom", 5f);
        yield return Foto("2_ajuda_aviso");
        hud.AlternarAjuda();
        dlg.Falar(null, PipaVerse.Demo.Dialogo.F("Digo", "Aí, chegou na Vila! Aqui todo mundo solta pipa na laje. Bora pegar a sua na Reelo Pipas?"));
        yield return new WaitForSeconds(2.5f); yield return Foto("3_dialogo");
        dlg.Falar(null);
        inv.Abrir(); yield return new WaitForSeconds(1.5f); yield return Foto("4_bag");
        inv.Fechar(); inv.Abrir("pipas"); yield return new WaitForSeconds(1.5f); yield return Foto("5_loja_pipas");
        inv.Fechar(); inv.Abrir("roupas"); yield return new WaitForSeconds(1.5f); yield return Foto("6_loja_roupas");
        inv.Fechar(); inv.modoCena = true; inv.Abrir("barbearia"); yield return new WaitForSeconds(1.5f); yield return Foto("6b_barbearia_cena"); inv.Fechar(); inv.modoCena = false;
        gps.GetType().GetMethod("Abrir").Invoke(gps, new object[] { true }); yield return new WaitForSeconds(1.5f); yield return Foto("7_mapa");
        gps.GetType().GetMethod("Abrir").Invoke(gps, new object[] { false });
        hud.Objetivo(""); hud.Dica(""); hud.EsconderInicio = false;
        System.IO.File.WriteAllText(F + "pronto.txt", "ok");
    }
    if (System.IO.File.Exists(F + "pronto.txt")) System.IO.File.Delete(F + "pronto.txt");
    j.StartCoroutine(Rot()); return "fotos da UI iniciadas";
} }
