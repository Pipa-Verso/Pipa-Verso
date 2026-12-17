# T2 — "teto de casa bugado": ACEITE do CORRETOR (12/12/2026)

Pedido do Eduardo: **"teto de casa bugado"**, com a foto `t2_teto/foto_eduardo_teto.jpg`. Na foto, a laje plana bege tem um
**triângulo laranja de outra cor por cima**, cortado na diagonal da laje. Também aparecem a mureta de pedra, dois toldos azuis e o jogador na calçada.

Nada foi gravado no Unity e o Play não foi aberto. Tudo abaixo foi medido na cena salva no disco (`Assets/PipaVerse/Cenas/ReeloCity.unity`,
12/12 05:20), nas malhas `.asset` e nas cenas de setor (`Gerado/Cidade/Setores`). Os scripts e resultados estão em `t2_teto/antes/`.

## 1. O que está errado (medido)

- **A casa da foto é a `Casa_G123`** (Vila, loja com 2 toldos azuis em z ≈ 54, parede `Paredes_fec350` amarelo-laranja).
  A laje usa a malha `Casa_G123_Laje_s` (`Cenario/ReeloCity/Malhas/Vila_Casas.asset`, fileID -8885280687095303527). Ela devia ter
  uma face de cima inteira a y = 5,78, mas **só tem um dos dois triângulos**:
  - Triângulo presente a 5,78: (73,2; 54,27) (66,51; 47,47) (66,51; 54,27).
  - O outro triângulo não existe. Nesse lugar sobra só a face de 5,60 da laje.
  - Por baixo dela fica a **tampa da parede** (`Vila_Casas_Casa_G123_Paredes_fec350_rodas.asset`, y = 5,60). Essa parede foi
    **subida +2 cm** (posição y = 0,02) pelo `tools/ue/rs/zfight_corrigir.cs` de 07/10, rodado duas vezes. O registro está em
    `tools/malha/unity/zfight_desfazer*.json`.
  - Resultado: a tampa laranja (5,62) fica **acima** da face da laje (5,60). Aparece um triângulo de 19,7 m² na cor da parede, que é
    o da foto. Antes dos +2 cm as duas faces estavam no mesmo plano e piscavam (z-fighting).
- No mesmo telhado da G123, na parte da parede `Paredes_1f74e9` (x 73,2–78,8), também falta o triângulo de cima da laje. Ali aparece
  **14,4 m² de tampa azul** a 5,60, 18 cm abaixo do resto da laje.
- **Outras casas com o mesmo defeito** (cálculo de vista de cima, grade de 10 cm, das 114 `Casa_G*`):
  - **Classe A, 21 casas** — tampa da parede 2 cm acima da face de baixo da laje, sem o triângulo de cima. É igual à foto:
    G4, G7, G15, G33, G34, G37, G38, G44, G50, G58, G66, G71, G72, G78, G85, G97, G104, G105, G123, G124, G125.
    Prova: `antes/tetos_21_casas_vista_cima.png`.
  - **Classe B, 7 casas** — tampa da parede como teto, sem laje por cima, no mesmo desenho de triângulo: G5, G75, G96, G101,
    G123 (parte azul), G130, G133. Prova: `antes/tetos_classeB_7_casas_vista_cima.png`.
  - **Total: 27 casas.** Os números de cada uma estão em `antes/auditoria_tetos.json` e `antes/auditoria_extra.json`.
- **No jogo** essas casas entram pelas cenas de setor, que usam a mesma malha. Exemplo: Casa_G123_Laje em `Perto_1_1.unity`
  aponta para o mesmo fileID/guid; `Medio_0_0.unity` tem `Casa_G123_Laje_medio`.
  **Corrigir só a ReeloCity.unity não muda o que o Eduardo vê.**
- **A colisão também tem o degrau**: o MeshCollider da laje usa a mesma malha. Na metade sem o triângulo, o jogador pisa a 5,60/5,62
  em vez de 5,78.

## 2. O que tem de estar no jogo para APROVAR (todos obrigatórios)

1. **Teto de uma cor só.** Nas 27 casas, toda a superfície de cima da laje aparece com o material da laje: nenhum triângulo ou faixa
   na cor da parede (laranja, azul, rosa, verde, tijolo…). A borda da tampa da parede no alto do muro (≤ 0,25 m de largura) é normal.
