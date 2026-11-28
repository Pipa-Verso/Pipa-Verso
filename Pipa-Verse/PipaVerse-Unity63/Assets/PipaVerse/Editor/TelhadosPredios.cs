using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Agrupa os blocos de Colisao que formam o mesmo telhado (01/10/2026): blocos que se tocam em planta e têm o topo
    /// na mesma altura (±0,3 m) são um telhado só e recebem uma escada só (de ferro, de concreto ou de agarrar).
    /// </summary>
    public static class TelhadosPredios
    {
        public static Dictionary<string, string> Grupos()
        {
            var blocos = new List<(string n, Vector3 c, Vector3 s)>();
            foreach (Transform t in GameObject.Find("Colisao").transform)
            {
                var b = t.GetComponent<BoxCollider>(); if (b == null) continue;
                var s = Vector3.Scale(b.size, t.lossyScale); s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                if (s.y < 2.5f || Mathf.Min(s.x, s.z) < 2.5f) continue;
                blocos.Add((t.name, t.TransformPoint(b.center), s));
            }
            var par = new int[blocos.Count]; for (int i = 0; i < par.Length; i++) par[i] = i;
            int F(int i) { while (par[i] != i) { par[i] = par[par[i]]; i = par[i]; } return i; }
            for (int i = 0; i < blocos.Count; i++)
                for (int j = i + 1; j < blocos.Count; j++)
                {
                    var a = blocos[i]; var c = blocos[j];
                    bool toca = Mathf.Abs(a.c.x - c.c.x) <= (a.s.x + c.s.x) / 2 + 0.3f && Mathf.Abs(a.c.z - c.c.z) <= (a.s.z + c.s.z) / 2 + 0.3f;
                    bool mesmoTopo = Mathf.Abs((a.c.y + a.s.y / 2) - (c.c.y + c.s.y / 2)) < 0.3f;
                    if (toca && mesmoTopo) par[F(i)] = F(j);
                }
            var g = new Dictionary<string, string>();
            for (int i = 0; i < blocos.Count; i++) g[blocos[i].n] = blocos[F(i)].n;
            return g;
        }
    }
}
