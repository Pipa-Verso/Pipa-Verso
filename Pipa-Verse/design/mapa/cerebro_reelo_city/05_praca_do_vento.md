# Praça do Vento (Bairro_Praca)

> Cérebro do mapa de Reelo City · bairro 05 · estado da cena `ReeloCity.unity` lida do disco em 03/12/2026.
> Coordenadas Unity: x = leste, z = norte, metros. "Local" = gerador do Blender (`tools/praca_vento`), com **Unity x = 771 + X,
> z = 40 + Y** (também vale para o gerador do Hall, `tools/historia/hall`).

## Resumo

A Praça do Vento é a grande praça de empinar pipa de Reelo City, "onde a gente empina de verdade", nas palavras do Digo. Ocupa
um quarteirão inteiro de **≈ 300 × 180 m**, cercado pela rua `Praca_Anel` (x 620…922, z −50…132). O centro fica em **(771, 40)**.
No meio está o **Campão**: um platô de grama e terra 2 degraus acima do piso intertravado. Em volta há canteiros com centenas de
árvores, bancos e postes de praça. Na borda norte fica o **Hall da Fama**, com a exposição dos campeões do Grande Rélo. Nos
cantos ficam uma **pista de skate** (noroeste), uma **quadra de basquete** com vestiário (nordeste), as **barracas** de bebidas,
cachorro-quente e conserto de pipa (leste), e um pergolado, uma praça redonda e a zeladoria (sudoeste). Em volta, casas da Vila
coloridas e, na esquina sudoeste, uma mansão murada com piscina.

No jogo, é o ponto de encontro da molecada (20 a 30 empinadores no Campão), cenário da missão 1.4 "O Hall" (Capítulo 1), do
marcador da missão 3.3 (Inscrição do campeonato) e de duas Missões Diárias.

**Atenção à caixa:** a caixa oficial do bairro (`_bairros_hoje`: x 547…925, z 23…279) não bate com a praça real. A praça vai de
z −50 a 132, e a parte de z 190…279 dessa caixa é a fileira sul de prédios do Parque Solto. Este arquivo descreve a praça real
e as quadras em volta. A zona de população usa o centro certo: (771, 40), meia-caixa 184 × 124 (`ZonasCidade.cs`).

## Como chegar

- **`Praca_Anel`**: rua local em retângulo em volta da praça (x 620 / 922, z −50 / 132), com placas R-19 de **30 km/h**.
- **Avenidas em volta:**
  - **Av. Leste** (x 562), a oeste, separa a Praça da Arena. As ligações `_7` (z −50), `_8` (z 52) e `_11` (z 130) cruzam com
    semáforo em (562, −50), (562, 52) e (562, 130).
  - **Avenida Central Reelo** (z 188), ao norte, separa a Praça do Parque Solto. As ligações `_12` (x 619), `_14` (x 762) e
    `_13` (x 920) cruzam com semáforo.
  - **Avenida Perimetral**, ao sul (z −130; ligações `_3` x 622 e `_4` x 764, com semáforo) e a leste (x 999; ligações `_9`
    z 58 e `_10` z 128, com semáforo).
- **Vizinhos:** Arena Reelo a oeste (do outro lado da Av. Leste), Parque Solto ao norte (do outro lado da Avenida Central),
  quadras de casas ao sul e a leste. A Vila fica ~770 m a oeste.
- **A pé:** o passeio intertravado é aberto em toda a volta. Para subir no Campão há duas escadarias (Sul e Norte); a rota
  direta da rua sul à rua norte tem ≈ 186 m, uns 93 s andando (memória `pipa-verse-praca-do-vento.md`).
- **GPS** (`pois_mapa.py`): "Praça do Vento (Campão)" (775, 36), "Hall da Fama" (765, 110), "Pista de skate" (665, 95),
  "Quadra de basquete" (885, 92).
- **NavMesh próprio:** `Navegacao_PracaVento`, assado com as áreas de pista e faixa (`Editor/NavMeshBairros`, 11/11).

---

## 1. Piso, Campão e escadarias

