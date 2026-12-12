# Convenções da API

## JSON

Usar camelCase nos nomes das propriedades, seguindo o padrão
do ASP.NET Core. Exemplo: clienteId, dataHora e nomeCompleto.

## Datas e horários

Usar ISO 8601 para datas e horários.

Os horários de atendimento seguem o fuso de São Paulo
(America/Sao_Paulo). Nos campos que representam data e hora
de um agendamento, informar também o deslocamento UTC.

Exemplo fictício:
2026-11-20T14:00:00-03:00

Para campos que representam apenas uma data, usar YYYY-MM-DD.
Exemplo: 2026-11-20.

## Rotas e exemplos

A API ainda não possui rotas funcionais.

Documentar as rotas e seus exemplos conforme cada
funcionalidade for implementada. Usar somente dados fictícios.

## Organização

- Controllers: receber requisições e retornar respostas HTTP.
- Services: implementar regras de negócio.
- Repositories: acessar o banco de dados.

Criar cada pasta ao adicionar seu primeiro arquivo.

## Tratamento de erros

O middleware centraliza o tratamento de exceções e retorna
erros no formato Problem Details (application/problem+json).

Erros inesperados retornam HTTP 500 com uma mensagem genérica.
Os detalhes da exceção ficam somente nos logs da aplicação.

O mapeamento de exceções de negócio para outros status HTTP
será acrescentado conforme as funcionalidades forem implementadas.

## Expediente da profissional

As rotas de expediente exigem autenticação JWT. A profissional é identificada pelo token; seu id não deve ser enviado no corpo da requisição.

Cada profissional pode definir um intervalo por dia da semana.

### Dias da semana

O parâmetro `dia` segue esta convenção:

| Valor | Dia |
|---|---|
| 0 | Domingo |
| 1 | Segunda-feira |
| 2 | Terça-feira |
| 3 | Quarta-feira |
| 4 | Quinta-feira |
| 5 | Sexta-feira |
| 6 | Sábado |

### Consultar expediente

`GET /api/expediente`

Retorna `200` com os dias da profissional autenticada, ordenados pelo número do dia da semana.

Quando não houver expediente cadastrado, retorna uma lista vazia.

Exemplo de resposta:

```json
[
  {
    "diaDaSemana": 1,
    "inicio": "09:00:00",
    "fim": "12:00:00"
  }
]
```

### Criar ou atualizar expediente

`PUT /api/expediente/{dia}`

Cria o expediente do dia informado ou atualiza o registro existente.

Os campos `inicio` e `fim` são obrigatórios e devem usar horários no formato `HH:mm:ss`. O início deve ser anterior ao fim, dentro do mesmo dia.

Exemplo para segunda-feira:

`PUT /api/expediente/1`

```json
{
  "inicio": "09:00:00",
  "fim": "12:00:00"
}
```

Retorna `200` com o expediente salvo, inclusive na primeira definição.

Retorna `400` para dia fora da faixa de 0 a 6, campos ausentes, horários inválidos ou início igual ou posterior ao fim.

### Remover expediente

`DELETE /api/expediente/{dia}`

- `204`: expediente removido, sem corpo de resposta.
- `404`: a profissional autenticada não possui expediente nesse dia.
- `400`: dia fora da faixa de 0 a 6.

### Autenticação e preservação dos dados

- As três rotas retornam `401` quando não há autenticação válida.
- Cada profissional consulta e altera apenas o próprio expediente.
- Alterar ou remover o expediente não modifica os agendamentos já gravados.
- A funcionalidade de novos agendamentos deverá consultar o expediente vigente.

## Clientes

As rotas exigem autenticação JWT. A profissional é identificada pelo token; seu id não deve ser enviado no corpo da requisição.

Cada profissional consulta e altera apenas as próprias clientes.

### Dados de entrada

POST e PUT recebem:

```json
{
  "nome": "Lia",
  "telefone": "(51) 99999-0000"
}
```

- `nome`: obrigatório, entre 2 e 100 caracteres. Espaços nas extremidades são removidos.
- `telefone`: texto obrigatório, preservado exatamente como informado, incluindo espaços, parênteses, hífens e zeros.

