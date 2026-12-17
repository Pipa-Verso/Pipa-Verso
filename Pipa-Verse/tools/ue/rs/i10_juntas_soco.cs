// 02/12/2026 (lote 02/12, item 10): conferência de JUNTAS da mistura COMPLETA do jogo (AplicarTronco + AfastarPunhosDoRosto), fora do Play,
// numa cena de prévia (não mexe na cena aberta, não grava nada no projeto). Mesmas medidas e limites da Biomecanica
// (tools/animacao/biomecanica.py — Blender é proibido neste lote, então as fórmulas de _bruto/medir/LIMITES foram portadas aqui):
// coluna (quadril→peito), pescoço (peito→cabeça), ombro (braço no referencial do peito), cotovelo (0…145°, desconta o repouso),
// punho (flexão ±80°, desvio ±30°, desconta o repouso) e torção de cada ForeArmTwist e da mão em relação ao anterior (≤ 36°).
// Casos: a pé (pose_kb_jab/direto/gancho/uppercut/guarda, todos os quadros) e no skate (cada pose_skate_* a cada 3 quadros × cada soco
// em todos os quadros × pesos 0,25/0,5/0,75/1). Cada caso é medido com a correção do punho LIGADA (como no jogo) e DESLIGADA (só os clipes aprovados).
// Saída: tools/pedidos_2026-12-02/10_soco_skate/saida_conferir_juntas.txt
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Reflection; using System.Collections.Generic; using System.IO;
using PipaVerse;

public class FonteJuntas : IFontePose, IFontePoseTronco
{
    public string clipe; public float quadro; public string golpe; public float qGolpe; public float pesoGolpe;
    public bool PoseAtiva => true; public string PoseClipe => clipe; public float PosePeso => 1f; public float PoseQuadro => quadro;
    public Vector3 PoseOrigem => Vector3.zero; public Quaternion PoseRot => Quaternion.identity;
    public string PoseClipe2 => null; public float PoseMistura => 0f; public bool PoseZerarLateral => false; public bool PoseTransicao => false;
    public Quaternion PoseGiro => Quaternion.identity; public float PoseQuadro2 => 0f; public Vector3 PoseOrigem2 => Vector3.zero;
    public Quaternion PoseRot2 => Quaternion.identity; public float PoseEscala => 1f;
    public string TroncoClipe => golpe; public float TroncoQuadro => qGolpe; public float TroncoPeso => pesoGolpe;
}

public static class Script
{
    static readonly Dictionary<string, Vector2> LIM = new Dictionary<string, Vector2> {
        { "coluna_flex", new Vector2(-30, 60) }, { "coluna_lat", new Vector2(-30, 30) }, { "coluna_rot", new Vector2(-45, 45) },
        { "pescoco_flex", new Vector2(-90, 50) }, { "pescoco_lat", new Vector2(-40, 40) }, { "pescoco_rot", new Vector2(-70, 70) },
        { "ombro_flex", new Vector2(-55, 180) }, { "ombro_abd", new Vector2(-30, 180) },
        { "cotovelo_flex", new Vector2(0, 145) }, { "punho", new Vector2(-80, 80) }, { "punho_lat", new Vector2(-30, 30) }, { "torcao", new Vector2(-36, 36) } };
    const float FOLGA = 0.5f;

    static Dictionary<string, Transform> T; static Dictionary<string, Quaternion> R0; static Dictionary<string, Vector3> P0;
    static Quaternion Dev(string n) => T[n].rotation * Quaternion.Inverse(R0[n]);
    static float Asin(float x) => Mathf.Asin(Mathf.Clamp(x, -1f, 1f)) * Mathf.Rad2Deg;
    static float Sig(Vector3 a, Vector3 b, Vector3 eixo) { a = Vector3.ProjectOnPlane(a, eixo); b = Vector3.ProjectOnPlane(b, eixo); return Vector3.SignedAngle(a, b, eixo); }
    static float Torcao(Quaternion dPrev, Quaternion dCur, Vector3 eixo)
    {
        var q = dCur * Quaternion.Inverse(dPrev); var v = new Vector3(q.x, q.y, q.z); var p = Vector3.Project(v, eixo.normalized);
        var tw = new Quaternion(p.x, p.y, p.z, q.w); float n = Mathf.Sqrt(tw.x * tw.x + tw.y * tw.y + tw.z * tw.z + tw.w * tw.w);
        if (n < 1e-6f) return 0f; tw = new Quaternion(tw.x / n, tw.y / n, tw.z / n, tw.w / n);
        float ang = 2f * Mathf.Acos(Mathf.Clamp(Mathf.Abs(tw.w), 0f, 1f)) * Mathf.Rad2Deg; return ang;
    }