| Peça | Onde (x, z) | Como é |
|---|---|---|
| `Praca_piso` | x 625…917, z −45…125 | **Piso intertravado** do quarteirão inteiro, com meio-fio. É o chão "de verdade" da praça: o antigo `Passeio_do_campao` foi apagado em 26/11 porque piscava em cima dele. |
| `Praca_guia_pintada` | borda do quarteirão | Meio-fio pintado em listras **amarelo e grafite** (a cada 1 m). |
| `Campao_grama_terra` | x 674…877, z −19…91 | **O Campão**: platô de grama com manchas de terra batida (textura recortada da imagem de referência), **0,375 m acima** do passeio (2 degraus), com talude gramado de 1,4 m na borda. |
| `GramaCurta_Campao` | sobre o Campão | Grama curta 3D em lâminas curvas, com a cor tirada da foto do chão do Campão (shader `PipaVerse/GramaLamina`, tarefa T09 de 29/10). |
| `Escadaria_Sul` | (762; −14,6) | Acesso principal ao Campão pelo lado da rua sul: escadaria de **8 m de largura** com 2 degraus de pedra (0,1875 / 0,27) e laterais de pedra escura. |
| `Escadaria_Norte` | (770; 81) | Igual à Sul, de frente para o Hall da Fama. |
| `Asfalto_ruas` | x 587…955, z −83…163 | Asfalto da `Praca_Anel` e dos tocos das ligações. |
| `Quarteirao_01…12` | quarteirões vizinhos | Calçadas de 3 m com meio-fio dos quarteirões em volta (onde ficam as casas). |

## 2. Hall da Fama — `Hall_da_Fama`, pivô (770; 112), borda norte

