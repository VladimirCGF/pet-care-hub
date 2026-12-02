# PetCare Hub — Documento de Escopo

**Tópicos em Programação III — 2026.2 • Avaliação final • Cenário 02 (Clínica veterinária)**

> Valores numéricos (duração de consulta, preços, intervalos de vacina) são **propostas** para o seed e podem ser ajustados — as decisões em aberto estão listadas na seção 15.

---

## 1. Identificação (Marco 1)

| Item | Informação |
|---|---|
| Cenário escolhido | 02 — PetCare Hub (mínimo de 17 entidades de domínio) |
| Repositório Git | https://github.com/VladimirCGF/pet-care-hub |
| Acesso do professor | jhoseju@gmail.com (concedido: **[ ] sim**) |
| Commit final avaliado | Hash do último commit da `main` no momento da entrega (`git log -1 --format=%h`) |

| Integrante | Perfil Git | Responsabilidades principais |
|---|---|---|
| Vladimir Coutinho Gimenes Filho | [@VladimirCGF](https://github.com/VladimirCGF) | Todo o projeto (trabalho individual): domínio, banco, API, integração ViaCEP, front-end, testes e documentação |

---

## 2. Visão geral

O PetCare Hub organiza a rotina de uma clínica veterinária: cadastro de tutores e animais, agenda de consultas, atendimentos com procedimentos e vacinas, histórico clínico do animal e cobrança.

**Objetivo mínimo (teste de aceite do enunciado):** agendar e concluir uma consulta com um procedimento e uma vacina, e depois recuperar o **histórico do animal**, a **próxima dose** da vacina e o **lançamento financeiro** gerado.

**Integração externa:** [ViaCEP](https://viacep.com.br) — completa o endereço do tutor a partir do CEP no cadastro e permite a correção manual quando o CEP retorna incompleto.

---

## 3. Perfis de usuário

| Perfil | O que faz no sistema |
|---|---|
| **Visitante** (sem login) | Consulta catálogos públicos (espécies, vacinas, procedimentos, veterinários), consulta CEP e se cadastra como tutor. |
| **Tutor** | Gerencia seus animais, agenda/cancela consultas, vê o histórico, as próximas doses e a cobrança dos seus animais. |
| **Atendente** | Cadastra tutores e animais, gerencia a agenda, registra pagamentos. |
| **Veterinário** | Vê a própria agenda, inicia e conclui atendimentos, registra procedimentos e vacinas, consulta o histórico clínico. |
| **Administrador** | Gerencia usuários e catálogos (procedimentos, vacinas, espécies, raças, especialidades). |

### Matriz de permissões

| Operação | Visitante | Tutor | Atendente | Veterinário | Admin |
|---|:-:|:-:|:-:|:-:|:-:|
| Consultar catálogos e CEP | ✔ | ✔ | ✔ | ✔ | ✔ |
| Cadastrar-se como tutor | ✔ | — | — | — | — |
| Cadastrar tutor no balcão | — | — | ✔ | — | ✔ |
| CRUD de animais | — | próprios | todos | leitura | todos |
| Criar/cancelar agendamento | — | próprios | ✔ | — | ✔ |
| Registrar falta (`Faltou`) | — | — | ✔ | — | ✔ |
| Ver agenda | — | próprios | todos | própria | todos |
| Iniciar/concluir atendimento | — | — | — | ✔ (seu agendamento) | — |
| Registrar anamnese/diagnóstico | — | — | — | ✔ (seu atendimento) | — |
| Registrar procedimento/vacina | — | — | — | ✔ | — |
| Ver histórico do animal | — | próprios | ✔ | ✔ | ✔ |
| Ver lançamento financeiro | — | próprios | ✔ | — | ✔ |
| Registrar pagamento | — | — | ✔ | — | ✔ |
| Gerenciar catálogos e usuários | — | — | — | — | ✔ |

---

## 4. Diagrama de casos de uso

```mermaid
flowchart LR
    VIS["Visitante"]
    TUT["Tutor"]
    ATE["Atendente"]
    VET["Veterinário"]
    ADM["Administrador"]
    VIA["ViaCEP (serviço externo)"]

    subgraph SIS["PetCare Hub"]
        UC00(["UC00 Autenticar (login)"])
        UC01(["UC01 Consultar catálogos públicos"])
        UC02(["UC02 Consultar CEP"])
        UC03(["UC03 Cadastrar tutor com endereço"])
        UC04(["UC04 Gerenciar animais (CRUD)"])
        UC05(["UC05 Agendar consulta"])
        UC06(["UC06 Cancelar agendamento"])
        UC07(["UC07 Consultar agenda"])
        UC08(["UC08 Iniciar atendimento"])
        UC09(["UC09 Registrar procedimento"])
        UC10(["UC10 Aplicar vacina"])
        UC11(["UC11 Concluir atendimento"])
        UC12(["UC12 Consultar histórico e próximas doses"])
        UC13(["UC13 Consultar cobrança"])
        UC14(["UC14 Registrar pagamento"])
        UC15(["UC15 Gerenciar catálogos e usuários"])
        UC16(["UC16 Registrar falta"])
        UC17(["UC17 Registrar anamnese e diagnóstico"])
    end

    VIS --> UC01
    VIS --> UC02
    VIS --> UC03
    TUT --> UC00
    ATE --> UC00
    VET --> UC00
    ADM --> UC00
    TUT --> UC04
    TUT --> UC05
    TUT --> UC06
    TUT --> UC07
    TUT --> UC12
    TUT --> UC13
    ATE --> UC03
    ATE --> UC04
    ATE --> UC05
    ATE --> UC06
    ATE --> UC07
    ATE --> UC12
    ATE --> UC13
    ATE --> UC14
    ATE --> UC16
    VET --> UC04
    VET --> UC07
    VET --> UC08
    VET --> UC09
    VET --> UC10
    VET --> UC11
    VET --> UC12
    VET --> UC17
    ADM --> UC03
    ADM --> UC04
    ADM --> UC05
    ADM --> UC06
    ADM --> UC07
    ADM --> UC12
    ADM --> UC13
    ADM --> UC14
    ADM --> UC15
    ADM --> UC16
    UC02 -.->|consulta| VIA
    UC03 -.->|usa| UC02
```

> O Veterinário acessa UC04 apenas para leitura. Ao concluir o atendimento (UC11), o sistema gera automaticamente o lançamento financeiro (RN12), que depois é consultado em UC13 e quitado em UC14.

---

## 5. Regras de negócio

| Cód. | Regra | Onde é aplicada | Resposta ao violar |
|---|---|---|---|
| RN01 | A API recebe espécie **e** raça no cadastro do animal e rejeita a raça que não pertence à espécie informada (só `RacaId` é persistido; a espécie é derivada da raça). A data de nascimento não pode ser futura. | `AnimalService` + validação | 400 / 422 |
| RN02 | O tutor só enxerga e manipula os **próprios** animais, agendamentos e cobranças. | Autorização por recurso | 403 / 404 |
| RN03 | Um agendamento exige animal ativo, veterinário ativo e data/hora futura. | `Agendamento.Criar` | 422 |
| RN04 | Um veterinário não pode ter dois agendamentos ativos (`Agendado` ou `EmAtendimento`) com horários sobrepostos (duração padrão: 30 min). A verificação e a gravação ocorrem na mesma transação, com isolamento que impeça duas requisições simultâneas de reservarem o mesmo horário. | `AgendamentoService` (transação) | 409 |
| RN05 | Estados do agendamento: `Agendado → EmAtendimento → Concluido`; `Agendado → Cancelado` ou `Faltou`. `Faltou` só pode ser registrado por Atendente/Admin depois do horário marcado. Transição fora disso é rejeitada. | Métodos de domínio de `Agendamento` | 422 |
| RN06 | Cancelamento exige antecedência mínima (padrão: 2 h); depois disso, só Atendente/Admin cancelam. | `Agendamento.Cancelar` | 422 |
| RN07 | Só o veterinário do agendamento inicia o atendimento, e apenas **no dia do agendamento** (pode ser antes do horário marcado — atraso ou adiantamento do paciente é comum). Ao iniciar, cria-se o `Atendimento` (1:1). | `AtendimentoService` | 403 / 422 |
| RN08 | Procedimento e vacina entram no atendimento com o **valor copiado do catálogo** (preço congelado). Adicionar de novo um procedimento já lançado **soma à quantidade** (não cria segunda linha). Atendimento concluído não aceita novos itens. | `Atendimento.AdicionarProcedimento` / `AplicarVacina` | 422 |
| RN09 | Vacina: espécie do animal = espécie-alvo. **Esquema primário:** dose = anterior + 1 até o total do esquema, respeitando o intervalo mínimo entre doses. **Reforço:** concluído o esquema, novas aplicações da mesma vacina são registradas com `EhReforco = true` (numeração continua) e só são aceitas a partir do prazo de reforço desde a última aplicação; vacina sem prazo de reforço não aceita dose além do esquema. | `AplicacaoVacina` / `VacinacaoService` | 422 |
| RN10 | Próxima dose = data da aplicação + intervalo entre doses, se a dose for menor que o total do esquema; na última dose do esquema **ou em um reforço**, + prazo de reforço (se houver); senão, não há próxima dose. | `AplicacaoVacina.CalcularProximaDose` | — |
| RN11 | Concluir exige atendimento `EmAtendimento` com pelo menos um item (procedimento ou vacina) — senão 422. Uma segunda tentativa de concluir é rejeitada com 409 e **não** duplica o lançamento; o índice único em `LancamentoFinanceiro.AtendimentoId` garante isso mesmo com requisições simultâneas. | `Atendimento.Concluir` + índice único | 422 / 409 |
| RN12 | Ao concluir, gera-se **um** `LancamentoFinanceiro` com os itens (procedimentos × quantidade + vacinas), total = soma, status `Pendente`, vinculado ao tutor — tudo na mesma transação. | `AtendimentoService` (transação) | — |
| RN13 | Pagamento deve ser > 0 e ≤ saldo devedor. Status: `Pendente → ParcialmentePago → Pago`. | `LancamentoFinanceiro.RegistrarPagamento` | 422 |
| RN14 | CEP deve ter 8 dígitos. Se o ViaCEP devolver endereço incompleto (sem logradouro/bairro), a interface libera a correção manual; a API só persiste com os campos obrigatórios preenchidos e marca `CorrigidoManualmente`. | `EnderecoService` + `ViaCepClient` | 400 / 404 / 503 |
| RN15 | Animal ou tutor com histórico não é excluído fisicamente: o `DELETE` inativa o registro. | Controllers + domínio | — |

---

## 6. Teste de aceite

### 6.1 Dados iniciais (seed idempotente)

O seed verifica a existência por chave natural (e-mail, nome, CRMV, CPF) antes de inserir, de modo que pode ser executado várias vezes **sem duplicar dados**. Todos os dados são **fictícios**.

| Tipo | Dados de demonstração (propostos) |
|---|---|
| Usuários | `admin@petcare.demo`, `atendente@petcare.demo`, `vet@petcare.demo`, `tutor@petcare.demo` (senha de demonstração a definir e documentar no README) |
| Atendente | Usuário `atendente@petcare.demo`, com matrícula fictícia |
| Veterinário | Dra. Ana Lima = usuário `vet@petcare.demo` — CRMV fictício; especialidade: Clínica geral |
| Tutor | Maria Souza (fictícia) = usuário `tutor@petcare.demo`, com endereço de demonstração. O CPF é fictício, mas **deve ter dígitos verificadores válidos** (senão o seed falha na validação). |
| Espécies / raças | Cão (Labrador, SRD), Gato (Siamês, SRD) |
| Animal | Thor — cão, Labrador, tutora Maria Souza |
| Procedimentos | Consulta clínica geral — R$ 120,00; Vermifugação — R$ 45,00; Curativo — R$ 60,00 |
| Vacinas | V10 (Cão) — 3 doses, intervalo de 21 dias, reforço de 365 dias, R$ 90,00; V4 (Gato) — 3 doses, 21 dias, 365 dias, R$ 95,00 |

### 6.2 Roteiro passo a passo

| # | Ator | Ação | Resultado esperado | Regra |
|---|---|---|---|---|
| 1 | Atendente | Login pela interface | Token JWT emitido; menu conforme o perfil | Autenticação |
| 2 | Atendente | Cadastrar novo tutor digitando o CEP (`POST /api/tutores`) | Endereço preenchido a partir do ViaCEP; tutor salvo; origem e data da consulta registradas | RN14 |
| 3 | Atendente | Cadastrar o animal do tutor (espécie + raça) | Animal salvo e listado | RN01 |
| 4 | Atendente | Agendar consulta com a Dra. Ana Lima **para hoje**, em horário futuro | Agendamento `Agendado` | RN03 |
| 5 | Atendente | Tentar agendar outro animal (Thor, do seed) no mesmo horário | **Rejeitado** (conflito) | RN04 |
| 6 | Veterinário | Login e abrir a agenda do dia | Vê somente a própria agenda, com a consulta do passo 4 | RN02 |
| 7 | Veterinário | Iniciar atendimento (antes do horário marcado, no mesmo dia) | Agendamento `EmAtendimento`; `Atendimento` criado | RN05, RN07 |
| 8 | Veterinário | Registrar procedimento "Consulta clínica geral" | Item gravado com valor R$ 120,00 | RN08 |
| 9 | Veterinário | Aplicar vacina V10 (dose 1, informar lote) | Aplicação gravada; **próxima dose = hoje + 21 dias** | RN09, RN10 |
| 10 | Veterinário | Concluir atendimento | Atendimento `Concluido`; lançamento de **R$ 210,00** (120 + 90) `Pendente` | RN11, RN12 |
| 11 | Veterinário | Tentar concluir novamente | **Rejeitado**; continua existindo um único lançamento | RN11 |
| 12 | Tutor | Login; abrir histórico do animal | Consulta, procedimento, vacina, próxima dose e cobrança visíveis | RN02 |
| 13 | Atendente | Registrar pagamento parcial e depois o restante | Status `ParcialmentePago` → `Pago` | RN13 |

### 6.3 Verificação no SQL Server

Ajustar os nomes de tabelas e colunas conforme o mapeamento final do EF Core.

```sql
-- Atendimento concluído e lançamento gerado
SELECT at.Id, at.Status, at.ConcluidoEm,
       l.Id AS LancamentoId, l.ValorTotal, l.Status AS StatusLancamento
FROM Atendimentos at
JOIN LancamentosFinanceiros l ON l.AtendimentoId = at.Id
WHERE at.Id = @AtendimentoId;

-- Itens cobrados
SELECT Descricao, Quantidade, ValorUnitario, Origem
FROM ItensLancamento
WHERE LancamentoFinanceiroId = @LancamentoId;

-- Vacinas aplicadas e próxima dose
SELECT va.Nome, av.NumeroDose, av.Lote, av.DataAplicacao, av.ProximaDoseEm
FROM AplicacoesVacina av
JOIN Vacinas va ON va.Id = av.VacinaId
WHERE av.AnimalId = @AnimalId
ORDER BY av.DataAplicacao;

-- Origem e data das consultas de CEP (log: uma linha por consulta)
SELECT Id, Cep, Origem, ConsultadoEm, Incompleto
FROM CepConsultas
WHERE Cep = @Cep
ORDER BY ConsultadoEm DESC;
```

Confirmação final pela API: `GET /api/animais/{id}/historico` e `GET /api/financeiro/lancamentos/{id}`.

### 6.4 Falhas e regras que impedem operações

| Situação | Regra | Resposta esperada |
|---|---|---|
| Agendar no mesmo horário do mesmo veterinário | RN04 | 409 |
| Concluir atendimento sem nenhum item | RN11 | 422 |
| Concluir o mesmo atendimento duas vezes | RN11 | 409, sem novo lançamento |
| Aplicar vacina canina em um gato | RN09 | 422 |
| Aplicar a dose 2 antes do intervalo mínimo | RN09 | 422 |
| Aplicar reforço antes do prazo de reforço | RN09 | 422 |
| Iniciar atendimento em dia diferente do agendamento | RN07 | 422 |
| Cadastrar animal com raça de outra espécie | RN01 | 422 |
| Chamar rota protegida sem token | Autenticação | 401 |
| Tutor chamando rota exclusiva de veterinário | Autorização | 403 |
| Tutor acessando animal de outro tutor | RN02 | 404 (ou 403) |
| Pagamento maior que o saldo | RN13 | 422 |
| CEP malformado (ex.: `123`) | RN14 | 400 |
| CEP bem formado mas inexistente (ex.: `00000000`) | RN14 | 404 |
| ViaCEP indisponível ou lento | RN14 | 503 + formulário manual |

---

## 7. Serviço externo gratuito — ViaCEP

| Item | Detalhe |
|---|---|
| Documentação | https://viacep.com.br |
| Endpoint | `GET https://viacep.com.br/ws/{cep}/json/` (CEP com 8 dígitos, só números) |
| Chave de API | Não exige (nada a guardar fora do Git; a URL base fica em configuração) |
| Campos usados | `cep`, `logradouro`, `complemento`, `bairro`, `localidade`, `uf`, `ibge` |
| Erros | Formato inválido → HTTP 400; CEP inexistente → HTTP 200 com o campo `erro`. Versões recentes devolvem `"erro": "true"` (texto), e as antigas `"erro": true` (booleano): o `ViaCepResponse` deve aceitar os dois formatos (ex.: um `JsonConverter` próprio ou ler o campo como `JsonElement`). |

> Confirmem na documentação do ViaCEP as condições de uso vigentes e o formato exato dos erros antes da implementação, e registrem o que foi observado no README.

### Implementação no servidor

- `IViaCepClient` / `ViaCepClient` registrado com `AddHttpClient<IViaCepClient, ViaCepClient>()` no `Program.cs`, com base URL em configuração e *timeout* curto.
- `ViaCepResponse` (DTO da resposta externa) e `EnderecoSugeridoDto` (DTO devolvido pela API própria, com a flag `incompleto`).
- Tratamento:

| Caso | Tratamento na API própria |
|---|---|
| Entrada inválida | 400 com `ProblemDetails`, sem chamar o ViaCEP |
| Ausência de resultado | 404 com mensagem clara |
| Indisponibilidade / *timeout* | 503; a interface exibe o aviso e libera o preenchimento manual |
| Resposta incompleta | 200 com `incompleto = true`; a interface destaca os campos a corrigir |

### Uso do retorno

1. O endereço sugerido preenche o formulário de cadastro do tutor (logradouro, bairro, cidade, UF, código IBGE).
2. A pessoa corrige o que vier incompleto; o `Endereco` é salvo com `CorrigidoManualmente` quando houver alteração.
3. Cada consulta é registrada como **uma nova linha** em `CepConsulta` (log de auditoria: CEP, origem "ViaCEP", data/hora e resposta), o que permite mostrar **a origem e a data do dado** na apresentação. O `Endereco` aponta para a consulta que o originou; se o endereço foi digitado manualmente (ViaCEP indisponível), essa referência fica nula.

### Exemplo de requisição à API própria

```http
GET /api/publico/cep/01001000
Accept: application/json
```

---

## 8. Modelo de dados

### 8.1 Entidades (20, contra o mínimo de 17)

| # | Entidade | Tipo | Descrição |
|---|---|---|---|
| 1 | `Usuario` | Base (herança) | Credenciais, perfil e status |
| 2 | `Tutor` | Especialização | CPF, telefone |
| 3 | `Atendente` | Especialização | Matrícula |
| 4 | `Veterinario` | Especialização | CRMV e UF |
| 5 | `Endereco` | 1:1 com Tutor | Endereço completo |
| 6 | `CepConsulta` | Auditoria (log) | Uma linha por consulta ao ViaCEP: origem, data, resposta |
| 7 | `Especie` | Catálogo | Cão, Gato… |
| 8 | `Raca` | Catálogo | Pertence a uma espécie |
| 9 | `Animal` | Núcleo | Pertence a um tutor |
| 10 | `Especialidade` | Catálogo | Clínica geral, Dermatologia… |
| 11 | `VeterinarioEspecialidade` | N:N | Veterinário ↔ Especialidade |
| 12 | `Agendamento` | Núcleo | Animal + veterinário + horário + status + usuário que registrou |
| 13 | `Atendimento` | Núcleo | 1:1 com Agendamento; anamnese e diagnóstico |
| 14 | `Procedimento` | Catálogo | Nome e valor padrão |
| 15 | `AtendimentoProcedimento` | N:N | Atendimento ↔ Procedimento (quantidade, valor cobrado) |
| 16 | `Vacina` | Catálogo | Espécie-alvo, esquema de doses, valor |
| 17 | `AplicacaoVacina` | N:N com atributos | Animal ↔ Vacina no atendimento (lote, dose, reforço, próxima dose) |
| 18 | `LancamentoFinanceiro` | Núcleo | 1:1 com Atendimento; total e status |
| 19 | `ItemLancamento` | Detalhe | Itens cobrados |
| 20 | `Pagamento` | Detalhe | Pagamentos do lançamento |

### 8.2 Diagrama do banco

```mermaid
erDiagram
    USUARIO ||--o| TUTOR : "herança"
    USUARIO ||--o| ATENDENTE : "herança"
    USUARIO ||--o| VETERINARIO : "herança"
    TUTOR ||--|| ENDERECO : "1:1"
    CEP_CONSULTA |o--o{ ENDERECO : "origem do dado (opcional)"
    TUTOR ||--o{ ANIMAL : "1:N"
    ESPECIE ||--o{ RACA : "1:N"
    RACA ||--o{ ANIMAL : "1:N"
    ESPECIE ||--o{ VACINA : "1:N"
    VETERINARIO ||--o{ VETERINARIO_ESPECIALIDADE : "N:N"
    ESPECIALIDADE ||--o{ VETERINARIO_ESPECIALIDADE : "N:N"
    ANIMAL ||--o{ AGENDAMENTO : "1:N"
    VETERINARIO ||--o{ AGENDAMENTO : "1:N"
    USUARIO ||--o{ AGENDAMENTO : "registra"
    AGENDAMENTO ||--o| ATENDIMENTO : "1:1"
    ATENDIMENTO ||--o{ ATENDIMENTO_PROCEDIMENTO : "N:N"
    PROCEDIMENTO ||--o{ ATENDIMENTO_PROCEDIMENTO : "N:N"
    ATENDIMENTO ||--o{ APLICACAO_VACINA : "1:N"
    VACINA ||--o{ APLICACAO_VACINA : "1:N"
    ANIMAL ||--o{ APLICACAO_VACINA : "1:N"
    ATENDIMENTO ||--o| LANCAMENTO_FINANCEIRO : "1:1"
    TUTOR ||--o{ LANCAMENTO_FINANCEIRO : "1:N"
    LANCAMENTO_FINANCEIRO ||--|{ ITEM_LANCAMENTO : "1:N"
    LANCAMENTO_FINANCEIRO ||--o{ PAGAMENTO : "1:N"
    USUARIO ||--o{ ASPNET_USER_ROLES : "N:N (Identity)"
    ASPNET_ROLES ||--o{ ASPNET_USER_ROLES : "N:N (Identity)"

    USUARIO {
        int Id PK
        string Nome
        string Email UK
        string NormalizedEmail
        string UserName UK
        string PasswordHash
        string SecurityStamp
        int AccessFailedCount
        datetimeoffset LockoutEnd
        string Perfil
        bool Ativo
    }
    TUTOR {
        int Id PK, FK
        string Cpf UK
        string Telefone
    }
    ATENDENTE {
        int Id PK, FK
        string Matricula UK
    }
    VETERINARIO {
        int Id PK, FK
        string Crmv UK
        string UfCrmv
    }
    ENDERECO {
        int TutorId PK, FK
        int CepConsultaId FK "nulo se digitado manualmente"
        string Cep
        string Logradouro
        string Numero
        string Complemento
        string Bairro
        string Cidade
        string Uf
        string CodigoIbge
        bool CorrigidoManualmente
    }
    CEP_CONSULTA {
        int Id PK
        string Cep "indice nao unico"
        string Origem
        string RespostaJson
        datetime ConsultadoEm
        bool Incompleto
    }
    ESPECIE {
        int Id PK
        string Nome UK
    }
    RACA {
        int Id PK
        int EspecieId FK
        string Nome
    }
    ANIMAL {
        int Id PK
        int TutorId FK
        int RacaId FK
        string Nome
        date DataNascimento
        decimal PesoKg
        bool Ativo
    }
    ESPECIALIDADE {
        int Id PK
        string Nome UK
    }
    VETERINARIO_ESPECIALIDADE {
        int VeterinarioId PK, FK
        int EspecialidadeId PK, FK
    }
    AGENDAMENTO {
        int Id PK
        int AnimalId FK
        int VeterinarioId FK
        int CriadoPorUsuarioId FK
        datetime DataHora
        int DuracaoMin
        string Motivo
        string Status
    }
    ATENDIMENTO {
        int Id PK
        int AgendamentoId FK, UK
        string Anamnese
        string Diagnostico
        datetime IniciadoEm
        datetime ConcluidoEm
        string Status
    }
    PROCEDIMENTO {
        int Id PK
        string Nome
        decimal ValorPadrao
        bool Ativo
    }
    ATENDIMENTO_PROCEDIMENTO {
        int AtendimentoId PK, FK
        int ProcedimentoId PK, FK
        int Quantidade
        decimal ValorCobrado
    }
    VACINA {
        int Id PK
        int EspecieId FK
        string Nome
        int TotalDosesEsquema
        int IntervaloDosesDias
        int ReforcoDias
        decimal ValorPadrao
    }
    APLICACAO_VACINA {
        int Id PK
        int AtendimentoId FK
        int VacinaId FK
        int AnimalId FK
        int NumeroDose
        bool EhReforco
        string Lote
        date DataAplicacao
        date ProximaDoseEm
        decimal ValorCobrado
    }
    LANCAMENTO_FINANCEIRO {
        int Id PK
        int AtendimentoId FK, UK
        int TutorId FK
        decimal ValorTotal
        string Status
        datetime CriadoEm
    }
    ITEM_LANCAMENTO {
        int Id PK
        int LancamentoFinanceiroId FK
        string Descricao
        int Quantidade
        decimal ValorUnitario
        string Origem
    }
    PAGAMENTO {
        int Id PK
        int LancamentoFinanceiroId FK
        decimal Valor
        string Forma
        datetime PagoEm
    }
    ASPNET_ROLES {
        int Id PK
        string Name
        string NormalizedName UK "Administrador, Atendente, Veterinario, Tutor"
        string ConcurrencyStamp
    }
    ASPNET_USER_ROLES {
        int UserId PK, FK "Usuarios.Id"
        int RoleId PK, FK "AspNetRoles.Id"
    }
```

### 8.3 Cardinalidades exigidas

| Tipo | Onde aparece |
|---|---|
| **1:1** | `Tutor`–`Endereco`; `Agendamento`–`Atendimento`; `Atendimento`–`LancamentoFinanceiro` |
| **1:N** | `Tutor`–`Animal`; `Especie`–`Raca`; `Raca`–`Animal`; `Veterinario`–`Agendamento`; `Animal`–`Agendamento`; `Lancamento`–`Item`; `Lancamento`–`Pagamento`; entre outros |
| **N:N** | `Veterinario`–`Especialidade`; `Atendimento`–`Procedimento` (com quantidade e valor); `Animal`–`Vacina` via `AplicacaoVacina` (com lote e dose) |

### 8.4 Herança, encapsulamento e validações

**Herança:** `Usuario` → `Tutor`, `Atendente`, `Veterinario` (*table-per-type* no EF Core). `Usuario` herda de `IdentityUser<int>` (ASP.NET Core Identity), então a cadeia é `IdentityUser<int>` → `Usuario` → `Tutor`/`Atendente`/`Veterinario`. O administrador é um `Usuario` com perfil `Administrador`. Cada perfil também é uma role do Identity (`AspNetRoles`/`AspNetUserRoles`); essas tabelas são de infraestrutura e não entram na contagem das 20 entidades de domínio. Senha, e-mail e bloqueio são alterados só pelo `UserManager`; as regras do usuário (`DefinirNome`, `Inativar`, `Reativar`) continuam encapsuladas.

**Encapsulamento:** propriedades com `private set`, construtores que garantem o estado válido e coleções expostas como `IReadOnlyCollection`. As regras ficam em métodos de domínio:

- `Agendamento.Criar`, `Cancelar`, `IniciarAtendimento`
- `Atendimento.AdicionarProcedimento`, `AplicarVacina`, `Concluir`
- `AplicacaoVacina.CalcularProximaDose`
- `LancamentoFinanceiro.RegistrarPagamento`
- `Animal.Inativar`

**Invariantes que o domínio/serviço deve garantir:**

- `AplicacaoVacina.AnimalId` é redundante (o animal também é alcançável por Atendimento → Agendamento → Animal); é mantido para facilitar as consultas de histórico e próximas doses, mas deve ser **igual** ao animal do agendamento — `Atendimento.AplicarVacina` preenche esse campo, ele nunca vem do cliente.
- `AtendimentoProcedimento` tem PK composta (`AtendimentoId`, `ProcedimentoId`): repetir um procedimento incrementa `Quantidade` (RN08).
- `LancamentoFinanceiro.AtendimentoId` tem índice único (proteção contra duplicidade na RN11).
- `Agendamento.CriadoPorUsuarioId` referencia `Usuario` (e não `Atendente`), pois tutores, atendentes e administradores podem agendar.

**Data Annotations (exemplos):**

| Campo | Validação |
|---|---|
| `Usuario.Email` | `[Required]`, `[EmailAddress]`, `[StringLength(150)]`, índice único |
| `Tutor.Cpf` | `[Required]`, `[RegularExpression(@"^\d{11}$")]` + validação de dígito verificador |
| `Endereco.Cep` | `[Required]`, `[RegularExpression(@"^\d{8}$")]` |
| `Endereco.Uf` | `[Required]`, `[StringLength(2, MinimumLength = 2)]` |
| `Animal.Nome` | `[Required]`, `[StringLength(80)]` |
| `Animal.PesoKg` | `[Range(0.1, 200)]` |
| `Veterinario.Crmv` | `[Required]`, `[StringLength(20)]` |
| Valores monetários | `[Column(TypeName = "decimal(18,2)")]`, `[Range(0, 100000)]` |
| `Pagamento.Valor` | `[Range(0.01, 100000)]` |
| `AplicacaoVacina.Lote` | `[Required]`, `[StringLength(40)]` |

---

## 9. Arquitetura proposta

```
PetCareHub.sln
├── src/PetCareHub.Domain   → entidades, enums, regras de negócio (opcional: pode ficar em Data)
├── src/PetCareHub.Data     → DbContext, Configurations, Migrations, Seed
├── src/PetCareHub.Api      → Controllers, Services, Integrations/ViaCep, DTOs, JWT, Swagger
└── src/PetCareHub.Web      → front-end que consome a API
```

- **Plataforma:** ASP.NET Core 10 (ou superior), EF Core e SQL Server. Informar no README a versão exata do SDK (`dotnet --version`).
- **Registros no `Program.cs`:** `AddDbContext` (SQL Server), serviços de negócio (`AddScoped`), `AddHttpClient<IViaCepClient, ViaCepClient>`, autenticação JWT Bearer, políticas de autorização por perfil, Swagger com esquema Bearer e o *seeder*.
- **Segredos fora do Git:** *connection string* e chave do JWT via *User Secrets* ou variáveis de ambiente. O repositório traz apenas um `appsettings` de exemplo.
- **Migrations:** versionadas no repositório; o README traz os comandos para aplicá-las.
- **Datas e fuso horário:** instantes (`DataHora`, `IniciadoEm`, `ConcluidoEm`, `PagoEm`, `ConsultadoEm`) gravados em UTC (`DateTime` UTC ou `DateTimeOffset`); regras baseadas em "dia" (agenda do dia, RN07, próxima dose) calculadas no fuso `America/Sao_Paulo`. Datas puras (`DataNascimento`, `DataAplicacao`, `ProximaDoseEm`) usam `DateOnly`.

---

## 10. API própria

Documentada no Swagger/OpenAPI. Códigos usados: 400 entrada inválida, 401 sem autenticação, 403 sem permissão, 404 não encontrado, 409 conflito, 422 regra de negócio violada, 503 serviço externo indisponível.

### 10.1 Operações públicas (sem token)

| Método | Rota | Descrição |
|---|---|---|
| GET | `/api/publico/especies` | Espécies e raças |
| GET | `/api/publico/vacinas` | Catálogo de vacinas |
| GET | `/api/publico/procedimentos` | Procedimentos e valores |
| GET | `/api/publico/veterinarios` | Veterinários e especialidades |
| GET | `/api/publico/cep/{cep}` | Consulta ao ViaCEP (integração externa) |
| POST | `/api/auth/login` | Autenticação e emissão do JWT |
| POST | `/api/auth/registrar-tutor` | Autocadastro de tutor com endereço |

### 10.2 Operações autenticadas

| Método | Rota | Perfis | Descrição |
|---|---|---|---|
| GET | `/api/tutores` e `/api/tutores/{id}` | Atendente, Admin (Tutor: só o próprio `{id}`) | Lista/busca tutores (por nome ou CPF) |
| POST | `/api/tutores` | Atendente, Admin | Cadastro de tutor no balcão, com endereço (RN14); cria o usuário do tutor com senha provisória |
| GET/POST/PUT/DELETE | `/api/animais` e `/api/animais/{id}` | Tutor (próprios), Atendente, Admin; Veterinário só GET | **CRUD do recurso** (RN01; DELETE inativa — RN15) |
| POST | `/api/agendamentos` | Tutor, Atendente, Admin | Agenda consulta (RN03, RN04) |
| POST | `/api/agendamentos/{id}/cancelar` | Tutor, Atendente, Admin | Cancela (RN06) |
| POST | `/api/agendamentos/{id}/registrar-falta` | Atendente, Admin | Marca `Faltou` (RN05) |
| GET | `/api/agendamentos` | Todos autenticados | Lista conforme o perfil (filtro por data, ex.: `?data=2026-12-01`) |
| POST | `/api/agendamentos/{id}/iniciar-atendimento` | Veterinário | Inicia o atendimento (RN07) |
| GET | `/api/atendimentos/{id}` | Veterinário, Atendente, Admin | Atendimento com procedimentos e vacinas |
| PUT | `/api/atendimentos/{id}` | Veterinário (seu atendimento) | Atualiza anamnese e diagnóstico (só `EmAtendimento`) |
| POST | `/api/atendimentos/{id}/procedimentos` | Veterinário | Registra procedimento (RN08) |
| POST | `/api/atendimentos/{id}/vacinas` | Veterinário | Aplica vacina (RN09, RN10) |
| POST | `/api/atendimentos/{id}/concluir` | Veterinário | **Operação principal de regra:** conclui e gera o lançamento (RN11, RN12) |
| GET | `/api/animais/{id}/historico` | Tutor (próprio), Atendente, Veterinário, Admin | Histórico clínico do animal |
| GET | `/api/animais/{id}/proximas-doses` | Idem | Próximas doses de vacina |
| GET | `/api/financeiro/lancamentos` | Tutor (próprios), Atendente, Admin | Lista lançamentos (filtros: tutor, status) |
| GET | `/api/financeiro/lancamentos/{id}` | Tutor (próprio), Atendente, Admin | Lançamento com itens e pagamentos |
| POST | `/api/financeiro/lancamentos/{id}/pagamentos` | Atendente, Admin | Registra pagamento (RN13) |
| PUT | `/api/tutores/{id}/endereco` | Tutor (próprio), Atendente | Correção manual do endereço (RN14) |
| CRUD | `/api/admin/procedimentos`, `/vacinas`, `/usuarios` | Admin | Gestão de catálogos e usuários |

### 10.3 Exemplo de requisição autenticada

```http
POST /api/atendimentos/42/concluir
Authorization: Bearer {token-do-veterinario}
```

---

## 11. Front-end

Consome a API própria nas etapas do fluxo principal (CEP, agendamento, atendimento, histórico). A tecnologia (por exemplo, ASP.NET Core MVC/Razor com Bootstrap e JavaScript, ou Blazor) é uma decisão da dupla.

| Tela | Perfil | Conteúdo |
|---|---|---|
| Login | Todos | Autenticação; redireciona conforme o perfil |
| Cadastro de tutor | Visitante, Atendente | Campo de CEP com busca, preenchimento automático e edição dos campos incompletos |
| Meus animais | Tutor, Atendente | Lista e formulário (CRUD) |
| Agendar consulta | Tutor, Atendente | Escolha de animal, veterinário e horário |
| Agenda | Veterinário, Atendente, Tutor | Agenda filtrada por perfil e data; Atendente cancela e registra falta |
| Atendimento | Veterinário | Anamnese, diagnóstico, procedimentos, vacinas e botão de concluir |
| Histórico do animal | Tutor, Atendente, Veterinário | Linha do tempo, próximas doses e cobrança |
| Financeiro | Atendente, Tutor | Lançamento, itens e registro de pagamento |
| Catálogos e usuários | Admin | Manutenção de cadastros |

**Requisitos de experiência:** estados de **carregamento**, **sucesso**, **ausência de dados** e **erro** em cada tela relevante; textos legíveis, navegação identificável, hierarquia visual e identidade consistentes; demonstração do fluxo principal em duas larguras (celular, por exemplo 375 px, e desktop, por exemplo 1280 px).

---

## 12. Roteiro de apresentação

- [ ] Executar a versão identificada pelo hash do commit final.
- [ ] Partir dos dados iniciais (seed), executar o teste de aceite da seção 6.2 pela interface.
- [ ] Mostrar o resultado persistido no SQL Server (seção 6.3).
- [ ] Confirmar o estado final por consulta à API (histórico e lançamento).
- [ ] Identificar a regra de negócio que permitiu ou impediu cada operação (ex.: RN04 e RN11).
- [ ] Mostrar o retorno do ViaCEP **e** uma falha tratada (CEP inválido, inexistente ou serviço fora do ar).
- [ ] Demonstrar uma rota pública e uma operação protegida **com e sem** autorização (401 e 403).
- [ ] Mostrar a interface em duas larguras.
- [ ] Explicar uma mudança própria, da motivação ao efeito observado na aplicação (trabalho individual).
- [ ] Se o ViaCEP estiver fora do ar: exibir a falha tratada e uma evidência anterior (print/log) de consulta real com o mesmo código.

---

## 13. Autoria e histórico de commits

Trabalho individual, com autoria identificável no Git. A relação completa entre funcionalidades e commits está na seção **Autoria e Histórico de Commits** do README.

| Integrante | Funcionalidades implementadas | Commits |
|---|---|---|
| Vladimir Coutinho Gimenes Filho ([@VladimirCGF](https://github.com/VladimirCGF)) | Solução completa (domínio, EF Core/SQL Server, API, ViaCEP, front-end, script de aceite); testes xUnit; migração para o ASP.NET Core Identity; documentação e diagramas | `bb1737f`, `ab92ec6`, `6285b93`, `af6be4f`, `4396154`, `4753a9f`, `9b7a1cb` |

---

## 14. Marcos e checklist de entrega

As datas serão informadas pelo professor.

| Marco | Entrega | Status |
|---|---|---|
| 1 — Definição | URL do repositório com acesso ao professor, nomes e perfis Git, cenário escolhido, diagrama de casos de uso (seção 4) | [ ] |
| 2 — Escopo | Este documento (perfis, regras, teste de aceite, API escolhida e uso do retorno) + diagrama do banco (seção 8.2) | [x] |
| 3 — Versão final | Código, migrations, seed, front-end, documentação da API, README, hash do commit final e apresentação | [ ] |

**O README deve conter:**

- [x] Versão do SDK e pré-requisitos
- [x] Configuração local do SQL Server
- [x] Comandos para restaurar dependências, aplicar migrations e iniciar os projetos
- [x] URLs da interface e do Swagger
- [x] Perfis de demonstração e dados de teste
- [x] Roteiro de aceite
- [x] Exemplo de requisição pública e de requisição autenticada
- [x] Endereço da documentação do ViaCEP (https://viacep.com.br)
- [x] Autoria por integrante, com commits/PRs

**Regra de nota máxima (lembrete):** se a aplicação não rodar **ou** o teste de aceite não for concluído de ponta a ponta, a nota de cada integrante fica limitada a 3,5. Priorizem o fluxo da seção 6.2 funcionando antes de refinamentos.

---

## 15. Premissas e decisões em aberto

1. **Duração da consulta (30 min) e antecedência de cancelamento (2 h):** valores propostos; a dupla define.
2. **Esquema de vacinas:** 3 doses, 21 dias de intervalo e reforço de 365 dias são exemplos; ajustar por vacina. O intervalo é tratado como **mínimo** (RN09); se quiserem tolerância (ex.: aceitar até 2 dias antes), registrem aqui.
3. **Início do atendimento:** permitido em qualquer horário do dia do agendamento (RN07). Alternativa mais restrita: a partir de N minutos antes do horário marcado.
4. **Cadastro de tutor no balcão:** o atendente define uma senha provisória (ou o tutor fica sem acesso até redefinir); a dupla escolhe o mecanismo.
5. **Mapeamento da herança:** *table-per-type* sugerido; *table-per-hierarchy* também atende.
6. **Tecnologia do front-end:** HTML5, Bootstrap 5 e JavaScript (`fetch`) consumindo a API própria (`PetCareHub.Web`).
7. **Pagamentos:** apenas registro interno, sem gateway.
8. **Entidades:** são 20 contra o mínimo de 17, o que dá margem para cortar até 3 se o prazo apertar. Candidatas: `Especialidade` + `VeterinarioEspecialidade` (a N:N continua coberta por `AtendimentoProcedimento` e `AplicacaoVacina`) e `Atendente` (vira apenas um `Usuario` com perfil `Atendente`, perdendo a matrícula). **Não cortar** `Pagamento`, `ItemLancamento` nem `CepConsulta`: as três são usadas no teste de aceite (passos 2 e 13 e consultas da seção 6.3). Conferir antes com o professor se a contagem de entidades de associação for questionada.
9. **Nomes de tabelas nas consultas SQL:** dependem do mapeamento final no EF Core.
