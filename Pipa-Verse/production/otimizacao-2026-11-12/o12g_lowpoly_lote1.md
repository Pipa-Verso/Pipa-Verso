# O12G — Low poly, lote 1 (casas) — BLOQUEADO (12/11/2026)

Status: **não iniciado no Blender**. Nenhum arquivo alterado, nada criado no Unity, nada exportado.

## Por que parou
- O Blender não estava aberto: o MCP (`localhost:9876`) recusou a conexão nas duas tentativas.
- A tentativa de abrir o Blender 5.2 com interface (`C:\Program Files\Blender Foundation\Blender 5.2\blender.exe`,
  sem `-b`) foi **negada pelo controle de permissões** da sessão. Como a regra exige Blender ao vivo pelo MCP, não usei
  o modo em segundo plano.

## O que foi conferido
| Arquivo (Assets/PipaVerse/Cenario/) | Tamanho | Triângulos (auditoria) | Cópias |
|---|---|---|---|
| CasasNovas/Praca_Casa1.glb | 6,6 MB | 105,2 mil (61,9 mil no Fer_forgé) | 129 |
| CasasNovas/LOD_T30/lod_t30.asset | 31,8 MB | 37,6 mil (T30meio) | — |
| CasasFavelaLN/CasaFavela_B.glb | 14,1 MB | 88,9 mil | 69 |
| CasasFavelaLN/CasaFavela_D.glb | 16,9 MB | 82,3 mil | 68 |
| CasasFavelaLN/CasaFavela_A.glb | 24,0 MB | 129,8 mil | 26 |

A pasta `D:\Pipa Verse\Pipa-Verse\Cenario_LowPoly\` ainda não existe.

## Para seguir
Abrir o Blender 5.2 com interface (o add-on mcp 1.0.3 sobe sozinho na porta 9876) ou liberar a permissão para o agente
abrir. Depois disso o o12g faz: importar os 4 glb, low poly de 1,5–3 mil tri por casa com a mesma silhueta, medidas e
aberturas; bake de cor + normal 1024; grades como plano com alfa; fotos lado a lado; grava
`Cenario_LowPoly/LowPoly_Lote1_APROVAR_2026-11-12.blend`.
