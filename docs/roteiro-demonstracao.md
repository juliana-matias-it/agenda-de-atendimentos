# Roteiro de demonstração — Agenda de Atendimentos

## Objetivo

Demonstrar o funcionamento da API utilizando um cenário inspirado na rotina real de uma manicure autônoma.

A apresentação contempla o problema identificado, a solução desenvolvida, as regras de negócio, os requisitos técnicos e a execução das principais funcionalidades pelo Swagger.

## Tempo estimado

| Etapa | Duração |
|---|---:|
| Apresentação do problema e público-alvo | 2 minutos |
| Objetivo da API e MVP | 2 minutos |
| Arquitetura e tecnologias utilizadas | 3 minutos |
| Demonstração pelo Swagger | 8 minutos |
| Testes e qualidade do código | 1 minuto |
| Facilidades e dificuldades encontradas | 2 minutos |
| Considerações finais | 1 minuto |
| **Total** | **19 minutos** |

## 1. Contextualização do problema

O projeto foi desenvolvido a partir de uma entrevista com uma manicure autônoma que atende aproximadamente três a quatro clientes por semana.

Durante o levantamento de requisitos, foram identificadas as seguintes necessidades:

- Organização dos horários de atendimento.
- Controle dos agendamentos realizados.
- Identificação de conflitos de horários.
- Gerenciamento de cancelamentos e remarcações.
- Organização dos retornos quinzenais.

A profissional relatou uma situação em que uma cliente cancelou o atendimento em cima da hora. Outras clientes interessadas naquele horário já haviam procurado outra profissional, ocasionando prejuízo financeiro.

Esse relato orientou a definição das funcionalidades da aplicação.

## 2. Objetivo da API

Centralizar o gerenciamento dos atendimentos de profissionais autônomas, permitindo organizar a agenda, evitar conflitos de horários e acompanhar os resultados financeiros.

## 3. MVP

O Produto Mínimo Viável contempla:

- Cadastro e autenticação de profissionais.
- Configuração do expediente.
- Gerenciamento de clientes.
- Gerenciamento de serviços.
- Criação de agendamentos.
- Controle de conflitos de horários.
- Alteração do status dos atendimentos.
- Consulta da agenda diária.
- Consulta do faturamento mensal.

## 4. Requisitos técnicos aplicados

- Desenvolvimento de API REST com C# e .NET 10.
- Arquitetura em camadas.
- Programação orientada a objetos.
- Injeção de dependência.
- Repository Pattern.
- DTOs para entrada e saída de dados.
- Entity Framework Core.
- Banco de dados SQLite.
- Relacionamentos entre entidades.
- Migrations.
- Autenticação JWT.
- Hash de senhas.
- Tratamento centralizado de exceções.
- Programação assíncrona.
- Controle de concorrência.
- Testes automatizados com xUnit.
- Documentação com Swagger.
- Publicação na AWS EC2.
- HTTPS com certificado digital.

## 5. Preparação da demonstração

