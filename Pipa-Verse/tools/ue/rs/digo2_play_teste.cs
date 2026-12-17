using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
// 30/10/2026 — Em Play: o Digo da cena está com o visual novo? Depois uma cópia do Digo na frente da câmera (sem o controle da
// missão) com o DigoNovoVisual montado do zero, tocando os clipes dele em cada conjunto, com fotos de frente e de lado e
// medidas (quadril/cabeça do visual novo × motor, piscada, malha antiga escondida). Saída: tools/ue/fotos_digo2
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador (no menu?)";
    var orig = GameObject.Find("Moradores/Digo") ?? GameObject.Find("Digo"); if (orig == null) return "sem Digo";
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_digo2/"; System.IO.Directory.CreateDirectory(F);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    var sb = new StringBuilder();
    var dv = orig.GetComponent<PipaVerse.Avatares.DigoNovoVisual>();
    sb.AppendLine($"Digo da cena: ativo={orig.activeInHierarchy} DigoNovoVisual={(dv != null)} visual={(dv != null && dv.Visual != null)} motor={(dv != null && dv.Motor != null ? dv.Motor.name : "-")}");
    if (dv != null && dv.Motor != null) sb.AppendLine("  malha antiga visível: " + dv.Motor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r => r.enabled));
    void Salvar() => System.IO.File.WriteAllText(F + "log.txt", sb.ToString());
    Salvar();
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Rot() {
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
        var c = Object.Instantiate(orig); c.name = "Digo_teste";
        var vel = c.transform.Find("Digo_visual_novo"); if (vel) Object.DestroyImmediate(vel.gameObject);
        foreach (var b in c.GetComponents<MonoBehaviour>()) if (!(b is PipaVerse.Personagem) && b.GetType().Name != "PesNoChao") Object.DestroyImmediate(b);
        foreach (var r in c.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.enabled = true;
        var nav = c.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (nav) Object.Destroy(nav);
        yield return null;
        var p = c.GetComponent<PipaVerse.Personagem>(); p.Preparar();
        var fr = j.transform.forward; fr.y = 0; fr.Normalize();
        var dir_ = Vector3.Cross(Vector3.up, fr).normalized; var pos = j.Posicao + fr * 2.2f + dir_ * 1.3f;
        if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out var h, 8f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) pos = h.point;
        c.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-fr));
        var nv = c.AddComponent<PipaVerse.Avatares.DigoNovoVisual>();
        for (int k = 0; k < 8; k++) yield return null;
        if (nv.Visual == null) { sb.AppendLine("ERRO: visual novo não montou na cópia"); Salvar(); Object.Destroy(c); yield break; }
        var roupa = nv.Visual.GetComponent<PipaVerse.Avatares.DigoRoupaDoDia>();
        var an = nv.Visual.GetComponent<Animator>();
        var t = rig.GetType();
        void Cam(float dist, float pitch, float yawExtra) { var al = pos - j.Posicao; al.y = 0; al.Normalize(); t.GetField("yaw").SetValue(rig, Mathf.Atan2(al.x, -al.z) + yawExtra * Mathf.Deg2Rad); t.GetField("pitch").SetValue(rig, pitch); t.GetField("distancia")?.SetValue(rig, dist); }
        Transform O(string n) => PipaVerse.Tri.Achar(nv.Motor, n);
        var quadM = O("Hips"); var cabM = O("Head");
        var quadN = an.GetBoneTransform(HumanBodyBones.Hips); var cabN = an.GetBoneTransform(HumanBodyBones.Head);
        var mE = an.GetBoneTransform(HumanBodyBones.LeftHand); var mD = an.GetBoneTransform(HumanBodyBones.RightHand);
        string Med() => $"novo: quadril {quadN.position.y - pos.y:F3} cabeça {cabN.position.y - pos.y:F3} mãos E {mE.position.y - pos.y:F2} D {mD.position.y - pos.y:F2} | antigo: quadril {quadM.position.y - pos.y:F3} cabeça {cabM.position.y - pos.y:F3}" + (float.IsNaN(quadN.position.x) ? " NaN!" : "");
        sb.AppendLine($"roupa do dia hoje = conjunto {roupa.Atual} (Hoje={PipaVerse.Diarias.RegrasDiarias.Hoje()})");
        sb.AppendLine("malha antiga visível na cópia: " + nv.Motor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r => r.enabled));
        // 4 conjuntos parado
        for (int n = 0; n < 4; n++) {
            roupa.fixo = n; roupa.enabled = false; roupa.enabled = true;
            p.Tocar("idle_peso", 0f);
            for (float k = 0; k < 0.6f; k += Time.deltaTime) { Cam(2.4f, 0.08f, 0f); yield return null; }
            yield return Foto($"conj{n}_frente");
            for (float k = 0; k < 0.3f; k += Time.deltaTime) { Cam(2.4f, 0.08f, 70f); yield return null; }
            yield return Foto($"conj{n}_lado");
            sb.AppendLine($"conjunto {n}: {Med()}"); Salvar();
        }
        // clipes do Digo no conjunto do dia 1 (boné) e 2
        string[] clipes = { "andar", "acenar", "falar", "comemorar", "frustrado", "pipa_parado" };
        float[] espera = { 0.5f, 1.2f, 1.0f, 1.0f, 1.6f, 0.8f };
        for (int i = 0; i < clipes.Length; i++) {
            roupa.fixo = i % 4; roupa.enabled = false; roupa.enabled = true;
            string n = clipes[i];
            if (!p.Tem(n)) { sb.AppendLine($"{n}: clipe ausente"); continue; }
            p.Tocar(n, 0f);
            for (float k = 0; k < espera[i]; k += Time.deltaTime) { Cam(2.2f, 0.08f, 0f); yield return null; }
            sb.AppendLine($"{n} (conj {i % 4}): {Med()}"); yield return Foto($"clip{i:00}_{n}_frente");
            for (float k = 0; k < 0.25f; k += Time.deltaTime) { Cam(2.2f, 0.08f, 70f); yield return null; }
            yield return Foto($"clip{i:00}_{n}_lado"); Salvar();
        }
        // piscada (ExpressaoFacial)
        var cab = nv.Visual.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.sharedMesh && r.sharedMesh.GetBlendShapeIndex("EYES_CLOSED_L") >= 0);
        float maxP = 0f;
        if (cab) { int bi = cab.sharedMesh.GetBlendShapeIndex("EYES_CLOSED_L"); for (float k = 0; k < 4f; k += Time.deltaTime) { maxP = Mathf.Max(maxP, cab.GetBlendShapeWeight(bi)); Cam(1.2f, 0.15f, 0f); yield return null; } }
        sb.AppendLine($"piscada: peso máx EYES_CLOSED_L em 4 s = {maxP:F0}");
        yield return Foto("rosto");
        Object.Destroy(c);
        sb.AppendLine("FIM"); Salvar();
    }
    j.StartCoroutine(Rot()); return "teste do Digo novo iniciado";
} }
