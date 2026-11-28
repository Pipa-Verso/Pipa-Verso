// 12/11/2026 (t10): parâmetros do chão natural — quem usa ChaoNatural.hlsl põe CHAO_NATURAL_PARAMS no seu CBUFFER UnityPerMaterial
#ifndef PV_CHAO_NATURAL_PARAMS
#define PV_CHAO_NATURAL_PARAMS
#define CHAO_NATURAL_PARAMS \
    float4 _BaseMap_ST; half4 _BaseColor; half _Smoothness; \
    half4 _TintaA, _TintaB, _TintaTrans, _TerraClara, _TerraEscura; \
    float _GramaM, _MisturaB, _MacroM, _MesoM, _SecoForca, _SecoLimiar, _VarBrilho, _TransM, _GastoLimiar, _GastoForca, \
          _TerraM, _InvasaoLimiar, _NormalForca, _SuavGrama, _SuavTerra;
#endif
