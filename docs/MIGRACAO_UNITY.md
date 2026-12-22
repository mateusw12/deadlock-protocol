# Plano de migração para Unity e lançamento na Steam

Situação em 22/12/2026. A versão web continua funcionando e serve de referência durante toda a migração.

## 1. Decisões recomendadas

| Tema | Recomendação | Motivo |
|---|---|---|
| Motor | Unity 6, a mesma versão do Vélthar (6000.4) no início; passar para a LTS antes do lançamento | Editor e licença já instalados e conhecidos |
| Render | **URP**, com Forward+ | O Unity não planeja recursos novos para o HDRP. O URP também roda em placa integrada e no Steam Deck |
| Licença | Unity Personal | Gratuita com receita e investimento de até US$ 200 mil em 12 meses; tela "Made with Unity" opcional |
| Plataforma | Windows 64 bits primeiro; Steam Deck pelo Proton, sem versão Linux própria | Uma só versão para manter |
| Jogadores | **Decidido em 22/12/2026:** solo e cooperativo de 2 a 4 já na primeira versão em Unity | A rede entra na etapa 1; colocar depois obrigaria a refazer boa parte do jogo |
| Repositório | Pasta `unity/` ao lado da versão web, com Git LFS para arte | As duas versões usam os mesmos dados e modelos |

## 2. O que se aproveita

| Hoje | No Unity | Trabalho |
|---|---|---|
| Regras em TypeScript: dano, armas, faca, granadas, economia, progressão | Portar para C# puro, sem depender do motor | Médio |
| Dados de armas, inimigos, melhorias e fases | Exportar em JSON e importar como ScriptableObject | Pequeno |
| Fases montadas por código (5) | `tools/export_levels.ts` já exporta a geometria; um importador cria a cena com malhas, objetos, luzes, inimigos e itens | Médio |
| Modelos (armas, mãos, inimigos, objetos) | Reexportar pelos scripts do Blender, com texturas de 2K em PNG | Médio |
| Testes de regras e o robô que joga cada fase | Reescrever no Unity Test Framework com os mesmos valores esperados | Médio |
| Sons sintetizados no navegador | Gravar em WAV por script e usar o Audio Mixer | Pequeno |
| Interface em HTML/CSS | Refazer em UI Toolkit, com o mesmo desenho | Grande |
| Render, física, navegação e efeitos | Refazer com os recursos do Unity | Grande |
| Destruição, clima dinâmico e rede | Não existem hoje: são criados direto no Unity (seção 4) | Grande |

Dois cuidados na importação:

- **Texturas WebP:** os modelos atuais usam WebP, que o importador glTF do Unity não lê. Por isso é preciso reexportar.
- **Eixos:** o Three.js e o Unity têm orientação oposta. O importador das fases deve inverter o mesmo eixo que o importador de modelos.

## 3. Como manter ou superar a qualidade visual

| Recurso atual | Equivalente no Unity |
|---|---|
| Luz pré-calculada no Blender | Adaptive Probe Volumes como base, com um cenário de luz por clima e transição entre eles. Lightmap só em interiores sem clima |
| Grade de sondas para objetos e personagens | As mesmas sondas, que também iluminam objetos que quebram ou mudam de lugar |
| Reflexo do céu atenuado na sombra | Reflection Probes por ambiente, com projeção em caixa |
| Shader de desgaste (manchas, sujeira, quinas) | Shader próprio do URP com a mesma lógica, mais dois controles: **molhado** e **queimado** |
| Copa das árvores em placas de folhas | Mesmos modelos, com vento e luz atravessando a folha |
| Fachos de luz | Névoa volumétrica própria no URP |
| MSAA, bloom, oclusão | SSAO, bloom, STP/TAA e, opcionalmente, DLSS/FSR |
| Níveis de detalhe | LOD Group, GPU Resident Drawer e oclusão pela GPU |

