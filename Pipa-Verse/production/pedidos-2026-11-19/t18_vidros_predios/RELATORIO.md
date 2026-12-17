# T18: vidros dos prédios tremendo (19/11/2026)

## Causa (medida)
Fiz a varredura das 81 cenas Perto do Centro, que são o que o jogo mostra (`tools/ue/rs/t18_varredura*.cs`). Ela procura faces verticais paralelas, viradas para o mesmo lado, que se cobrem a menos de 6 mm (e depois a menos de 60 mm). Não achei nenhum prédio duplicado (novo × antigo) nem nada dentro de outra coisa. O defeito é **vidro colado 1 cm na frente de uma parede que continua inteira atrás dele**. A essa distância a profundidade não separa as duas faces, e o vidro pisca entre o vidro (azul-claro) e a parede (cinza).

| Caso | O que é | Área sobreposta (antes) |
|---|---|---|
| 5 prédios antigos do Centro (Predio_Q15_044, Q21_045, Q9_013, Q4_015 e Q7_024, os de loja com interior) | vitrine do térreo (`Terreo_lojas`, Vidro_vitrine) 10 mm na frente do `Corpo` | 189 m² |
| 82 prédios low poly do O12G (LOD1, a versão de longe, que aparece no anel médio de 50–150 m) | janelas, vitrines e portas chapadas (LP_Fachada_Atlas) 1 cm na frente da parede (`gerador_predios.py`, `vao()` com `M.lod`: `d=0.01`) | 24.893 m² |
| LP_137 (LOD1, LP_Colonial_Atlas) e a porta da cobertura de 55 low poly (LOD0) | atlas 1 cm na frente da parede ou da casa de máquinas | 106 m² + 55 × 1,9 m² |
| 12 torres (SM_Torre_Tn) | janelas a 20 mm e vitrines a 10 mm do Corpo_elev | 23.386 m², **não mexi** (ver abaixo) |

O prédio do vídeo é um dos Predio_Q: bege, com sacadas, duas vitrines claras e a porta escura no meio. O Q9_013, visto da avenida, é idêntico ao quadro 12 do vídeo. A vitrine dele aparece com a parede atrás também na cópia do anel médio.

Não achei o caso do "chão das lojas" no git log nem na memória. O mais parecido é o das pistas de skate subidas 6 cm por z-fighting (17/10).

## O que mudou (nada cortado da rua, cena ReeloCity intacta)
1. **Paredes dos 5 Predio_Q:** tirei da malha do `Corpo` só o pedaço escondido atrás de cada triângulo de vidro (recorte exato; o vidro e o resto ficam iguais). Foram 191 m² de parede escondida. Arquivos (malhas .asset, também usadas pelo médio):
   - `Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Predio_Q15_044_Corpo.043_rodas.asset` (não aparece no git: arquivo não rastreado)
   - `Assets/PipaVerse/Cenario/ReeloCity/Malhas/Quadra_21.asset`, `Quadra_9.asset`, `Quadra_4.asset` e `Quadra_7.asset`
   - Ferramenta: `tools/ue/rs/t18_cortar.cs`
2. **LOD1 dos 82 low poly:** as faces verticais do atlas passaram de 1 cm para 15 cm na frente da parede.
   - Edição só dos números de POSITION dentro do .glb (`tools/pedidos_2026-11-19/t18_vidros_predios/lod1_vidros.py`). A estrutura, os nomes e os materiais ficam iguais, então o Unity mantém os IDs.
   - Pastas: `Assets/PipaVerse/Cenario/LowPoly_Predios/Glb/*_LOD1.glb`
3. **LP_137 LOD1 (colonial) e a porta da cobertura de 55 LOD0:** foram para 15 cm e 6 cm, com `glb_sobrepostos.py`. A conferência final dá **0 primitivas** com atlas a menos de 2 cm da parede.
4. **Gerador:** `tools/agentes_2026-11-12/o12g/gerador_predios.py` tem o LOD1 a 0,15 e a porta da cobertura a 0,06, para que um prédio regerado não volte a ter o defeito.
5. **Setores:** regerados 2 vezes com `o12f_gerar_cidade.cs`: 1085 cenas, 20,4 min, fonte intacta.

Não usei o Blender. Reexportar os .glb pelo Blender trocaria nomes e estrutura e quebraria as referências da cena; a edição numérica deixa o modelo igual, só desloca as faces.

Cópias de antes ficam em `tools/pedidos_2026-11-19/t18_vidros_predios/antes/`: os 5 .asset, `glb/`, `lod1_glb/`, o gerador e o PipaVerse_Renderer.

