# TAREFA 5: lojas separadas por categoria, pipa grátis e carretéis de quebrada (18/11/2026)

## Causa
- A Reelo Pipas tinha só as abas "Pipas e peças" e "Manobras", com baús, carretéis, linhas, peças e pipas misturados.
- Não existia nenhuma pipa grátis. As pipas custavam de 1.050 a 3.800 RC, e quem tinha 450 RC não comprava nenhuma.
- Os carretéis eram todos o mesmo modelo (carretilha/"halteres" de madeira) em níveis diferentes.

## O que mudou
1. **Abas por categoria**
   - Reelo Pipas: **Pipas · Baús · Carretéis · Linhas · Peças · Manobras**. O "Vender" de cada item fica na aba do tipo dele.
   - Reelo Wear: **Masculino · Feminino · Bonés · Mochilas**. Os bonés e as mochilas saíram do meio das roupas.
   - Reelo Bikes e Reelo Skate já tinham Manobras, Peças, Visual e Serviços: ficaram como estavam e foram fotografadas.
2. **Pipa quadrada básica GRÁTIS**
   - Fica no topo da aba Pipas.
   - Com o jogador sem pipa inteira na bag, o botão é "Pegar grátis": a pipa vem montada e equipada. O nível acompanha o carretel equipado.
   - Com o jogador já tendo pipa, o botão fica "Já tem pipa na bag", desligado.
   - Ela não desmonta nem vende, então não vira dinheiro grátis. Quando a grátis se perde, ela some e o jogador pega outra.
3. **Preços das pipas**
   - As 44 pipas-modelo agora custam 25% do preço antigo: de 260 a 950 RC. A aba Pipas vai da mais barata para a mais cara.
   - Com 450 RC o jogador compra as de plástico (260–290) e as quadradas de seda (350–440).
   - A mesma regra foi posta no gerador `preparar_unity.py`.
4. **Carretéis de quebrada**
   - Nível 1 = **Latinha** (269 ml). Nível 2 = **Garrafa PET** cortada. Nível 3 = **Lata de leite**. Nível 4 em diante = **Carretilha**, o modelo aprovado de sempre, que a animação do recolher usa.
   - Os três novos têm o mesmo cabo e a mesma manivela do carretel aprovado, então as poses aprovadas (segurar na loja, empinar, recolher) continuam iguais.
   - Os três foram APROVADOS pelo Eduardo no Blender.
   - Cada um tem ícone e modelo, e aparece na mão do avatar na loja e na mão do jogador empinando.
   - A latinha também substitui o carretel antigo dos NPCs empinadores.
5. **Carretel antigo APAGADO**: `Assets/PipaVerse/Acessorios/carretel`. A cópia está em `tools/pedidos_2026-11-18/t5/antes/`.
6. **Ícones das pipas-modelo**: o ícone mostra só a pipa, sem a rabiola comprida. Antes a pipa de plástico ficava minúscula no cartão.

## Arquivos
- Scripts:
  - `Demo/CarreteisQuebrada.cs` (novo)
  - `Demo/Inventario.cs`
  - `Demo/InventarioRodas.cs`
  - `Demo/VitrinePrevia.cs`
  - `Historia/Equipamento.cs`
  - `CarretelNaMao.cs`
  - `JogoCenasLoja.cs`
  - `JogoEquipamento.cs`
  - `JogoDemo.cs`
  - `JogoInteriores.cs`
- Dados: `Resources/PipasModelos/catalogo.json` (preços).
- Modelos:
  - `Resources/Lojas/Carreteis/carretel_{latinha,pet,lata}.prefab`
  - `Lojas/Carreteis/` (malhas, materiais e texturas PNG de 256 px já comprimidas)
  - `FonteGlb/Lojas/Carreteis/*.glb`
  - O prefab não usa a textura do .glb, que fica só como fonte. Por isso o otimiza_glb não precisou rodar.
- Blender: `cenarios/Lojas/Carreteis_Quebrada_APROVAR_2026-11-18.blend` (gerador em `tools/pedidos_2026-11-18/t5/blender/`).
- Ferramentas: `tools/ue/rs/t5_*.cs` e `tools/t5.sh`.
- Cópias "antes": `tools/pedidos_2026-11-18/t5/antes/`.

## Prova no Play (`production/qa/evidence/pedidos_2026-11-18/t5/`, medidas em `relatorio_play.txt`)
- **Abas:**
  - Reelo Pipas: `pipas_1_pipas_*.png` a `pipas_6_manobras_*.png`.
  - Reelo Wear: `roupas_1..4_*.png`.
  - Reelo Bikes e Reelo Skate: `bicicletaria_*`, `skate_*`.
- **Pipa grátis:** `gratis_1_antes.png`, `gratis_2_depois.png`, `gratis_3_ja_tem.png`, `gratis_rodada1/2_depois.png`.
  - Sem pipa, o botão "Pegar grátis" funcionou: a pipa veio equipada, nível 1, `podeEmpinar=True`, e o saldo não mudou.
  - Na 2ª vez o botão ficou desligado.
  - Testado duas vezes seguidas: a grátis perdida foi removida e o jogador ficou com 14 itens, sem fantasma.
- **Carretéis na mão:**
  - Na loja: `carreteis_mao_zoom.png` (tela 4×). Latinha, PET, lata e carretilha estão entre as duas mãos, no mesmo lugar do carretel aprovado.
  - Empinando: `relatorio_play.txt` (rodada 6). Com a pipa voando, o recipiente certo estava ativo na manivela nos níveis 1–3, e a linha sai do raio dele (37,5/49,5/52,5 mm).
- Save do Eduardo devolvido intacto (md5 5e2f9d40…, `cmp` igual). O teste rodou com `SemGravar`.

## O que sobrou / avisos
- **Blender de outra sessão travado:** a minha 1ª tentativa de exportar pelo MCP travou o Blender PID 74900, que é de outra sessão: `bike_genies_montar_tenis_APROVAR_2026-11-16.blend`, com alterações não salvas. Ele ficou "Não respondendo" e não aceita mais o MCP (porta 9876). Não matei esse processo porque não é meu. Ele deixou dentro dele uma cena "T5_Carreteis"/"T5_medida_tmp". Os modelos foram refeitos num Blender meu, com janela, que já foi fechado.
- **Foto do voo:** a foto de frente do carretel durante o voo não ficou boa. O diálogo do Cap. 1 do save ("Marreco", "cachorro") puxa a câmera, e NPCs entram na frente. A prova do voo é a medida no relatório. A pose e o referencial são os mesmos da loja, onde há foto.
- **Painel de instruções (T3):** o texto de `UI/ConfigInstrucaoLoja.cs` ainda cita a aba "Pipas e peças". Esse arquivo é da TAREFA 3; avisar.
- **Campo sem uso:** `Jogo.prefabCarretel` ficou sem uso. As cenas apontam para o asset apagado, o que é inofensivo. Não gravei as cenas.
- **ProjectSettings:** o `git diff` mostra mudanças em ProjectSettings que não fiz (o editor regrava). Conferir antes da build.
