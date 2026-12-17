// 11/11/2026 (mãos novas do Digo, APROVADAS no Blender; cópia do i3_final2): mesmo teste com a malha nova.
// (origem: agente item 3, 2ª rodada): cópia do Digo num lugar aberto (como o i3_clone), com a mão reduzida e o braço afastado.
// Mede, em cada clipe parado, a folga MALHA×MALHA da mão/dedos à bermuda, à camiseta e ao corpo (fora braço/mão) ao longo do clipe
// (amostras a cada 0,2 s), a distorção no punho (bordas e triângulos virados, escala 1 × escalaMao) e o tamanho da mão. Fotos final2_*.
using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
    public static string Pasta = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/digo-maos-blender-2026-11-11/";
    public static string Prefixo = "flex10_";
    public static bool SoMedir = true;
    public static string[] ClipesFoto = { "idle_peso", "falar" };
    public static float Abertura = 10f, Escala = float.NaN;
    public static string[] Clipes = { "pipa_parado", "puxar_linha" };
    public static string Run() {
        if (!Application.isPlaying) return "fora do Play";
        Application.runInBackground = true;
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
        var orig = Object.FindObjectsByType<PipaVerse.Avatares.DigoNovoVisual>(FindObjectsSortMode.None).FirstOrDefault(d => d.name == "Digo")?.gameObject;
        if (jogo == null || j == null || orig == null) return "sem jogo/jogador/Digo";
        System.IO.Directory.CreateDirectory(Pasta);
        const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", B).GetValue(jogo);
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
        var sb = new StringBuilder();
        void Salvar() => System.IO.File.WriteAllText(Pasta + Prefixo + "medidas.txt", sb.ToString());
        IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(Pasta + Prefixo + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
        IEnumerator Rot() {
            var c = Object.Instantiate(orig); c.name = "Digo_teste_m3c";
            var vel = c.transform.Find("Digo_visual_novo"); if (vel) Object.DestroyImmediate(vel.gameObject);
            foreach (var b in c.GetComponents<MonoBehaviour>()) if (!(b is PipaVerse.Personagem) && b.GetType().Name != "PesNoChao") Object.DestroyImmediate(b);
            var nav = c.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (nav) Object.Destroy(nav);
            foreach (var a in c.GetComponentsInChildren<Animator>(true)) a.enabled = true;
            yield return null;
            var p = c.GetComponent<PipaVerse.Personagem>(); p.Preparar();
            var fr = j.transform.forward; fr.y = 0; fr.Normalize();
            var pos = j.Posicao + fr * 4.5f;
            if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out var h, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) pos = h.point;
            c.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-fr));
            var nv = c.AddComponent<PipaVerse.Avatares.DigoNovoVisual>();
            if (!float.IsNaN(Abertura)) nv.aberturaBraco = Abertura; if (!float.IsNaN(Escala)) nv.escalaMao = Escala;
            for (int k = 0; k < 30 && nv.Visual == null; k++) yield return null;
            if (nv.Visual == null) { sb.AppendLine("ERRO: visual não montou"); Salvar(); Object.Destroy(c); yield break; }
            var roupa = nv.Visual.GetComponent<PipaVerse.Avatares.DigoRoupaDoDia>(); if (roupa) { roupa.fixo = 0; roupa.enabled = false; roupa.enabled = true; }
            yield return null; yield return null;
            var an = nv.Visual.GetComponent<Animator>();
            Transform O(HumanBodyBones b) => an.GetBoneTransform(b);
            SkinnedMeshRenderer Rn(string pre) => nv.Visual.GetComponentsInChildren<SkinnedMeshRenderer>(false).FirstOrDefault(r => r.enabled && r.name.StartsWith(pre));
            var corpo = Rn("Digo_corpo"); var berm = Rn("Bermuda"); var cam = Rn("Camiseta");
            sb.AppendLine($"escalaMao {nv.escalaMao} aberturaBraco {nv.aberturaBraco}° larguraPes {nv.larguraPes} | malhas: {corpo?.name} {berm?.name} {cam?.name}");
            var bs = corpo.bones; var w = corpo.sharedMesh.boneWeights; int nvc = w.Length;
            bool EMao(Transform b) => b != null && (b.name.Contains("Hand"));
            bool EBraco(Transform b) => b != null && (b.name.Contains("Hand") || b.name.Contains("Arm") || b.name.Contains("Shoulder"));
            var idxMao = Enumerable.Range(0, nvc).Where(i => EMao(bs[w[i].boneIndex0])).ToArray();
            var idxCorpo = Enumerable.Range(0, nvc).Where(i => !EBraco(bs[w[i].boneIndex0]) && !bs[w[i].boneIndex0].name.Contains("Head") && !bs[w[i].boneIndex0].name.Contains("Neck")).ToArray();
            // ---- distorção do punho: escala 1 × escalaMao no mesmo quadro (a pose não muda entre as duas assadas) ----
            {
                var mE = O(HumanBodyBones.LeftHand).Find("LeftHandBind"); var mD = O(HumanBodyBones.RightHand).Find("RightHandBind");
                var tri = corpo.sharedMesh.triangles; Mesh a1 = new Mesh(), a2 = new Mesh();
                var e0 = mE.localScale; mE.localScale = Vector3.one; mD.localScale = Vector3.one; corpo.BakeMesh(a1, true);
                mE.localScale = e0; mD.localScale = e0; corpo.BakeMesh(a2, true);
                var v1 = a1.vertices; var v2 = a2.vertices; float rmin = 9f, rmax = 0f; int vir = 0, nt = 0;
                float PesoMao(int i) { var q = w[i]; float s = 0; if (EMao(bs[q.boneIndex0])) s += q.weight0; if (EMao(bs[q.boneIndex1])) s += q.weight1; if (EMao(bs[q.boneIndex2])) s += q.weight2; if (EMao(bs[q.boneIndex3])) s += q.weight3; return s; }
                var pm = new float[nvc]; for (int i = 0; i < nvc; i++) pm[i] = PesoMao(i);
                for (int t = 0; t < tri.Length; t += 3) {
                    int a = tri[t], b = tri[t + 1], d = tri[t + 2];
                    bool faixa = (pm[a] > 0.02f && pm[a] < 0.98f) || (pm[b] > 0.02f && pm[b] < 0.98f) || (pm[d] > 0.02f && pm[d] < 0.98f);
                    if (!faixa) continue; nt++;
                    foreach (var (x, y) in new[] { (a, b), (b, d), (d, a) }) { float l1 = (v1[x] - v1[y]).magnitude; if (l1 < 1e-5f) continue; float r = (v2[x] - v2[y]).magnitude / l1; rmin = Mathf.Min(rmin, r); rmax = Mathf.Max(rmax, r); }
                    var n1 = Vector3.Cross(v1[b] - v1[a], v1[d] - v1[a]); var n2 = Vector3.Cross(v2[b] - v2[a], v2[d] - v2[a]); if (Vector3.Dot(n1, n2) <= 0f) vir++;
                }
                Object.Destroy(a1); Object.Destroy(a2);
                sb.AppendLine($"punho (faixa de peso misto mão×antebraço): {nt} triângulos | razão das bordas {rmin:F2}…{rmax:F2} (esperado entre {nv.escalaMao:F2} e 1) | triângulos virados {vir}");
                // tamanho da mão agora: punho → ponta mais longe (dedos relaxados), no mundo
                Mesh a3 = new Mesh(); corpo.BakeMesh(a3, true); var v3 = a3.vertices; var L = corpo.transform.localToWorldMatrix; Object.Destroy(a3);
                var pul = O(HumanBodyBones.LeftHand).position; float mx = idxMao.Where(i => bs[w[i].boneIndex0].name.StartsWith("Left")).Max(i => (L.MultiplyPoint3x4(v3[i]) - pul).magnitude);
                sb.AppendLine($"mão E agora (dedos relaxados): punho→ponta mais longe {mx:F3} m"); Salvar();
                // carretel: fica em mao.Centro + Lateral × (meio carretel) — a folga muda o quanto a borda da mão se move ao longo de Lateral
                var md = PipaVerse.Mao.Medir(nv.Visual, "RightHand");
                sb.AppendLine($"Mao.Medir (carretel) mão D: centro {md.centroLocal.x:F3},{md.centroLocal.y:F3},{md.centroLocal.z:F3} largura {md.largura:F3} m");
                float Borda(float esc) {
                    var bD = O(HumanBodyBones.RightHand).Find("RightHandBind"); var e1 = bD.localScale; bD.localScale = Vector3.one * esc;
                    Mesh m = new Mesh(); corpo.BakeMesh(m, true); var vv = m.vertices; Object.Destroy(m);
                    var cen = md.Centro; var lat = md.Lateral; float bmax = -9f, bmin = 9f;
                    foreach (var i in idxMao) if (bs[w[i].boneIndex0].name.StartsWith("Right")) { float a = Vector3.Dot(L.MultiplyPoint3x4(vv[i]) - cen, lat); bmax = Mathf.Max(bmax, a); bmin = Mathf.Min(bmin, a); }
                    bD.localScale = e1; return bmax; }
                float b1 = Borda(1f), b8 = Borda(nv.escalaMao);
                sb.AppendLine($"carretel: borda da mão no lado do tambor a {b1 * 1000f:F0} mm do centro da pegada (escala 1) e {b8 * 1000f:F0} mm (escala {nv.escalaMao}) → folga até o tambor cresce {(b1 - b8) * 1000f:F0} mm"); Salvar();
            }
            // ---- folga mão × bermuda/camiseta/corpo, malha × malha ----
            Vector3[] Mundo(SkinnedMeshRenderer r, Mesh m) { r.BakeMesh(m, true); var L = r.transform.localToWorldMatrix; var v = m.vertices; for (int i = 0; i < v.Length; i++) v[i] = L.MultiplyPoint3x4(v[i]); return v; }
            Mesh mc = new Mesh(), mb = new Mesh(), mk = new Mesh();
            string Folga(out float folgaMin) {
                var vc = Mundo(corpo, mc); var vb = Mundo(berm, mb); var vk = cam ? Mundo(cam, mk) : new Vector3[0];
                var nb = mb.normals; var nk = cam ? mk.normals : new Vector3[0];
                var alvo = new List<(Vector3 p, Vector3 n, int q)>(vb.Length + vk.Length + idxCorpo.Length);
                var Lb = berm.transform.localToWorldMatrix; var Lk = cam ? cam.transform.localToWorldMatrix : Matrix4x4.identity;
                for (int i = 0; i < vb.Length; i++) alvo.Add((vb[i], Lb.MultiplyVector(nb[i]).normalized, 0));
                for (int i = 0; i < vk.Length; i++) alvo.Add((vk[i], Lk.MultiplyVector(nk[i]).normalized, 1));
                foreach (var i in idxCorpo) alvo.Add((vc[i], Vector3.zero, 2));
                float min = 9f; int dentro = 0; string quem = "";
                string[] nomes = { "bermuda", "camiseta", "corpo" };
                foreach (var i in idxMao) {
                    var pw = vc[i]; float best = 9f; int bi = -1;
                    for (int k = 0; k < alvo.Count; k++) { float d = (alvo[k].p - pw).sqrMagnitude; if (d < best) { best = d; bi = k; } }
                    best = Mathf.Sqrt(best);
                    if (best < min) { min = best; quem = $"{bs[w[i].boneIndex0].name}×{nomes[alvo[bi].q]}"; }
                    if (alvo[bi].q < 2 && best < 0.03f && Vector3.Dot(pw - alvo[bi].p, alvo[bi].n) < 0f) dentro++;
                }
                folgaMin = min;
                return $"folga mín {min * 1000f:F0} mm ({quem}), vért. de mão por dentro {dentro}";
            }
            var d0 = c.transform;
            string[] clipes = Clipes;
            foreach (var clip in clipes) {
                if (!p.Tem(clip)) { sb.AppendLine($"{clip}: ausente"); continue; }
                p.Tocar(clip, 0f);
                for (float k = 0; k < 0.6f; k += Time.deltaTime) yield return null;   // entra no clipe e o peso do ajuste chega a 1
                float pior = 9f; string txtPior = ""; int amostras = 0; float dur = clip == "idle_peso" ? 8f : 6f;
                for (float t = 0; t < dur; t += 0.2f) {
                    for (float k = 0; k < 0.2f; k += Time.deltaTime) yield return null;
                    { var fw = d0.forward; var dir = d0.right; foreach (var (ba, ma) in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftHand), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightHand) }) { var bt = O(ba); var rel = O(ma).position - bt.position; var q = Quaternion.AngleAxis(10f, dir); if (Vector3.Dot(q * rel - rel, fw) < 0f) q = Quaternion.AngleAxis(-10f, dir); bt.rotation = q * bt.rotation; } }
                    var s = Folga(out float f); amostras++; if (f < pior) { pior = f; txtPior = $"t={t:F1}s {s}"; }
                }
                var fl = O(HumanBodyBones.LeftFoot).position; var fr2 = O(HumanBodyBones.RightFoot).position; fl.y = fr2.y = 0;
                sb.AppendLine($"{clip}: {amostras} amostras | pior: {txtPior} | tornozelos {(fl - fr2).magnitude:F3} m"); Salvar();
            }
            Object.Destroy(mc); Object.Destroy(mb); Object.Destroy(mk);
            if (!SoMedir) {
                // fotos limpas: fecha conversa, esconde o Digo da cena (a missão anda com ele perto) e a interface; tudo volta no fim
                var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
                for (int i = 0; i < 40 && dlg != null && dlg.Ativo; i++) { if (dlg.Perguntando) dlg.TesteEscolher(0); else dlg.TesteAvancar(); for (int k = 0; k < 8; k++) yield return null; }
                var escondidos = new List<Renderer>(); foreach (var r in orig.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; escondidos.Add(r); }
                var guis = new List<Behaviour>(); foreach (var gm in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) { if (gm == null || !gm.enabled) continue; var tn = gm.GetType().Name; if (tn == "HudUI" || tn == "Dialogo" || tn == "UIDocument" || gm.GetType().GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) != null) { gm.enabled = false; guis.Add(gm); } }
                var telas = new List<Canvas>(); foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (cv.enabled && cv.isRootCanvas) { cv.enabled = false; telas.Add(cv); }
                foreach (var clip in ClipesFoto) {
                    p.Tocar(clip, 0f);
                    for (float k = 0; k < (clip == "falar" ? 3.4f : 1.5f); k += Time.deltaTime) { rig.retrato = (pos + Vector3.up * 0.85f, d0.forward, 2.6f); if (hud) hud.EsconderInicio = true; yield return null; }
                    (string n, System.Func<Vector3> alvo, System.Func<Vector3> frente, float dist)[] tomadas = {
                        ("corpo_frente", () => pos + Vector3.up * 0.85f, () => d0.forward, 2.6f),
                        ("corpo_lado", () => pos + Vector3.up * 0.85f, () => d0.right, 2.6f),
                        ("maos_frente", () => (O(HumanBodyBones.LeftHand).position + O(HumanBodyBones.RightHand).position) * 0.5f, () => d0.forward, 1.1f),
                        ("mao_esq_coxa_frente", () => O(HumanBodyBones.LeftHand).position, () => d0.forward, 0.9f),
                        ("mao_esq_coxa_lado", () => O(HumanBodyBones.LeftHand).position, () => -d0.right, 0.9f),
                        ("mao_dir_coxa_lado", () => O(HumanBodyBones.RightHand).position, () => d0.right, 0.9f),
                        ("punho_esq", () => O(HumanBodyBones.LeftHand).position, () => -d0.right, 0.5f),
                        ("punho_esq_frente", () => O(HumanBodyBones.LeftHand).position, () => d0.forward, 0.5f),
                        ("pes_frente", () => (O(HumanBodyBones.LeftFoot).position + O(HumanBodyBones.RightFoot).position) * 0.5f, () => d0.forward, 1.0f),
                    };
                    foreach (var t in tomadas) {
                        for (float k = 0; k < 0.2f; k += Time.deltaTime) { rig.retrato = (t.alvo(), t.frente(), t.dist); if (hud) hud.EsconderInicio = true; yield return null; }
                        yield return Foto($"{clip}_{t.n}");
                    }
                }
                rig.retrato = null;
                foreach (var r in escondidos) if (r) r.enabled = true; foreach (var cv in telas) if (cv) cv.enabled = true; foreach (var g in guis) if (g) g.enabled = true;
            }
            Object.Destroy(c);
            sb.AppendLine("FIM"); Salvar();
        }
        jogo.StartCoroutine(Rot());
        return "final3 iniciado";
    }
}
