# Projeto: FPS tático de navegador

## 1. Objetivo
Crie um jogo FPS 3D single-player, inspirado na sensação de movimentação e partidas por rodadas de Counter-Strike, com identidade visual e conteúdo originais. Tudo deve funcionar no navegador desktop, sem instalação, com campanha de várias fases, inimigos controlados por IA, arsenal fictício, loja e upgrades. Priorize uma experiência jogável antes de ampliar conteúdo. Não copie mapas, modelos, sons ou marcas de outros jogos.

## 2. Stack e arquitetura
- TypeScript, Vite e Three.js (WebGL 2); Rapier para colisões e física; GLTF/GLB para modelos, texturas PBR e áudio espacial via Web Audio.
- Interface HTML/CSS sobre o canvas; menus responsivos para desktop. Sem backend obrigatório; progresso e configurações em IndexedDB ou localStorage com versão de esquema.
- Loop com requestAnimationFrame, delta limitado e atualização física em passo fixo. Separe renderização, simulação, entrada, IA, fases, inventário, áudio e UI.
- Estrutura sugerida: src/core, player, combat, enemies, levels, assets, audio, ui, persistence, data; public/assets; tests.
- Scripts npm run dev, build, preview e test. Documente execução e publicação estática no README.

## 3. Experiência visual
Realismo visual por iluminação coerente, materiais PBR, sombras suaves, oclusão ambiente quando viável, iluminação ambiente, neblina discreta, decalques e efeitos de partículas moderados. Ambientes detalhados com escala consistente, iluminação interna e externa, superfícies com variação de rugosidade e modelos licenciados para uso. Use tone mapping e gerenciamento de cores. Não dependa de recursos que exijam ray tracing. Inclua presets baixo/médio/alto, resolução ajustável e opção de reduzir efeitos. Carregue recursos por fase; forneça placeholders quando assets faltarem e registre créditos/licenças. Não use URLs externas como dependência obrigatória em runtime.

## 4. Controles e jogador
WASD movimenta, mouse controla câmera via Pointer Lock após clique, Shift corre, Ctrl agacha, Espaço pula, R recarrega, 1/2 alternam equipamento, E interage, Esc pausa. Configure sensibilidade, FOV, volume e inversão vertical. Implemente colisão com paredes, gravidade, limites do mapa, vida, proteção e feedback visual de dano. Pausar deve liberar o cursor e interromper a simulação. Evite movimento através de paredes e comandos presos ao perder foco.

## 5. Combate e equipamentos fictícios
Implemente armas exclusivamente como mecânicas de videogame, com nomes e modelos fictícios: pistola, carabina, submetralhadora, escopeta e arma de precisão. Cada item tem atributos de jogo configuráveis em dados: dano, cadência, capacidade, reserva, tempo de recarga, dispersão, alcance de jogo e custo. Use raycasting para acertos virtuais, com feedback de impacto, animação de recarga, efeitos sonoros, recuo visual e retículo dinâmico. Diferencie os itens por equilíbrio e sensação de jogo. Não simule fabricação ou funcionamento mecânico real. Inimigos e jogador compartilham um sistema de dano; trate morte, vitória e reinício sem erros.

## 6. Inimigos
Crie IA de jogo com estados de patrulha, alerta, perseguição, ataque, busca e retorno. Use pontos de navegação e verificação de visibilidade; não permita que inimigos vejam através de paredes. Varie dificuldade por tempo de reação, precisão de jogo, quantidade e agressividade. Inclua três arquétipos com aparência e comportamento distintos, animações básicas e indicadores legíveis. Limite atualizações de IA para preservar desempenho.

## 7. Campanha e fases
Implemente pelo menos cinco fases originais, desbloqueadas em sequência: armazém industrial, estação abandonada, centro urbano fictício, complexo de pesquisa fictício e porto. Cada fase precisa de entrada, saída, pontos de surgimento validados, cobertura, rotas alternativas, objetivo e condição de vitória. Varie iluminação, cenário e quantidade de inimigos. Use dados por fase para objetivos como eliminar uma onda, ativar um terminal e chegar à extração. Não gere mapas idênticos com apenas troca de cor. Inclua minimapa opcional, briefing, tela de vitória e seleção de fase desbloqueada.

## 8. Economia e upgrades
Recompense objetivos e conclusão de fase com créditos. Crie loja entre fases para comprar equipamentos e upgrades de jogo, como capacidade adicional de reserva, proteção, mobilidade e redução de tempo de recarga. Defina preços, pré-requisitos, níveis máximos e descrição do efeito em dados. Impeça saldo negativo, compras duplicadas indevidas e aplicação repetida de bônus. Mostre saldo, custo e atributos antes/depois. Salve inventário, upgrades, créditos e progresso localmente; ofereça reinício com confirmação.

## 9. Interface e áudio
Menu inicial com jogar, campanha, configurações e créditos. HUD com vida, proteção, munição, retículo, objetivo e pausa. Interface de loja navegável por mouse e teclado. Áudio de ambiente, passos, impactos e interface com volumes separados; respeite a exigência de interação do navegador antes de iniciar áudio. Inclua tela de carregamento e mensagens de erro recuperáveis.

## 10. Desempenho e qualidade
Meta de 60 FPS em desktop com GPU dedicada em 1080p, ajustando qualidade conforme hardware; não prometa desempenho sem medir. Use instancing, frustum culling, LOD, compressão de texturas e descarte de recursos ao trocar de fase. Evite alocações por frame e limite partículas. Teste Chrome e Firefox atuais. Mostre FPS e tempo de frame em modo de diagnóstico opcional. Trate perda de contexto WebGL e falta de suporte gráfico.

## 11. Testes e critérios de aceite
- Build de produção funciona em hospedagem estática e não exige servidor de aplicação.
- Jogador consegue iniciar, mover-se, mirar, disparar, recarregar, vencer e perder.
- Cinco fases distintas são concluíveis e desbloqueadas na ordem correta.
- Inimigos navegam sem atravessar paredes e respeitam obstáculos visuais.
- Loja valida créditos e upgrades; progresso persiste após recarregar a página.
- Pausa, reinício, troca de fase e perda de foco não deixam áudio ou controles presos.
- Testes automatizados cobrem economia, progressão, inventário e regras de combate; teste manual cobre colisões, controles e desempenho.

## 12. Ordem de implementação
1. Protótipo: cenário simples, câmera, movimento, colisão e um inimigo.
2. Combate: equipamentos fictícios, dano, recarga, HUD e vitória/derrota.
3. IA e campanha: navegação, objetivos e primeira fase completa.
4. Economia: loja, upgrades, persistência e seleção de fase.
5. Conteúdo: demais fases, inimigos e variedade visual.
6. Polimento: assets PBR, áudio, efeitos, otimização e testes.

## 13. Entrega esperada
Entregue código executável, arquivos de configuração, dados das fases e equipamentos, assets ou placeholders documentados, testes e README com comandos. Não deixe botões sem função nem simule funcionalidades inexistentes. Se o escopo for grande, implemente em etapas verificáveis, mantendo o projeto executável a cada etapa. Documente limitações e próximos passos reais.