**Prédio** (gerador `etapa_hall` em `gerar_praca.py`):
- **Corpo principal** (`Hall_corpo`): x ≈ 756…784, z ≈ 104…123 (28 × 19,4 m). Parede **laranja** (#d9773f) com 2 pavimentos:
  térreo de 4,2 m com janelas reais e 2º pavimento cenográfico, fechado, **creme** (#e7d6b8), com janelas aplicadas e platibanda.
- **Bloco central branco** (#efe8dc), mais alto, é o vestíbulo. Avança para o Campão (x ≈ 764,5…775,5, z ≈ 101,5…104) e tem
  **3 portas de vidro duplas** (`Hall_porta_vidro_1a…3b`, em x 766,5…773,5, z 101,6) com bandeira de vidro.
- **Marquise** sobre 4 colunas brancas, patamar de pedra com 1 degrau e **rampa 1:12** no lado leste.
- **Ala oeste** (`Hall_ala_oeste`, (751; 113), x ≈ 746…756): 1 pavimento de 4 m, laranja, telhado cerâmico de 4 águas. No
  desenho é a "sala de troféus e arquivo". Não tem exposição montada.

**Como se entra** (`JogoHall.cs`): as folhas de vidro são sólidas. Em cada uma das 3 portas (x 767, 770 e 773) há um **"E entrar
no Hall da Fama"** na calçada do alpendre (z 100,6) e um **"E sair"** do lado de dentro (z 102,6). A transição é igual à das
lojas (escurece e o jogador aparece do outro lado). Lá dentro a câmera fica presa nas paredes (`CameraInterior`). O sol e o céu
continuam, porque o Hall fica no próprio mapa. O salão vai de x 756,25 a 783,75 e de z 104,25 a 123,5. O Digo que estiver
junto entra e sai junto.

**Exposição** (`Hall_Exposicao`, gerada por `tools/historia/hall/gerar_hall.py`; Bíblia Mestra, Cap. 1, Missão 1.4):
- **Título** na parede do fundo (norte, z ≈ 123): "**HALL DA FAMA · GRANDE RÉLO DE REELO CITY**", em letras laranja sobre um
  painel azul-escuro (`Titulo_Hall`, `Painel_Titulo`).
- **Painel de exposição** vermelho-tijolo com friso dourado cobrindo a parede do fundo (`Painel_Exposicao_Fundo`, `_Friso`).
- **7 quadros de campeões** (`Foto_0…6`, `Foto_Moldura_*`, `Placa_*`), cada um com um spot em cima. As fotos são renders de
  NPCs reais do jogo posando com pipas na cor da equipe (T13, 21/10), com fundo do mirante da favela ou do Campão com o Centro
  atrás. As mais antigas têm um leve desbotado de época:
  1. **Os Ventania**: Campeão do Grande Rélo 1998, pipas vermelhas, 5 pessoas.
  2. **Linha Fina da Vila**: 2003, amarelas, 4 pessoas.
  3. **Céu de Lata**: 2007, azuis, 6 pessoas.
  4. **Rabiola Brava**: 2011, verdes, 5 pessoas.
  5. a 7. **Linha de Frente**: 2019, 2021 e 2023, pipas pretas, 4, 5 e 6 pessoas, sempre com o mesmo núcleo de jogadores.

  (Os nomes e anos foram uma proposta do gerador; as equipes são fictícias.)
- **8º quadro, o espaço reservado** (`Reservado_Moldura`, `_Fundo`, `_Placa`, em x 781,1): moldura **dourada vazia**, sem foto
  de propósito ("o único que não pode ter foto é o do próximo campeão", Eduardo), com a placa "**Próximo campeão — Grande Rélo
  de Reelo City**" e um spot dourado. `Ponto_Reservado` (781,1; 122,3) é onde o Digo para e aponta. Pelo comentário do gerador,
  o Capítulo 11 põe o nome ali.
- **Pipas antigas nas paredes laterais:** 9 na parede oeste e 4 na leste (`PipaRealista_Pipa_Oeste/Leste_*`), com rabiola e em
  alturas variadas.
- **4 pedestais com vitrine de vidro** no meio do salão (x 763, 768, 773 e 778; z 114), cada um com uma **Pipinha Dourada**
  (`Pipinha_Dourada_0…3`) e placa dourada.
- **7 bandeirolas** nas cores das equipes campeãs, penduradas do teto (z 110). **Tapete vermelho** do vestíbulo até a parede dos
  campeões. Iluminação: 3 `Luz_Salao` + 8 spots (`Luzes_Hall`).

**Na história** (`cap01.json`, missão 1.4 "O Hall"):
1. O Digo chama: "Bora passar na Praça do Vento. Quero te mostrar uma coisa. Te encontro lá na porta do Hall."
2. Ele espera em `hall_porta_digo` (768,5; 98,6). O objetivo é "Encontre o Digo na porta do Hall da Fama, na Praça do Vento",
   em `hall_porta` (770; 97,5).
3. Na porta ele diz: "O Hall da Fama. Tudo quanto é campeão do Grande Rélo tá aqui dentro: as pipas, as fotos, os nomes."
4. Os dois entram, ele segue até `hall_reservado` (780,4; 120,6), olha para `hall_parede_campeoes` e diz: "Tá vendo esse espaço
   vazio? É do próximo campeão do Grande Rélo." / "Um dia nós vai colocar nosso nome aí."

## 3. Pavilhão de Inscrição — `Pavilhao_inscricao`, (790,5; 93,5)

- Pérgola de **madeira** de 10 × 7 m e 3,1 m de altura, com cobertura de **policarbonato**, perto do Hall e de frente para o
  Campão (`Pavilhao_estrutura`).
- Tem um **balcão de inscrição** de madeira (1,05 m) e um **painel do chaveamento** azul-escuro (#2b3f6b) voltado para o Campão.
- É a **Inscrição do campeonato**. Ali fica o marcador **L** da missão **3.3 "Quem filma também joga"** (Lekinho), em (791, 94)
  (`marcadores.json`). Pisar no marcador ainda mostra "em breve".

## 4. Pista de skate — `Pista_skate`, (665,5; 95), canto noroeste

O deck é de concreto e ocupa x 642…689, z 73…117,5 (`Skate_deck`).

| Peça | Onde (x, z) | Como é |
|---|---|---|
| `Skate_bowl` | (657; 106) | Bowl de fundo plano com transição de raio 2 m e coping de tubo metálico. |
| `Skate_quarter_sul` / `_leste` | (647; 76,9) / (685,1; 111) | Quarter pipes de raio 2,4 m, 1,6 m de altura, com deck de 1,5 m e coping. |
| `Skate_funbox` | (668; 90) | Funbox central com duas rampas. |
| `Skate_ledge_1` / `_2` | (654; 83) / (678; 106) | Caixotes (ledges). |
| `Skate_corrimao_reto` | (676; 80,5) | Corrimão reto. É trilho de grind (`Grind_rail_Skate_corrimao_reto`). |
| `Skate_plataforma_degraus` | (649; 79,5) | Plataforma com 3 degraus (0,1875 / 0,27) e corrimão de borda. |
| `Skate_mureta` | (665; 117,3) | Mureta de contenção de 0,45 m nos lados da rua (norte e oeste). |

- Ao sul da pista há 3 bancos de frente para ela (z ≈ 70).
- Manobras pelas teclas 1–4 e grind nos trilhos (`Skate.cs`). A pista tem obstáculo de NavMesh. Fonte: `gerar_praca.py`
  `etapa_skate`, memória `pipa-verse-bicicletaria-skate.md`.

## 5. Quadra de basquete e vestiário — `Quadra_basquete`, (881; 98), canto nordeste

- `Quadra_piso_tabelas`: base **verde** (#4e8a6a) de 19 × 32 m e quadra **azul** (#3f6aa8) de 15 × 28 m. Garrafões e círculo
  central **vermelhos** (#c8483a), linhas brancas e linha de 3 pontos com arco de 6,75 m. **2 tabelas** em poste metálico: tabela
  de 1,80 × 1,05 m, aro a 3,05 m.
- `Quadra_alambrado`: alambrado de 4 m só atrás das tabelas, com retornos de 5 m nos cantos. As laterais são abertas.
- `Vestiario_quadra` (892; 75,5): casinha **amarela** (#f0c040) de 13 × 9 × 3,2 m, ao sul da quadra, com platibanda, 2 portas
  cinzas na face oeste, janelas e caixa d'água em cima. É vestiário e depósito.
- Há bancos a oeste da quadra, de frente para ela.

## 6. Barracas e mesas (lateral leste)

Cada barraca é um quiosque com fundo e laterais de 2,6 m, **bancada de 1,05 m voltada para o oeste** (para o passeio) e porta
lateral de 0,9 m.

| Barraca | Onde (x, z) | Como é |
|---|---|---|
| `Barraca_cachorro_quente` | (900,5; 55,0) | 4 × 5 m, paredes **amarelas**, cobertura de **lona amarela** de 2 águas |
| `Barraca_bebidas` | (905,0; 35,2) | 4 × 5 m, paredes **creme**, **telha metálica** inclinada |
| `Barraca_conserto_pipa` | (907,0; 22,4) | 4 × 6 m, paredes de lona branca, **tenda listrada vermelha e branca** em pirâmide |
| `Mesa_barracas_1…5` | (896; 30,5), (896,5; 24,5), (892; 27,5), (897,5; 17), (892,5; 20) | Mesas redondas de madeira com 4 banquinhos (assento a 0,48 m). As mesas 1 e 4 têm **guarda-sol** (amarelo/vermelho e branco). |

- Estas barracas são o modelo copiado para a praça da Arena (`PovoarArena`).
- Os moradores vêm comprar e sentar pela agenda (`AgendaNpc` → `LugaresCidade.Barraca`/`Banco`). As fontes não citam vendedor
  fixo nas barracas da Praça.

## 7. Canto sudoeste: pergolado, praça redonda e zeladoria

- **Pergolado** (`Pergolado`, (647; −15)): madeira, 10 × 7 × 3 m, com vigas e ripas. Embaixo há **2 mesas com bancos**
  (`Pergolado_mesa_1/2`).
- **Praça redonda** (`Praca_redonda`, (667; −26)):
  - círculo de **11 m de raio** com piso de concreto e dois anéis de intertravado;
  - no centro, um **canteiro-banco de pedra** (raio 3 m, mureta de 0,48 m que serve de assento) com uma **árvore grande** de 10,5 m;
  - **4 postes de globo** e **8 bancos** em volta (`Praca_redonda_banco_1a…4b`).
- **Zeladoria e banheiros** (`Zeladoria_banheiros`, (633; −37)): casinha **creme** de 8 × 7 × 2,9 m com telhado cerâmico de
  4 águas, 2 portas cinzas e 1 janela.

## 8. Jardineira sudeste — `Jardineira_sudeste`, (863,8; −23,8)

Jardineira elevada de **pedra** de 16 × 7 m com cantos arredondados. A mureta de 0,48 m serve de assento. Em cima, terra e
**2 palmeiras** de 5,5 m (`Jardineira_palmeira_1/2`). As flores do gerador não estão na cena.

## 9. Vegetação e mobiliário do passeio

- **Canteiros** (`Canteiro_*`, ×48): mureta de 0,30 m. São as ilhas verdes do desenho em volta do Campão.
- **Árvores:** `Arvore_*` ×233, modelos do jogo `arvore_media`, `media2` e `grande`, de copa densa. Ficam dentro dos canteiros,
  na metade norte (z 24…123) e na sul (z −42…22). `Palmeira_*` ×19. `Arvore_rua_*` ×36 nas calçadas.
- **Postes:** `Poste_praca_*` ×36, a 0,7 m da borda do Campão, a cada ~20 m. `Poste_rua_*` ×53, postes de rua de 9 m, com o
  braço para a rua.
- **Bancos:**
  - `Banco_passeio_*` ×24: de costas para o canteiro e de frente para o Campão, a cada ~13 m.
  - `Banco_*` ×14: voltados para o skate, para a quadra, para as barracas, para o acesso sul e para a frente do Hall.
- **Lixeiras** (`Lixeira_*`, ×16).
- **Rede elétrica:** postes de energia com luminária LED nas calçadas (`PosteRE_simples_lum_*`).

## 10. Quem fica na Praça (NPCs e vida)

- **Empinadores:** de **20 a 30 crianças** empinando no Campão, em duas fileiras de ~52 m ao longo da borda de onde vem o vento,
  em volta de (775; 0,4; 36) (`Missao.cs` → `GarantirPracaViva`, grupo 0). É "onde a molecada corta entre si". Há também um
  **cachorro dormindo** perto, em (766; 42). Mais **soltos** empinam nas calçadas das ruas da Praça (`PovoarSoltos`).
- **Piqueniques e cachorros** (`PovoarArena/PracaDoVento`, marcadores que viram moradores no Play):

| Quem | Onde (x, z) | Detalhe |
|---|---|---|
| Piquenique 2 (`Piquenique_2`) | (768,2; 47,3) | Toalha atoalhada com Pai, Mãe, Filho e Filha, no Campão |
| Piquenique 3 (`Piquenique_3`) | (742,9; 53,4) | Toalha xadrez com a mesma família-modelo |
| Moço com o cachorro | (736,0; 30,3) | Base "Malandro da praça", com um **pastor-alemão**, passeando |
| Senhor com o cachorro | (748,4; 13,6) | Base "Seu Zé (idoso)", com um **vira-lata**, passeando |
| Menina com o cachorro | (766,0; 23,3) | Base "Adolescente do campinho", com um **chihuahua**, brincando |

- **Moradores, carros e cães** (`PovoarCidade.cs`): Praça com 6 moradores + 6 novos, 12 carros e 4 cães.
- **Missões Diárias** (`RegrasDiarias.cs`, `JogoDiarias.cs`):
  - Quinta: "**O cachorro na Praça do Vento**". "Ele foi para a Praça do Vento, perto dos bancos."
  - Sábado: "**Chamar o filho na praça**". "O Lucas está na Praça do Vento, perto dos bancos."
- **Falas do Digo gravadas** (`VozDigo.cs`, do treinamento da demo antiga): "Bem-vindo à Praça do Vento: aqui é onde a gente
  empina de verdade" e "Agora você é da Praça do Vento".
- **Fauna:** borboletas e pássaros (`FaunaCidade`).

## 11. Casas em volta da Praça

As casas comuns estão listadas uma a uma em `inventario/casas.md`. Desde 12/11 (O12I), as casas pesadas da Praça (`Praca_Casa1`)
foram trocadas por **casas da Vila** (tipos 1, 2 e 3), grupo `CasasNova_VilaPraca`. As cores são as 5 variantes (c1 coral, c2
mostarda, c3 azul-claro, c4 verde-claro, c5 rosa) ou a original. Os lotes que sobraram são quintal gramado.

**Zona "Praça do Vento" (87 casas, metade norte e oeste):**

| Rua | Casas | Modelos | Onde |
|---|---|---|---|
| Praca_Anel | 35 | Casa1 ×12, Casa2 ×13, Casa3 ×10; 7 coral, 7 mostarda, 7 rosa, 7 originais, 6 verde, 1 azul | lado oeste (x ≈ 609, z 24…110) e fileira norte (z ≈ 141, x 634…897), de frente para a praça |
| Avenida Central Reelo | 28 | Casa1 ×13, Casa2 ×12, Casa3 ×3 (7 azul, 7 rosa, …) | z ≈ 163, x 587…891, de frente para a avenida (costas para a praça) |
| Ligacao_8 / _11 / Av. Leste | 5 / 5 / 5 | Casas 1–3 | lado oeste, x 586…609 |
| Ligacao_14 / _12 / _13 | 4 / 3 / 2 | Casas 1–3 | z ≈ 163 |

**Quadras ao sul, sudeste, sudoeste e leste da praça** (zonas "Quadras ao … de Praça do Vento" no inventário):
- **Sul (50):** Avenida Perimetral 21 (z −111…−93), Praca_Anel 16 (fileira sul, z ≈ −61), Ligacao_4 13.
- **Sudeste (67):** Avenida Perimetral 32 (x 846…981), Praca_Anel 31 (x 824…958), Ligacao_9 4.
- **Sudoeste (16):** Praca_Anel 9, Av. Leste 6, Ligacao_3 1.
- **Leste (24):** Perimetral 7, Ligacao_10 6, Praca_Anel 5, Ligacao_9 3, Ligacao_13 2, Av. Central 1.

### A Mansão da Praça (casa especial)

- **Objeto:** `CasaNova_Praca_0521_Praca_Casa2_LP_c2`, no grupo `CasasNovas/Praca`, em **(597,6; −76,0)**, giro −90°.
- **Onde:** **esquina sudoeste**, entre a Av. Leste (x 562) e a `Ligacao_Praça do Vento_3` (x 622), ao sul da praça. No
  inventário cai na zona "Quadras ao sudeste de Arena Reelo".
- **Como é:** modelo Casa2 da Praça em versão leve (1,04 M → 305 mil triângulos). **Terreno murado de 37 × 30 m com piscina e
  gramado**, parede **amarelo-mostarda** (#f2c14e). A grama do lote é a textura fotográfica Grass004 (ambientCG), aprovada em
  18/10 ("Agora sim") depois de uma versão reprovada por "parecer PSX".
- **Uso no jogo / quem mora:** sem descrição nas fontes.
- Há outras 3 mansões iguais (rosa, azul e mostarda) ao norte do Parque Solto (ver `06_parque_solto.md`).

### Fileira sul de prédios do Parque (vizinha ao norte)

Do outro lado da Avenida Central (z 188), os prédios `Predio_001…018` do Bairro_Parque (z ≈ 223–227) formam a frente sul do
Parque Solto. Estão descritos em `06_parque_solto.md`.

---

## Lacunas e observações

- A caixa oficial do bairro (z 23…279) corta a metade sul da praça e inclui prédios do Parque. A praça real é x 620…922,
  z −50…132.
- **Ala oeste do Hall** (sala de troféus e arquivo) e **2º andar do Hall:** sem interior. A exposição fica só no salão principal.
- Flores da jardineira e reservas do interior do Hall (mural da história, balcão de recepção): estão no gerador, mas não na
  cena.
- **Mansão:** nenhuma fonte diz quem mora ou se tem uso em missão.
- As barracas da Praça não têm vendedor fixo nas fontes; só as cópias da Arena têm.

## Fontes consultadas

- `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\por_bairro\Praça_do_Vento.txt`, `Entre_bairros.txt`, `arvore.txt`, `cena.json`, `eixos.json`
- `D:\Pipa Verse\Pipa-Verse\tools\praca_vento\gerar_praca.py`, `praca_lib.py`
- `D:\Pipa Verse\Pipa-Verse\tools\historia\hall\gerar_hall.py`, `imagens_hall.py`
- `D:\Pipa Verse\Pipa-Verse\tools\agentes_21-10\T13_hall_fotos\PEDIDO.txt`, `ENTREGAS.json`
- `D:\Pipa Verse\Pipa-Verse\tools\agentes_21-10\T09_grama_praca\grama3d\unity\t09l_aplicar.cs`
- `D:\Pipa Verse\Pipa-Verse\tools\ue\rs\o12i_trocar_todas.cs` (troca das casas da Praça, 12/11)
- `D:\Pipa Verse\Pipa-Verse\tools\uniao\unity\cidade.json` (limites das malhas)
- `D:\Pipa Verse\Pipa-Verse\tools\malha\unity\malha_viaria.json`
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\JogoHall.cs`, `JogoCapitulo1.cs`, `JogoDiarias.cs`, `Diarias\RegrasDiarias.cs`, `Demo\Missao.cs`, `Demo\VozDigo.cs`, `Mundo\PovoarCidade.cs`, `Mundo\AgendaNpc.cs`, `GTA4\Populacao\ZonasCidade.cs`, `Skate.cs`
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Editor\PovoarArena.cs`
- `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Historia\capitulos\cap01.json`, `pontos.json`, `marcadores.json`
- `D:\Pipa Verse\Pipa-Verse\tools\mapa\pois_mapa.py`
- `D:\Pipa Verse\Pipa-Verse\design\mapa\cerebro_reelo_city\inventario\casas.md` e `casas.json`
- Memórias em `C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\`: `pipa-verse-praca-do-vento.md`, `pipa-verse-casas-novas.md`, `pipa-verse-historia-relo.md`, `pipa-verse-marcadores-gta.md`, `pipa-verse-empinadores-lotados.md`, `pipa-verse-bicicletaria-skate.md`, `pipa-verse-mapa-gps.md`, `pipa-verse-reelo-city-unida.md`