2. **Nada piscando.** Câmera em movimento e de qualquer ângulo: nenhuma face sobreposta (z-fighting) no teto.
   **Teste de disco depois da correção:** dentro da área de cada laje, nenhuma face voltada para cima de outra peça pode estar a
   menos de 3 cm da face de cima da laje.
3. **A laje inteira na mesma altura.** A face de cima é contínua na cota de cima (G123: 5,78; nas outras, a cota de cada uma no
   `auditoria_tetos.json`: laje_topo). Não pode sobrar degrau de 18 cm entre as duas metades.
   Não vale "esconder": desligar o renderer, trocar o material da parede para bege ou subir/descer mais alguns centímetros não serve.
   Foi esse remendo de +2 cm que gerou o triângulo (LEIS l.1010–1012, sem remendo).
4. **Colisão andável intacta e igual ao visual** (LEIS l.694):
   - O MeshCollider da laje usa a malha nova do visual.
   - Grade de raios a cada 0,25 m sobre cada teto: o raio bate na laje na cota de cima, com tolerância de ±1 cm, e não cai em buraco.
   - Andando pela diagonal do teto da G123 (onde hoje fica o triângulo), o jogador não desce nem sobe degrau, não atravessa e não fica preso.
   - Escadas de mão, pontes e escadas que chegam a esses tetos continuam funcionando, e a G123 continua acessível como hoje.
5. **Vale no jogo, não só na cena.** As cenas de setor dos lugares afetados (Perto e Medio) apontam para a malha corrigida:
   - Perto: `Perto_-2_-2`, `-2_-1`, `-2_0`, `-2_1`, `-1_-2`, `-1_-1`, `-1_0`, `-1_1`, `0_-2`, `0_-1`, `0_0`, `0_1`, `1_-1`, `1_0`, `1_1`.
   - Medio: `Medio_-1_-1`, `-1_0`, `0_-1`, `0_0`.
   - Conferir por grep do m_Mesh de cada `Casa_Gxx_Laje` e `..._Laje_medio`. De longe (anel médio, > 50 m), o teto também não pode
     mostrar o triângulo.
6. **Nada mais alterado** (LEI l.659, sem regressão; "não faça nada além do que eu to mandando"):
   - Mudam apenas a malha/transform de `Casa_Gxx_Laje` e, se preciso, de `Casa_Gxx_Paredes_*`/`_Tijolo` dessas 27 casas.
   - Diff de objetos, transforms e materiais da cena antes/depois: mais nenhum objeto muda.
   - Fachadas, cores das paredes, toldos, Pedras/mureta, caixas d'água, janelas, portas e escadas de mão ficam idênticas.
     As fotos de fachada de antes e depois têm de bater.
   - Os 19 itens aprovados do pedido 11/12 ficam intactos.
   - `git status PipaVerse-Unity63/ProjectSettings` limpo e 0 `error CS`.
   - Sem build, sem câmera temporária ou RenderTexture.
   - Contagem de triângulos das malhas trocadas: no máximo +5 % (só repor faces).
7. **Prova completa:** `relatorio.md` do FAZEDOR com causa, medição antes/depois (as duas auditorias rodadas de novo dando 0 casas)
   e os prints do Play listados abaixo.

## 3. Como o CORRETOR vai testar no Play (quando o coordenador mandar)

**Protocolo (LEIS l.60–100), com a fila `tools/pedidos_2026-12-12b/fila_trava.txt` e a trava:**
1. Copiar o save `jogador.json` e o `.bak`.
2. Rodar, nesta ordem: `sem_gravar.cs` → `play_on.cs` → `fundo_on.cs` → `continuar_sem_gravar.cs` → `fundo_on.cs` →
   `db_entrar_cidade.cs` → `db_modo_livre.cs`.
