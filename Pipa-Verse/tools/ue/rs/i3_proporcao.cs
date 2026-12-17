// 11/11/2026 (agente item 3): proporção da mão do Digo na pose de ligação (malha aprovada, sem animação) — fora do Play.
// mão = punho (junta do osso da mão) → ponta do dedo médio, na malha; altura total; cabeça = queixo → topo; rosto ≈ queixo → linha do
// cabelo (medido no perfil). Também o modelo antigo (motor Meshy) da cena, se estiver carregado.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
    static Dictionary<string, Matrix4x4> Repouso(SkinnedMeshRenderer r) {
        var d = new Dictionary<string, Matrix4x4>(); var bp = r.sharedMesh.bindposes; var bs = r.bones;
        for (int i = 0; i < bs.Length && i < bp.Length; i++) if (bs[i] != null && !d.ContainsKey(bs[i].name)) d[bs[i].name] = bp[i].inverse;
        return d;
    }
    static Vector3 P(Matrix4x4 m) => m.GetColumn(3);
    public static string Run() {
        var sb = new StringBuilder();
        var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/DigoGenies2/Digo_genies2.prefab");
        var rs = pf.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var corpo = rs.First(r => r.name == "Digo_corpo_0"); var cab = rs.First(r => r.sharedMesh && r.sharedMesh.name.Contains("cabeca") || r.name.Contains("cabeca"));
        sb.AppendLine($"corpo {corpo.name} ({corpo.sharedMesh.vertexCount} v), cabeça {cab.name} ({cab.sharedMesh.vertexCount} v)");
        var R = Repouso(corpo); var Rc = Repouso(cab);
        foreach (var k in Rc) if (!R.ContainsKey(k.Key)) R[k.Key] = k.Value;
        // altura: menor y do corpo (sola) ao maior y da cabeça
        var vc = corpo.sharedMesh.vertices; var vh = cab.sharedMesh.vertices;
        var ten = rs.First(r => r.name == "Tenis_Digo").sharedMesh.vertices; float ymin = Mathf.Min(vc.Min(v => v.y), ten.Min(v => v.y)), ymax = Mathf.Max(vh.Max(v => v.y), vc.Max(v => v.y));
        float altura = ymax - ymin;
        foreach (var lado in new[] { "Left", "Right" }) {
            string mao = R.ContainsKey(lado + "HandBind") ? lado + "HandBind" : lado + "Hand";
            var pulso = P(R[mao]);
            var m3 = R.ContainsKey(lado + "HandMiddle3Bind") ? P(R[lado + "HandMiddle3Bind"]) : P(R[lado + "HandMiddle1Bind"]);
            var eixo = (m3 - pulso).normalized;
            var w = corpo.sharedMesh.boneWeights; var bs = corpo.bones;
            float comp = 0f, larg = 0f; var lat = Vector3.Cross(eixo, Vector3.up).normalized; if (lat.sqrMagnitude < 0.1f) lat = Vector3.forward;
            int n = 0;
            for (int i = 0; i < vc.Length; i++) {
                var b = bs[w[i].boneIndex0]; if (b == null || !b.name.StartsWith(lado + "Hand")) continue; n++;
                var d = vc[i] - pulso; float a = Vector3.Dot(d, eixo); if (a > comp) comp = a;
                if (a > 0f && a < 0.11f) { float l = Mathf.Abs(Vector3.Dot(d, lat)); if (l > larg) larg = l; }
            }
            var ds = new List<float>(); string longe = "";
            for (int i = 0; i < vc.Length; i++) { var b = bs[w[i].boneIndex0]; if (b == null || !b.name.StartsWith(lado + "Hand")) continue; float a = Vector3.Dot(vc[i] - pulso, eixo); ds.Add(a); if (a > comp - 0.005f) longe = b.name + " " + vc[i]; }
            ds.Sort(); sb.AppendLine($"  punho {pulso} médio1 {(P(R[lado + "HandMiddle1Bind"]) - pulso).magnitude:F3} médio3 {(m3 - pulso).magnitude:F3} | percentis 50/90/99 {ds[ds.Count/2]:F3}/{ds[ds.Count*9/10]:F3}/{ds[ds.Count*99/100]:F3} | mais longe: {longe}");
            sb.AppendLine($"[aprovado/Unity] mão {lado}: {n} v | punho→ponta {comp:F3} m = {comp / altura * 100f:F1}% da altura | meia largura da palma {larg:F3}");
        }
        // cabeça: olhos → frente; queixo = ponto mais baixo do perfil da frente (até 4 cm atrás da frente do rosto)
        Vector3 T(string n) { var t = pf.GetComponentsInChildren<Transform>(true).First(x => x.name == n); return pf.transform.InverseTransformPoint(t.position); }
        sb.AppendLine($"renderer cabeça local pos {cab.transform.localPosition} rot {cab.transform.localEulerAngles} escala {cab.transform.lossyScale}; corpo {corpo.transform.localPosition} {corpo.transform.lossyScale}");
        var olhoE = T("LeftEye"); var olhoD = T("RightEye"); var cabeca = T("Head");
        var meioOlho = (olhoE + olhoD) * 0.5f; var frente = meioOlho - cabeca; frente.y = 0; frente.Normalize();
        var dirX = (olhoE - olhoD); dirX.y = 0; dirX.Normalize();
        float frenteMax = vh.Max(v => Vector3.Dot(v - cabeca, frente));
        float queixo = vh.Where(v => Mathf.Abs(Vector3.Dot(v - cabeca, dirX)) < 0.02f && Vector3.Dot(v - cabeca, frente) > frenteMax - 0.045f).Min(v => v.y);
        float topo = vh.Max(v => v.y);
        sb.AppendLine($"[aprovado/Unity] altura total {altura:F3} m | cabeça queixo→topo {topo - queixo:F3} m | olhos a {meioOlho.y - queixo:F3} do queixo | frente do rosto {frenteMax:F3}");
        // modelo antigo (motor Meshy) na cena aberta
        var digo = GameObject.Find("Digo") ?? GameObject.Find("Moradores/Digo");
        var motor = digo ? digo.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.bones.Any(b => b && b.name == "LeftHand")).OrderByDescending(r => r.sharedMesh ? r.sharedMesh.vertexCount : 0).FirstOrDefault() : null;
        if (motor == null) sb.AppendLine("modelo antigo: não achado na cena aberta");
        else {
            var Rm = Repouso(motor); var vm = motor.sharedMesh.vertices; var wm = motor.sharedMesh.boneWeights; var bm = motor.bones;
            var L = motor.transform.localToWorldMatrix; // malha → mundo (escala do modelo)
            var vw = vm.Select(v => L.MultiplyPoint3x4(v)).ToArray();
            float a0 = vw.Min(v => v.y), a1 = vw.Max(v => v.y);
            var pulso = L.MultiplyPoint3x4(P(Rm["LeftHand"])); var cot = L.MultiplyPoint3x4(P(Rm["LeftForeArm"]));
            var eixo = (pulso - cot).normalized; float comp = 0f; int n = 0;
            for (int i = 0; i < vm.Length; i++) { var b = bm[wm[i].boneIndex0]; if (b == null || b.name != "LeftHand") continue; n++; float a = Vector3.Dot(vw[i] - pulso, eixo); if (a > comp) comp = a; }
            var hd = L.MultiplyPoint3x4(P(Rm["Head"])); var nk = Rm.ContainsKey("Neck") ? L.MultiplyPoint3x4(P(Rm["Neck"])) : hd;
            sb.AppendLine($"[antigo Meshy {motor.name}] altura {a1 - a0:F3} m | mão E punho→ponta {comp:F3} m = {comp / (a1 - a0) * 100f:F1}% ({n} v) | pescoço→topo {a1 - nk.y:F3}");
        }
        var s = sb.ToString(); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-11/item3_proporcao.txt", s); return s;
    }
}
