# Regras dos agentes — lista do Eduardo de 26/11/2026 (tarde) — coordenador: sessão 0f182f76

LEIS (sem exceção):
1. Responder/relatar em pt-BR. Nunca inferir pronomes (usar "o Eduardo" / neutro).
2. SÓ CÓDIGO E CÁLCULO. Proibido abrir o Unity, dar Play, rodar rs.sh / roteiros jb*/play* / qualquer medição dentro do Unity.
   Dados (malhas .asset, cenas .unity, prefabs, clipes) se leem DO DISCO (YAML/binário) e a correção sai da conta.
3. NUNCA gravar em PipaVerse-Unity63/Assets nem ProjectSettings. Outra sessão está com a trava (tools/.trava_unity) aplicando um lote.
   Trabalhe em tools/pedidos_2026-11-26b/<sua_tarefa>/:
     antes/  = cópia datada dos arquivos originais que você vai mudar (copiar ANTES de editar) + md5 de cada um em antes/md5.txt
     novo/   = os arquivos novos/alterados, mesmo nome do original; em novo/CAMINHOS.txt o caminho relativo de cada um dentro de Assets/
   O coordenador leva ao jogo depois, com a trava.
4. Compilar a seco OBRIGATÓRIO antes de relatar:
     cd "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs" && python -I sentar/seco_assets_novos.py "<pasta novo>"
   Tem que dar 0 erros.
5. Um MonoBehaviour por arquivo (nome do arquivo = nome da classe). Nada de desligar/esconder o sistema em vez de consertar.
6. Fazer só o que a tarefa pede. Não mexer em arquivos de outra tarefa (lista abaixo). Se precisar, dizer no relatório.
7. Sem commit, sem build. Não abrir Blender.
8. Relatório final curto: causa encontrada (com arquivo:linha), conta feita, arquivos mudados, resultado da compilação a seco.

Tarefas e donos:
- t01_t02_npcs   : NPC troca de roupa ao chegar perto + NPC em pose T de longe
- t03_pipas_setor: pipas/linhas de NPCs de outros setores aparecem no céu da cidade toda
- t07_t08_lojas  : travamento na entrada das lojas + câmera dentro da loja + vendedores flutuando
- t09_plato_vila : casas da vila nos gramados vazios do platô do campinho + textura de concreto no muro do platô
- t04_jogabilidade: jogabilidade nova da pipa (primeira pessoa, linha, vento, manobras, carretel, rabiola) — PDF em C:\Users\Usuário\Desktop\PipaVerse-Analise-e-Prompt-Jogabilidade.pdf
- (coordenador, Blender) modelos: rabiola de fitas, rolinho de linha, carretel novo
