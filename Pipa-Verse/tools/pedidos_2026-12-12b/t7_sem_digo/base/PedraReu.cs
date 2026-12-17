using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (réu): a pedra amarrada na ponta da linha. Proibido low poly: esfera de 72 × 36 faixas (5° por faixa), deformada
    /// por ruído 3D (seixo irregular, um pouco achatado) com normais suaves; textura de pedra (granito/basalto da rua: grão, pintas
    /// claras e escuras, veios) gerada pelo mesmo ruído 3D na direção de cada ponto — sem costura no UV.
    /// </summary>
    public static class PedraReu
    {
        const int FAIXAS = 72, ANEIS = 36, TEX = 256;
        static Mesh malha;
        static Material material;
        static Texture2D textura;

        /// <summary>Malha da pedra com raio médio 1 (escalar pelo raio da pedra).</summary>
        public static Mesh Malha()
        {
            if (malha != null) return malha;
            int nv = (FAIXAS + 1) * (ANEIS + 1);
            var v = new Vector3[nv]; var uv = new Vector2[nv];
            var esc = new Vector3(1.12f, 0.82f, 0.97f);   // seixo: mais comprido que largo, achatado
            for (int a = 0; a <= ANEIS; a++)
            {
                float fi = Mathf.PI * a / ANEIS;
                for (int f = 0; f <= FAIXAS; f++)
                {
                    float th = 2f * Mathf.PI * f / FAIXAS;
                    var d = new Vector3(Mathf.Sin(fi) * Mathf.Cos(th), Mathf.Cos(fi), Mathf.Sin(fi) * Mathf.Sin(th));
                    float r = 1f + 0.10f * (Ruido(d * 1.6f, 3) - 0.5f) * 2f + 0.025f * (Ruido(d * 7f + new Vector3(3.1f, 1.7f, 5.3f), 2) - 0.5f) * 2f;
                    v[a * (FAIXAS + 1) + f] = Vector3.Scale(d, esc) * r;
                    uv[a * (FAIXAS + 1) + f] = new Vector2(f / (float)FAIXAS, 1f - a / (float)ANEIS);
                }
            }
            var t = new int[FAIXAS * ANEIS * 6]; int k = 0;
            for (int a = 0; a < ANEIS; a++)
                for (int f = 0; f < FAIXAS; f++)
                {
                    int i0 = a * (FAIXAS + 1) + f, i1 = i0 + 1, i2 = i0 + FAIXAS + 1, i3 = i2 + 1;
                    t[k++] = i0; t[k++] = i1; t[k++] = i2;
                    t[k++] = i1; t[k++] = i3; t[k++] = i2;
                }
            malha = new Mesh { name = "PedraReu" };
            malha.vertices = v; malha.uv = uv; malha.triangles = t;
            malha.RecalculateNormals();
            // costura (f = 0 e f = FAIXAS no mesmo ponto) e polos: mesma normal dos dois lados (sem vinco)
            var n = malha.normals;
            for (int a = 0; a <= ANEIS; a++)
            {
                int i0 = a * (FAIXAS + 1), i1 = i0 + FAIXAS;
                var m = (n[i0] + n[i1]).normalized; n[i0] = n[i1] = m;
            }
            for (int pol = 0; pol < 2; pol++)
            {
                int a = pol == 0 ? 0 : ANEIS; var s = Vector3.zero;
                for (int f = 0; f <= FAIXAS; f++) s += n[a * (FAIXAS + 1) + f];
                s.Normalize();
                for (int f = 0; f <= FAIXAS; f++) n[a * (FAIXAS + 1) + f] = s;
            }
            malha.normals = n;
            malha.RecalculateTangents();
            malha.RecalculateBounds();
            return malha;
        }

        /// <summary>Material URP Lit com a textura de pedra (fosco, um brilho leve de pedra lisa de rua).</summary>
        public static Material MaterialPedra()
        {
            if (material != null) return material;
            material = MateriaisBase.Lit(Color.white, 0.18f);
            material.name = "PedraReu";
            var tx = Textura();
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", tx);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", tx);
            return material;
        }

        /// <summary>Textura 256² da pedra (6 cm: sobra resolução) (cor de basalto/granito cinza-marrom).</summary>
        public static Texture2D Textura()
        {
            if (textura != null) return textura;
            textura = new Texture2D(TEX, TEX, TextureFormat.RGBA32, true) { name = "PedraReu", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[TEX * TEX];
            var baseCor = new Color(0.43f, 0.41f, 0.38f);
            var escura = new Color(0.20f, 0.19f, 0.18f);
            var clara = new Color(0.72f, 0.70f, 0.66f);
            var ferrugem = new Color(0.50f, 0.38f, 0.28f);
            for (int y = 0; y < TEX; y++)
            {
                float fi = Mathf.PI * (1f - (y + 0.5f) / TEX);
                for (int x = 0; x < TEX; x++)
                {
                    float th = 2f * Mathf.PI * (x + 0.5f) / TEX;
                    var d = new Vector3(Mathf.Sin(fi) * Mathf.Cos(th), Mathf.Cos(fi), Mathf.Sin(fi) * Mathf.Sin(th));
                    float g = Ruido(d * 3f, 4);                                       // manchas grandes
                    float grao = Ruido(d * 40f + new Vector3(7f, 2f, 9f), 2);          // grão fino
                    float pinta = Ruido(d * 85f + new Vector3(1f, 5f, 3f), 1);         // pintas (feldspato/mica)
                    float veio = Mathf.Abs(Ruido(d * 5f + new Vector3(4f, 8f, 2f), 3) - 0.5f);
                    var c = Color.Lerp(baseCor, ferrugem, Mathf.SmoothStep(0.55f, 0.85f, g) * 0.55f);
                    c = Color.Lerp(c, escura, Mathf.SmoothStep(0.45f, 0.2f, g) * 0.5f);
                    c *= 0.82f + 0.36f * grao;
                    if (pinta > 0.78f) c = Color.Lerp(c, clara, (pinta - 0.78f) / 0.22f * 0.9f);
                    else if (pinta < 0.18f) c = Color.Lerp(c, escura, (0.18f - pinta) / 0.18f * 0.8f);
                    if (veio < 0.025f) c = Color.Lerp(c, clara, (0.025f - veio) / 0.025f * 0.45f);
                    c.a = 1f;
                    px[y * TEX + x] = c;
                }
            }
            textura.SetPixels32(px);
            textura.Apply(true, true);   // mipmaps e sem cópia na CPU
            return textura;
        }

        // ---------------------------------------------------------------- ruído de valor 3D (fractal), determinístico
        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + z * 1274126177;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static float Valor(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float fx = p.x - x, fy = p.y - y, fz = p.z - z;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); fz = fz * fz * (3f - 2f * fz);
            float a = Mathf.Lerp(Hash(x, y, z), Hash(x + 1, y, z), fx), b = Mathf.Lerp(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx);
            float c = Mathf.Lerp(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), d = Mathf.Lerp(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx);
            return Mathf.Lerp(Mathf.Lerp(a, b, fy), Mathf.Lerp(c, d, fy), fz);
        }

        /// <summary>Ruído fractal 0..1.</summary>
        public static float Ruido(Vector3 p, int oitavas)
        {
            float s = 0f, amp = 0.5f, tot = 0f;
            for (int i = 0; i < oitavas; i++) { s += Valor(p) * amp; tot += amp; p *= 2.03f; amp *= 0.5f; }
            return s / tot;
        }
    }
}
