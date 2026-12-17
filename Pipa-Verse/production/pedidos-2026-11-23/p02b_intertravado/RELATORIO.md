# P02b: devolver o intertravado da Praça fora da volta do campão (regressão do t10 de 12/11)

**Estado: APLICADO e provado no Play por setores (23/11, 17:37).** Só mexe em assets (shader, textura e material); não precisa regerar setores. Save intacto (md5 5e2f…, `cmp` igual). Trava solta e P02b fora da fila às 18:15. `aplicar_log.txt`: shader `PipaVerse/PisoPraca` com 0 erros e suportado; material com `_BaseMap` u_piso_intertravado e `_Mascara` Piso_terra_mascara; keyword `_CHAO_TERRA` desligada; 0 `error CS`.

## Resultado no Play (fotos em production/qa/evidence/pedidos_2026-11-23/p02b_intertravado/, folha `FOLHA_antes_depois.jpg`)
- **Bancos da foto 1 do P03** (`p02b_antes/depois_banco027_foto1.png`):
  - antes: terra laranja na praça toda;
  - depois: a terra só junto ao campão (os bancos 027 ficam na faixa de terra) e o intertravado rosa/laranja volta a partir de cerca de 8 m;
  - a emenda é irregular, quebrada pelo ruído, sem linha reta. Zoom conferido.
- **Praça de perto, caminho a oeste do campão** (`p02b_antes/depois_praca_perto_intertravado.png`, `p02b_depois2_praca_caminho_oeste.png`): terra → intertravado (blocos de cerca de 20 × 10 cm, repetição de 2 m, sem padrão visível).
- **Praça redonda e quadra** (`p02b_depois2_praca_redonda.png`, `p02b_depois2_quadra_norte.png`): intertravado em volta, como antes de 12/11.
- **Faixa de terra ao sul do campão** (`p02b_depois2_faixa_terra_sul.png`): o intertravado chega até a faixa de terra, que encosta no gramado.
- **Longe, do meio do campão** (`p02b_antes/depois_longe_do_campao.png`): a faixa de terra em volta do gramado continua lá (foi o que o Eduardo pediu em 12/11).
- **Enquadramento da foto do Eduardo** (`p02b_depois_como_foto_eduardo.png`): pista de concreto cinza e, à esquerda, a faixa junto ao campão.
- **Raio:** o colisor do piso continua o mesmo (`Praca_piso`, y 0,100). A troca é só de visual. Na pista, `Skate_deck` y 0,120.
- **Cor** comparada com antes de 12/11: é a mesma textura (`u_piso_intertravado.png`) e o mesmo brilho (0,12) do URP Lit original. A luz laranja da cena deixa os blocos mais quentes, igual ao resto da cidade.
- **Fotos tapadas e apagadas:** as tentativas do `Banco_025` (foto 3 do P03) ficaram tapadas por árvore nas 3 rodadas. No mapa (`previa_planta_D8.png`) o `Banco_025` cai no intertravado (máscara 0).
- **team-qa** (solo): **APROVADO**. O piso volta a ser intertravado fora da faixa do campão, a terra fica só onde foi pedida e não há emenda reta.


## O que o t10 fez e o que o Eduardo pediu
- **Pedido de 12/11** (foto `tools/agentes_12-11/imagens/t10_campo_grama.png`): "Esse campo a grama tá estranha, não parece grama, e a terra não parece terra". Ele estava olhando o campão e a faixa alaranjada em volta.
- **O que o t10 fez** (`tools/ue/rs/t10_aplicar.cs`; entrou no commit `8c8f431d0`): passou o `Piso_intertravado.mat` inteiro para o shader `ChaoNatural` no modo `_CHAO_TERRA`, com a textura `ChaoN_Terra_Cor.jpg`.
- **Como era antes** (`tools/agentes_12-11/t10_campo_grama/antes/Piso_intertravado.mat`, igual ao git `8c8f431d0~1`): URP Lit (shader 933532a4…), `_BaseMap`/`_MainTex` = `Texturas/u_piso_intertravado.png` (guid 85347b72…, blocos rosa e laranja, 1024²; a textura ainda existe), tinta branca, brilho 0,12. A UV do piso repete a textura a cada 2 m.
- **Usos do material na cidade** (varredura da cena fonte, guid a048ea05…):
  1. `Bairro_Praca/Praca_piso`, slot 1 de 2: uma laje só, de 288 × 168 m, embaixo da praça inteira (submalha 0 vazia). Detalhe em `tools/pedidos_2026-11-23/p02b_intertravado/planta_praca_piso.png`.
  2. `Bairro_Praca/Praca_redonda/Praca_redonda_piso_canteiro`, slot 1 de 4 (praça redonda, em 667; −26).
  3. `MalhaViaria/Preenchimento_frestas`, slot 12 de 38 (pedaços de fresta que usam esse piso).
- **Área pedida:** a faixa em volta do campão, do anel de concreto `Passeio_do_campao` para fora, embaixo das árvores. Mais de 40 árvores ficam a menos de 8 m do anel, e é essa a faixa laranja que aparece na foto.
- **Área que virou terra sem ele pedir:** todo o resto do Praca_piso (caminhos, entorno da quadra de basquete, entorno da pista, cantos da praça), o piso da praça redonda e as frestas.

