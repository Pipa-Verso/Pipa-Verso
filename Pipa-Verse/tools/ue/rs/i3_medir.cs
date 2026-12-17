// 11/11/2026 (agente item 3): em Play, mede o Digo — mão x antebraço (ossos e malha assada x pose de ligação), largura dos pés
// parado, escala dos ossos, malha antiga visível, clipe tocando. Saída: string + tools/agentes_2026-11-11/item3_medir.txt
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
    static string V(Vector3 v) => $"({v.x:F3},{v.y:F3},{v.z:F3})";
    public static string Run() {
        var sb = new StringBuilder();
        var digos = Object.FindObjectsByType<PipaVerse.Avatares.DigoNovoVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        sb.AppendLine($"DigoNovoVisual na cena: {digos.Length}");
        foreach (var dv in digos) {
            var o = dv.gameObject;
            sb.AppendLine($"== {Caminho(o.transform)} ativo={o.activeInHierarchy} escala={o.transform.lossyScale.y:F3} visual={(dv.Visual != null)} motor={(dv.Motor ? dv.Motor.name : "-")}");
            var p = o.GetComponent<PipaVerse.Personagem>();
            if (p) sb.AppendLine($"  clipe: {p.Animacao}  semAjusteBracos={p.semAjusteBracos}");
            foreach (var c in o.GetComponents<MonoBehaviour>()) sb.Append(c.GetType().Name + " "); sb.AppendLine();
            if (dv.Motor) {
                sb.AppendLine("  malha antiga visível: " + dv.Motor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r => r.enabled && r.gameObject.activeInHierarchy));
                Ossos(sb, "motor", n => PipaVerse.Tri.Achar(dv.Motor, n));
            }
            if (dv.Visual) {
                var an = dv.Visual.GetComponent<Animator>();
                sb.AppendLine($"  visual escala={dv.Visual.lossyScale.y:F3} avatar={an.avatar?.name}");
                Ossos(sb, "visual", n => {
                    switch (n) {
                        case "Hips": return an.GetBoneTransform(HumanBodyBones.Hips);
                        case "Head": return an.GetBoneTransform(HumanBodyBones.Head);
                        case "LeftForeArm": return an.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                        case "LeftHand": return an.GetBoneTransform(HumanBodyBones.LeftHand);
                        case "RightHand": return an.GetBoneTransform(HumanBodyBones.RightHand);
                        case "LeftArm": return an.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                        case "LeftHandMiddle1": return an.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
                        case "LeftHandMiddle3": return an.GetBoneTransform(HumanBodyBones.LeftMiddleDistal);
                        case "LeftUpLeg": return an.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                        case "RightUpLeg": return an.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                        case "LeftFoot": return an.GetBoneTransform(HumanBodyBones.LeftFoot);
                        case "RightFoot": return an.GetBoneTransform(HumanBodyBones.RightFoot);
                    }
                    return null;
                });
                // escala de qualquer osso != 1
                foreach (var t in dv.Visual.GetComponentsInChildren<Transform>(true))
                    if ((t.localScale - Vector3.one).sqrMagnitude > 1e-4f) sb.AppendLine($"  ESCALA osso {t.name} = {V(t.localScale)}");
                foreach (var r in dv.Visual.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
                    if (!r.enabled || !r.sharedMesh) continue;
                    Malha(sb, r);
                }
            }
        }
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-11/item3_medir.txt", sb.ToString());
        return sb.ToString();
    }
    static string Caminho(Transform t) => t.parent ? Caminho(t.parent) + "/" + t.name : t.name;
    static void Ossos(StringBuilder sb, string q, System.Func<string, Transform> A) {
        var hips = A("Hips"); var head = A("Head"); var arm = A("LeftArm"); var fa = A("LeftForeArm"); var h = A("LeftHand"); var m1 = A("LeftHandMiddle1"); var m3 = A("LeftHandMiddle3");
        var ul = A("LeftUpLeg"); var ur = A("RightUpLeg"); var fl = A("LeftFoot"); var fr = A("RightFoot");
        float chao = Mathf.Min(fl ? fl.position.y : 0, fr ? fr.position.y : 0);
        sb.Append($"  [{q}] ");
        if (hips && head) sb.Append($"quadril→cabeça {(head.position - hips.position).magnitude:F3} ");
        if (arm && fa) sb.Append($"braço {(fa.position - arm.position).magnitude:F3} ");
        if (fa && h) sb.Append($"antebraço {(h.position - fa.position).magnitude:F3} ");
        if (h && m1) sb.Append($"mão→dedo1 {(m1.position - h.position).magnitude:F3} ");
        if (h && m3) sb.Append($"mão→dedo3 {(m3.position - h.position).magnitude:F3} ");
        if (h) sb.Append($"escalaMão {V(h.lossyScale)} ");
        if (ul && ur) sb.Append($"| quadris(coxas) {Horiz(ul.position - ur.position):F3} ");
        if (fl && fr) sb.Append($"pés(tornozelos) {Horiz(fl.position - fr.position):F3} ");
        sb.AppendLine();
    }
    static float Horiz(Vector3 d) { d.y = 0; return d.magnitude; }
    // tamanho da mão na malha: vértices com peso dominante em osso de mão/dedo esquerdo; distância máx ao osso LeftHand*,
    // assada (agora) x na pose de ligação (bindpose). Razão > 1 = a mão está maior que na malha aprovada.
    static void Malha(StringBuilder sb, SkinnedMeshRenderer r) {
        var m = r.sharedMesh; var bones = r.bones; var bp = m.bindposes;
        int hand = -1; for (int i = 0; i < bones.Length; i++) if (bones[i] && (bones[i].name == "LeftHandBind" || bones[i].name == "LeftHand")) { hand = i; break; }
        if (hand < 0) return;
        var w = m.boneWeights; var vs = m.vertices;
        var sel = new List<int>();
        for (int i = 0; i < w.Length; i++) { var b = bones[w[i].boneIndex0]; if (b && b.name.StartsWith("LeftHand") && w[i].weight0 > 0.5f) sel.Add(i); }
        if (sel.Count == 0) return;
        var baked = new Mesh(); r.BakeMesh(baked, true); var bv = baked.vertices; Object.Destroy(baked);
        var l2w = r.transform.localToWorldMatrix; var hp = bones[hand].position;
        float dB = 0, dA = 0; Bounds bb = new Bounds(bp[hand].MultiplyPoint3x4(vs[sel[0]]), Vector3.zero), ba = new Bounds(l2w.MultiplyPoint3x4(bv[sel[0]]) - hp, Vector3.zero);
        foreach (var i in sel) {
            var pb = bp[hand].MultiplyPoint3x4(vs[i]); dB = Mathf.Max(dB, pb.magnitude); bb.Encapsulate(pb);
            var pa = l2w.MultiplyPoint3x4(bv[i]) - hp; dA = Mathf.Max(dA, pa.magnitude); ba.Encapsulate(pa);
        }
        sb.AppendLine($"  malha {r.name}: {sel.Count} vért. da mão E | máx dist ao osso: ligação {dB:F3} agora {dA:F3} razão {dA / Mathf.Max(dB, 1e-5f):F2} | caixa ligação {V(bb.size)} agora {V(ba.size)} | renderer escala {V(r.transform.lossyScale)}");
    }
}
