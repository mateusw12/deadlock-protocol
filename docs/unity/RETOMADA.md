# Retomada (pausa em 24/12/2026, 08:45)

Pausado a pedido do dono, para trocar de conta. Tudo commitado em `feat/unity-migration`, sem push. Nenhum agente, tarefa ou agendamento ficou rodando.

## Terminar primeiro

1. **Coronhada** (`32e8a55`): regras, bots, tecla V, sons e animações escritos; 8 testes próprios passam. Falta:
   - `PartidaSoDeBotsVaiAteOFimComVitoriasDosDoisLados(2,11)` falha: 13 rodadas para a defesa e 0 para o ataque. Descobrir se a coronhada dos bots desequilibrou a Bomba ou se foi só o sorteio daquela partida; não trocar a semente sem saber.
   - A parte `Bomb`, `MatchPlay` e `Modes` da suíte foi cortada pelo limite de tempo depois de 99 testes: rodar de novo, dividida.
   - Ver as duas animações (primeira pessoa em `GunView`, soldado em `SoldierPose`): nunca foram vistas na Unity.
   - Controle: a ação `Butt` não tem botão, porque todos estão em uso.
2. **Batedores realistas** (`0442da7`): modelos e clips copiados, código compila; a conferência dos dois na Unity não terminou. Depois, pesado e atirador dos dois times. Retratos dos menus ainda usam os soldados antigos (`tools/unity/ui/KeyArt.cs`).
3. **Desempenho**: `CheckLogic` deu 356 de 356. Faltam os números de FPS e memória das 4 qualidades em 8 contra 8, as listras do chão, as marcas de bala e a bateria de testes em `docs/unity/TESTES.md`.

## Depois

Feitos nas regras, faltando conferir em jogo: clima, Conquista, táticas e jeitos dos bots, carregamento inicial. A fazer: Vila na montanha (em andamento) e Base na neve, e os outros 6 mapas; conferir na Unity a destruição, as opções gráficas (detalhe, sombras, reflexos), a sombra de nuvem e o clarão do sol. Os pedidos estão em [DECISOES.md](DECISOES.md).

## Regras de trabalho

No máximo 3 agentes. Nada novo acima de 90% do uso da seção; parar em 95% e esperar a renovação. O número que vale é o do `/usage`. Commits pequenos, sem push.
