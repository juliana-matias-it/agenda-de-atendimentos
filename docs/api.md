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