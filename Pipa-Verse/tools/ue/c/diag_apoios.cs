using System.Text;
using UnityEngine;
using PipaVerse;

// Diagnóstico quadro a quadro da travessia: cronograma da raiz, pesos dos apoios, erro de mãos e pés
// em relação às superfícies reais e osso mais fundo dentro do muro.
public static class Script
{
    public static string Run()
    {
        var j = Object.FindFirstObjectByType<Jogador>();
        var av = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
        var cont = Object.FindFirstObjectByType<PipaVerse.Avatares.ContatosJogadorGenies>();
        var late = typeof(PipaVerse.Avatares.ContatosJogadorGenies).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var an = av.AnimatorVisivel; var p = j.personagem;
        var inicio = new Vector3(1000, 20, 1000); var pos0 = j.Posicao;
        var raiz = new GameObject("T");
        var chao = GameObject.CreatePrimitive(PrimitiveType.Cube); chao.transform.SetParent(raiz.transform); chao.transform.position = inicio + new Vector3(0, -0.5f, 0); chao.transform.localScale = new Vector3(30, 1, 30);
        var sb = new StringBuilder();
        var ossos = (HumanBodyBones[])System.Enum.GetValues(typeof(HumanBodyBones));
        float dt = 1f / 60f;
        foreach (float h in new[] { 0.5f, 0.75f, 1.08f, 1.5f })
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.transform.SetParent(raiz.transform);
            box.transform.localScale = new Vector3(1.2f, h, 2.5f); box.transform.position = inicio + new Vector3(0, h / 2, 0.55f + 1.25f);
            float faceZ = box.transform.position.z - 1.25f, topo = inicio.y + h;
            j.Teleportar(inicio + Vector3.up * 0.02f); j.facing = 0; j.transform.rotation = Tri.Rot(0); j.grounded = true; p.TocarAgora("idle_peso"); Physics.SyncTransforms();
            for (int s = 0; s < 60; s++) { j.PassoFixo(dt, new Intencao()); j.Animar(dt, AcaoPipa.Nenhuma, null); p.Avancar(dt); if (cont != null) late.Invoke(cont, null); }
            float tornIdle = an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y - an.transform.position.y;
            j.PassoFixo(dt, new Intencao { jump = true });
            sb.AppendLine($"== h={h} clipe={p.Animacao} tornozeloIdle={tornIdle:F3}");
            int n = 0;
            while (j.Escalando && n < 900)
            {
                j.PassoFixo(dt, new Intencao()); j.Animar(dt, AcaoPipa.Nenhuma, null); p.Avancar(dt); if (cont != null) late.Invoke(cont, null); n++;
                if (n % 6 != 1) continue;
                j.ApoiosTravessia(out var ap);
                float raizY = j.Posicao.y - (inicio.y + 0.02f);
                var pe = an.GetBoneTransform(HumanBodyBones.LeftFoot).position; var pd = an.GetBoneTransform(HumanBodyBones.RightFoot).position;
                string PeInfo(Vector3 f, float wc, float wt)
                {
                    string s = $"z={f.z - faceZ:+0.00;-0.00} y={f.y - inicio.y:0.00}";
                    if (wc > 0) s += $" chao{wc:0.0}:{(f.y - 0.056f - inicio.y) * 100:+0.0;-0.0}cm";
                    if (wt > 0) s += $" topo{wt:0.0}:{(f.y - 0.056f - topo) * 100:+0.0;-0.0}cm";
                    return s;
                }
                string MaoInfo(bool esq, float w)
                {
                    if (w <= 0) return "";
                    var m = an.GetBoneTransform(esq ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand).position;
                    var d = an.GetBoneTransform(esq ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal).position;
                    var palma = Vector3.Lerp(m, d, 0.6f);
                    return $" mao{(esq ? "E" : "D")}{w:0.0}: pulso={(m.y - topo) * 100:+0.0;-0.0} palma={(palma.y - topo) * 100:+0.0;-0.0}cm z={palma.z - faceZ:+0.00;-0.00}";
                }
                string fundo = ""; float maisFundo = 0.01f;
                foreach (var o in ossos)
                {
                    if (o == HumanBodyBones.LastBone) continue; var t = an.GetBoneTransform(o); if (t == null) continue;
                    var w = t.position; if (w.z > faceZ && w.z < faceZ + 2.5f && w.y < topo && Mathf.Abs(w.x - inicio.x) < 0.6f)
                    { float d = Mathf.Min(w.z - faceZ, topo - w.y); if (d > maisFundo) { maisFundo = d; fundo = $" DENTRO {o} {d * 100:0.0}cm"; } }
                }
                // vértice mais fundo no muro e no chão, com o osso mais próximo
                {
                    float fundoMuro = 0.01f, fundoChao = 0.01f; Vector3 vMuro = Vector3.zero, vChao = Vector3.zero;
                    foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        if (!smr.enabled || smr.sharedMesh == null) continue;
                        var malha = new Mesh(); smr.BakeMesh(malha, true); var vs = malha.vertices; var mm = smr.transform.localToWorldMatrix;
                        for (int i = 0; i < vs.Length; i += 2) { var w = mm.MultiplyPoint3x4(vs[i]);
                            if (Mathf.Abs(w.x - inicio.x) < 0.6f && w.z > faceZ && w.z < faceZ + 2.5f && w.y < topo) { float d = Mathf.Min(w.z - faceZ, topo - w.y); if (d > fundoMuro) { fundoMuro = d; vMuro = w; } }
                            if (w.z < faceZ && inicio.y - w.y > fundoChao) { fundoChao = inicio.y - w.y; vChao = w; } }
                        Object.DestroyImmediate(malha);
                    }
                    string Perto(Vector3 v) { HumanBodyBones melhor = HumanBodyBones.Hips; float md = 9f; foreach (var o in ossos) { if (o == HumanBodyBones.LastBone) continue; var t = an.GetBoneTransform(o); if (t == null) continue; float d = Vector3.Distance(t.position, v); if (d < md) { md = d; melhor = o; } } return melhor + $"({md * 100:0}cm)"; }
                    if (fundoMuro > 0.01f) fundo += $" MALHA-MURO {fundoMuro * 100:0.0}cm perto de {Perto(vMuro)}";
                    if (fundoChao > 0.01f) fundo += $" MALHA-CHAO {fundoChao * 100:0.0}cm perto de {Perto(vChao)}";
                }
                sb.AppendLine($"q{n:000} raizY={raizY * 100:+0.0;-0.0}cm | pE {PeInfo(pe, ap.peChaoE, ap.peTopoE)} | pD {PeInfo(pd, ap.peChaoD, ap.peTopoD)}{MaoInfo(true, ap.maoE)}{MaoInfo(false, ap.maoD)}{fundo}");
            }
            Object.DestroyImmediate(box);
        }
        j.Teleportar(pos0); Object.DestroyImmediate(raiz);
        System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../production/qa/evidence/travessia/diag_apoios.txt"), sb.ToString());
        return "ok " + sb.Length;
    }
}