    // medidas brutas (posições: dicionário pos; quadros de referência: rotações de desvio dev)
    static Dictionary<string, float> Bruto(System.Func<string, Vector3> pos, System.Func<string, Quaternion> dev)
    {
        var m = new Dictionary<string, float>();
        var dh = dev("HipsBind"); var dc = dev("Spine2Bind"); var dk = dev("FaceBind");
        Vector3 fp = dh * Vector3.forward, rp = dh * Vector3.right, upp = dh * Vector3.up;
        Vector3 fc = dc * Vector3.forward, rc = dc * Vector3.right, upc = dc * Vector3.up;
        Vector3 rh = dk * Vector3.right, uph = dk * Vector3.up;
        m["coluna_flex"] = Mathf.Atan2(Vector3.Dot(upc, fp), Vector3.Dot(upc, upp)) * Mathf.Rad2Deg; m["coluna_lat"] = Asin(Vector3.Dot(upc, rp)); m["coluna_rot"] = Sig(rp, rc, upp);
        m["pescoco_flex"] = Mathf.Atan2(Vector3.Dot(uph, fc), Vector3.Dot(uph, upc)) * Mathf.Rad2Deg; m["pescoco_lat"] = Asin(Vector3.Dot(uph, rc)); m["pescoco_rot"] = Sig(rc, rh, upc);
        foreach (var l in new[] { "Left", "Right" })
        {
            var outc = l == "Right" ? rc : -rc;
            Vector3 S = pos(l + "ArmTwist1Bind"), E = pos(l + "ForeArmTwist1Bind"), W = pos(l + "HandBind");
            var a = (E - S).normalized; var fr = (W - E).normalized;
            m[l + "_ombro_flex"] = Mathf.Atan2(Vector3.Dot(a, fc), -Vector3.Dot(a, upc)) * Mathf.Rad2Deg; m[l + "_ombro_abd"] = Asin(Vector3.Dot(a, outc));
            m[l + "_cotovelo_flex"] = Vector3.Angle(a, fr);
            var hd = (pos(l + "HandMiddle1Bind") - W).normalized; float ang = Vector3.Angle(fr, hd);
            var radial = Vector3.ProjectOnPlane(pos(l + "HandIndex1Bind") - pos(l + "HandPinky1Bind"), fr).normalized;
            var palma = Vector3.Cross(fr, radial).normalized;
            var dobra = hd - fr * Vector3.Dot(fr, hd);
            if (dobra.sqrMagnitude > 1e-10f) { dobra.Normalize(); m[l + "_punho"] = ang * Vector3.Dot(dobra, palma); m[l + "_punho_lat"] = ang * Vector3.Dot(dobra, radial) * (l == "Right" ? 1f : -1f); }
            else { m[l + "_punho"] = 0f; m[l + "_punho_lat"] = 0f; }
        }
        return m;
    }