## Prova
- **Varredura de antes e depois:** `perto60mm_3_11_3_11_ANTES.tsv` / `_DEPOIS.tsv`. Vidro × parede a menos de 25 mm:
  - Predio_Q: 189 → 0 m²
  - LOD1 low poly: 24.893 → 106 m² depois do 1º passo, e 0 primitivas depois do 2º (`glb_sobrepostos.py medir`)
  - **A varredura final do Centro depois do 2º passo não foi refeita**, porque o editor teve de ser reiniciado (17,7 GB).
- **Play por setores, save do Eduardo devolvido (cmp ok, md5 5e2f9d40…):** fotos em `production/qa/evidence/pedidos_2026-11-19/`.
  - Folha: `t18_FOLHA_antes_depois.jpg`, com a tira de 8 quadros do vídeo dele (o vidro piscando) ao lado do depois.
  - Q15 (Reelo Bikes/Skate), Q9_013 e Q21_045 com rajadas de quadros seguidos, **parado** (`*_parado_depois_*`) e **andando** (`*_anda_depois_*`), de 23 a 72 m, no anel perto e no anel médio. Também há o zoom do médio (`t18_q15_medio_zoom_parado_depois`).
  - O brilho da vitrine entre quadros seguidos fica em `t18_medidas_vitrine.txt`: 0,0 parado; andando, a variação média é de 0,2 a 2,1 em 255. O único salto grande (30) é o balão de fala de um NPC que passou na frente.
- **Ressalva honesta:** no editor (profundidade de 32 bits) o "antes" não pisca nem quando recriei em memória a parede de 1 cm atrás do vidro, nem forçando 24 bits. O tremor só aparece no PC do Eduardo (o vídeo).
  - Por isso a correção não depende da placa: a parede atrás do vidro foi tirada (Predio_Q) ou o vidro passou a ficar a 15 cm dela (LOD1).
  - **Falta ele confirmar no PC dele** (precisa de build nova, só com ordem).

## O que sobrou / decisão
- **As torres (LEI "torres ficam como estão")** têm o mesmo defeito: janelas a 20 mm e vitrines da galeria a 10 mm do Corpo_elev, em 23.386 m² nas 12 torres.
  - As malhas delas vêm de FBX (`Environment/Centro/Elevadores/Models/Torre_Tn.fbx`).
  - Não mexi por causa da LEI. Se ele quiser, o conserto é o mesmo (tirar a parede atrás do vidro, sem mudar a aparência).
- **Fora do Centro (varredura informativa, sem vidro):**
  - degrau × muro coplanares nas escadarias da Laje Nova (38 m²)
  - quadra LN_R1_Q-2_8 × meio-fio (21 m²)
  - Plataforma da arena × praça de entrada (10 m²)
  - paredes do Hall (Praça) e barracas
  - painéis e murais a 12–24 mm
  - Não mexi em nada disso.
  - O lote central da Vila (x −1..2) não terminou: o editor chegou a 17,7 GB e foi reiniciado.
- **Editor:** reiniciado às ~11:55 (D3D11) por causa da memória. Nenhum Play ficou aberto.
- Sem commit e sem build.

## Colisão das vitrines cortadas (prova pedida pelo coordenador, 19/11 14:40–14:50, Play por setores, save devolvido com cmp ok)
- Teste (`t18_play.cs`, comando `colide`): a mesma cápsula do jogador (CharacterController 0,32 × 1,84 m; a pé, skate e bike usam ela) empurrada contra cada ponto de vitrine a 5,2 / 9 / 13 m/s, a 0° e ±35°, 90 passos de 1/60 s. "Atravessou" = cruzou o plano do vidro DENTRO da área do vidro.
- Controle (ponto aberto na avenida): 9 de 9 atravessaram (o teste detecta).
- Os 5 prédios: Q15_044 0/90 (18 pontos dentro das lojas Reelo Bikes/Skate não contam), Q21_045 0/54, Q9_013 0/108, Q7_024 0/36, Q4_015 0/36 — com e sem caixas extras: o colisor do próprio vidro já segura. A 1ª medida (que dava "atravessou") contava o jogador escorregando pela fachada e passando da quina do prédio; corrigido.
- Como não atravessa, o `VitrinesColisao.cs` (caixas extras) foi APAGADO do Assets (cópia em `tools/.../VitrinesColisao.cs.nao_usado`); compilação 0 erros.
- Lojas do Q15 a pé: Reelo Bikes ENTROU (andou 4,0 m, 1,5 m para dentro da frente), Reelo Skate ENTROU (4,0 m).
- Resultado: `tools/pedidos_2026-11-19/t18_vidros_predios/colisao_final.txt`.
