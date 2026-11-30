# sprint-kanban
Sistema desktop em C# de gerenciamento ágil que combina quadros Kanban, limites de WIP (Work in Progress) e ciclos de Sprint com 4 templates prontos para foco individual ou pequenas equipes.

[![License: CC0-1.0](https://img.shields.io/badge/License-CC0_1.0-lightgrey.svg)](https://creativecommons.org/publicdomain/zero/1.0/)



# 📋 Meu Kanban Sprint

Um sistema desktop leve e objetivo desenvolvido em **C#** para gerenciamento pessoal e de pequenas equipes. O projeto une a visualização contínua e o controle de limite de tarefas simultâneas (**WIP - Work in Progress**) do **Kanban** com ciclos de entrega organizados (**Sprints**) do **Scrum**.

---

## ✨ Principais Funcionalidades

* **4 Modelos (Templates) Prontos:** Escolha o fluxo ideal ao criar um projeto, desde o foco individual extremo (1 tarefa por vez) até fluxos completos de desenvolvimento com QA.
* **Controle Rígido de Limite WIP:** Bloqueio automático ao tentar mover mais tarefas do que o limite configurado para colunas ativas, evitando sobrecarga e troca de contexto.
* **Gestão de Sprints:** Planejamento de ciclos com data de início e fim, seleção de tarefas da reserva e fechamento de sprint.
* **Rastreamento Automático de Tempo:** Registro de data/hora de início, término e cálculo de tempo total decorrido por tarefa (com opção de ajuste manual).
* **Indicador de Bloqueios e Prioridades:** Classificação visual por prioridade (*Baixa, Média, Alta, Crítica*) e sinalização rápida de impedimentos.
* **Relatório de Feitos (Analytics):** Dashboard com total concluído, taxa de entrega da sprint, tempo médio por tarefa e gráfico de entregas por prioridade.
* **Persistência Local Simples:** Projetos salvos localmente em arquivos individuais, permitindo abrir, criar e gerenciar múltiplos quadros facilmente.

---

## 🗂️ Modelos de Fluxo Disponíveis

Ao iniciar um novo quadro, o usuário pode selecionar um dos 4 templates pré-configurados:

| Modelo | Colunas do Fluxo | Limite WIP | Perfil Ideal |
| :--- | :--- | :--- | :--- |
| **Modelo 1: Foco Individual Direto** | `Ideias / Reserva` → `A Fazer (Sprint)` → `Fazendo` → `Feito` | **1** em *Fazendo* | Uso pessoal, estudos e execução solo sem dependências. |
| **Modelo 2: Individual com Validação** | `Ideias / Reserva` → `A Fazer (Sprint)` → `Fazendo` → `Em Revisão` → `Feito` | **1** em *Fazendo*<br>**1** em *Em Revisão* | Freelancers e profissionais que aguardam aprovação de clientes. |
| **Modelo 3: Geral / Multitarefa** | `Ideias / Reserva` → `A Fazer (Sprint)` → `Fazendo` → `Em Revisão` → `Feito` | **3** em *Fazendo*<br>**2** em *Em Revisão* | Pequenas equipes administrativas, marketing ou operações. |
| **Modelo 4: Desenvolvimento / Tech** | `Backlog` → `Sprint Atual` → `Em Andamento` → `Revisão / QA` → `Concluído` | **3** em *Em Andamento*<br>**2** em *Revisão / QA* | Times de software e produto digital com etapa de testes. |

---

## 🖥️ Telas do Sistema

1. **Tela Inicial (Hub):** Acesso rápido a projetos recentes, abertura de arquivos locais e seleção visual dos 4 templates.
2. **Quadro Kanban (Board):** Área principal com suporte a *Drag-and-Drop*, contadores de WIP e filtro da sprint ativa.
3. **Modal de Detalhes da Tarefa:** Edição de título, notas, prioridade, status de bloqueio e ajuste de horários de início/término.
4. **Planejamento de Sprint:** Interface dividida para transferir itens de *Ideias / Reserva* para *A Fazer* antes de iniciar um ciclo.
5. **Relatório de Feitos:** Resumo de produtividade da sprint com tabela detalhada de tempos e exportação de dados.

---

## 🛠️ Tecnologias Utilizadas

* **Linguagem:** C# (.NET)
* **Arquitetura:** Separação entre Modelos de Domínio, Serviços de Regra de Negócio (`IKanbanService`) e Repositório de Persistência (`IKanbanRepository`).

---

## 🚀 Como Executar

1. Clone este repositório:
   ```bash
   git clone https://github.com/ciolexcosta/sprint-kanban
   ```
2. Abra a solução (`.sln`) no **Visual Studio** ou **JetBrains Rider**.
3. Compile e execute o projeto (`F5`).

---

## 📄 Licença

Este projeto é dedicado ao **Domínio Público** sob a licença [![License: CC0-1.0](https://img.shields.io/badge/License-CC0_1.0-lightgrey.svg)](https://creativecommons.org/publicdomain/zero/1.0/)
 Você pode copiar, modificar, distribuir e usar o código livremente, inclusive para fins comerciais, sem precisar pedir permissão.