3. Teleporte: `bash tel.sh "pos x;y;z"`.
4. Câmera do próprio jogo: rig `pitch`/`yaw`, como em `ue/rs/cam_pitch.cs`, ou `Jogo.ConferirOlhar(ponto,false,dist)`, como em `a8_olhar.cs`.
5. Prints com `cap_tela.cs` (prefixo t2_) em `production/qa/evidence/pedido-2026-12-12b/t2/`.
6. No fim: `parar_play.cs`, devolver o save, conferir com `cmp`, rodar `com_gravar.cs`.
7. Play só no setor do teste, nunca na cidade inteira.

**Casa da foto, `Casa_G123`** (teto 5,78; triângulo laranja centrado em x 70,84 z 49,75; parte azul em x 76,78 z 50,52):

| # | Ponto (tel.sh pos) | Câmera | O que tem de ver |
|---|---|---|---|
| G123-1 | Calçada em frente: `70.8;0.1;57.5` | pitch −0,70, olhando para −z, como na foto do Eduardo | Laje toda bege; toldos azuis e mureta iguais aos de antes |
| G123-2 | Teto vizinho G124: `51.82;6.08;50.46` | olhando para +x (G123), pitch −0,4 | Mesmo ângulo alto da foto: sem triângulo laranja nem azul |
| G123-3 | No teto: `70.84;6.08;49.75` | pitch −0,7, yaw a cada 45° (0, 45, 90 … 315) = 8 prints | Uma cor só e sem piscar em nenhum dos 8 prints |
| G123-4 | No teto: andar de `67.5;6.08;48.5` até `72.8;6.08;53.8` (atravessa a diagonal) | registro `a9_vigia.cs` | Altura dos pés constante, 5,78 ± 0,01; sem degrau nem queda |
| G123-5 | Teto alto da G44: `71.75;14.88;-29.38` (≈ 79 m, anel médio) | olhando para a G123 | De longe, sem triângulo |

**As outras 26 casas** — teleporte no teto (pontos medidos: centro da área com defeito, y = laje_topo + 0,3).
Em cada uma: 1 print de cima (pitch −0,7) e 1 print da rua ou do teto vizinho com o ângulo da foto.

| Casa | tel.sh pos | Casa | tel.sh pos | Casa | tel.sh pos |
|---|---|---|---|---|---|
| G4 | `-4.82;12.28;-51.97` | G44 | `71.75;14.88;-29.38` | G85 | `72.72;11.88;0.75` |
| G7 | `-46.89;17.88;-51.39` | G50 | `48.35;12.28;-49.94` | G97 | `71.09;9.28;-18.43` |
| G15 | `35.67;16.28;-85.55` | G58 | `47.89;12.28;-75.08` | G104 | `64.05;6.28;37.76` |
| G33 | `-70.54;15.08;-74.57` | G66 | `-15.26;12.08;-8.81` | G105 | `42.26;6.28;38.44` |
| G34 | `-75.07;14.88;0.84` | G71 | `53.74;12.08;-19.36` | G124 | `51.82;6.08;50.46` |
| G37 | `-26.59;14.88;1.97` | G72 | `23.70;9.28;-19.72` | G125 | `-18.35;3.28;50.68` |
| G38 | `-50.30;9.28;1.98` | G78 | `35.31;11.88;37.89` | G5 | `-76.43;9.28;-44.46` |
| G75 | `76.45;12.08;-40.24` | G96 | `-77.14;9.28;-36.25` | G101 | `17.53;9.28;-28.86` |
| G130 | `59.59;3.28;50.54` | G133 | `-71.56;3.28;50.84` | | |

**Também no disco, sem Play:**
- Rodar de novo `antes/cena.py` + `antes/auditar.py` + `auditar2.py` na cena salva. O resultado tem de ser **0 casas** nas duas classes.
- Conferir, por grep, as malhas das cenas de setor da lista do item 5.
- Diff dos objetos e transforms da cena (item 6).

## 4. Veredito

- **APROVADO** só se os itens 1–7 passarem nas 27 casas, com os prints guardados.
- Qualquer triângulo ou faixa de outra cor, face piscando, degrau ou furo na colisão, setor sem a malha nova ou objeto fora da lista
  alterado = **REPROVADO**, com o motivo em `cq.md`.
- Se o defeito voltar numa 2ª rodada, vale a LEI l.1010–1012: refazer a laje dessas casas inteira, com gerador coerente, e não remendar.