### Cadastrar cliente

`POST /api/clientes`

Retorna `201` com a cliente criada:

```json
{
  "id": 1,
  "nome": "Lia",
  "telefone": "(51) 99999-0000"
}
```

Dados inválidos retornam `400`. Por exemplo, nome `"A"` é rejeitado com erro de validação no campo `Nome`.

### Listar clientes

`GET /api/clientes`

Retorna `200` com as clientes da profissional autenticada, ordenadas por nome e id.

Quando não há clientes, retorna `[]`.

### Atualizar cliente

`PUT /api/clientes/{id}`

Recebe o mesmo formato do cadastro e altera apenas nome e telefone.

- `200`: cliente atualizada, com id, nome e telefone.
- `400`: dados inválidos.
- `404`: cliente inexistente ou pertencente a outra profissional.

### Excluir cliente

`DELETE /api/clientes/{id}`

- `204`: cliente excluída, sem corpo de resposta.
- `404`: cliente inexistente ou pertencente a outra profissional.
- `409`: cliente possui algum agendamento vinculado.

O bloqueio considera todos os status de agendamento, inclusive cancelado. A restrição de chave estrangeira no banco também impede a exclusão caso um vínculo surja entre a consulta e a tentativa de remoção.

### Autenticação

Todas as rotas retornam `401` quando não há autenticação válida.

## Serviços

As rotas exigem autenticação JWT. A profissional é identificada pelo token; seu id não deve ser enviado no corpo da requisição.

Cada profissional consulta e altera apenas os próprios serviços.

### Dados de entrada

POST e PUT recebem:

```json
{
  "nome": "Pé e mão",
  "duracaoMinutos": 60,
  "preco": 70.00
}
```

- `nome`: obrigatório, entre 2 e 100 caracteres. Espaços nas extremidades são removidos antes de salvar.
- `duracaoMinutos`: inteiro obrigatório, de pelo menos 5 minutos e múltiplo de 5.
- `preco`: decimal obrigatório, maior ou igual a zero. Preço zero é permitido; campo ausente não é.
- Os erros de validação dos campos retornam `400`.

O conjunto “Pé e mão” é cadastrado como um único serviço.

### Cadastrar serviço

`POST /api/servicos`

Retorna `201` com id, nome, duração e preço:

```json
{
  "id": 1,
  "nome": "Pé e mão",
  "duracaoMinutos": 60,
  "preco": 70.00
}
```

### Listar serviços

`GET /api/servicos`

Retorna `200` com os serviços da profissional autenticada, ordenados por nome e id.

Quando não há serviços, retorna `[]`.

### Atualizar serviço

`PUT /api/servicos/{id}`

Recebe o mesmo formato do cadastro e altera apenas nome, duração e preço.

Exemplo:

```json
{
  "nome": "Pé e mão",
  "duracaoMinutos": 75,
  "preco": 80.00
}
```

- `200`: serviço atualizado, com id, nome, duração e preço.
- `400`: dados inválidos.
- `404`: serviço inexistente ou pertencente a outra profissional.

A alteração preserva os horários e o preço aplicado dos agendamentos já gravados. A criação de novos agendamentos deverá utilizar a duração e o preço vigentes.

### Excluir serviço

`DELETE /api/servicos/{id}`

- `204`: serviço excluído, sem corpo de resposta.
- `404`: serviço inexistente ou pertencente a outra profissional.
- `409`: serviço possui algum agendamento vinculado.

O bloqueio considera todos os status, inclusive cancelado. A restrição de chave estrangeira também protege o histórico se um vínculo surgir entre a consulta e a tentativa de exclusão.

### Autenticação

Todas as rotas retornam `401` quando não há autenticação válida.

## Criar agendamento

`POST /api/agendamentos`

Exige autenticação JWT. A profissional é identificada pelo token.

### Entrada

```json
{
  "clienteId": 2,
  "servicoId": 3,
  "inicio": "2026-12-15T10:00:00"
}
```