**Critério:** cada fase tem fotos de referência tiradas dos mesmos pontos nas duas versões. A fase só é aprovada quando a versão Unity ficar igual ou melhor lado a lado.

## 4. Recursos novos

### 4.1 Destruição parcial

A estrutura (paredes principais, piso, telhado, escadas) nunca cai. Isso preserva as rotas, a navegação dos inimigos e o desempenho. O resto reage em três níveis:

| Nível | O que acontece | Exemplos |
|---|---|---|
| **1. Reage** | É empurrado, tomba e rola | Cadeiras, caixas de papelão, cones, baldes, vasos, pneus |
| **2. Quebra** | Tem resistência e se parte em pedaços | Mesas, bancos, caixotes, paletes, barracas, vidros, luminárias, máquinas de venda |
| **3. Trecho marcado** | Partes escolhidas da fase abrem passagem ou perdem cobertura | Divisória de gesso, porta de madeira, muro baixo, vitrine, pilha de carga |

- **Granadas** empurram, quebram e espalham tudo no raio, com força menor quanto mais longe. Cobertura sólida protege o que está atrás.
- **Balas** lascam e furam. A madeira e o vidro deixam passar, o concreto e o aço grosso não.
- **Barris e botijões** explodem e podem causar reação em cadeia.
- **Pedaços** são preparados antes, por script no Blender (6 a 20 por objeto). Nada é cortado durante o jogo.
- **Inimigos** percebem a mudança: procuram outra cobertura quando a deles quebra, e o caminho é recalculado só naquele trecho.
- **Luz:** objetos que quebram ficam fora da luz pré-calculada. Sem isso, sobraria a sombra deles no chão depois de destruídos.

### 4.2 Marcas no cenário

| Causa | Marca |
|---|---|
| Tiro | Furo próprio de cada material: concreto, metal, madeira, vidro, terra, tecido |
| Faca | Risco na direção do golpe |
| Explosão | Mancha preta irregular no chão, paredes e teto, com respingos e trincas |
| Fogo | Superfície queimada que escurece aos poucos, com brasa e fumaça por alguns segundos |
| Objetos próximos | Ficam chamuscados pelo controle "queimado" do shader, sem trocar de modelo |

As marcas ficam até o fim da fase, dentro de um limite por qualidade gráfica. Ao passar do limite, somem primeiro as mais antigas e fora da visão.

### 4.3 Clima dinâmico

- **Estados:** limpo, nublado, chuva fraca, tempestade e neblina, com transição suave. O horário do dia é fixo em cada fase na primeira versão.
- **Visual:** céu, cor e força do sol, neblina, superfícies molhadas, poças, gotas, raios e vento nas árvores, toldos e fumaça.
- **Som:** chuva diferente em telhado de metal, asfalto e interior; trovão com atraso conforme a distância.
- **Efeito no jogo:** chuva abafa passos e tiros distantes, neblina reduz a visão dos dois lados, vento desloca a fumaça e a chuva apaga o fogo.
- **Interiores:** áreas marcadas não recebem chuva, só o som e a luz que entram pelas aberturas.
- **Controle:** cada fase tem uma lista de climas possíveis. O sorteio usa uma semente, para que todos os jogadores vejam o mesmo clima.

### 4.4 Quantidade de jogadores

| Modo | Jogadores | Recomendação |
|---|---|---|
| Campanha solo | 1 | Sempre disponível, sem internet |
| **Campanha cooperativa** | **2 a 4** | **Primeira versão com rede.** Usa as mesmas fases e inimigos, e o custo é baixo |
| Sobrevivência cooperativa | 2 a 4 | Logo depois, nas mesmas fases |
| Competitivo | 5 contra 5 | Só depois do lançamento, se houver público |

