// Chuva, etapa 1 (18/10/2026): céu coberto sobre a MESMA foto do céu (Ceu.mat, Skybox/Panoramic latitude-longitude).
// Com _Nublado = 0 a conta é a do Skybox/Panoramic (foto igual). Com _Nublado = 1: a foto vira uma camada cinza de nuvens
// (o claro das nuvens da foto vira nuvem clara, o azul vira cinza médio), com nuvens procedurais andando devagar,
// zênite mais escuro, horizonte casando com a cor da névoa (_CorHorizonte, posta pelo ClimaHorario) para a cidade sumir
// no cinza sem emenda. _Pesado escurece as nuvens grossas (tempestade). _Tint e _Exposure continuam do CicloDiaNoite/clima.
Shader "PipaVerse/CeuNublado"
{
    Properties
    {
        _Tint ("Tint Color", Color) = (.5, .5, .5, .5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        [NoScaleOffset] _MainTex ("Spherical  (HDR)", 2D) = "grey" {}
        _Nublado ("Céu coberto", Range(0, 1)) = 0
        _Pesado ("Nuvens pesadas (tempestade)", Range(0, 1)) = 0
        _CorNuvem ("Cor das nuvens", Color) = (0.66, 0.69, 0.73, 1)
        _CorZenite ("Cor do alto", Color) = (0.46, 0.49, 0.54, 1)
        _CorHorizonte ("Cor do horizonte (névoa)", Color) = (0.6, 0.63, 0.67, 1)
        _Vento ("Vento das nuvens (xy)", Vector) = (0.006, 0.0025, 0, 0)
        _NuvensLeves ("Nuvens leves no céu limpo", Range(0, 1)) = 0.35
        _Estrelas ("Estrelas", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _MainTex_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;
            half _Nublado, _Pesado;
            half4 _CorNuvem, _CorZenite, _CorHorizonte;
            float4 _Vento;
            half _NuvensLeves, _Estrelas;
            // 03/11/2026: postos pelo CicloDiaNoite (globais): direção para o sol/lua (a mesma luz direcional) e 0 dia .. 1 noite
            float4 _PV_AstroDir;
            half _PV_Noite;
            // 12/11/2026 (t32): sol e lua fixos, cada um no seu lugar (w = 1 quando o CicloDiaNoite pôs) e quanto cada um aparece
            float4 _PV_SolDir, _PV_LuaDir;
            half _PV_SolVis, _PV_LuaVis;

            float3 RotateAroundYInDegrees(float3 vertex, float degrees)
            {
                float alpha = degrees * UNITY_PI / 180.0;
                float sina, cosa;
                sincos(alpha, sina, cosa);
                float2x2 m = float2x2(cosa, -sina, sina, cosa);
                return float3(mul(m, vertex.xz), vertex.y).xzy;
            }

            struct appdata_t { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; float3 texcoord : TEXCOORD0; float3 dirMundo : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 rotated = RotateAroundYInDegrees(v.vertex.xyz, _Rotation);
                o.vertex = UnityObjectToClipPos(rotated);
                o.texcoord = v.vertex.xyz;
                o.dirMundo = rotated;   // a direção no mundo (a foto gira com _Rotation, os astros não)
                return o;
            }

            inline float2 ToRadialCoords(float3 coords)
            {
                float3 n = normalize(coords);
                float latitude = acos(n.y);
                float longitude = atan2(n.z, n.x);
                float2 sphereCoords = float2(longitude, latitude) * float2(0.5 / UNITY_PI, 1.0 / UNITY_PI);
                return float2(0.5, 1.0) - sphereCoords;
            }

            // ruído de valor + fbm (nuvens procedurais)
            // hash sem listras (Dave Hoskins, hash12): o anterior fazia faixas diagonais no céu
            float hash21(float2 p) { float3 p3 = frac(float3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.x + p3.y) * p3.z); }
            float ruido(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), u.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), u.x), u.y);
            }
            float fbm(float2 p)
            {
                float s = 0.0, a = 0.5;
                for (int k = 0; k < 5; k++) { s += a * ruido(p); p = p * 2.03 + float2(17.1, 9.2); a *= 0.5; }
                return s;
            }

            half4 frag(v2f i) : SV_Target
            {
                // ---- a foto, igual ao Skybox/Panoramic (latitude-longitude, 360°)
                float2 tc = ToRadialCoords(i.texcoord);
                // derivadas sem a emenda do atan2 (evita a linha vertical no mip)
                float2 dx = ddx(tc), dy = ddy(tc);
                dx.x = frac(dx.x + 0.5) - 0.5; dy.x = frac(dy.x + 0.5) - 0.5;
                half4 tex = tex2Dgrad(_MainTex, tc, dx, dy);
                half3 tinta = _Tint.rgb * unity_ColorSpaceDouble.rgb;
                half3 foto = DecodeHDR(tex, _MainTex_HDR) * tinta * _Exposure;

                // ---- 03/11/2026: astros e nuvens leves por cima da foto (somem com o céu coberto, no fim)
                float3 dm = normalize(i.dirMundo);
                half acima = saturate(dm.y * 4.0);
                float mu = dot(dm, normalize(_PV_AstroDir.xyz));
                half noite = saturate(_PV_Noite);
                bool fixos = _PV_SolDir.w > 0.5;
                float muSol = fixos ? dot(dm, normalize(_PV_SolDir.xyz)) : mu;
                float muLua = fixos ? dot(dm, normalize(_PV_LuaDir.xyz)) : mu;
                half visSol = fixos ? saturate(_PV_SolVis) : 1.0 - noite;
                half visLua = fixos ? saturate(_PV_LuaVis) : noite;
                // nuvens leves andando com o vento: plano a ~1 km, só acima do horizonte; à noite ficam escuras (pegam a tinta)
                float2 pn = dm.xz / max(dm.y + 0.25, 0.05) * 0.8 + frac(_Time.y * _Vento.xy / 64.0) * 64.0;
                half cob = smoothstep(0.52, 0.78, fbm(pn)) * smoothstep(0.02, 0.2, dm.y) * _NuvensLeves;
                half3 corNuvemLeve = lerp(half3(1.0, 0.98, 0.95), half3(0.1, 0.12, 0.18), noite) * lerp(1.0, _Exposure * 2.0, noite);
                foto = lerp(foto, corNuvemLeve, cob * 0.8);
                // estrelas: célula da direção com hash; cintilam devagar; somem perto do horizonte e atrás das nuvens
                float3 ce = floor(dm * 300.0);
                float he = frac(sin(dot(ce, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                half est = step(0.9975, he) * (0.6 + 0.4 * sin(_Time.y * (1.0 + he * 3.0) + he * 40.0));
                foto += est * acima * noite * (1.0 - cob) * _Estrelas * half3(0.9, 0.93, 1.0);
                // lua (noite): disco com halo, na direção da luz da lua
                half luaDisco = smoothstep(0.99955, 0.99972, muLua), luaHalo = pow(saturate(muLua), 400.0);
                // 13/11 t32 rodada3: disco da lua some aos poucos (força 0,35+1,45·vis², opacidade vis, nunca mais escuro que o céu)
                foto = lerp(foto, max(half3(0.85, 0.9, 1.0) * (0.35 + 1.45 * visLua * visLua), foto), saturate(luaDisco * visLua * (1.0 - cob * 0.7))) + visLua * luaHalo * 0.12 * half3(0.85, 0.9, 1.0) * (1.0 - cob * 0.7);
                // sol (dia): disco forte (o bloom pega) + brilho em volta
                half solDisco = smoothstep(0.99965, 0.99985, muSol), solHalo = pow(saturate(muSol), 900.0);
                // 13/11 t32 rodada3: disco do sol some aos poucos de 16h30 a 18h00 (força 0,5+0,6·vis+7,9·vis¹²; vis 1 = 9 como antes; nunca mais escuro que o céu)
                foto = lerp(foto, max(half3(1.0, 0.93, 0.78) * (0.5 + 0.6 * visSol + 7.9 * pow(visSol, 12.0)), foto), saturate(solDisco * visSol * acima)) + visSol * solHalo * 0.7 * half3(1.0, 0.93, 0.78) * acima;

                if (_Nublado <= 0.0005) return half4(foto, 1);

                // ---- céu coberto
                float3 d = normalize(i.texcoord);
                half3 cru = DecodeHDR(tex, _MainTex_HDR);
                half l = dot(cru, half3(0.2126, 0.7152, 0.0722));            // nuvem da foto ~1, azul ~0,2
                half alto = saturate(d.y);
                half3 camada = lerp(_CorNuvem.rgb, _CorZenite.rgb, smoothstep(0.05, 0.85, alto));
                camada *= lerp(0.88, 1.12, saturate(l * 1.3));                // o desenho das nuvens da foto continua por baixo

                // nuvens procedurais: plano a ~1 km projetado no céu, andando com o vento
                float2 p = d.xz / max(d.y + 0.25, 0.05) * 1.1 + frac(_Time.y * _Vento.xy / 64.0) * 64.0;
                float n = fbm(p);
                float n2 = fbm(p * 2.7 + 31.0);
                half perto = smoothstep(0.0, 0.18, d.y);                      // perto do horizonte o ruído some (sem serrilhado)
                camada *= lerp(1.0, lerp(0.82, 1.14, n) * lerp(0.94, 1.04, n2), perto);
                // tempestade: blocos grossos escuros
                half grosso = smoothstep(0.42, 0.72, n) * _Pesado;
                camada *= lerp(1.0, 0.5, grosso * perto);
                camada *= lerp(1.0, 0.72, _Pesado * alto);

                half3 nublado = camada * tinta * _Exposure;
                // horizonte = cor da névoa (já com dia/noite e clima) — a cidade some no mesmo cinza
                half h = smoothstep(-0.03, 0.28, d.y);
                nublado = lerp(_CorHorizonte.rgb, nublado, h);

                return half4(lerp(foto, nublado, _Nublado), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
