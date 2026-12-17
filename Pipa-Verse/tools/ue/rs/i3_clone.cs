// 11/11/2026 (agente item 3): cópia do Digo (Personagem + PesNoChao + DigoNovoVisual, sem o controle da missão) num lugar aberto
// perto do jogador, como o digo2_play_teste de 30/10; fotos pela câmera do jogo em retrato (sem câmera extra): corpo de frente e de
// lado, zoom das mãos e dos pés, parado (idle_peso) e falando (mãos abertas, como no print). Medidas em <prefixo>medidas.txt.
using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
public static class Script {
    public static string Pasta = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/digo-maos-2026-11-11/";
    public static string Prefixo = "final_";
    public static bool Manter = false;
    public static float Dobra = float.NaN, Abertura = 0f, PolDobra = 0f, PolAbertura = 0f;
    public static string Run() {
        if (!Application.isPlaying) return "fora do Play";
        Application.runInBackground = true;
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem jogo";
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
        var orig = Object.FindFirstObjectByType<PipaVerse.Avatares.DigoNovoVisual>()?.gameObject; if (orig == null) return "sem Digo";
        System.IO.Directory.CreateDirectory(Pasta);
        const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", B).GetValue(jogo);
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
        var sb = new StringBuilder();
        IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(Pasta + Prefixo + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
        void Salvar() => System.IO.File.WriteAllText(Pasta + Prefixo + "medidas.txt", sb.ToString());
        IEnumerator Rot() {
            var c = Object.Instantiate(orig); c.name = "Digo_teste_i3";
            var vel = c.transform.Find("Digo_visual_novo"); if (vel) Object.DestroyImmediate(vel.gameObject);
            foreach (var b in c.GetComponents<MonoBehaviour>()) if (!(b is PipaVerse.Personagem) && b.GetType().Name != "PesNoChao") Object.DestroyImmediate(b);
            var nav = c.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (nav) Object.Destroy(nav);
            // a cópia herda o Animator do motor desligado pelo LodPersonagens (o original está longe): liga, senão a cópia fica estátua
            foreach (var a in c.GetComponentsInChildren<Animator>(true)) a.enabled = true;
            yield return null;
            var p = c.GetComponent<PipaVerse.Personagem>(); p.Preparar();
            var fr = j.transform.forward; fr.y = 0; fr.Normalize();
            var pos = j.Posicao + fr * 4.5f;
            if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out var h, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) pos = h.point;
            c.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-fr));
            var nv = c.AddComponent<PipaVerse.Avatares.DigoNovoVisual>();
            if (!float.IsNaN(Dobra)) { nv.dedosDobra = Dobra; nv.dedosAbertura = Abertura; nv.polegarDobra = PolDobra; nv.polegarAbertura = PolAbertura; }
            sb.AppendLine($"dedos: dobra {nv.dedosDobra} abertura {nv.dedosAbertura} polegar {nv.polegarDobra}/{nv.polegarAbertura}");
            for (int k = 0; k < 30 && nv.Visual == null; k++) yield return null;
            if (nv.Visual == null) { sb.AppendLine("ERRO: visual novo não montou na cópia"); Salvar(); Object.Destroy(c); yield break; }
            var roupa = nv.Visual.GetComponent<PipaVerse.Avatares.DigoRoupaDoDia>(); if (roupa) { roupa.fixo = 0; roupa.enabled = false; roupa.enabled = true; }
            var an = nv.Visual.GetComponent<Animator>();
            Transform O(HumanBodyBones b) => an.GetBoneTransform(b);
            float Hz(Vector3 d) { d.y = 0; return d.magnitude; }
            float Fr(Vector3 a, Vector3 b) { var v = b - a; var dir = c.transform.right; return Mathf.Atan2(Vector3.Dot(v, dir), -Vector3.Dot(v, Vector3.up)) * Mathf.Rad2Deg; }
            string Contato() {
                SkinnedMeshRenderer corpo = null, berm = null;
                foreach (var r in nv.Visual.GetComponentsInChildren<SkinnedMeshRenderer>(false)) { if (!r.enabled) continue; if (r.name.StartsWith("Digo_corpo")) corpo = r; else if (r.name.StartsWith("Bermuda")) berm = r; }
                if (corpo == null || berm == null) return "contato: sem malha";
                Mesh mc = new Mesh(), mb = new Mesh(); corpo.BakeMesh(mc, true); berm.BakeMesh(mb, true);
                var vc = mc.vertices; var vb = mb.vertices; var nb = mb.normals; var w = corpo.sharedMesh.boneWeights; var bs = corpo.bones;
                var Lc = corpo.transform.localToWorldMatrix; var Lb = berm.transform.localToWorldMatrix;
                var wb = new Vector3[vb.Length]; for (int i = 0; i < vb.Length; i++) wb[i] = Lb.MultiplyPoint3x4(vb[i]);
                float min = 9f, prof = 0f; int dentro = 0, n = 0; string quem = "";
                for (int i = 0; i < vc.Length; i++) {
                    var b = bs[w[i].boneIndex0]; if (b == null) continue; var nm = b.name;
                    if (!(nm.Contains("Index") || nm.Contains("Middle") || nm.Contains("Ring") || nm.Contains("Pinky") || nm.Contains("Thumb"))) continue;
                    n++; var pw = Lc.MultiplyPoint3x4(vc[i]); float best = 9f; int bi = -1;
                    for (int k = 0; k < wb.Length; k++) { float d = (wb[k] - pw).sqrMagnitude; if (d < best) { best = d; bi = k; } }
                    best = Mathf.Sqrt(best); if (best < min) { min = best; quem = nm + " y=" + (pw.y - pos.y).ToString("F2") + " bermY=" + (wb[bi].y - pos.y).ToString("F2"); }
                    if (bi >= 0 && best < 0.02f) { float dd = Vector3.Dot(pw - wb[bi], Lb.MultiplyVector(nb[bi]).normalized); if (dd < 0f) { dentro++; if (-dd > prof) prof = -dd; } }
                }
                Object.Destroy(mc); Object.Destroy(mb);
                return $"contato dedos×bermuda: {n} vért. de dedo, menor distância {min * 1000f:F0} mm, vért. por dentro {dentro}, profundidade máx {prof * 1000f:F0} mm ({quem})";
            }
            string Med() {
                var fl = O(HumanBodyBones.LeftFoot).position; var fr2 = O(HumanBodyBones.RightFoot).position;
                var tl = O(HumanBodyBones.LeftToes).position; var tr = O(HumanBodyBones.RightToes).position;
                var ul = O(HumanBodyBones.LeftUpperLeg).position; var ur = O(HumanBodyBones.RightUpperLeg).position;
                return $"clipe={p.Animacao} tornozelos {Hz(fl - fr2):F3} m, pontas {Hz(tl - tr):F3} m, coxas {Hz(ul - ur):F3} m, pés acima do chão E {fl.y - pos.y:F3} D {fr2.y - pos.y:F3}, perna no plano frontal (graus da vertical) E {Fr(ul, fl):F1} D {Fr(ur, fr2):F1}";
            }
            var d0 = c.transform;
            string[] clipes = { "idle_peso", "falar", "andar" }; float[] espera = { 1.5f, 3.4f, 1.0f };
            for (int ci = 0; ci < clipes.Length; ci++) {
                var clip = clipes[ci];
                if (!p.Tem(clip)) { sb.AppendLine(clip + ": ausente"); continue; }
                p.Tocar(clip, 0f);
                for (float k = 0; k < espera[ci]; k += Time.deltaTime) { rig.retrato = (pos + Vector3.up * 0.85f, d0.forward, 2.6f); if (hud) hud.EsconderInicio = true; yield return null; }
                (string n, System.Func<Vector3> alvo, System.Func<Vector3> frente, float dist)[] tomadas = {
                    ("corpo_frente", () => pos + Vector3.up * 0.85f, () => d0.forward, 2.6f),
                    ("maos_frente", () => (O(HumanBodyBones.LeftHand).position + O(HumanBodyBones.RightHand).position) * 0.5f, () => d0.forward, 1.1f),
                    ("pes_frente", () => (O(HumanBodyBones.LeftFoot).position + O(HumanBodyBones.RightFoot).position) * 0.5f, () => d0.forward, 1.0f),
                    ("corpo_lado", () => pos + Vector3.up * 0.85f, () => d0.right, 2.6f),
                    ("mao_esq_lado", () => O(HumanBodyBones.LeftHand).position, () => -d0.right, 0.55f),
                    ("mao_esq_frente", () => O(HumanBodyBones.LeftHand).position, () => d0.forward, 0.55f),
                    ("pes_lado", () => (O(HumanBodyBones.LeftFoot).position + O(HumanBodyBones.RightFoot).position) * 0.5f, () => d0.right, 1.0f),
                };
                foreach (var t in tomadas) {
                    for (float k = 0; k < 0.2f; k += Time.deltaTime) { rig.retrato = (t.alvo(), t.frente(), t.dist); if (hud) hud.EsconderInicio = true; yield return null; }
                    yield return Foto($"{clip}_{t.n}");
                }
                var am = nv.Motor.GetComponentInChildren<Animator>(); var mh = PipaVerse.Tri.Achar(nv.Motor, "RightHand");
                { var esp = nv.Visual.GetComponent<PipaVerse.Avatares.EspelhoHumanoide>(); var fpo = typeof(PipaVerse.Avatares.EspelhoHumanoide).GetField("pose", BindingFlags.Instance | BindingFlags.NonPublic); var hp = (HumanPose)fpo.GetValue(esp);
                  var ms = new StringBuilder(); for (int mi = 0; mi < hp.muscles.Length; mi++) { var nm = HumanTrait.MuscleName[mi]; if (nm.Contains("Right") && (nm.Contains("Hand") || nm.Contains("Index") || nm.Contains("Middle") || nm.Contains("Thumb") || nm.Contains("Ring") || nm.Contains("Little") || nm.Contains("Arm"))) ms.Append($"{nm}={hp.muscles[mi]:F2}; "); }
                  sb.AppendLine($"  músculos {clip}: {ms}"); }
                sb.AppendLine("  " + Contato());
                sb.AppendLine($"{clip}: {Med()} | p.enabled={p.enabled} motorAnim={(am ? am.enabled.ToString() : "-")} maoMotorY={(mh ? (mh.position.y - pos.y).ToString("F3") : "-")} maoVisY={(O(HumanBodyBones.RightHand).position.y - pos.y):F3} espelho={nv.Visual.GetComponent<PipaVerse.Avatares.EspelhoHumanoide>()?.Ativo}"); Salvar();
            }
            rig.retrato = null;
            if (!Manter) Object.Destroy(c);
            sb.AppendLine("FIM"); Salvar();
        }
        jogo.StartCoroutine(Rot());
        return "cópia do Digo: fotos iniciadas";
    }
}