- **Conexão:** um jogador hospeda a partida pela rede da Steam, com convite de amigos. Não exige servidor próprio.
- **Base técnica:** Netcode for GameObjects, com o anfitrião decidindo dano, inimigos, economia e destruição.
- **Destruição e clima em rede:** só trafegam o evento e a semente. Cada máquina simula os pedaços pequenos por conta própria, e apenas objetos que servem de cobertura são sincronizados.
- **Dificuldade:** quantidade e resistência dos inimigos sobem com o número de jogadores. O dinheiro é individual.
- **Queda e entrada:** aliado caído pode ser levantado, e é possível entrar com a partida em andamento no início de cada objetivo.

O competitivo fica para depois porque exige servidor dedicado, proteção contra trapaça, mapas equilibrados e público suficiente para formar partidas.

**Decidido:** o cooperativo de 2 a 4 faz parte da primeira versão. Toda regra, inimigo, objeto destrutível e clima é feito para rede desde a etapa 1, e o modo solo roda como uma partida hospedada localmente com um jogador.

### 4.5 Fases maiores

Hoje o Galpão 12 ocupa cerca de 94 × 122 m. Esticar o mapa só aumentaria a caminhada, então o crescimento vem de áreas novas com função:

- **Alvo inicial:** de duas a três vezes a área jogável de hoje, confirmado na etapa 3.
- **Estrutura:** de três a cinco setores por fase, ligados por pelo menos duas rotas, com um atalho que se abre depois.
- **Cooperativo:** corredores e portas mais largos, coberturas para quatro pessoas e objetivos que podem ser divididos.
- **Combate:** trechos curtos, médios e longos em cada fase, para que todas as armas tenham utilidade.
- **Desempenho:** setores carregados e descarregados por proximidade, com oclusão entre eles.

| Fase | Ampliação sugerida |
|---|---|
| Galpão 12 | Pátio ferroviário e prédio administrativo |
| Estação Lameiro | Segunda plataforma e túnel de manutenção |
| Avenida do Relógio | Interiores de lojas, telhados e metrô |
| Complexo Ícaro | Subsolo e heliponto |
| Cais Morto | Interior do navio e pátio de contêineres maior |

## 5. Etapas

Cada etapa termina com algo jogável e só avança quando o critério é cumprido.

1. **Base.** Projeto, URP, controles (teclado, mouse e controle), rede entre dois jogadores, importador de dados e de modelos.
   *Pronto quando:* duas máquinas se veem andando e atirando na mesma cena.
2. **Regras em C#.** Dano, armas, faca, granadas, economia e progressão, com o anfitrião decidindo.
   *Pronto quando:* os mesmos testes da versão web passam com os mesmos valores.
3. **Fatia vertical: Galpão 12.** Fase ampliada, três inimigos, quatro armas, faca, granada, interface, som e luz final. Inclui os três níveis de destruição, as marcas e uma mudança de clima.
   *Pronto quando:* passa na comparação lado a lado e cumpre a meta de desempenho, sozinho e com quatro jogadores. **É aqui que se decide se a migração continua.**
4. **Ferramentas de conteúdo.** Script que prepara os pedaços dos objetos, tabela de resistência por material e perfis de clima por fase.
   *Pronto quando:* um objeto novo vira destrutível sem escrever código.
5. **Conteúdo.** As outras quatro fases ampliadas, todas as armas, facas e granadas, loja e melhorias.
   *Pronto quando:* a campanha inteira pode ser concluída sozinho e em cooperativo.
6. **Interface e acessibilidade.** Menus, sala de espera, configurações, troca de teclas, legendas, português e inglês. Opção para reduzir clarões, raios e tremor.
   *Pronto quando:* tudo funciona só com teclado, só com mouse e só com controle.
7. **Steam.** Convites, conquistas, salvamento na nuvem, estatísticas, sobreposição e tela do Steam Deck.
   *Pronto quando:* uma instalação limpa pela Steam funciona em um ramo de teste.
8. **Teste e lançamento.** Playtest pela Steam, correções, demo e lançamento.

**Metas de desempenho, a medir e não a prometer:** 60 FPS em 1080p na qualidade alta com uma placa intermediária, e 40 a 60 FPS no Steam Deck. O pior caso do teste é uma granada em área cheia de objetos, com chuva e quatro jogadores.

