# t12 — interior dos prédios aparecendo/pesando de fora (vídeo `C:\Users\Usuário\Desktop\Prédio.mp4`, 12/11/2026)

## STATUS: PRONTO PARA APLICAR (FASE A) + PROVA PRONTA (FASE B) — ainda NÃO aplicado, NÃO visto no Play
O Unity está disputado. Pelas regras eu não esperei a fila: o coordenador aplica e prova com os comandos abaixo.

## O que o Eduardo pediu (fala do vídeo)
"Nesse prédio aqui, ele está sendo renderizado lá dentro, a interna; não precisa renderizar; se a gente não entrou no prédio, não
precisa renderizar a parte de dentro do prédio, porque senão só pesa. E olha essa galera em cima do banco aqui, bugada ... isso daqui
é por dentro, não podia aparecer por dentro do prédio."

## Qual é o prédio (quadros `videos/predio/quadros/q_0010, q_0040, q_0046`)
- Térreo vermelho de loja do Centro, com dois vãos de vitrine. Pela vitrine aparece a sala de dentro: parede rosa, quadro de avisos
  ("Linha ... da Vila"), lâmpada acesa e piso cinza de tatame.
- É um dos 5 prédios do Centro que têm interior montado pelo gerador do Centro (memória pipa-verse-centro: "5 interiores").
  O mais provável é o **Predio_Q4_015** (Sede da Linha de Frente: Tatame, Quadro_avisos, Quadro_negro, Lampada, Divisorias).
  Os outros 4 têm o mesmo defeito: Q9_013 (loja de roupas), Q21_045 (loja de pipas), Q7_024 (lanchonete) e Q4_018 (oficina).
- Onde procurei:
  - Cena `ReeloCity.unity` lida do disco (parser `t25_predios/cena_parse.py`), com a árvore e os componentes de cada objeto.
  - Interiores/Interior_* e Lojas_Reelo da Vila, Lojas_Rodas, Bairro_LajeNova, Praca, Parque e CasasNovas (estes não têm interior).
  - Código: JogoInteriores.cs, DistanciaDeCorte.cs, StreamingSetores.cs, tools/web/WebCorte.cs e WebSetoresCenas.cs.

## Causa
- As peças do interior (móveis, divisórias, lâmpadas, prateleiras, balcão, caixa registradora...) são filhas soltas do `Predio_Q*`.
  Ficam sempre ligadas, e nada liga ou desliga essas peças pela posição do jogador.
- A vitrine do térreo (`Vitrines_vidro`, material `Vidro_vitrine_transp`, alfa 0,22) é transparente. Por isso a sala aparece de longe.
- O corte por camada da build otimizada (`WebCorte`, 50 m) não pega essas peças. Ele só corta nomes como `Interior_Detalhes`/`Luzes_Interior`.
- Medido na cena:
  - 108 renderizadores internos com 308 submalhas (draws) nos 5 prédios: Q9_013 19/83, Q21_045 23/68, Q4_018 25/63, Q7_024 22/53, Q4_015 19/41.
  - Algumas peças são pesadas. A malha `Interior_LojaPipas.asset` tem 16 MB, Caixa_registradora tem 9 materiais e Cones_linha tem 8.
- Lojas de vitrine da Vila e as Lojas_Rodas:
  - `SM_Interior_Detalhes_*`, `Luzes_Interior` (3 luzes pontuais por loja), `Pipas_Realistas` e `Barbearia_Interior_T22` (243 peças com LOD) ficavam sempre ligados.
  - Isso acontecia mesmo com a sala `Interior_*` já desligada a 40 m pelo JogoInteriores.

## O que fiz (arquivo NOVO, nenhum .cs existente editado, nenhuma cena gravada)
O arquivo é `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/InterioresPredios.cs`. A cópia de trabalho está em `t12_interior_predio/InterioresPredios.cs`.
Ele nasce sozinho (`RuntimeInitializeOnLoadMethod` + `sceneLoaded`) quando carrega uma cena com esses prédios.
Acha as peças só pelo nome, no núcleo e nas cenas de setor do streaming, e solta o que descarregou.

