using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
// Em Play (11/10): cópia do Digo novo na frente da câmera tocando cada clipe (fora do controle da missão), com fotos e
// números (quadril, cabeça, mãos, NaN). Também o olhar (alvoOlhar) e o carretel de manivela no corpo (pipa_parado).
// Saída: tools/ue/fotos_digo_novo
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador (no menu?)";
    var orig = GameObject.Find("Moradores/Digo") ?? GameObject.Find("Digo"); if (orig == null) return "sem Digo";
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_digo_novo/"; System.IO.Directory.CreateDirectory(F);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    var sb = new StringBuilder();
    void Salvar() => System.IO.File.WriteAllText(F + "log.txt", sb.ToString());
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + "b_" + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Rot() {
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
        // cópia do Digo, sem o controle da missão
        var c = Object.Instantiate(orig); c.name = "Digo_teste";
        foreach (var b in c.GetComponents<MonoBehaviour>()) if (!(b is PipaVerse.Personagem) && b.GetType().Name != "PesNoChao") Object.Destroy(b);
        var nav = c.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (nav) Object.Destroy(nav);
        yield return null;
        var p = c.GetComponent<PipaVerse.Personagem>(); p.Preparar();
        // na frente do jogador, virado para ele
        var fr = j.transform.forward; fr.y = 0; fr.Normalize();
        var dir_ = Vector3.Cross(Vector3.up, fr).normalized; var pos = j.Posicao + fr * 2.2f + dir_ * 1.3f;
        if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out var h, 8f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) pos = h.point;
        c.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-fr));
        var t = rig.GetType();
        void Cam(float dist, float pitch, float yawExtra) { var al = pos - j.Posicao; al.y = 0; al.Normalize(); t.GetField("yaw").SetValue(rig, Mathf.Atan2(al.x, -al.z) + yawExtra * Mathf.Deg2Rad); t.GetField("pitch").SetValue(rig, pitch); t.GetField("distancia")?.SetValue(rig, dist); }
        var novo = c.transform.Find("digo_novo"); Transform O(string n) => PipaVerse.Tri.Achar(novo, n);
        var quad = O("Hips"); var cab = O("Head"); var me = O("LeftHand"); var md = O("RightHand");
        string Med() => $"quadril {quad.position.y - pos.y:F3} m, cabeça {cab.position.y - pos.y:F3} m, mãos E {me.position.y - pos.y:F2} D {md.position.y - pos.y:F2}" + (float.IsNaN(quad.position.x) ? " NaN!" : "");
        string[] clipes = { "frustrado", "pipa_parado", "puxar_linha" };
        float[] espera = { 1.6f, 0.8f, 0.3f };
        for (int i = 0; i < clipes.Length; i++) {
            string n = clipes[i];
            if (n == "pipa_parado") {
                var piv = new GameObject("piv_teste").transform;
                var cn = c.AddComponent<PipaVerse.CarretelNaMao>(); cn.Configurar(c.transform, piv, 0.15f); cn.ManivelaFixaNoCorpo(PipaVerse.Demo.DigoNaBike.CARRETEL_DIGO);
            }
            p.Tocar(n, 0f);
            for (float k = 0; k < espera[i]; k += Time.deltaTime) { Cam(2.0f, 0.08f, 0f); yield return null; }
            var man = GameObject.Find("carretel_manivela"); var lh = O("LeftHand");
            sb.AppendLine($"{n}: {Med()}" + (man != null && n != "frustrado" ? $" | carretel × mão esq {Vector3.Distance(man.transform.position, lh.position):F3} m" : "")); yield return Foto($"{i:00}_{n}_frente");
            for (float k = 0; k < 0.25f; k += Time.deltaTime) { Cam(2.0f, 0.08f, 70f); yield return null; }
            yield return Foto($"{i:00}_{n}_lado"); Salvar();
        }
        // olhar: alvo à direita e acima (como o jogador perto)
        p.Tocar("idle_peso", 0f); p.alvoOlhar = c.transform.position + c.transform.right * 2f + Vector3.up * 1.6f + c.transform.forward * 2f;
        var r0 = cab.rotation;
        for (float k = 0; k < 1.2f; k += Time.deltaTime) { Cam(2.0f, 0.08f, 0f); yield return null; }
        sb.AppendLine($"olhar: cabeça girou {Quaternion.Angle(r0, cab.rotation):F0}° para o alvo"); yield return Foto("20_olhar");
        Salvar();
        Object.Destroy(c);
        sb.AppendLine("FIM"); Salvar();
    }
    j.StartCoroutine(Rot()); return "teste do Digo novo iniciado";
} }
