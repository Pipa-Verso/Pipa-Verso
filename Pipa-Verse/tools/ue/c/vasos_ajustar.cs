using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;

// Modo de edição. Regra: nenhum vértice de vaso ou planta dentro de caixa de prédio/mureta.
// 1) vaso (pote) dentro de parede -> empurra para fora até 1,5 m, com chão sob ele e espaço livre; senão sai.
// 2) folhas dentro de parede -> gira (a planta não é simétrica), depois afasta até 0,6 m, depois poda até 0,6;
//    o que não resolver fica marcado para a variante de planta com lado plano (Blender) e é listado.
public static class Script
{
    static List<BoxCollider> caixas;
    static Vector3 Empurrao(List<Vector3> pts, out float prof)
    {
        prof = 0f; var soma = Vector3.zero;
        foreach (var w in pts)
            foreach (var b in caixas)
            {
                if (!b.bounds.Contains(w)) continue;
                var l = b.transform.InverseTransformPoint(w) - b.center; var h = b.size * 0.5f;
                float dx = h.x - Mathf.Abs(l.x), dz = h.z - Mathf.Abs(l.z), dy = h.y - Mathf.Abs(l.y);
                if (dy < Mathf.Min(dx, dz)) continue;                       // encosta por cima/baixo: não é parede
                Vector3 n = dx < dz ? b.transform.right * Mathf.Sign(l.x) : b.transform.forward * Mathf.Sign(l.z);
                float d = Mathf.Min(dx, dz);
                n.y = 0; n.Normalize();
                if (d > prof) prof = d;
                if (Vector3.Dot(soma, n) < d) soma += n * (d - Vector3.Dot(soma, n));
            }
        return soma;
    }
    static float Profundidade(List<Vector3> pts)
    {
        float p = 0f;
        foreach (var w in pts)
            foreach (var b in caixas)
            {
                if (!b.bounds.Contains(w)) continue;
                var l = b.transform.InverseTransformPoint(w) - b.center; var h = b.size * 0.5f;
                float d = Mathf.Min(h.x - Mathf.Abs(l.x), h.z - Mathf.Abs(l.z), h.y - Mathf.Abs(l.y));
                if (d > p) p = d;
            }
        return p;
    }
    static List<Vector3> Pontos(Transform v, bool soPlanta, bool soPote)
    {
        var l = new List<Vector3>();
        foreach (var mf in v.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            bool planta = mf.name == "planta";
            if (soPlanta && !planta) continue;
            if (soPote && planta) continue;
            var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices;
            for (int i = 0; i < vs.Length; i++) l.Add(M.MultiplyPoint3x4(vs[i]));
        }
        return l;
    }
    static float Chao(Vector3 p)
    {
        float best = float.NaN;
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.6f, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore))
        { if (h.collider.transform.root.name == "Vasos") continue; if (float.IsNaN(best) || h.point.y > best) best = h.point.y; }
        return best;
    }
    static bool Livre(Transform v)
    {
        var b = new Bounds(v.position + Vector3.up * 0.35f, new Vector3(0.5f, 0.6f, 0.5f));
        foreach (var c in Physics.OverlapBox(b.center, b.extents * 0.9f))
            if (c.transform.root.name != "Vasos" && c.transform.root.name != "ChaoIrregular" && c.name != "Cuboid_0" && !c.name.StartsWith("grama") && !c.name.StartsWith("calcada") && !c.name.StartsWith("asfalto") && !c.name.StartsWith("terra"))
            {
                // só conta o que fica acima do piso do vaso (não o piso em si)
                if (c.bounds.max.y <= v.position.y + 0.03f) continue;
                return false;
            }
        return true;
    }
    static bool Mover(Transform v, Vector3 np, float y0, float maxMov, Vector3 pos0)
    {
        float ch = Chao(np);
        if (float.IsNaN(ch) || Mathf.Abs(ch - y0) > 0.25f || (np - pos0).magnitude > maxMov) return false;
        np.y = ch; v.position = np; Physics.SyncTransforms();
        return true;
    }
    public static string Run()
    {
        caixas = new List<BoxCollider>();
        foreach (Transform t in GameObject.Find("Colisao").transform) { var b = t.GetComponent<BoxCollider>(); if (b != null && b.name != "Cuboid_0" && b.bounds.size.y < 30) caixas.Add(b); }
        int ok = 0, poteMovido = 0, poteRetirado = 0, girados = 0, afastados = 0, podados = 0, pendentes = 0;
        var log = new StringBuilder(); var pend = new StringBuilder();
        foreach (Transform v in GameObject.Find("Vasos").transform)
        {
            if (!v.gameObject.activeInHierarchy) continue;
            var pos0 = v.position; var rot0 = v.rotation;
            // ---- 1) pote dentro de parede
            Empurrao(Pontos(v, false, true), out float pp);
            if (pp > 0.002f)
            {
                bool saiu = false;
                for (int it = 0; it < 16 && !saiu; it++)
                {
                    var e = Empurrao(Pontos(v, false, true), out float pr);
                    if (pr <= 0.002f) { saiu = Livre(v); break; }
                    if (!Mover(v, v.position + e + e.normalized * 0.03f, pos0.y, 1.6f, pos0)) break;
                }
                if (!saiu) { v.position = pos0; v.gameObject.SetActive(false); poteRetirado++; log.AppendLine($"retirado (pote na parede {pp * 100:F0}cm): {v.name} {pos0:F1}"); continue; }
                poteMovido++;
            }
            // ---- 2) folhas dentro de parede
            float prof = Profundidade(Pontos(v, true, false));
            if (prof <= 0.002f) { ok++; continue; }
            // 2a) giro: melhor yaw
            var basePos = v.position; float melhor = prof; Quaternion melhorRot = v.rotation;
            for (int k = 1; k < 24; k++)
            {
                v.rotation = rot0 * Quaternion.Euler(0f, k * 15f, 0f); Physics.SyncTransforms();
                float p = Profundidade(Pontos(v, true, false));
                if (p < melhor) { melhor = p; melhorRot = v.rotation; }
                if (p <= 0.002f) break;
            }
            v.rotation = melhorRot; Physics.SyncTransforms();
            if (melhor <= 0.002f) { girados++; continue; }
            // 2b) afasta (com o melhor giro), até 0,6 m
            bool res = false;
            for (int it = 0; it < 10; it++)
            {
                var e = Empurrao(Pontos(v, true, false), out float pr);
                if (pr <= 0.002f) { res = Livre(v); break; }
                if (!Mover(v, v.position + e + e.normalized * 0.02f, pos0.y, 0.6f, basePos)) break;
            }
            if (res) { afastados++; continue; }
            v.position = basePos; Physics.SyncTransforms();
            // 2c) poda leve (até 0,7) — além disso a planta fica mirrada
            var planta = v.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "planta");
            if (planta != null)
            {
                var e0 = planta.localScale;
                for (float f = 0.92f; f >= 0.7f; f -= 0.04f)
                {
                    planta.localScale = e0 * f; Physics.SyncTransforms();
                    if (Profundidade(Pontos(v, true, false)) <= 0.002f) { res = true; break; }
                }
                if (res) { podados++; continue; }
                planta.localScale = e0;
            }
            // 2d) pendente: variante com lado plano (Blender). Registra a direção da parede.
            var emp = Empurrao(Pontos(v, true, false), out float pf);
            pendentes++;
            pend.AppendLine($"{v.name} pos={v.position:F2} yaw={v.eulerAngles.y:F0} parede={(-emp.normalized):F2} prof={pf * 100:F1}cm");
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        var dir = Path.GetFullPath("../production/qa/evidence/cena-2026-09-30");
        File.WriteAllText(Path.Combine(dir, "vasos_pendentes.txt"), pend.ToString());
        File.WriteAllText(Path.Combine(dir, "vasos_log.txt"), log.ToString());
        return $"ok={ok} poteMovido={poteMovido} poteRetirado={poteRetirado} girados={girados} afastados={afastados} podados={podados} pendentes(lado plano)={pendentes}";
    }
}
