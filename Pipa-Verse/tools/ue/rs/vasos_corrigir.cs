using UnityEngine;
using System.Collections.Generic;
public static class Script
{
    static List<BoxCollider> caixas;
    // maior empurrão (xz) que tira os pontos de dentro das caixas dos prédios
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
                var e = n * d; if (Vector3.Dot(soma, n) < d) soma += n * (d - Vector3.Dot(soma, n));
            }
        return soma;
    }
    static List<Vector3> Pontos(Transform v, bool soPlanta)
    {
        var l = new List<Vector3>();
        foreach (var mf in v.GetComponentsInChildren<MeshFilter>())
        {
            if (soPlanta && mf.name != "planta") continue;
            var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices;
            for (int i = 0; i < vs.Length; i++) l.Add(M.MultiplyPoint3x4(vs[i]));
        }
        return l;
    }
    static float Chao(Vector3 p)
    {
        float best = float.NaN;
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.6f, Vector3.down, 2f, ~(1 << 12), QueryTriggerInteraction.Ignore))
        { if (h.collider.transform.root.name == "Vasos") continue; if (float.IsNaN(best) || h.point.y > best) best = h.point.y; }
        return best;
    }
    public static string Run()
    {
        caixas = new List<BoxCollider>();
        foreach (Transform t in GameObject.Find("Colisao").transform) { var b = t.GetComponent<BoxCollider>(); if (b != null && b.bounds.size.y < 30) caixas.Add(b); }
        int movidos = 0, reduzidos = 0, retirados = 0, ok = 0; float maxMov = 0;
        foreach (Transform v in GameObject.Find("Vasos").transform)
        {
            if (!v.gameObject.activeInHierarchy) continue;
            var pos0 = v.position; var esc0 = v.localScale;
            var pts = Pontos(v, false); Empurrao(pts, out float p0);
            if (p0 <= 0.002f) { ok++; continue; }
            bool resolvido = false;
            // 1) afasta da parede (até 0,6 m), apoiando no chão real
            for (int it = 0; it < 12; it++)
            {
                var e = Empurrao(Pontos(v, false), out float pr);
                if (pr <= 0.002f) { resolvido = true; break; }
                var np = v.position + e + e.normalized * 0.02f;
                float ch = Chao(np);
                if (float.IsNaN(ch) || Mathf.Abs(ch - pos0.y) > 0.25f || (np - pos0).magnitude > 0.6f) break;
                np.y = ch; v.position = np; Physics.SyncTransforms();
            }
            // o vaso novo não pode encostar em nada além do chão
            if (resolvido)
            {
                var b = new Bounds(v.position + Vector3.up * 0.35f, new Vector3(0.5f, 0.6f, 0.5f));
                foreach (var c in Physics.OverlapBox(b.center, b.extents * 0.9f))
                    if (c.transform.root.name != "Vasos" && c.transform.root.name != "ChaoIrregular" && c.gameObject.layer != 12 && c.name != "Cuboid_0") { resolvido = false; break; }
            }
            if (resolvido) { movidos++; maxMov = Mathf.Max(maxMov, (v.position - pos0).magnitude); continue; }
            v.position = pos0; Physics.SyncTransforms();
            // 2) planta menor (poda) até sair da parede
            var planta = v.Find("planta") ?? FindDeep(v, "planta");
            if (planta != null)
            {
                var e0 = planta.localScale;
                for (float f = 0.9f; f >= 0.45f; f -= 0.05f)
                {
                    planta.localScale = e0 * f; Physics.SyncTransforms();
                    Empurrao(Pontos(v, false), out float pr);
                    if (pr <= 0.002f) { resolvido = true; break; }
                }
                if (resolvido) { reduzidos++; continue; }
                planta.localScale = e0;
            }
            // 3) não cabe: sai
            v.gameObject.SetActive(false); retirados++;
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return $"ok={ok} afastados={movidos} (max {maxMov:F2} m) podados={reduzidos} retirados={retirados}";
    }
    static Transform FindDeep(Transform t, string n) { foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == n) return c; return null; }
}