    public static string Run()
    {
        if (EditorApplication.isPlaying) return "EM PLAY: nada feito";
        var sb = new StringBuilder(); var cena = EditorSceneManager.NewPreviewScene();
        bool corrAntes = PoseCalculadaGenies.PUNHO_LONGE_DO_ROSTO;
        try
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/DigoGenies2/Digo_genies2.prefab");
            var av = (GameObject)PrefabUtility.InstantiatePrefab(pf, cena);
            av.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var an in av.GetComponentsInChildren<Animator>(true)) an.enabled = false;
            // repouso (bind pose) de cada osso ...Bind
            T = new Dictionary<string, Transform>(); R0 = new Dictionary<string, Quaternion>(); P0 = new Dictionary<string, Vector3>();
            var w2r = av.transform.worldToLocalMatrix;
            foreach (var smr in av.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = smr.sharedMesh; if (m == null) continue; var bp = m.bindposes; var bs = smr.bones; var R = w2r * smr.transform.localToWorldMatrix;
                for (int i = 0; i < bs.Length && i < bp.Length; i++) if (bs[i] != null && !T.ContainsKey(bs[i].name)) { var M = R * bp[i].inverse; T[bs[i].name] = bs[i]; R0[bs[i].name] = M.rotation; P0[bs[i].name] = M.GetColumn(3); }
            }
            var restM = Bruto(n => P0[n], n => Quaternion.identity);
            var pc = av.AddComponent<PoseCalculadaGenies>(); var f = new FonteJuntas(); pc.Configurar(f, av.transform);
            var late = typeof(PoseCalculadaGenies).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);

            var pior = new Dictionary<string, (float v, string onde)>(); var piorSem = new Dictionary<string, (float v, string onde)>();
            int casos = 0, fora = 0, foraSem = 0, piorouAlemAprovado = 0; var exemplos = new List<string>();
            Dictionary<string, float> Medir()
            {
                var b = Bruto(n => T[n].position, Dev); var m = new Dictionary<string, float>();
                foreach (var kv in b)
                {
                    string baseN = kv.Key.Contains("_") && (kv.Key.StartsWith("Left_") || kv.Key.StartsWith("Right_")) ? kv.Key.Substring(kv.Key.IndexOf('_') + 1) : kv.Key;
                    float v = kv.Value;
                    if (baseN == "punho" || baseN == "punho_lat" || baseN == "coluna_flex" || baseN == "coluna_lat" || baseN == "pescoco_flex" || baseN == "pescoco_lat") v -= restM[kv.Key];
                    else if (baseN == "cotovelo_flex") v = Mathf.Max(0f, v - restM[kv.Key]);
                    m[kv.Key] = v;
                }
                foreach (var l in new[] { "Left", "Right" })
                {
                    var eixo = T[l + "HandBind"].position - T[l + "ForeArmTwist1Bind"].position;
                    string[] cad = { l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind", l + "HandBind" };
                    for (int k = 1; k < cad.Length; k++) m[l + "_torcao" + k] = Torcao(Dev(cad[k - 1]), Dev(cad[k]), eixo);
                }
                return m;
            }
            void Caso(string onde)
            {
                PoseCalculadaGenies.PUNHO_LONGE_DO_ROSTO = false; late.Invoke(pc, null); var sem = Medir();
                PoseCalculadaGenies.PUNHO_LONGE_DO_ROSTO = true; late.Invoke(pc, null); var com = Medir();
                casos++; bool f1 = false, f0 = false;
                foreach (var kv in com)
                {
                    string baseN = kv.Key; int u = baseN.IndexOf('_'); if (baseN.StartsWith("Left_") || baseN.StartsWith("Right_")) baseN = baseN.Substring(u + 1);
                    if (baseN.StartsWith("torcao")) baseN = "torcao";
                    var lim = LIM[baseN]; float v = kv.Value, v0 = sem[kv.Key];
                    if (!pior.ContainsKey(kv.Key) || Mathf.Abs(v) > Mathf.Abs(pior[kv.Key].v)) pior[kv.Key] = (v, onde);
                    if (!piorSem.ContainsKey(kv.Key) || Mathf.Abs(v0) > Mathf.Abs(piorSem[kv.Key].v)) piorSem[kv.Key] = (v0, onde);
                    bool fv = v < lim.x - FOLGA || v > lim.y + FOLGA, fv0 = v0 < lim.x - FOLGA || v0 > lim.y + FOLGA;
                    if (fv) { f1 = true; if (exemplos.Count < 25) exemplos.Add($"{onde} {kv.Key}={v:F1} (limite {lim.x}…{lim.y}; sem a correção {v0:F1})"); }
                    if (fv0) f0 = true;
                    // a correção não pode piorar uma junta que o clipe aprovado deixava dentro
                    if (fv && !fv0) piorouAlemAprovado++;
                }
                if (f1) fora++; if (f0) foraSem++;
            }
            string[] socos = { "pose_kb_jab", "pose_kb_direto", "pose_kb_gancho", "pose_kb_uppercut" };
            // a pé: golpe = pose inteira
            foreach (var g in new[] { "pose_kb_jab", "pose_kb_direto", "pose_kb_gancho", "pose_kb_uppercut", "pose_kb_guarda" })
            {
                int n = PoseCalculadaGenies.Quadros(g);
                for (int q = 0; q < n; q++) { f.clipe = g; f.quadro = q; f.golpe = null; f.pesoGolpe = 0f; Caso($"a pé {g} q{q}"); }
            }
            // no skate: skate = pose de cena, soco só no tronco
            foreach (var s in new[] { "pose_skate_andar", "pose_skate_remar", "pose_skate_remar_entra", "pose_skate_remar_sai", "pose_skate_curva_esq", "pose_skate_curva_dir", "pose_skate_frear" })
            {
                int ns = PoseCalculadaGenies.Quadros(s);
                for (int qs = 0; qs < ns; qs += 3)
                    foreach (var g in socos)
                    {
                        int n = PoseCalculadaGenies.Quadros(g);
                        for (int q = 0; q < n; q++)
                            foreach (var w in new[] { 0.25f, 0.5f, 0.75f, 1f })
                            { f.clipe = s; f.quadro = qs; f.golpe = g; f.qGolpe = q; f.pesoGolpe = w; Caso($"skate {s} q{qs} × {g} q{q} peso {w:0.00}"); }
                    }
            }
            // referência: o skate SOZINHO (sem soco), como já estava no jogo antes deste item
            var soSkate = new Dictionary<string, float>(); int casosSkate = 0, foraSkate = 0;
            foreach (var s in new[] { "pose_skate_andar", "pose_skate_remar", "pose_skate_remar_entra", "pose_skate_remar_sai", "pose_skate_curva_esq", "pose_skate_curva_dir", "pose_skate_frear" })
                for (int qs = 0; qs < PoseCalculadaGenies.Quadros(s); qs += 3)
                {
                    f.clipe = s; f.quadro = qs; f.golpe = null; f.pesoGolpe = 0f; late.Invoke(pc, null); var m = Medir(); casosSkate++; bool fo = false;
                    foreach (var kv in m)
                    {
                        string bn = kv.Key; if (bn.StartsWith("Left_") || bn.StartsWith("Right_")) bn = bn.Substring(bn.IndexOf('_') + 1); if (bn.StartsWith("torcao")) bn = "torcao";
                        if (!soSkate.ContainsKey(kv.Key) || Mathf.Abs(kv.Value) > Mathf.Abs(soSkate[kv.Key])) soSkate[kv.Key] = kv.Value;
                        if (kv.Value < LIM[bn].x - FOLGA || kv.Value > LIM[bn].y + FOLGA) fo = true;
                    }
                    if (fo) foraSkate++;
                }
            sb.AppendLine("código: GiroUmeroECotovelo=" + (typeof(PoseCalculadaGenies).GetMethod("GiroUmeroECotovelo", BindingFlags.NonPublic | BindingFlags.Static) != null) + " LimitarAducaoOmbro=" + (typeof(PoseCalculadaGenies).GetMethod("LimitarAducaoOmbro", BindingFlags.NonPublic | BindingFlags.Instance) != null) + " RepartirTorcao=" + (typeof(PoseCalculadaGenies).GetMethod("RepartirTorcao", BindingFlags.NonPublic | BindingFlags.Instance) != null));
            sb.AppendLine($"casos: {casos} (a pé: 4 socos + guarda, todos os quadros; skate: 7 clipes a cada 3 quadros × 4 socos × todos os quadros × pesos 0,25/0,5/0,75/1)");
            sb.AppendLine($"casos com alguma junta fora do limite: COM a correção do punho (como no jogo) = {fora}; SEM a correção (clipes aprovados) = {foraSem}");
            sb.AppendLine($"juntas que a correção levou para FORA do limite (estavam dentro sem ela): {piorouAlemAprovado}");
            sb.AppendLine("junta | pior COM a correção | onde | pior SEM a correção | limite");
            foreach (var kv in pior)
            {
                string baseN = kv.Key; if (baseN.StartsWith("Left_") || baseN.StartsWith("Right_")) baseN = baseN.Substring(baseN.IndexOf('_') + 1); if (baseN.StartsWith("torcao")) baseN = "torcao";
                sb.AppendLine($"{kv.Key} | {kv.Value.v:F1} | {kv.Value.onde} | {piorSem[kv.Key].v:F1} | {LIM[baseN].x}…{LIM[baseN].y}");
            }
            sb.AppendLine($"REFERÊNCIA skate sozinho (sem soco, como já estava no jogo): {casosSkate} quadros, {foraSkate} com alguma junta fora; pior: " + string.Join(", ", new List<string>(System.Linq.Enumerable.Select(soSkate, kv => $"{kv.Key}={kv.Value:F1}"))));
            if (exemplos.Count > 0) { sb.AppendLine("primeiros casos fora:"); foreach (var e in exemplos) sb.AppendLine("  " + e); }
            sb.AppendLine(fora == 0 ? "APROVADO — mistura completa (AplicarTronco + AfastarPunhosDoRosto) dentro dos limites da Biomecanica em todos os casos." : "REPROVADO");
        }
        catch (System.Exception e) { sb.Append("ERRO ").Append(e.GetType().Name).Append(": ").Append(e.InnerException?.Message ?? e.Message).Append(e.StackTrace); }
        finally { PoseCalculadaGenies.PUNHO_LONGE_DO_ROSTO = corrAntes; EditorSceneManager.ClosePreviewScene(cena); }
        File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/10_soco_skate/saida_conferir_juntas.txt", sb.ToString());
        var linhas = sb.ToString().Split('\n'); return string.Join("\n", linhas, 0, Mathf.Min(4, linhas.Length)) + "\n" + linhas[linhas.Length - 2];
    }
}
