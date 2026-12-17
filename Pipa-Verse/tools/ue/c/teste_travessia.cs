using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using PipaVerse;

// Teste da travessia calculada em Play Mode: obstáculos de alturas conhecidas longe do mapa, passo a passo.
// Mede por quadro: penetração da malha do avatar no muro e no chão, distância das mãos ao topo durante o apoio,
// comprimento dos ossos dos membros (distorção) e a posição final. Fotos laterais em production/qa/evidence/travessia.
public static class Script
{
    static readonly HumanBodyBones[,] Pares =
    {
        { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm }, { HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand },
        { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm }, { HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand },
        { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg }, { HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot },
        { HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg }, { HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot },
        { HumanBodyBones.Hips, HumanBodyBones.Spine }, { HumanBodyBones.Neck, HumanBodyBones.Head },
    };

    public static string Run()
    {
        var alturas = new[] { 0.35f, 0.5f, 0.7f, 0.9f, 1.1f, 1.3f, 1.5f, 1.8f, 2.1f, 2.35f };
        var j = UnityEngine.Object.FindFirstObjectByType<Jogador>();
        var av = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
        var cont = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Avatares.ContatosJogadorGenies>();
        var late = typeof(PipaVerse.Avatares.ContatosJogadorGenies).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var anim = av.AnimatorVisivel;
        var dir = Path.GetFullPath("../production/qa/evidence/travessia");
        Directory.CreateDirectory(dir);
        var pos0 = j.Posicao; var facing0 = j.facing;
        var raiz = new GameObject("TesteTravessia");
        var inicio = new Vector3(1000, 20, 1000);
        var chao = GameObject.CreatePrimitive(PrimitiveType.Cube);
        chao.transform.SetParent(raiz.transform); chao.transform.position = inicio + new Vector3(0, -0.5f, 0); chao.transform.localScale = new Vector3(30, 1, 30);
        var sb = new StringBuilder();
        // comprimentos de referência (pose parada)
        j.personagem.TocarAgora("idle_peso");
        var ref0 = Comprimentos(anim);
        var smrs = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>();
        var malha = new Mesh();
        float dt = 1f / 60f;
        try
        {
            foreach (float h in alturas)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.transform.SetParent(raiz.transform);
                box.transform.localScale = new Vector3(1.2f, h, 2.5f); var mr = box.GetComponent<MeshRenderer>(); mr.material.color = new Color(0.85f, 0.45f, 0.2f);
                box.transform.position = inicio + new Vector3(0, h / 2, 0.55f + 1.25f);   // face do muro a 0,55 m dos pés
                j.congelado = false; j.poseFixa = null;
                j.Teleportar(inicio + Vector3.up * 0.02f); j.facing = 0; j.transform.rotation = Tri.Rot(0); j.grounded = true;
                j.personagem.TocarAgora("idle_peso");
                Physics.SyncTransforms();
                for (int s = 0; s < 60; s++) { j.PassoFixo(dt, new Intencao()); j.Animar(dt, AcaoPipa.Nenhuma, null); j.personagem.Avancar(dt); if (cont != null) late.Invoke(cont, null); }   // assenta a cápsula e mede o tornozelo
                j.PassoFixo(dt, new Intencao { jump = true });
                if (!j.Escalando) { sb.AppendLine($"h={h:F2} RECUSADA"); UnityEngine.Object.DestroyImmediate(box); continue; }
                string clipe = j.personagem.Animacao;
                float penChao0 = 0; foreach (var smr in smrs) { if (!smr.enabled || smr.sharedMesh == null) continue; j.personagem.TocarAgora("idle_peso"); smr.BakeMesh(malha, true); var m0 = smr.transform.localToWorldMatrix; foreach (var v in malha.vertices) penChao0 = Mathf.Max(penChao0, inicio.y - m0.MultiplyPoint3x4(v).y); } j.personagem.Tocar(clipe, 0f, 0f);
                float faceZ = box.transform.position.z - 1.25f, topo = inicio.y + h;
                float penMuro = 0, penChao = 0, maxDistorcao = 0, maoMax = 0, flutuaChao = 0, erroTopo = 0; int quadroPenMuro = -1, n = 0, fotos = 0;
                string ossoPen = "";
                while (j.Escalando && n < 900)
                {
                    j.PassoFixo(dt, new Intencao());
                    j.Animar(dt, AcaoPipa.Nenhuma, null);
                    j.personagem.Avancar(dt);
                    if (cont != null) late.Invoke(cont, null);
                    n++;
                    foreach (var smr in smrs)
                    {
                        if (!smr.enabled || smr.sharedMesh == null) continue;
                        smr.BakeMesh(malha, true);
                        var vs = malha.vertices; var m = smr.transform.localToWorldMatrix;
                        for (int i = 0; i < vs.Length; i += 2)
                        {
                            var w = m.MultiplyPoint3x4(vs[i]);
                            if (Mathf.Abs(w.x - inicio.x) < 0.6f && w.z > faceZ && w.z < faceZ + 2.5f && w.y < topo)
                            {
                                float d = Mathf.Min(w.z - faceZ, topo - w.y);
                                if (d > penMuro) { penMuro = d; quadroPenMuro = n; ossoPen = smr.name; }
                            }
                            if (w.z < faceZ && inicio.y - w.y > penChao) penChao = inicio.y - w.y;
                        }
                    }
                    if (j.ApoiosTravessia(out var ap))
                    {
                        // pé no chão: sola do pé (menor y da malha antes do muro) deve estar no chão; pé no topo: no topo
                        float minChao = float.MaxValue, minTopo = float.MaxValue;
                        foreach (var smr in smrs)
                        {
                            if (!smr.enabled || smr.sharedMesh == null) continue;
                            smr.BakeMesh(malha, true); var vs = malha.vertices; var m = smr.transform.localToWorldMatrix;
                            for (int i = 0; i < vs.Length; i += 2) { var w = m.MultiplyPoint3x4(vs[i]); if (w.z < faceZ) minChao = Mathf.Min(minChao, w.y); else if (w.y > topo - 0.3f) minTopo = Mathf.Min(minTopo, w.y); }
                        }
                        if ((ap.peChaoE >= 0.95f || ap.peChaoD >= 0.95f) && minChao < float.MaxValue) flutuaChao = Mathf.Max(flutuaChao, minChao - inicio.y);
                        if ((ap.peTopoE >= 0.95f || ap.peTopoD >= 0.95f) && minTopo < float.MaxValue) erroTopo = Mathf.Max(erroTopo, Mathf.Abs(minTopo - topo));
                    }
                    var cmp = Comprimentos(anim);
                    for (int k = 0; k < cmp.Length; k++) maxDistorcao = Mathf.Max(maxDistorcao, Mathf.Abs(cmp[k] - ref0[k]));
                    if (j.CorrecaoMaosTravessia(out _, out var pe, out var pd))
                    {
                        if (pe > 0.95f) maoMax = Mathf.Max(maoMax, Mathf.Abs(Palma(anim, true).y - topo));
                        if (pd > 0.95f) maoMax = Mathf.Max(maoMax, Mathf.Abs(Palma(anim, false).y - topo));
                    }
                    if (n % 16 == 1 && fotos < 15)
                    {
                        fotos++;
                        var alvo = new Vector3(inicio.x, inicio.y + h * 0.6f + 0.4f, faceZ);
                        Foto(Path.Combine(dir, $"h{h * 100:000}_q{n:000}.png"), alvo + new Vector3(6f, 0f, 0f), alvo, 1.5f);
                    }
                }
                var fim = j.Posicao;
                Foto(Path.Combine(dir, $"h{h * 100:000}_fim.png"), new Vector3(inicio.x + 6f, inicio.y + h * 0.6f + 0.4f, faceZ), new Vector3(inicio.x, inicio.y + h * 0.6f + 0.4f, faceZ), 1.5f);
                sb.AppendLine($"h={h:F2} clipe={clipe} quadros={n} penMuro={penMuro * 100:F1}cm(q{quadroPenMuro} {ossoPen}) penChao={penChao * 100:F1}cm(parado {penChao0 * 100:F1}) flutuaChao={flutuaChao * 100:F1}cm erroSolaTopo={erroTopo * 100:F1}cm maoTopo={maoMax * 100:F1}cm distorcaoOsso={maxDistorcao * 1000:F2}mm fimY={fim.y - inicio.y:F3} fimZ={fim.z - faceZ:F2} anim={j.personagem.Animacao}");
                UnityEngine.Object.DestroyImmediate(box);
            }
        }
        catch (Exception e) { sb.AppendLine("ERRO " + e); }
        finally
        {
            UnityEngine.Object.DestroyImmediate(malha);
            j.Teleportar(pos0); j.facing = facing0; j.transform.rotation = Tri.Rot(facing0);
            UnityEngine.Object.DestroyImmediate(raiz);
        }
        File.WriteAllText(Path.Combine(dir, "relatorio.txt"), sb.ToString());
        return sb.ToString();
    }

    static Vector3 Palma(Animator a, bool esq)
    {
        var mao = a.GetBoneTransform(esq ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        var dedo = a.GetBoneTransform(esq ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
        return dedo != null ? Vector3.Lerp(mao.position, dedo.position, 0.6f) : mao.position;
    }

    static float[] Comprimentos(Animator a)
    {
        var r = new float[Pares.GetLength(0)];
        for (int i = 0; i < r.Length; i++)
        {
            var x = a.GetBoneTransform(Pares[i, 0]); var y = a.GetBoneTransform(Pares[i, 1]);
            r[i] = x != null && y != null ? Vector3.Distance(x.position, y.position) : 0f;
        }
        return r;
    }

    static void Foto(string arq, Vector3 pos, Vector3 alvo, float orto = 0f)
    {
        var go = new GameObject("CamTeste"); var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = 45; if (orto > 0f) { cam.orthographic = true; cam.orthographicSize = orto; } cam.nearClipPlane = 0.05f; cam.farClipPlane = 200;
        go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(1);
        var rt = new RenderTexture(800, 600, 24); cam.targetTexture = rt; var prev = RenderTexture.active;
        try
        {
            cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(800, 600, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 800, 600), 0, 0); tex.Apply();
            File.WriteAllBytes(arq, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
        }
        finally { RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go); }
    }
}