**Prédios do Centro (`Predio_Q<n>*` que têm peça fora da casca)**
- A casca fica sempre: Corpo, Janelas, Terreo_lojas, Batentes, Vitrines_vidro, Piso, Porta, Toldos, Sacadas, CaixaDagua, CasaMaquinas e EscadaMao.
- O resto é interior. Fica **desligado** (SetActive false) enquanto o jogador e a câmera estão fora.
- Liga quando o jogador está a ≤ 3,5 m da porta ou dentro do térreo (caixa do Corpo, até 4,5 m de altura). Também liga se a câmera está dentro do térreo.
- Desliga ao passar de 6 m da porta. A folga é para não piscar.
- A oficina Q4_018 não tem malha de porta, só o vão. Nela a "porta" é a frente das vitrines.
- Com o interior desligado, a vitrine troca para o vidro **opaco** da própria fachada (`Vidro_vitrine`, o mesmo das portas e batentes).
  - De fora não aparece nem a sala vazia nem "o lado de dentro".
  - Ao chegar na porta, ela volta a ser transparente.

**Lojas de vitrine (Vila e Lojas_Rodas)**
- `SM_Interior_Detalhes*`, `Luzes_Interior`, `Pipas_Realistas` e `Barbearia_Interior_T22` seguem a mesma regra das salas `Interior_*`: ligam a 30 m e desligam a 40 m.
- Essas lojas têm vitrine de vidro que o Eduardo aprovou, então ela continua transparente. De perto a loja aparece igual.
- As salas `Interiores/Interior_*` continuam com o JogoInteriores (não mexi).

**Cuidados**
- Só mexe no que estava LIGADO ao carregar.
- `InterioresPredios.Desligado = true` volta ao comportamento antigo. A prova usa isso para medir antes e depois.

## Item (2): a "galera em cima do banco"
É o mesmo caso do t16 (quadros q_0028, q_0040): moradores em pé em cima de um banco de madeira na calçada, com poste de globo.
- A causa é a mesma: o pé usava o assento como chão e o NavMesh passava por cima do banco.
- O conserto já está aplicado pelo t16 (PesNoChaoNpc/LugaresCidade, APLICADO 13:25).
- Aqui não fiz nada para isso, para não duplicar. A prova do t16 cobre esse item.
- Efeito do t12 junto: os bancos de DENTRO da lanchonete e da sede (Banco_madeira*) ficam desligados quando o jogador está fora.
  - No editor, o LugaresCidade não os registra como lugar de sentar, porque o scan dele só vê renderizador ligado.
  - Na build, os lugares vêm do pacote do pipeline. Lá um morador ainda pode ir sentar lá dentro, mas de fora não aparece (a vitrine fica opaca).

## Sobreposição
- **t25**: faces faltando / prédio 93_mega. O t25 mediu 0 face sumindo no Q9_013, então não é o mesmo defeito.
- **t23**: brilho "chromium" + interna do prédio. Se a parte "interna" do t23 for este mesmo pedido, já está coberta aqui. Avisar o t23 para não duplicar.
- **t07**: LOD das janelas. Não mexo em `Janelas`/`Batentes`, só uso o material deles.

## FASE A — aplicar (coordenador, com a trava, SEM Play, ~1–2 min)
`bash "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t12_interior_predio/aplicar.sh"`
- Confere play=False e copia o .cs novo.
- Faz Refresh, espera compilar e procura `error CS` no Editor.log. Se o erro for do arquivo, apaga o arquivo e recompila sozinho.
- Escreve "APLICADO <hora>" aqui e solta a trava.
- Compilação já conferida fora do Unity (Roslyn do 6000.3.25f1 contra o Assembly-CSharp atual): 0 erros no InterioresPredios.cs e no t12_prova.cs.

