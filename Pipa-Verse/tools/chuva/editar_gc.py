# Guarda-chuva (teste final, pedidos do coordenador):
#  • cor: o glb exportou só a textura de trama clara (237) — no Blender o pano é azul-marinho escuro (Base Color 0,020/0,035/0,085
#    multiplicado na textura). Aqui o material do pano (GC_nailon) recebe esse tom no baseColorFactor (cópia por objeto).
#  • tamanho: diâmetro aberto realista, proporcional ao morador (≈ 0,68 × altura, entre 0,85 e 1,05 m).
#  • haste ao lado da cabeça: inclina o guarda-chuva em volta da pegada (a mão não sai do cabo) para o lado de fora do morador,
#    o suficiente para a haste passar ao lado da cabeça (raio do cabelo + 5 cm), até 22°.
#  • folga da cúpula sobre o CABELO (malha): mede uma vez o topo da malha da cabeça/cabelo (BakeMesh) acima do osso Head;
#    publica a folga em FolgaCabeloCm para o teste (o ajuste de altura que faltar exige mudar a animação — ver relatório).
import os
os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/chuva/espera13/Scripts/GTA4/Chuva")
p = 'ChuvaNoNpc.cs'
s = open(p, encoding='utf-8').read()
def R(a, b):
    global s
    assert a in s, a[:80]
    s = s.replace(a, b, 1)

R("""            foreach (var r in rGuarda) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;""",
"""            foreach (var r in rGuarda)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                // pano azul-marinho escuro como no Blender (o glb só levou a textura clara da trama)
                var ms = r.materials;
                foreach (var m in ms)
                    if (m != null && m.name.StartsWith("GC_nailon"))
                    {
                        var cor = new Color(0.018f, 0.032f, 0.078f).gamma;   // linear do Blender → cor de material (sRGB)
                        if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", cor);
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
                    }
                r.materials = ms;
            }""")

R("""            guarda.transform.localScale = Vector3.one * (s * Lm / pai);""",
"""            guarda.transform.localScale = Vector3.one * (s * Lm / pai);
            if (AjusteGuardaChuva) Ajustar(an, pai);""")

R("""        /// <summary>Encaixe no quadro fracionário q (laço)""",
"""        // ---------------------------------------------------------------- ajuste do guarda-chuva ao corpo (19/10/2026)
        /// <summary>Liga o ajuste (tamanho, inclinação para o lado, cor). Desligado = encaixe cru do Blender (para comparar).</summary>
        public static bool AjusteGuardaChuva = true;
        const float R_MOD = 0.50f, ARO_MOD = 0.465f;               // raio da cúpula e altura do aro sobre a pegada (unidades do glb)
        float topoCabelo = -1f;                                     // topo da malha da cabeça/cabelo acima do osso Head (m)
        /// <summary>Folga medida neste quadro entre o aro da cúpula e o topo do cabelo (cm) e diâmetro (cm) — para o teste.</summary>
        [System.NonSerialized] public float FolgaCabeloCm, DiametroCm, InclinacaoGraus, HasteLadoCm;

        void MedirCabelo(Animator an, Transform cab)
        {
            topoCabelo = 0.14f;
            float melhor = float.MinValue; var assado = new Mesh();
            foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr == null || !smr.enabled) continue;
                smr.BakeMesh(assado, true);
                var v = assado.vertices; var M = smr.transform.localToWorldMatrix;
                for (int i = 0; i < v.Length; i += 3)
                {
                    var w = M.MultiplyPoint3x4(v[i]);
                    if ((new Vector2(w.x - cab.position.x, w.z - cab.position.z)).sqrMagnitude > 0.35f * 0.35f) continue;   // só a cabeça
                    if (w.y > melhor) melhor = w.y;
                }
            }
            Destroy(assado);
            if (melhor > cab.position.y) topoCabelo = melhor - cab.position.y;
        }

        void Ajustar(Animator an, float pai)
        {
            var cab = an.GetBoneTransform(HumanBodyBones.Head); if (cab == null) return;
            if (topoCabelo < 0f) MedirCabelo(an, cab);
            var t = guarda.transform;
            float esc = t.lossyScale.x;
            float topo = cab.position.y + topoCabelo;
            float alt = Mathf.Max(0.8f, topo - transform.position.y);
            // 1) tamanho realista (aberto ~0,85–1,05 m)
            float diam = Mathf.Clamp(alt * 0.68f, 0.85f, 1.05f);
            float k = Mathf.Clamp(diam / (2f * R_MOD * esc), 0.7f, 1.8f);
            t.localScale *= k; esc *= k;
            // 2) haste ao lado da cabeça: gira em volta da pegada (origem do modelo) para fora (direita do morador)
            var G = t.position; var dir = transform.right; var fr = transform.forward;
            float hCab = cab.position.y - G.y;
            float lat = Vector3.Dot(G - cab.position, dir);
            float raioCab = 0.12f * alt / 1.4f;
            float th = hCab > 0.05f ? Mathf.Clamp(Mathf.Atan2(raioCab + 0.05f - lat, hCab) * Mathf.Rad2Deg, 0f, 22f) : 0f;
            t.rotation = Quaternion.AngleAxis(-th, fr) * t.rotation;
            var U = t.up;
            // medidas para o teste: aro mais baixo × topo do cabelo; haste ao lado da cabeça
            float aro = G.y + (ARO_MOD * U.y - R_MOD * Mathf.Sqrt(Mathf.Max(0f, 1f - U.y * U.y))) * esc;
            FolgaCabeloCm = (aro - topo) * 100f; DiametroCm = 2f * R_MOD * esc * 100f; InclinacaoGraus = th;
            var naCabeca = G + U * (hCab / Mathf.Max(0.2f, U.y));
            HasteLadoCm = Vector3.Dot(naCabeca - cab.position, dir) * 100f;
        }

        /// <summary>Encaixe no quadro fracionário q (laço)""")
open(p, 'w', encoding='utf-8', newline='').write(s)
print('ok')