Acessar o [Swagger da aplicação](https://3.145.16.28/swagger).

Utilizar uma conta nova e dados fictícios para cada ensaio.

Anotar os identificadores retornados pelas requisições.

| Registro | Identificador |
|---|---|
| Profissional | |
| Cliente Lia | |
| Cliente Bia | |
| Serviço Pé e mão | |
| Agendamento de Lia às 10h | |
| Agendamento de Bia às 16h | |
| Agendamento de Bia às 10h | |
| Agendamento de Bia às 15h | |
| Retorno quinzenal de Bia | |

Os identificadores utilizados nos exemplos devem ser substituídos pelos valores retornados pela API.

## 6. Demonstração das funcionalidades

### 6.1. Cadastro da profissional

**POST /api/auth/cadastro**

```json
{
  "nome": "Janete",
  "email": "janete.demonstracao4827@example.test",
  "senha": "Demonstracao2026!"
}
```

Resultado esperado: `201 Created`.

Utilizar um e-mail exclusivo e uma senha de teste própria em cada demonstração.

Destacar que a senha é armazenada utilizando hash e que a resposta não expõe informações sensíveis.

### 6.2. Autenticação

**POST /api/auth/login**

```json
{
  "email": "janete.demonstracao4827@example.test",
  "senha": "Demonstracao2026!"
}
```

Resultado esperado: `200 OK`.

1. Copiar o token JWT.
2. Clicar em Authorize.
3. Inserir o token sem o prefixo Bearer.
4. Confirmar a autorização.

Explicar que o token identifica a profissional autenticada e permite o acesso aos próprios dados.

### 6.3. Configuração do expediente

Cadastrar o expediente de terça-feira e quarta-feira.

**PUT /api/expediente/2**

**PUT /api/expediente/3**

```json
{
  "inicio": "09:00:00",
  "fim": "18:00:00"
}
```

Resultado esperado: `200 OK`.

Consultar os expedientes cadastrados.

**GET /api/expediente**

### 6.4. Cadastro das clientes

**POST /api/clientes**

Cliente Lia:

```json
{
  "nome": "Lia",
  "telefone": "(51) 99999-0000"
}
```

Cliente Bia:

```json
{
  "nome": "Bia",
  "telefone": "(51) 98888-0000"
}
```

Resultado esperado: `201 Created` para cada cadastro.

### 6.5. Cadastro do serviço

**POST /api/servicos**

```json
{
  "nome": "Pé e mão",
  "duracaoMinutos": 60,
  "preco": 70.00
}
```

Resultado esperado: `201 Created`.

Explicar que a duração e o preço foram definidos com base nas informações coletadas durante a entrevista.

### 6.6. Criar um agendamento para Lia

**POST /api/agendamentos**

```json
{
  "clienteId": 1,
  "servicoId": 1,
  "inicio": "2026-11-17T10:00:00"
}
```

Resultado esperado: `201 Created`.

Conferir:

- Início às 10h.
- Término às 11h.
- Preço aplicado de R$ 70,00.
- Status Agendado.

Destacar que a aplicação calcula automaticamente o horário de término.

### 6.7. Demonstrar um conflito de horários

Tentar cadastrar Bia durante o atendimento de Lia.

**POST /api/agendamentos**

```json
{
  "clienteId": 2,
  "servicoId": 1,
  "inicio": "2026-11-17T10:30:00"
}
```

Resultado esperado: `409 Conflict`.

Explicar que o atendimento de Lia termina às 11h e que a aplicação impede a sobreposição de horários.

### 6.8. Criar um agendamento válido para Bia

**POST /api/agendamentos**

```json
{
  "clienteId": 2,
  "servicoId": 1,
  "inicio": "2026-11-17T16:00:00"
}
```

Resultado esperado: `201 Created`.

### 6.9. Consultar a agenda diária

**GET /api/agendamentos?data=2026-11-17**

Resultado esperado: `200 OK`.

| Cliente | Início | Fim | Status |
|---|---|---|---|
| Lia | 10h | 11h | Agendado |
| Bia | 16h | 17h | Agendado |

Demonstrar que os atendimentos são apresentados em ordem cronológica.

### 6.10. Cancelar o atendimento de Lia

**PATCH /api/agendamentos/{id}/status**

Utilizar o identificador do agendamento de Lia.

```json
{
  "status": "Cancelado"
}
```

Resultado esperado: `200 OK`.

Explicar que o cancelamento libera o horário e preserva o histórico do atendimento.

### 6.11. Reaproveitar o horário liberado

Cadastrar Bia no horário anteriormente reservado para Lia.

**POST /api/agendamentos**

```json
{
  "clienteId": 2,
  "servicoId": 1,
  "inicio": "2026-11-17T10:00:00"
}
```

Resultado esperado: `201 Created`.

Consultar novamente a agenda diária e demonstrar que o registro cancelado permanece disponível.

### 6.12. Remarcar o atendimento de Bia

Cancelar o agendamento de Bia das 16h.

**PATCH /api/agendamentos/{id}/status**

```json
{
  "status": "Cancelado"
}
```

Resultado esperado: `200 OK`.

Criar um novo agendamento para as 15h.

**POST /api/agendamentos**

```json
{
  "clienteId": 2,
  "servicoId": 1,
  "inicio": "2026-11-17T15:00:00"
}
```

Resultado esperado: `201 Created`.

Explicar que a remarcação preserva o registro original e cria um novo atendimento.

### 6.13. Registrar um retorno quinzenal

Criar manualmente um novo atendimento para Bia, 15 dias depois.

**POST /api/agendamentos**

```json
{
  "clienteId": 2,
  "servicoId": 1,
  "inicio": "2026-12-02T10:00:00"
}
```

Resultado esperado: `201 Created`.

Consultar a agenda de 02/12/2026 e demonstrar que os agendamentos são independentes.

### 6.14. Concluir o atendimento

Concluir o atendimento de Bia realizado em 17/11/2026 às 10h.

**PATCH /api/agendamentos/{id}/status**

```json
{
  "status": "Concluido"
}
```

Resultado esperado: `200 OK`.

### 6.15. Conferir o histórico da agenda

**GET /api/agendamentos?data=2026-11-17**

Resultado esperado:

| Cliente | Início | Fim | Status |
|---|---|---|---|
| Lia | 10h | 11h | Cancelado |
| Bia | 10h | 11h | Concluido |
| Bia | 15h | 16h | Agendado |
| Bia | 16h | 17h | Cancelado |

### 6.16. Consultar o faturamento mensal

**GET /api/faturamento?ano=2026&mes=11**

Resultado esperado: `200 OK`.

```json
{
  "ano": 2026,
  "mes": 11,
  "quantidade": 1,
  "total": 70
}
```

Explicar que apenas os atendimentos concluídos são contabilizados no faturamento.

### 6.17. Demonstrar o isolamento entre contas

1. Remover o token atual utilizando Logout no Swagger.
2. Consultar uma rota protegida e conferir o retorno 401.
3. Cadastrar uma segunda profissional com outro e-mail.
4. Realizar login com a segunda conta.
5. Autorizar o novo token.
6. Consultar os clientes.
7. Consultar a agenda de 17/11/2026.
8. Consultar o faturamento de novembro.

Resultados esperados:

- Lista de clientes vazia.
- Agenda vazia.
- Faturamento igual a zero.

Explicar que cada profissional possui acesso exclusivamente aos próprios registros.

## 7. Testes e qualidade do código

Apresentar os resultados dos testes automatizados.

| Indicador | Resultado |
|---|---:|
| Testes executados | 187 |
| Testes aprovados | 187 |
| Testes com falha | 0 |
| Erros de compilação | 0 |
| Avisos de compilação | 0 |

Destacar os testes relacionados a:

- Autenticação e autorização.
- Validação de dados.
- Conflitos de horários.
- Requisições simultâneas.
- Isolamento entre contas.
- Integridade referencial.
- Faturamento mensal.
- Fluxo completo da aplicação.

## 8. Facilidades e dificuldades encontradas

### Facilidades

- Utilização do Swagger para testar os endpoints.
- Organização das funcionalidades em camadas.
- Reutilização de componentes e serviços.
- Utilização do Entity Framework Core para acesso ao banco.
- Utilização de migrations para versionamento do banco de dados.

### Dificuldades

- Transformação das necessidades da usuária em regras de negócio.
- Implementação da autenticação JWT.
- Validação de sobreposição de horários.
- Tratamento de requisições simultâneas.
- Configuração dos testes de integração.
- Isolamento dos dados entre profissionais.
- Configuração da infraestrutura AWS.
- Publicação da aplicação em ambiente Linux.
- Configuração do Nginx e do certificado HTTPS.

## 9. Melhorias futuras

- Consulta de horários disponíveis por período.
- Retornos recorrentes automáticos.
- Lembretes de atendimento.
- Lista de espera para cancelamentos.
- Controle de deslocamento.
- Interface gráfica para utilização da agenda.
- Automatização do processo de publicação com CI/CD.

## 10. Checklist de entrega

### Código e qualidade

- [ ] Revisar a organização das camadas.
- [ ] Conferir código duplicado e arquivos de exemplo.
- [ ] Conferir o isolamento dos dados entre contas.
- [ ] Conferir as restrições de exclusão.
- [ ] Verificar se existem informações sensíveis versionadas.
- [x] Corrigir avisos de compilação.
- [x] Corrigir a vulnerabilidade identificada nas dependências.
- [x] Executar os testes automatizados.
- [ ] Validar a versão final em uma cópia limpa do repositório.

### Documentação

- [x] Atualizar o README.
- [x] Documentar as regras de negócio.
- [x] Documentar o modelo de dados.
- [x] Documentar a arquitetura da aplicação.
- [x] Documentar os testes automatizados.
- [ ] Finalizar o roteiro de demonstração.

### Publicação

- [x] Publicar a API na AWS.
- [x] Configurar HTTPS.
- [x] Configurar renovação automática do certificado.
- [x] Validar a persistência do banco.
- [ ] Republicar a versão com as correções finais.
- [ ] Validar novamente o acesso público ao Swagger.
- [ ] Executar o roteiro completo em produção.

### Apresentação e entrega

- [ ] Finalizar os slides.
- [ ] Ensaiar a demonstração.
- [ ] Confirmar a participação das apresentadoras.
- [ ] Conferir o tempo máximo de apresentação.
- [ ] Conferir o quadro Kanban.
- [ ] Conferir as revisões das Pull Requests.
- [ ] Realizar o merge final para a main.
- [ ] Registrar o commit da versão entregue.
- [ ] Validar os links públicos.
- [ ] Confirmar o canal de entrega.
- [ ] Submeter o projeto ao bootcamp.

## Links

- [Repositório](https://github.com/juliana-matias-it/agenda-de-atendimentos)
- [Swagger público](https://3.145.16.28/swagger)
- [README](../README.md)
- [Definição do MVP](mvp.md)
- [Modelo de dados](modelo.md)
- [Documentação da API](api.md)
- [Documentação dos testes](testes.md)