**Limites iniciais por qualidade, a ajustar na etapa 3:**

| | Baixa | Média | Alta |
|---|---|---|---|
| Pedaços soltos ao mesmo tempo | 60 | 150 | 350 |
| Marcas no cenário | 80 | 250 | 600 |
| Tempo até um pedaço pequeno sumir | 6 s | 15 s | 40 s |
| Chuva | Simples | Com respingos | Com respingos e poças |

Hoje só há uma máquina de teste, com placa integrada. Vai ser preciso ter acesso a pelo menos um PC com placa dedicada e a um segundo PC para a rede.

## 6. O que falta para vender na Steam

As cinco fases de hoje são curtas para um jogo pago. Fases maiores e cooperativo ajudam a justificar um preço. Antes de definir, vale decidir entre estes caminhos:

- **Gratuito ou bem barato**, com a campanha atual;
- **Pago**, com fases ampliadas, cooperativo, sobrevivência, chefe e mais tipos de inimigo;
- **Demo gratuita** primeiro, para medir interesse pela lista de desejos.

## 7. Publicação na Steam

- Cadastro no Steamworks com dados fiscais, bancários e de identidade.
- Taxa de **US$ 100 por jogo**, não reembolsável, recuperada quando a receita bruta ajustada chega a US$ 1.000.
- Espera mínima de **30 dias** entre pagar a taxa e lançar.
- Página "Em breve" publicada com antecedência. Quanto mais cedo, mais tempo para juntar lista de desejos.
- Página e versão do jogo passam por análise da Valve. Confirmar os prazos na documentação antes de marcar a data.
- Material: cápsulas em vários tamanhos, no mínimo cinco capturas, trailer e textos em português e inglês.
- Questionário de conteúdo: violência e **declaração do uso de IA** no conteúdo do jogo.
- Classificação indicativa para o Brasil.

## 8. Riscos

| Risco | O que fazer |
|---|---|
| **Nome "Deadlock Protocol":** a Valve tem um jogo chamado *Deadlock* na própria Steam. Pode gerar confusão, dificuldade de busca ou conflito de marca | Pesquisar marcas e definir o nome antes da página da loja. O nome atual no jogo é "Linha Morta" |
| Visual inferior na primeira importação | Fazer a etapa 3 inteira antes de portar o resto |
| Escopo: destruição, clima, rede e fases maiores somam muito trabalho | Provar os quatro na etapa 3, em uma fase só. Se algum pesar demais, cortar nesta ordem: trechos marcados, tempestade, quinta fase ampliada |
| Destruição derruba o FPS ou diverge entre jogadores | Limites por qualidade, pedaços prontos e anfitrião decidindo o que é cobertura |
| Clima muda a visibilidade e deixa a fase injusta | Neblina e chuva afetam inimigos e jogadores da mesma forma, com alcance mínimo de visão |
| Regras diferentes entre as versões | Mesmos dados em JSON e mesmos casos de teste |
| Licença de algum recurso | O que vem de fora é CC0 (Poly Haven), que permite uso comercial. Manter a lista de créditos |
| Dois projetos ao mesmo tempo (este e o Vélthar) | Começar pela fatia vertical e só então decidir a prioridade |

## 9. Antes de começar

1. Terminar a versão web: armas novas, facas, granadas, mãos, desempenho e testes. Ela é a especificação do que será portado.
2. Decidir o nome do jogo.
3. Decidir gratuito, pago ou demo primeiro.

## Fontes

- [Steam: taxa por aplicativo](https://partner.steamgames.com/doc/gettingstarted/appfee)
- [Steam Direct](https://partner.steamgames.com/steamdirect)
- [Unity: estratégia de render para 2026](https://unity.com/topics/render-pipelines-strategy-for-2026)
- [Unity: planos](https://unity.com/products)
- [Unity: termos do editor](https://unity.com/legal/editor-terms-of-service/software)
