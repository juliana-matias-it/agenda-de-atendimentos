# Testes automatizados

## Executar a suíte

Na raiz do repositório:

```powershell
dotnet restore
dotnet test
```

É necessário ter um SDK compatível com o projeto e o runtime .NET 10 disponíveis.

Os testes iniciam a API automaticamente. Não é necessário executar `dotnet run`, configurar User Secrets ou acessar uma API publicada.

## Executar testes específicos

Exemplo de fluxo completo:

```powershell
dotnet test --filter "FullyQualifiedName~FluxoAgendaTests"
```

Exemplo de concorrência no cadastro:

```powershell
dotnet test --filter "FullyQualifiedName~CadastroConcorrenciaTests"
```

Para listar os testes encontrados:

```powershell
dotnet test --list-tests
```

Para mostrar mais detalhes:

```powershell
dotnet test --logger "console;verbosity=normal"
```

## Interpretar o resultado

- `bem-sucedido`: teste aprovado.
- `falhou`: comportamento diferente do esperado; verificar a mensagem e a linha indicadas.
- `ignorado`: teste não executado.
- `total: 0`: nenhum teste foi executado; conferir o filtro, o nome da classe e se o arquivo foi salvo.
- Erro de compilação: corrigir antes de avaliar os resultados dos testes.

Na conclusão desta etapa, a suíte possui 187 casos aprovados. Esse número deve ser atualizado conforme novos testes forem adicionados.

## Banco e configurações

A `AgendaApiFactory` utiliza SQLite em memória, com banco isolado por instância da factory.

A `AgendaApiConcorrenciaFactory` utiliza um arquivo SQLite temporário e conexões separadas, permitindo testar requisições simultâneas. O arquivo é removido ao encerrar a factory.

As migrations são aplicadas na preparação dos bancos de teste. Não é necessário executar a ferramenta `dotnet-ef` para rodar a suíte.

As configurações JWT são fictícias e fornecidas pelas factories. Os testes não utilizam o banco nem os segredos da aplicação publicada.

Cada teste deve preparar os próprios dados e funcionar independentemente da ordem de execução.

## Cobertura por funcionalidade

| Arquivo ou classe | Verificações principais |
|---|---|
| `AgendaDbContextTests` | Unicidade e restrições de exclusão |
| `ProfissionalRepositoryTests` | Tratamento de e-mail duplicado |
| `AuthServiceTests` | Cadastro, hash e duplicidade |
| `AuthControllerTests` | Cadastro, login, validações e autenticação JWT |
| `ExpedienteControllerTests` | CRUD, horários, isolamento e preservação dos agendamentos |
| `ClientesControllerTests` | CRUD, validações, telefone preservado, isolamento e histórico |
| `ServicosControllerTests` | CRUD, duração, preço, centavos, isolamento e histórico |
| `AgendamentosControllerTests` | Criação, expediente, conflitos, retorno quinzenal e preço histórico |
| `AgendamentoConcorrenciaTests` | Dois POSTs para a mesma vaga |
| `StatusAgendamentoTests` | Transições, remarcação e alterações simultâneas |
| `AgendaDiariaTests` | Ordenação, datas, nomes, status e fim histórico |
| `FaturamentoControllerTests` | Soma dos concluídos, centavos, período e isolamento |
| `FluxoAgendaTests` | Fluxo completo por HTTP |
| `CadastroConcorrenciaTests` | Dois cadastros simultâneos com o mesmo e-mail |

Os testes de regra já estão incluídos nas funcionalidades correspondentes, utilizando banco relacional real de teste e chamadas HTTP. Não há duplicação desses cenários apenas para criar classes de testes de Service.

## Fluxo completo

O `FluxoAgendaTests` percorre:

1. Cadastro da profissional.
2. Login e uso do token.
3. Definição do expediente.
4. Cadastro da cliente.
5. Cadastro do serviço.
6. Criação do agendamento.
7. Rejeição da reserva duplicada.
8. Faturamento sem contar o atendimento ainda agendado.
9. Conclusão pelo PATCH.
10. Consulta da agenda.
11. Faturamento incluindo o concluído.
12. Bloqueio da exclusão da cliente e do serviço vinculados.

## Matriz de isolamento entre contas

| Recurso | Verificação |
|---|---|
| Clientes | B não lista, atualiza nem exclui clientes de A |
| Serviços | B não lista, atualiza nem exclui serviços de A |
| Expediente | Consultas e alterações do mesmo dia em B preservam o expediente de A |
| Agendamentos | Cliente ou serviço de outra profissional retorna 404 |
| Disponibilidade | Reserva em A não bloqueia o mesmo horário em B |
| Status | B não altera o status de um agendamento de A |
| Agenda diária | A consulta mostra somente os agendamentos da conta autenticada |
| Faturamento | O cálculo inclui somente os concluídos da conta autenticada |

As rotas protegidas também possuem testes de acesso sem token.

A matriz de horários livres será acrescentada se a I15 for implementada.

## Concorrência

Os testes utilizam conexões separadas para o mesmo banco temporário e verificam os códigos HTTP e o estado persistido:

- Criação simultânea na mesma vaga: um 201, um 409 e um agendamento.
- Alterações simultâneas de status: um 200, um 409 e preservação do status vencedor.
- Cadastro simultâneo com o mesmo e-mail: um 201, um 409 e uma conta.

## Validação em cópia limpa

Após publicar a branch, clonar o repositório em uma nova pasta e executar:

```powershell
dotnet restore
dotnet test
```

A execução deve funcionar sem copiar banco local, arquivos de build ou User Secrets.