- `clienteId`: obrigatório, inteiro positivo.
- `servicoId`: obrigatório, inteiro positivo.
- `inicio`: obrigatório, em ISO 8601, no horário local da agenda, sem sufixo de fuso.

A cliente e o serviço devem pertencer à profissional autenticada.

Fim, preço aplicado, status e profissional são definidos pelo servidor.

### Resposta de sucesso

Retorna `201`:

```json
{
  "id": 1,
  "clienteId": 2,
  "servicoId": 3,
  "inicio": "2026-12-15T10:00:00",
  "fim": "2026-12-15T11:00:00",
  "precoAplicado": 70,
  "status": "Agendado"
}
```

O status inicial é `Agendado`, enviado como texto no JSON.

O fim é calculado com a duração do serviço. O preço vigente é copiado para `precoAplicado`.

Alterações posteriores no serviço não modificam os horários nem o preço aplicado dos agendamentos existentes. Novos agendamentos utilizam os valores atualizados.

### Expediente e conflitos

O atendimento deve começar e terminar no mesmo dia, dentro do expediente vigente.

Existe conflito quando:

`novoInicio < existenteFim && novoFim > existenteInicio`

- A consulta considera apenas agendamentos da profissional autenticada.
- Agendamentos cancelados não ocupam o intervalo.
- Agendado, Concluído e Faltou continuam ocupando o intervalo.
- Horários encostados são permitidos: um atendimento pode começar exatamente quando outro termina.
- O início do agendamento não precisa seguir passos de 30 minutos. Esse passo será utilizado na consulta de horários livres.

### Retorno quinzenal

O retorno é criado manualmente por outro POST, com início 15 dias depois.

Cada agendamento é independente e passa pelas mesmas validações de expediente e disponibilidade. Não há criação automática de recorrência.

### Requisições simultâneas

A verificação final de conflito e a gravação ocorrem na mesma transação SQLite não adiada.

O teste de concorrência utiliza conexões separadas para o mesmo banco temporário e verifica que dois POSTs para a mesma vaga resultam em um `201`, um `409` e apenas um registro.

### Respostas de erro

- `400`: campos inválidos, início com fuso, dia sem expediente ou atendimento fora dos limites do expediente ou do mesmo dia.
- `401`: autenticação ausente ou inválida.
- `404`: cliente ou serviço inexistente ou pertencente a outra profissional.
- `409`: conflito com um agendamento que ocupa o intervalo.

## Alterar status de agendamento

`PATCH /api/agendamentos/{id}/status`

Exige autenticação JWT. O agendamento é buscado pelo id e pela profissional autenticada.

### Entrada

```json
{
  "status": "Concluido"
}
```

O campo `status` é obrigatório. Os valores do enum são enviados como texto:

- `Agendado`
- `Concluido`
- `Cancelado`
- `Faltou`

Números e valores desconhecidos retornam `400`.

### Transições permitidas

Somente um agendamento com status `Agendado` pode mudar para:

- `Concluido`: atendimento realizado.
- `Cancelado`: atendimento desmarcado.
- `Faltou`: cliente não compareceu.

A alteração retorna `200` com o agendamento atualizado.

Repetir o mesmo status, definir `Agendado` ou tentar alterar um registro que já está Concluido, Cancelado ou Faltou retorna `409`.

A mudança preserva cliente, serviço, início, fim e preço aplicado.

### Disponibilidade

- `Cancelado` libera o intervalo, desde que não existam outros conflitos.
- `Concluido` e `Faltou` continuam ocupando o intervalo.
- O registro original permanece no banco.

### Alterações simultâneas

A atualização no banco exige que o status atual ainda seja `Agendado`.

Duas chamadas simultâneas para o mesmo registro permitem apenas uma mudança: uma retorna `200` e a outra `409`. O status da chamada vencedora é preservado.

### Remarcação

A remarcação utiliza duas operações independentes:

1. Conferir a disponibilidade pretendida.
2. Cancelar o agendamento original com PATCH.
3. Criar outro agendamento com POST.

Exemplo de cancelamento:

```json
{
  "status": "Cancelado"
}
```

O novo registro começa como `Agendado`.

