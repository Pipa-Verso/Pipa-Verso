# c_horizonte — itens 7 e 8 (paredões azuis no céu / face gigante colada na câmera) — 06/12/2026

Nada foi gravado em PipaVerse-Unity63/Assets, nada foi rodado (Unity, build e .exe intocados). O horizonte NÃO foi desligado: foi consertado.

## Arquivos (caminho relativo a Assets; originais em antes/)
| Arquivo | Mudança |
|---|---|
| Assets/PipaVerse/Shaders/HorizonteSilhueta.shader | Reescrito: transparente (Blend SrcAlpha OneMinusSrcAlpha, ZWrite Off, Queue Transparent-50 = depois do céu, antes das transparentes comuns), alfa = força, sem pass DepthOnly. Stencil bit 6 (Ref/ReadMask/WriteMask 64, Comp NotEqual, Pass Replace): um prisma por pixel, sobrepostos não somam até virar parede. O prisma some (fora do recorte) enquanto a BORDA mais próxima (distância do centro - raio da planta) está dentro de `_HzCheio` (antes era pelo centro e só até `_HzPerto`), com rampa smoothstep de `_Rampa` m depois. Some também se a distância do centro < diagonal x `_FatorTam` (1,5). `clip()` de qualquer fragmento a menos de `_FragMin` (25 m) da câmera. |
| Assets/PipaVerse/Resources/Horizonte/HorizonteSilhueta.mat | Só valores: `_ForcaPerto` 0,35→0,30, `_ForcaLonge` 0,18→0,14 (agora é alfa; "bem de leve"), novos `_Rampa` 60, `_FragMin` 25, `_FatorTam` 1,5. É a "config" ajustável (propriedades do material). Mesmo GUID/shader: copiar por cima. |
| Assets/PipaVerse/Scripts/Mundo/HorizonteSilhuetas.cs | Só log e docs: lê Resources/Horizonte/HorizonteResumo (TextAsset "excluidos=M", gerado pelo regerar) e loga `[Horizonte] prismas=N excluidos=M (... transparente=True, perto=.. m, cheio=.. m)` uma vez ao carregar a ReeloCity. `Ligado` continua true. Lógica de globais inalterada. |
| tools/ue/rs/hz_regerar.cs (cópia igual em c_horizonte/hz_regerar.cs) | Gerador novo (derivado de i09_gerar.cs, original em antes/tools/). Veja abaixo. NÃO rodei. |

## Gerador (hz_regerar.cs)
- Exclui por caminho: estatua, estátua, monumento, arquibancada, estadio, estádio, tribuna.
- Exclui peça com nome cobertura/estrutura e lado > 25 m (teto/estrutura de estádio; barracas e casas ficam).
- Exclui peça grande (> 40 m) cuja razão volume da malha / volume da caixa < 0,03 (soma de tetraedros em valor absoluto; só quando a malha é legível; sem leitura a peça fica e o relatório conta "sem leitura").
- Quebra prisma com lado > 40 m em caixas de até 30 m (grade em planta, cada célula refaz as checagens de altura/lado/ocupação com as peças recortadas pela célula).
- UV0.w = raio da planta (o shader usa para o "nunca colado"). Grava HorizonteResumo.txt ("excluidos=M" = peças tiradas pelas regras novas).
- Trava: aceita dono.txt contendo "hz", "i09" ou "horizonte". `MODO = "conferir"` no topo só conta e imprime `[Horizonte] prismas=N excluidos=M (conferir)`; "aplicar" (padrão) grava. Relatório: c_horizonte/regerar_relatorio.txt (lista até 60 nomes excluídos pelas regras novas).
- Ordem para o coordenador: aplicar shader + .mat + .cs (trava, fora do Play) -> abrir editor -> `bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/hz_regerar.cs" 900` (conferir primeiro, depois aplicar) -> conferir regerar_relatorio.txt -> compilar. A malha regerada TEM que estar junto do shader novo (a malha antiga, sem raio em w, ainda funciona: raio 0 = só pelo centro).

## Simulação com prismas.py (malha atual, 1774 prismas)
- Caixas das arquibancadas: 8 prismas (4 em (310,67), 4 em (430,67); 84-91 x 128-142 m, altura 6-12 m). Peças sob `Bairro_Arena/Arquibancada/Arquibancada_Dir|Esq/...` (Corpo, Assentos, Cobertura_estrutura, Cobertura_ripas, Escadas...: todas com "arquibancada" no caminho; Arquibancada_Dir/Esq em x = ±77,6 do pai). Todas passam a ser excluídas pelo caminho (e também pela regra cobertura/estrutura > 25 m). Nenhuma peça "Arquibancada" sobra, logo os 8 prismas deixam de existir.
- Estátua: prisma 43 x 37 x 43,5 m em (401,24,-33). A cena tem a instância de prefab `Estatua_Digo` (m_Name no modificador, linha 1425628 da ReeloCity.unity) com filhos Estatua_Digo_LOD1/LOD2; o caminho das peças contém "estatua" -> excluída.
- Outros candidatos grandes que o gerador quebra/avalia: prisma 8 x 84 m em (-62,9,-20) e 73 x 3 m em (371,7,-47) (muros/compridos) viram caixas de até 30 m; o resto (< 50 m de diagonal) segue igual.
- Limite da simulação: não consegui listar as peças reais fora do editor (ReeloCity.unity tem 136 MB e as malhas não são lidas aqui), então a contagem final N/M e as razões de volume saem do gerador ao rodar: `prismas=N excluidos=M`. Esperado: N ~ 1774 - 9 + algumas caixas novas dos compridos (~1770-1790).

## Log de prova no .exe (uma linha ao carregar a ReeloCity)
`[Horizonte] prismas=N excluidos=M (... vértices, ... triângulos, 1 desenho, transparente=True, perto=.. m, cheio=.. m)`
Critério: transparente=True; M > 0; N próximo de 1775; nenhuma linha "[Horizonte] silhuetas não achadas".

## Roteiro de fotos para o .exe (mesmo formato do roteiro_c6.txt)
```
esperar 25
foto hz_gramado_estatua 371 - 41 401 15 -33 12 0
foto hz_gramado_arq_dir 371 - 41 448 8 67 12 0
foto hz_gramado_arq_esq 371 - 41 292 8 67 12 0
foto hz_gramado_horizonte 371 - 41 371 25 400 12 0
foto hz_rua_arena_bike 371 - -80 401 10 -33 10 0
foto hz_rua_arena_bike_lado 340 - -80 330 8 -60 8 0
```
Esperado: do gramado olhando a estátua e as arquibancadas (vídeo 20.06.50) não há parede azul opaca (só o cenário real; ao fundo, prédios distantes em silhueta bem leve, sem borda dura); na rua da Arena de bike o cenário não some e nenhuma face cobre a tela. Comparar com antes (mesmos pontos) se o Eduardo pedir. Rodar também com a bike andando pela rua (vídeo do item 8) e conferir que o horizonte ao longe continua levemente visível (efeito "não vazio" preservado).

## Riscos / pontos de atenção
- Stencil bit 6 (64): nenhum outro shader do projeto deveria usar; se algum usar (decal, outline), trocar o Ref/máscara do shader.
- Não compilei o C# do gerador (sem UnityEngine fora do editor); revisei chaves/escopos. Se o rs.sh reportar erro de compilação, o texto da mensagem diz a linha.
- Alfa depende da cor da névoa (unity_FogColor) e do `_Tinta`; se ainda parecer pesado, baixar `_ForcaPerto/_ForcaLonge` no .mat (sem recompilar).
