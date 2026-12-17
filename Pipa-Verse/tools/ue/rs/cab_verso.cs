// Teste (só em Play): cópia do cabelo do jogador com os triângulos VIRADOS e o material original — desenha o verso das mechas.
// Fotos no mesmo instante: sem a cópia e com a cópia, câmera atrás da cabeça (ângulo em cabelo_modo.txt).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script { static double t0; static int ang, etapa; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw0, f0; static GameObject copia;
  public static string Run() { if (!Application.isPlaying) return "fora";
    ang = int.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim());
    foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name == "CabeloProfundidade")) r.gameObject.SetActive(false);
    var mgr = Object.FindFirstObjectByType<PipaVerse.Avatares.CabeloComProfundidade>(); if (mgr != null) mgr.enabled = false;
    var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
    var smr = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.sharedMaterials.Any(m => m != null && m.shader.name.Contains("MegaHair")));
    int sub = System.Array.FindIndex(smr.sharedMaterials, m => m != null && m.shader.name.Contains("MegaHair"));
    var m0 = smr.sharedMesh; var tri = m0.GetTriangles(sub); var mapa = new Dictionary<int, int>(); var us = new List<int>();
    foreach (var t in tri) if (!mapa.ContainsKey(t)) { mapa[t] = us.Count; us.Add(t); }
    var vs = m0.vertices; var nr = m0.normals; var tg = m0.tangents; var uv = m0.uv; var cols = m0.colors; var uv2 = m0.uv2;
    var bpv = m0.GetBonesPerVertex(); var pw = m0.GetAllBoneWeights(); var ini = new int[bpv.Length]; int acc = 0; for (int i = 0; i < bpv.Length; i++) { ini[i] = acc; acc += bpv[i]; }
    var nb = new Unity.Collections.NativeArray<byte>(us.Count, Unity.Collections.Allocator.Temp); var lw = new List<BoneWeight1>();
    var V = new Vector3[us.Count]; var N = new Vector3[us.Count]; var Tg = new Vector4[us.Count]; var U = new Vector2[us.Count]; var C = cols.Length > 0 ? new Color[us.Count] : null; var U2 = uv2.Length > 0 ? new Vector2[us.Count] : null;
    for (int k = 0; k < us.Count; k++) { int o = us[k]; V[k] = vs[o]; N[k] = nr.Length > 0 ? -nr[o] : Vector3.up; Tg[k] = tg.Length > 0 ? new Vector4(tg[o].x, tg[o].y, tg[o].z, -tg[o].w) : Vector4.zero; U[k] = uv[o]; if (C != null) C[k] = cols[o]; if (U2 != null) U2[k] = uv2[o]; nb[k] = bpv[o]; for (int q = 0; q < bpv[o]; q++) lw.Add(pw[ini[o] + q]); }
    var nt = new int[tri.Length]; for (int i = 0; i < tri.Length; i += 3) { nt[i] = mapa[tri[i]]; nt[i + 1] = mapa[tri[i + 2]]; nt[i + 2] = mapa[tri[i + 1]]; }   // triângulos virados
    var me = new Mesh { name = "cabelo_verso" }; me.vertices = V; me.normals = N; me.tangents = Tg; me.uv = U; if (C != null) me.colors = C; if (U2 != null) me.uv2 = U2; me.triangles = nt;
    var nw = new Unity.Collections.NativeArray<BoneWeight1>(lw.ToArray(), Unity.Collections.Allocator.Temp); me.SetBoneWeights(nb, nw); nw.Dispose(); nb.Dispose(); me.bindposes = m0.bindposes; me.RecalculateBounds();
    if (copia != null) Object.Destroy(copia);
    copia = new GameObject("CabeloVerso"); copia.transform.SetParent(smr.transform.parent, false); copia.transform.localPosition = smr.transform.localPosition; copia.transform.localRotation = smr.transform.localRotation; copia.transform.localScale = smr.transform.localScale;
    var c = copia.AddComponent<SkinnedMeshRenderer>(); c.sharedMesh = me; c.bones = smr.bones; c.rootBone = smr.rootBone; c.localBounds = smr.localBounds; c.sharedMaterial = smr.sharedMaterials[sub]; c.updateWhenOffscreen = true;
    copia.SetActive(false);
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); rig = jd.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jd) as PipaVerse.CameraRig;
    var f = PipaVerse.Tri.Frente(j.facing); yaw0 = Mathf.Atan2(f.x, -f.z); f0 = j.facing; etapa = 0; Time.timeScale = 1f;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"cópia virada: {us.Count} vértices, material {smr.sharedMaterials[sub].name}"; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0;
    rig.yaw = yaw0; rig.distancia = 1.0f; rig.pitch = 0.25f; j.facing = f0 + 0.15f * ang;            // câmera ATRÁS da cabeça, um pouco de cima
    if (etapa == 0 && t > 1.2) { ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/verso_sem_{ang}.png", 2); etapa = 1; }
    else if (etapa == 1 && t > 1.5) { copia.SetActive(true); etapa = 2; }
    else if (etapa == 2 && t > 1.9) { ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/verso_com_{ang}.png", 2); etapa = 3; EditorApplication.update -= T; } } }
