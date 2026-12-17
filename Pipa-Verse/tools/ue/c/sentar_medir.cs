using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using PipaVerse;

// Play, com o jogador sentado: mede a malha do avatar contra a cadeira (vértices que atravessam superfície da cadeira
// no caminho quadril→vértice), a altura do quadril em relação ao assento, e fotografa de lado, frente e trás.
public static class Script
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var dir = Path.GetFullPath("../production/qa/evidence/cena-2026-09-30");
        var j = Object.FindFirstObjectByType<Jogo>();
        var cena = typeof(Jogo).GetField("cenaPonto", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(j) as Transform;
        var jog = Object.FindFirstObjectByType<Jogador>();
        var av = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
        var an = av.AnimatorVisivel;
        sb.AppendLine($"cenaLoja={typeof(Jogo).GetField("cenaLoja", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(j)} poseCena={jog.PoseCenaAtiva} clipe={jog.PoseClipe} anim={jog.personagem.Animacao}");
        if (cena == null) return sb.ToString();
        var sala = cena.parent;
        foreach (Transform c in sala) sb.AppendLine($"  sala/{c.name} pos={c.position:F2} col={(c.GetComponent<Collider>() != null ? c.GetComponent<Collider>().GetType().Name : "-")} rend={(c.GetComponent<Renderer>() != null)}");
        var cadeira = new HashSet<Collider>();
        foreach (Transform c in sala) if (c.name.ToLower().Contains("assento") || c.name.ToLower().Contains("cadeira") || c.name.ToLower().Contains("encosto") || c.name.ToLower().Contains("braco") || c.name.ToLower().Contains("pe_")) foreach (var col in c.GetComponentsInChildren<Collider>()) cadeira.Add(col);
        sb.AppendLine($"colisores da cadeira: {cadeira.Count} ({string.Join(",", cadeira.Select(c => c.name).Take(6))})");
        var hips = an.GetBoneTransform(HumanBodyBones.Hips);
        float assentoY = float.NaN;
        var assento = sala.Find("assento");
        if (assento != null && Physics.Raycast(assento.position + Vector3.up * 1.6f, Vector3.down, out var ha, 2f, Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) assentoY = ha.point.y;
        sb.AppendLine($"quadril y={hips.position.y:F3} assento y={assentoY:F3} dif={(hips.position.y - assentoY) * 100:F1}cm");
        // malha: vértices cujo caminho a partir do centro do quadril cruza a cadeira
        int n = 0, dentro = 0; float pior = 0f; Vector3 vPior = Vector3.zero; string colPior = "";
        var malha = new Mesh();
        foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!smr.enabled || smr.sharedMesh == null) continue;
            smr.BakeMesh(malha, true); var vs = malha.vertices; var M = smr.transform.localToWorldMatrix;
            for (int i = 0; i < vs.Length; i += 2)
            {
                var w = M.MultiplyPoint3x4(vs[i]); n++;
                var o = hips.position;
                if (Physics.Linecast(o, w, out var h, Tri.MascaraCamera, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(av.Raiz) && h.collider.transform.root != jog.transform.root)
                {
                    float d = Vector3.Distance(h.point, w);
                    if (d > 0.005f) { dentro++; if (d > pior) { pior = d; vPior = w; colPior = h.collider.name; } }
                }
            }
        }
        Object.DestroyImmediate(malha);
        sb.AppendLine($"vertices={n} atravessando={dentro} pior={pior * 100:F1}cm em {colPior} v={vPior:F2}");
        // ossos das pernas: dentro de algum colisor da cadeira (ClosestPoint só para primitivas)
        foreach (var b in new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.Hips, HumanBodyBones.Spine })
        {
            var t = an.GetBoneTransform(b); if (t == null) continue;
            sb.AppendLine($"  {b} y={t.position.y - cena.position.y:F3} frente={Vector3.Dot(t.position - cena.position, cena.forward):F3}");
        }
        var f = cena.forward; var lado = Vector3.Cross(Vector3.up, f);
        var alvo = hips.position + Vector3.up * 0.05f;
        Foto(Path.Combine(dir, "sentado_lado.png"), alvo + lado * 2.2f + Vector3.up * 0.2f, alvo);
        Foto(Path.Combine(dir, "sentado_frente.png"), alvo + f * 2.4f + Vector3.up * 0.3f, alvo);
        Foto(Path.Combine(dir, "sentado_diag.png"), alvo + (f + lado).normalized * 2.2f + Vector3.up * 0.6f, alvo);
        Foto(Path.Combine(dir, "sentado_baixo.png"), alvo + (f - lado).normalized * 1.6f - Vector3.up * 0.2f, alvo - Vector3.up * 0.2f);
        File.WriteAllText(Path.Combine(dir, "sentado.txt"), sb.ToString());
        return sb.ToString();
    }

    static void Foto(string arq, Vector3 pos, Vector3 alvo)
    {
        var go = new GameObject("CamTeste"); var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = 45; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100;
        go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(0);
        var rt = new RenderTexture(1000, 800, 24); cam.targetTexture = rt; var prev = RenderTexture.active;
        try
        {
            cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1000, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1000, 800), 0, 0); tex.Apply();
            File.WriteAllBytes(arq, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        }
        finally { RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go); }
    }
}
