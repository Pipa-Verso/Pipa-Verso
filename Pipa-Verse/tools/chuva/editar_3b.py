# Chuva etapa 3b: poça refletindo o céu (Fresnel) e anéis visíveis; ChuvaPocas manda a cor do céu do quadro.
import os
os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/chuva/espera8")

def edit(p, pares):
    s = open(p, encoding='utf-8').read()
    for a, b in pares:
        assert a in s, (p, a[:80])
        s = s.replace(a, b, 1)
    open(p, 'w', encoding='utf-8', newline='').write(s)

edit('Shaders/PocaChuva.shader', [
("""            float _ChuvaAgora;     // ChuvaChao (= ClimaHorario.Chuva)""",
"""            float _ChuvaAgora;     // ChuvaChao (= ClimaHorario.Chuva)
            float4 _ChuvaCeuCor;   // ChuvaPocas: cor do céu/horizonte deste quadro (névoa), já com dia/noite e clima"""),
("""                float2 dn = chuva > 0.01 ? Aneis(s.posicaoWS.xz, chuva) * _Aneis * 0.35 : 0;""",
"""                float2 dn = chuva > 0.01 ? Aneis(s.posicaoWS.xz, chuva) * _Aneis * 0.6 : 0;"""),
("""                half4 c = UniversalFragmentPBR(id, sd);
                c.rgb = MixFog(c.rgb, s.nevoa);
                c.a = mascara * _Opacidade;""",
"""                half4 c = UniversalFragmentPBR(id, sd);
                // espelho d'água: o céu refletido pela lei de Fresnel (água F0 = 0,02) — de cima a poça é escura e deixa ver o
                // fundo; olhando de longe/rasante ela vira o céu cinza. Os anéis entortam esse reflexo (por isso aparecem).
                float ndv = saturate(dot(normalWS, id.viewDirectionWS));
                float fres = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);
                float anel = saturate(length(dn) * 2.5);
                c.rgb += _ChuvaCeuCor.rgb * (fres * 0.95 + anel * 0.22);
                c.rgb = MixFog(c.rgb, s.nevoa);
                c.a = mascara * _Opacidade * lerp(0.62, 1.0, saturate(fres * 3.0 + anel * 0.5));"""),
])

edit('Scripts/GTA4/Mundo/ChuvaPocas.cs', [
("""        static readonly int idAgora = Shader.PropertyToID("_ChuvaAgora");""",
"""        static readonly int idAgora = Shader.PropertyToID("_ChuvaAgora"), idCeu = Shader.PropertyToID("_ChuvaCeuCor");"""),
("""            Shader.SetGlobalFloat(idAgora, ClimaHorario.Chuva);""",
"""            Shader.SetGlobalFloat(idAgora, ClimaHorario.Chuva);
            Shader.SetGlobalColor(idCeu, RenderSettings.fogColor.linear);"""),
])
print('ok')
