# Chuva etapa 3c (poças melhores): reflexo das luzes à noite (mesmas 16 luzes do GotaChuva), anéis só como distorção do
# reflexo (sem linha branca), reflexo do céu quebrado e borda mais irregular de longe. ChuvaGotas passa a mandar as luzes
# também quando o chão está molhado sem chover.
import os
os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/chuva/espera9")

def edit(p, pares):
    s = open(p, encoding='utf-8').read()
    for a, b in pares:
        assert a in s, (p, a[:80])
        s = s.replace(a, b, 1)
    open(p, 'w', encoding='utf-8', newline='').write(s)

edit('Scripts/GTA4/Mundo/ChuvaGotas.cs', [
("""            bool fechado = cam == null || LugarFechado(cam);
            Abrigada = fechado;""", """            bool fechado = cam == null || LugarFechado(cam);
            Abrigada = fechado;
            // luzes para o shader das gotas E das poças (que seguem molhadas depois da chuva)
            if (cam != null && (c > 0.001f || ChuvaChao.Umidade > 0.01f)) LuzesNasGotas(cam.transform.position);"""),
("""            ResolverMarquises();
            LuzesNasGotas(cam.transform.position);
            PararNasMarquises""", """            ResolverMarquises();
            PararNasMarquises"""),
])

edit('Shaders/PocaChuva.shader', [
("""            float4 _ChuvaCeuCor;   // ChuvaPocas: cor do céu/horizonte deste quadro (névoa), já com dia/noite e clima""",
"""            float4 _ChuvaCeuCor;   // ChuvaPocas: cor do céu/horizonte deste quadro (névoa), já com dia/noite e clima
            #define MAX_LUZES 16
            float4 _ChuvaLuzPos[MAX_LUZES];   // ChuvaGotas: posição, w = 1/alcance²
            float4 _ChuvaLuzCor[MAX_LUZES];   // ChuvaGotas: cor × força × 0,35
            float _ChuvaLuzN;"""),
# anéis: perfil suave (só inclinação da superfície), sem cortes
("""                    float2 v = g - centro; float r = length(v);
                    float raio = fase * 0.85;
                    float anel = sin(saturate((r - raio) * 9.0 + 1.0) * 3.14159) * step(r, raio + 0.12) * step(raio - 0.25, r);
                    d += (r > 1e-4 ? v / r : 0) * anel * (1.0 - fase) * (1.0 - fase);""",
"""                    float2 v = g - centro; float r = length(v);
                    float raio = fase * 0.8;
                    float x = r - raio;
                    // onda que abre: derivada de um anel gaussiano (só entorta a normal, não desenha nada)
                    float inclinacao = -x * 18.0 * exp(-x * x * 55.0);
                    d += (r > 1e-4 ? v / r : 0) * inclinacao * (1.0 - fase) * (1.0 - fase) * saturate(r * 12.0);"""),
# borda mais irregular
("""                float n = ruido(p * 2.2 + s.semente * 31.0) * 0.6 + ruido(p * 5.1 + s.semente * 17.0) * 0.4;
                float r = length(p) + (n - 0.5) * 0.55;""",
"""                float n = ruido(p * 2.2 + s.semente * 31.0) * 0.55 + ruido(p * 5.1 + s.semente * 17.0) * 0.3 + ruido(p * 11.0 + s.semente * 5.0) * 0.15;
                float r = length(p) + (n - 0.5) * 0.75;"""),
("""                float mascara = smoothstep(borda, borda - 0.22, r);""",
"""                float mascara = smoothstep(borda, borda - 0.3, r);
                // dentro da poça, partes mais rasas (o asfalto aparece): quebra a mancha lisa
                float raso = ruido(s.posicaoWS.xz * 1.7 + 3.1) * 0.6 + ruido(s.posicaoWS.xz * 4.3) * 0.4;
                mascara *= lerp(0.55, 1.0, smoothstep(0.3, 0.7, raso));"""),
("""                float2 dn = chuva > 0.01 ? Aneis(s.posicaoWS.xz, chuva) * _Aneis * 0.6 : 0;""",
"""                float2 dn = chuva > 0.01 ? Aneis(s.posicaoWS.xz, chuva) * _Aneis * 0.22 : 0;"""),
("""                float ndv = saturate(dot(normalWS, id.viewDirectionWS));
                float fres = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);
                float anel = saturate(length(dn) * 2.5);
                c.rgb += _ChuvaCeuCor.rgb * (fres * 0.95 + anel * 0.22);
                c.rgb = MixFog(c.rgb, s.nevoa);
                c.a = mascara * _Opacidade * lerp(0.62, 1.0, saturate(fres * 3.0 + anel * 0.5));""",
"""                float3 V = id.viewDirectionWS;
                float ndv = saturate(dot(normalWS, V));
                float fres = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);
                float3 R = reflect(-V, normalWS);
                // céu refletido: claro perto do horizonte, mais escuro para cima, com variação (nuvem) — nada de cor chapada
                float alto = saturate(R.y);
                float nuvem = ruido(R.xz / max(R.y + 0.15, 0.1) * 0.8 + _Time.y * 0.01) ;
                float3 ceu = _ChuvaCeuCor.rgb * lerp(1.15, 0.55, alto) * lerp(0.75, 1.15, nuvem);
                float3 refl = ceu * fres * 0.9;
                // luzes refletidas (poste, farol, vitrine): reflexo nítido + halo, entortado pelos anéis
                int nl = (int)_ChuvaLuzN;
                [loop] for (int k = 0; k < MAX_LUZES; k++)
                {
                    if (k >= nl) break;
                    float3 dl = _ChuvaLuzPos[k].xyz - s.posicaoWS; float dist2 = dot(dl, dl);
                    float alcance2 = 1.0 / max(_ChuvaLuzPos[k].w, 1e-4);
                    float3 l = dl * rsqrt(max(dist2, 1e-4));
                    float rl = saturate(dot(R, l));
                    float lobo = pow(rl, 900.0) * 6.0 + pow(rl, 60.0) * 0.35;
                    float queda = saturate(1.0 - dist2 / (alcance2 * 9.0));          // reflexo vê a luz de bem mais longe que ela ilumina
                    refl += _ChuvaLuzCor[k].rgb * lobo * queda * (0.3 + fres);
                }
                c.rgb += refl;
                c.rgb = MixFog(c.rgb, s.nevoa);
                c.a = mascara * _Opacidade * lerp(0.6, 1.0, saturate(fres * 3.0));"""),
])
print('ok')