Se o novo POST falhar, o original permanece `Cancelado`. A profissional deve escolher outro horário e tentar novamente. As duas operações não formam uma transação única.

### Respostas

- `200`: status alterado.
- `400`: status ausente, numérico ou desconhecido.
- `401`: autenticação ausente ou inválida.
- `404`: agendamento inexistente ou de outra profissional.
- `409`: transição não permitida ou registro alterado por outra chamada.

### Integração com faturamento

Somente agendamentos com status `Concluido` entram no faturamento mensal. O período é determinado pela data de início do atendimento.

## Consultar agenda diária

`GET /api/agendamentos?data=2026-12-22`

Exige autenticação JWT. Retorna apenas os agendamentos da profissional autenticada.

### Parâmetro obrigatório

- `data`: data válida no formato exato `yyyy-MM-dd`.
- Data ausente, inexistente ou em outro formato retorna `400`.
- A data `9999-12-31` também retorna `400`, pois não permite calcular o início do próximo dia.

### Resposta

Retorna `200` com uma lista ordenada pelo início do atendimento e, em caso de empate, pelo id.

Exemplo:

```json
[
  {
    "id": 10,
    "clienteId": 2,
    "nomeCliente": "Lia",
    "servicoId": 3,
    "nomeServico": "Pé e mão",
    "inicio": "2026-12-22T10:00:00",
    "fim": "2026-12-22T11:00:00",
    "precoAplicado": 70,
    "status": "Agendado"
  },
  {
    "id": 9,
    "clienteId": 3,
    "nomeCliente": "Bia",
    "servicoId": 3,
    "nomeServico": "Pé e mão",
    "inicio": "2026-12-22T16:00:00",
    "fim": "2026-12-22T17:00:00",
    "precoAplicado": 70,
    "status": "Cancelado"
  }
]
```

### Regras da consulta

- Inclui todos os status, inclusive Cancelado.
- Considera o início do dia inclusivo e o início do próximo dia exclusivo.
- Dias sem registros retornam `200` com `[]`.
- Agendamentos de outras datas ou profissionais não aparecem.
- Início, fim e preço aplicado são os valores gravados no agendamento.
- Os nomes da cliente e do serviço refletem os cadastros atuais.
- Alterar a duração ou o preço do serviço não modifica o fim histórico nem o preço aplicado.

Os campos `nomeCliente` e `nomeServico` também são preenchidos nas respostas de criação de agendamento e alteração de status.

### Respostas de erro

- `400`: data ausente, inválida ou não suportada.
- `401`: autenticação ausente ou inválida.

## Consultar faturamento mensal

`GET /api/faturamento?ano=2026&mes=11`

Exige autenticação JWT. Retorna o faturamento e a quantidade de atendimentos concluídos da profissional autenticada.

### Parâmetros obrigatórios

- `ano`: inteiro de 1 a 9999.
- `mes`: inteiro de 1 a 12.
- Dezembro de 9999 não é aceito, pois não permite calcular o início do mês seguinte.

Parâmetros ausentes, não numéricos ou fora dos limites retornam `400`.

### Resposta

Retorna `200`:

```json
{
  "ano": 2026,
  "mes": 11,
  "quantidade": 3,
  "total": 280.00
}
```

Quando não há atendimentos concluídos no período:

```json
{
  "ano": 2026,
  "mes": 11,
  "quantidade": 0,
  "total": 0
}
```

### Regras do cálculo

- Considera somente agendamentos com status `Concluido`.
- Usa a data de início do agendamento para determinar o mês.
- Inclui o primeiro instante do mês e exclui o primeiro instante do mês seguinte.
- Soma `PrecoAplicado`, registrado no agendamento.
- Alterações posteriores no preço do serviço não modificam o faturamento histórico.
- A soma utiliza `decimal`, preservando centavos.
- Um atendimento concluído com preço zero entra na quantidade, sem aumentar o total.
- Agendado, Cancelado e Faltou não entram na quantidade nem no total.
- Dados de outras profissionais não entram no cálculo.

### Respostas de erro

- `400`: ano ou mês ausente, inválido ou não suportado.
- `401`: autenticação ausente ou inválida.