## Reversão (só assets; não mexe em malha nem em cena, e não precisa regerar setores)
Separar a malha não serve: o Praca_piso é uma laje única de triângulos enormes, então seria preciso recortar a malha e mexer na cena fonte, e isso força uma nova geração. Por isso a escolha é por shader:
- **`novo/PisoPraca.shader`** ("PipaVerse/PisoPraca"): cópia do `ChaoNatural.shader`, que não muda; a grama 3D usa o mesmo `.hlsl`.
  - Desenha o **intertravado de antes** pela UV da malha (`_BaseMap` = `u_piso_intertravado.png`, brilho 0,12, relevo plano, como o Lit).
  - Desenha a **terra do t10** (mesmo `ChaoTerraCor`, mesmas texturas e parâmetros) só onde a máscara manda.
  - A borda da máscara é quebrada pelo mesmo ruído do chão natural, para não virar uma linha reta.
  - Fora da caixa da máscara, sempre intertravado (praça redonda e frestas do resto da cidade).
- **`novo/Piso_terra_mascara.png`**: 600 × 360, 0,5 m/px, sobre a caixa x 620–920 e z −50–130 do mundo.
  - Gerada por `tools/pedidos_2026-11-23/p02b_intertravado/gerar_mascara.py D BORDA`: terra até **D = 8 m** das arestas do `Passeio_do_campao`, borda de 1,5 m, cerca de 10.380 m².
  - Prévia em planta: `tools/pedidos_2026-11-23/p02b_intertravado/previa_planta_D8.png`.
  - D é um ajuste: se a faixa ficar larga ou estreita, basta gerar a máscara de novo, sem mexer em código.
- **`Piso_intertravado.mat`**: troca o shader, `_BaseMap` = intertravado, `_Mascara`, `_MascaraCaixa` (620; −50; 1/300; 1/180), `_PavSuav` 0,12.
  - O nome do material não muda, porque a ChuvaChao molha o piso pelo nome. `_BaseColor` e `_Smoothness` continuam, porque a chuva usa os dois.
  - A cidade distante lê `_BaseMap`, que volta a ser o intertravado.
- **Aplicação:** `tools/ue/rs/p02b_aplicar.cs`, fora do Play e com a trava.
  - Copia o shader e a máscara.
  - Configura a máscara: linear, clamp, sem mip, sem compressão.
  - Confere se o shader compilou sem erro. Se houver erro, não troca o material.
- **Cópia de antes:** `antes/2026-11-23_1610/` (material atual + meta e o material de antes do t10).
- Pontos conferidos na máscara: `Banco_027` = terra (1,0); `Banco_025` = intertravado (0); entorno da quadra = intertravado (0); borda sul da pista = 0,24 (transição).

## Prova (na vez do P02b: `rodada.sh tudo`, Play em setores, save copiado e conferido com `cmp`)
- **Fotos de antes e depois** (`tools/ue/rs/p02b_fotos.cs`), em `production/qa/evidence/pedidos_2026-11-23/p02b_intertravado/`:
  - o enquadramento da foto do Eduardo do P02 (`p02_pista_concreto/imagem.png`);
  - os bancos das fotos do P03: `Banco_027` (foto 1, na faixa de terra) e `Banco_025` (foto 3, no intertravado);
  - a praça de perto, no intertravado;
  - a quadra;
  - a praça de longe, vista do meio do campão para oeste.
- **Raios** nos mesmos pontos.
- **No mesmo Play**, `p02_medio.cs`: a prova da pista na distância da cena Medio (75 m ou mais), que estava faltando no P02.

## Skills
- **engineering:debug**: a causa é o t10 ter trocado um material compartilhado por 3 objetos inteiros, quando o pedido era só uma faixa. A correção vai na regra (onde é terra), não em retoque de textura.
- **bug-report**: `production/qa/bugs/BUG-P02b-2026-11-23.md` (S2, P1).
- **asset-audit** (medido no disco; veredito: AVISOS):
  - `Piso_terra_mascara.png`: 600 × 360 L8, 8,7 KB no disco, cerca de 211 KB na memória sem compressão. Aviso: o tamanho não é potência de 2, de propósito. A máscara importa sem reescala (npot None), linear e com clamp.
  - `PisoPraca.shader`: 9,6 KB.
  - `u_piso_intertravado.png`: 1024² RGB, 327 KB, sRGB, máximo 2048, comprimida e com streaming. Volta a ter uso.
  - Nada fica órfão: o `ChaoNatural` continua com o `Campao_grama_terra.mat` e a grama 3D.
  - Nada faltando: as texturas da terra (`ChaoNatural/ChaoN_*`) e o ruído já existem.
- **design:design-critique** sobre a prévia em planta:
  - **Primeira leitura:** o gramado verde, o anel de concreto, a faixa de terra à sombra das árvores e a praça de intertravado formam camadas claras. O campão de pipa fica destacado e a praça volta a parecer praça.
  - **Risco 1:** alguns bancos e lixeiras ficam dentro da faixa de terra (o `Banco_027` e o grupo em L junto da pista). Funciona como canto de estar na terra sob as árvores, mas tem de ser conferido na foto.
  - **Risco 2:** a transição passa perto da borda sul da pista (máscara 0,24 em 670; 72). Precisa ser conferida de perto.
  - **Ajuste disponível:** D de 6 a 10 m, mudando só a máscara.
- **team-qa**: no fim, depois das fotos de depois.