## FASE B — prova (Play já aberto com a cidade, ~1,5 min)
`bash rs.sh t12_prova.cs 60` (pasta tools). O FIM sai em `t12_interior_predio/prova.txt`.
Para cada um dos 5 prédios:
- fora a 8 m da porta, ANTES (tudo ligado) × DEPOIS: batches, setpass, draws e triângulos (UnityStats), mais foto;
- na porta, por dentro: interior ligado e vitrine transparente, mais foto;
- saiu (8 m): interior desligado.

Fotos em `t12_interior_predio/fotos/t12_<prédio>_{antes_fora,depois_fora,dentro}.png`. Põe a hora 16h20, como no vídeo, e devolve hora e jogador no fim.
- **Só funciona num Play iniciado DEPOIS do APLICADO.** O componente nasce no carregamento da cena.

## Arquivos
- Novo: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/InterioresPredios.cs` (depois do aplicar).
- Scripts: `tools/agentes_12-11/t12_interior_predio/aplicar.sh`, `tools/ue/rs/t12_prova.cs`.
- Cena: não alterada. Save: não usei.
- Antes: não há arquivo antigo a copiar (arquivo novo). O aplicar.sh copia para `antes/` se por acaso já existir.
APLICADO 21:07 (InterioresPredios.cs novo em Scripts/Mundo, compilado com 0 error CS; sem Play, sem cena)

## Fase B (22:00) — veredito: FALHOU em 1 de 5 (Q4_018); números válidos, fotos INVÁLIDAS
- As fotos `fotos/t12_*_{antes_fora,depois_fora,dentro}.png` não servem: as 15 mostram o Digo e o diálogo "Esse é o Marreco..." (câmera presa).
- Os números do `prova.txt` valem, porque são lidos do estado e não da câmera. Fora, a 8 m: interior ativo 0/N e vitrine opaca em Q4_015, Q21_045,
  Q9_013 e Q7_024. Na porta: N/N e vitrine transparente. Ao sair: 0/N. Triângulos a 8 m: −225 mil (Q4_015), −142 mil (Q21_045), −259 mil (Q9_013),
  −200 mil (Q7_024) e −108 mil (Q4_018). As 288 peças internas somam 818 mil triângulos, todas desligadas fora. Batches: −11 a −108.
- FALHOU: no **Predio_Q4_018** (oficina) a lista mostra `0 vitrines`, e fora a 8 m ficou `vitrine Vidro_vitrine_transp` com o interior desligado.
  Ou seja, de fora se vê a sala vazia, que é exatamente a queixa. Causa: `InterioresPredios.cs`, `RegistrarPredio` (ver linhas ~140–150).
  O vidro opaco é procurado só em Batentes/Janelas/Terreo_lojas. O Q4_018 não tem Terreo_lojas, e o Batentes.002 só tem Esquadria_escura,
  então `fechado == null` e a vitrine não é registrada.
- Rodada 2: `rodada2/InterioresPredios.cs` com edição mínima: +1 função `VidroOpaco()` (o `Vidro_vitrine` opaco já carregado na cena) e +1 linha.
  Compila com 0 erros. `rodada2/aplicar.sh` usa a trava do arquivo, confere a base das 23:00, guarda cópia em antes/ e desfaz se der erro.
  Prova `tools/ue/rs/t12_prova2.cs`: fecha o diálogo, chão seco, fotos `t12p2_*`. Precisa de Play novo depois do aplicar. Ver `rodada2/ORDEM.txt`.
APLICADO rodada2 23:47 — InterioresPredios.cs: vidro opaco de reserva (Q4_018)

## Fase C (00:00) — veredito: PASSOU
- O vidro de reserva foi aplicado; `prova2.txt` traz `Predio_Q4_018:desligado(25 peças, 1 vitrines, 1 portas)`.
- Nos 5 prédios: fora a 8 m, `interior ativo 0/N | vitrine Vidro_vitrine`; na porta, `N/N | Vidro_vitrine_transp`; ao sair, 0/N.
  Triângulos fora: −304 mil (Q4_015), −403 mil (Q21_045), −276 mil (Q9_013), −351 mil (Q7_024) e −327 mil (Q4_018).
- Fotos válidas, sem o diálogo:
  - `fotos/t12p2_Predio_Q4_018_antes_fora.png`: pela vitrine aparecem a sala e os móveis (a queixa).
  - `..._depois_fora.png`: vitrine opaca, sem nada por dentro.
  - `t12p2_Predio_Q4_015_dentro.png`: na porta, a sala aparece (tatame, quadro, ventilador).
- Observação, que não é deste tópico: no Q4_018 a vitrine opaca mostra o serrilhado das sombras nas bordas, o mesmo das janelas de cima
  (qualidade de sombra = t14/t20).

## Rodada LP (15/11/2026) — prédios low poly (O12G) — PROVA PRONTA, ainda NÃO rodada no Play
- Os 5 prédios com interior (Q4_015, Q21_045, Q9_013, Q7_024 e Q4_018) NÃO foram trocados e continuam na cena (`rodada_lp/interiores_lista.txt`).
  Os 82 `LP_*` são só casca. O nome `LP_...` não casa com `InterioresPredios.EhPredio` (`StartsWith("Predio_Q")`).
- Análise fora do Unity (`t07_janelas_predios/rodada_lp/lp_glb_analise.py`), nos 83 LP:
  - **127.796 raios de fora para dentro em cada nível (LOD0 e LOD1): 0 bateram em face de costas e 0 atravessaram**;
  - nenhum material transparente. O guarda-corpo usa recorte (fila 2450).
  - Ou seja, não há por onde ver o vazio de dentro.
- A prova confirma isso com as malhas carregadas dos setores. Ela também reconfere o InterioresPredios nos 5 prédios antigos, inclusive se o `LP_203` tampa a porta do Q4_015.
- Prova: `bash tools/agentes_12-11/t12_interior_predio/rodada_lp/prova.sh`, que roda `tools/ue/rs/t12_prova_lp.cs` (0 erros CS).
  O resultado sai em `rodada_lp/registro.txt` (`T12_LP=PASSOU|FALHOU`), com as fotos em `rodada_lp/fotos/t12lp_*`. Não há aplicar.sh.

## Rodada LP2 (16/11/2026) — análise da fase P (T12_LP=FALHOU)
- Casca dos 82 LP: PASSOU (91.550 raios, 0 de costas, 0 atravessando, 0 transparentes, nenhum LP no InterioresPredios).
- "dentro da casca 17" (só informativo): 16 são `LOD1_medio`, a cópia do PRÓPRIO prédio no anel médio (o mesmo falso positivo do o12k).
  O outro é `Chao_grama_cidade_c_-5_4`, o chão de grama sob o `LP_residencial_a_beira-mar`. Nenhum dos dois é defeito. A lp2 ignora `*_medio`.
- O que falhou: `Predio_Q21_045` (loja de pipas). Na porta, o interior continuou "desligado" e a vitrine ficou opaca. Os outros 4 ligaram.
  - Não tem relação com os LP: nenhum LP fica na linha da porta. O `Poste_031` está na frente da porta, mas isso só é anotado e não reprova.
  - Em 13/11 a mesma conta passou, com o jogador em (350,1; 0,2; 428,5).
  - No Editor.log da fase P não há nenhuma ativação das peças do Q21_045, mas há das peças do Q4_018, Q7_024 e Q9_013. Ou seja, o InterioresPredios não ligou.
  - A prova não registrava onde o jogador ficou, então não dá para saber se é defeito ou medidor.
  - No setor (Perto_7_8) a estrutura é igual à dos outros: Corpo/Porta/Vitrines com renderer e caixa de 13,6 x 17,2 x 21 m.
- Por isso, sem aplicar.sh: nada comprovado para corrigir.
  `rodada_lp2/prova.sh` → `tools/ue/rs/t12_prova_lp2.cs` (0 erros CS) repete a prova com diagnóstico na porta: posição real × pedida, até 5 s de espera e as entradas internas do InterioresPredios (caixa, portas, jogador dentro). No fim classifica DEFEITO × MEDIDOR. Foto nova: `t12lp2_Predio_Q21_045_fora_8m.png`.
