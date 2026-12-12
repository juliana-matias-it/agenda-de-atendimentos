# Agenda de Atendimentos

API REST desenvolvida em C# e .NET 10 para auxiliar profissionais autônomas na organização de seus atendimentos, no gerenciamento de clientes e serviços e no acompanhamento do faturamento mensal.

Projeto final do Bootcamp Back-end .NET da WoMakersCode, em parceria com o Instituto Localiza.

## Aplicação publicada

A aplicação está hospedada na AWS e disponível para testes através do Swagger.

- [Acessar o Swagger](https://3.145.16.28/swagger)
- [Acessar a aplicação](https://3.145.16.28/)
- [Repositório no GitHub](https://github.com/juliana-matias-it/agenda-de-atendimentos)

**URL base da API:** `https://3.145.16.28/api`

Para realizar os testes, utilize exclusivamente dados fictícios.

## Contextualização do problema

O projeto foi inspirado na rotina de uma manicure autônoma que atende cerca de três a quatro clientes por semana, com horários que variam conforme a disponibilidade das clientes.

Durante o levantamento de requisitos, foram identificadas dificuldades relacionadas à organização dos horários, aos cancelamentos de última hora e à perda de oportunidades de atendimento.

Em uma das situações relatadas, uma cliente cancelou o atendimento em cima da hora. Outras clientes que haviam solicitado o mesmo horário já tinham procurado outra profissional, ocasionando prejuízo financeiro.

A aplicação foi desenvolvida para centralizar essas informações, facilitar a consulta da agenda e evitar conflitos de horários.

## MVP — Produto Mínimo Viável

A primeira versão da aplicação permite que a profissional organize seus atendimentos de forma centralizada, consulte sua agenda diária e gerencie os horários reservados.

O MVP contempla o fluxo desde o cadastro da profissional até a conclusão do atendimento e a consulta do faturamento mensal.

Consulte a [documentação do MVP](docs/mvp.md).

## Funcionalidades

### Autenticação

- Cadastro de profissionais.
- Login com e-mail e senha.
- Autenticação utilizando JWT.
- Armazenamento seguro de senhas utilizando hash.
- Validação de e-mail duplicado.
- Isolamento dos dados entre profissionais.

### Expediente

- Cadastro dos dias e horários de atendimento.
- Consulta do expediente semanal.
- Atualização dos horários de atendimento.
- Remoção de dias de expediente.
- Validação dos horários de início e fim.

### Clientes

- Cadastro de clientes.
- Listagem de clientes.
- Atualização de dados cadastrais.
- Exclusão de clientes sem agendamentos vinculados.
- Preservação do histórico de atendimentos.

### Serviços

- Cadastro de serviços.
- Definição de preço e duração.
- Listagem de serviços.
- Atualização de serviços.
- Exclusão de serviços sem agendamentos vinculados.

### Agendamentos

- Criação de agendamentos.
- Cálculo automático do horário de término.
- Validação do expediente da profissional.
- Prevenção de conflitos de horários.
- Proteção contra reservas simultâneas para o mesmo intervalo.
- Preservação do preço e da duração originais.
- Consulta da agenda diária em ordem cronológica.
- Registro de conclusão, cancelamento e falta.
- Remarcação de atendimentos com preservação do histórico.
- Registro manual de retornos quinzenais.

### Faturamento

- Consulta do faturamento mensal.
- Consulta da quantidade de atendimentos concluídos.
- Cálculo baseado no preço registrado no momento do agendamento.

## Tecnologias utilizadas

| Tecnologia | Finalidade |
|---|---|
| C# | Linguagem de programação |
| .NET 10 | Plataforma de desenvolvimento |
| ASP.NET Core Web API | Desenvolvimento da API REST |
| Entity Framework Core | Mapeamento e acesso ao banco de dados |
| SQLite | Banco de dados relacional |
| LINQ | Consultas e manipulação de dados |
| JWT | Autenticação e autorização |
| PasswordHasher | Geração e verificação de hash de senhas |
| Swagger / OpenAPI | Documentação e execução dos endpoints |
| xUnit | Testes automatizados |
| WebApplicationFactory | Testes de integração |
| Git e GitHub | Versionamento de código |
| AWS EC2 | Hospedagem da aplicação |
| Amazon EBS | Armazenamento persistente |
| Ubuntu Server 24.04 LTS | Sistema operacional do servidor |
| Nginx | Proxy reverso |
| Let's Encrypt | Certificado HTTPS |
| Certbot | Emissão e renovação do certificado |
| systemd | Gerenciamento do serviço da API |

## Arquitetura da aplicação

A aplicação utiliza uma arquitetura em camadas, com separação de responsabilidades entre Controllers, Services e Repositories.

```mermaid
flowchart TD
    A[Cliente HTTP / Swagger] --> B[Controllers]
    B --> C[Services]
    C --> D[Repositories]
    D --> E[Entity Framework Core]
    E --> F[(SQLite)]

    G[DTOs] -.-> B
    H[Models] -.-> C
    H -.-> D
    I[Middlewares] -.-> B
```

| Camada | Responsabilidade |
|---|---|
| Controllers | Receber requisições HTTP e retornar respostas |
| Services | Executar regras de negócio |
| Repositories | Consultar e persistir dados |
| DTOs | Definir os dados de entrada e saída da API |
| Models | Representar as entidades do domínio |
| Data | Configurar o contexto e as migrations do banco |
| Middlewares | Centralizar o tratamento de exceções |
| Exceptions | Representar exceções específicas da aplicação |
| Serialization | Configurar a serialização de dados |

## Arquitetura de publicação na AWS

A aplicação está hospedada em uma instância Amazon EC2 com Ubuntu Server 24.04 LTS.

O Nginx recebe as requisições externas por HTTPS e as encaminha à aplicação ASP.NET Core, executada pelo servidor Kestrel.

```mermaid
flowchart TD
    A[Navegador / Swagger] -->|HTTPS - Porta 443| B

    subgraph AWS["AWS - Amazon EC2"]
        B[Nginx - Proxy Reverso]
        C[ASP.NET Core 10 - Kestrel]
        D[Entity Framework Core]
        E[(SQLite - Amazon EBS)]
        F[systemd]
        G[Certbot / Let's Encrypt]

        B -->|HTTP - Porta 5000| C
        C --> D
        D --> E
        F -.->|Gerenciamento do serviço| C
        G -.->|Certificado HTTPS| B
    end
```

### Infraestrutura

| Recurso | Configuração |
|---|---|
| Provedor | Amazon Web Services |
| Serviço | Amazon EC2 |
| Região | us-east-2 — Ohio |
| Tipo de instância | t3.micro |
| Sistema operacional | Ubuntu Server 24.04 LTS |
| Armazenamento | Amazon EBS — 20 GiB gp3 |
| Ambiente | Production |
| Servidor de aplicação | Kestrel |
| Proxy reverso | Nginx |
| Protocolo | HTTPS |
| Banco de dados | SQLite |

### Persistência dos dados

Os arquivos da aplicação e do banco de dados são armazenados em diretórios separados.

| Diretório | Finalidade |
|---|---|
| `/var/www/agenda-api` | Arquivos publicados da aplicação |
| `/var/lib/agenda-api` | Banco de dados SQLite |

Essa organização permite atualizar os arquivos da aplicação preservando o banco de dados.

A persistência foi validada por meio da reinicialização do serviço da API e posterior consulta dos dados cadastrados.

### Segurança da infraestrutura

- Acesso administrativo via SSH utilizando chave privada.
- Porta SSH restrita ao endereço IP autorizado.
- Comunicação externa utilizando HTTPS.
- Redirecionamento de HTTP para HTTPS.
- Certificado digital emitido pelo Let's Encrypt.
- Renovação automática do certificado utilizando Certbot.
- Recarregamento automático do Nginx após a renovação.
- Aplicação .NET acessível internamente pela porta 5000.
- Configurações sensíveis armazenadas fora do repositório.
- Inicialização automática da aplicação utilizando systemd.

## Modelo de dados

A aplicação possui cinco entidades principais.

| Entidade | Descrição |
|---|---|
| Profissional | Representa a proprietária da agenda |
| Cliente | Representa uma cliente cadastrada pela profissional |
| Servico | Representa um serviço oferecido |
| Expediente | Representa os dias e horários de atendimento |
| Agendamento | Representa a reserva de um atendimento |

```mermaid
erDiagram
    PROFISSIONAL ||--o{ CLIENTE : cadastra
    PROFISSIONAL ||--o{ SERVICO : oferece
    PROFISSIONAL ||--o{ EXPEDIENTE : define
    PROFISSIONAL ||--o{ AGENDAMENTO : possui
    CLIENTE ||--o{ AGENDAMENTO : realiza
    SERVICO ||--o{ AGENDAMENTO : compoe

    PROFISSIONAL {
        int Id PK
        string Nome
        string Email
        string SenhaHash
    }

    CLIENTE {
        int Id PK
        string Nome
        string Telefone
        int ProfissionalId FK
    }

    SERVICO {
        int Id PK
        string Nome
        int DuracaoMinutos
        decimal Preco
        int ProfissionalId FK
    }

    EXPEDIENTE {
        int Id PK
        int ProfissionalId FK
        int DiaDaSemana
        time Inicio
        time Fim
    }

    AGENDAMENTO {
        int Id PK
        int ProfissionalId FK
        int ClienteId FK
        int ServicoId FK
        datetime Inicio
        datetime Fim
        decimal PrecoAplicado
        int Status
    }
```

Consulte a [documentação do modelo de dados](docs/modelo.md).

## Regras de negócio

### Autenticação e autorização

- O e-mail da profissional deve ser único.
- O e-mail é normalizado antes da consulta e persistência.
- A senha deve possuir pelo menos oito caracteres.
- Apenas o hash da senha é armazenado.
- Cada profissional possui acesso exclusivamente aos próprios dados.
- O identificador da profissional é obtido a partir do token JWT validado.
- Cadastro e login são públicos.
- As demais rotas exigem autenticação.

### Expediente

- O dia da semana deve estar entre 0 e 6.
- O horário inicial deve ser anterior ao horário final.
- Cada profissional pode cadastrar um intervalo por dia da semana.
- Alterações no expediente preservam os agendamentos existentes.

| Valor | Dia da semana |
|---|---|
| 0 | Domingo |
| 1 | Segunda-feira |
| 2 | Terça-feira |
| 3 | Quarta-feira |
| 4 | Quinta-feira |
| 5 | Sexta-feira |
| 6 | Sábado |

### Serviços

- O nome deve possuir entre 2 e 100 caracteres.
- A duração mínima é de cinco minutos.
- A duração deve ser múltipla de cinco.
- O preço deve ser maior ou igual a zero.
- Alterações de preço e duração preservam os valores dos agendamentos anteriores.

### Agendamentos

- O horário de término é calculado automaticamente.
- O atendimento deve permanecer dentro do expediente.
- O atendimento deve começar e terminar no mesmo dia.
- A cliente e o serviço devem pertencer à profissional autenticada.
- O preço aplicado é registrado no momento do agendamento.
- Horários sobrepostos são recusados.
- Agendamentos consecutivos são permitidos.
- Agendamentos cancelados liberam o horário.

A verificação de conflito utiliza a seguinte condição:

```csharp
novoInicio < existenteFim && novoFim > existenteInicio
```

Considerando um atendimento existente das 10h às 11h:

| Novo atendimento | Resultado |
|---|---|
| 09:00 às 10:00 | Permitido |
| 09:30 às 10:30 | Conflito |
| 10:00 às 11:00 | Conflito |
| 10:15 às 10:45 | Conflito |
| 10:30 às 11:30 | Conflito |
| 11:00 às 12:00 | Permitido |

### Status dos agendamentos

```mermaid
stateDiagram-v2
    [*] --> Agendado
    Agendado --> Concluido
    Agendado --> Cancelado
    Agendado --> Faltou
```

| Status | Descrição | Ocupa horário | Entra no faturamento |
|---|---|---|---|
| Agendado | Atendimento reservado | Sim | Não |
| Concluido | Atendimento realizado | Sim | Sim |
| Cancelado | Atendimento desmarcado | Não | Não |
| Faltou | Cliente não compareceu | Sim | Não |

Apenas agendamentos com status `Agendado` podem ter seu status alterado.

Após uma alteração para um status final, novas alterações retornam `409 Conflict`.

Para remarcar um atendimento, a profissional deve cancelar o registro original e criar um novo agendamento.

### Faturamento

- Apenas atendimentos concluídos são contabilizados.
- O cálculo utiliza o preço registrado no agendamento.
- O mês de referência é determinado pela data de início do atendimento.
- Meses sem atendimentos concluídos retornam quantidade e total iguais a zero.
- Os cálculos monetários utilizam o tipo `decimal`.

### Concorrência

A aplicação possui mecanismos para evitar inconsistências em requisições simultâneas.

- Índice único para impedir cadastros com e-mails duplicados.
- Verificação de disponibilidade dentro de uma transação para impedir reservas simultâneas no mesmo intervalo.
- Atualização condicional do status para impedir que duas requisições sobrescrevam o resultado de um atendimento.
- Restrições de integridade referencial para preservar o histórico de agendamentos.

## Endpoints

### Autenticação

| Método | Endpoint | Descrição |
|---|---|---|
| POST | `/api/auth/cadastro` | Cadastrar profissional |
| POST | `/api/auth/login` | Autenticar profissional |
| GET | `/api/auth/profissional-autenticada` | Consultar profissional autenticada |

### Expediente

| Método | Endpoint | Descrição |
|---|---|---|
| GET | `/api/expediente` | Consultar expediente |
| PUT | `/api/expediente/{dia}` | Cadastrar ou atualizar expediente |
| DELETE | `/api/expediente/{dia}` | Remover expediente |

### Clientes

| Método | Endpoint | Descrição |
|---|---|---|
| POST | `/api/clientes` | Cadastrar cliente |
| GET | `/api/clientes` | Listar clientes |
| PUT | `/api/clientes/{id}` | Atualizar cliente |
| DELETE | `/api/clientes/{id}` | Excluir cliente |

### Serviços

| Método | Endpoint | Descrição |
|---|---|---|
| POST | `/api/servicos` | Cadastrar serviço |
| GET | `/api/servicos` | Listar serviços |
| PUT | `/api/servicos/{id}` | Atualizar serviço |
| DELETE | `/api/servicos/{id}` | Excluir serviço |

### Agendamentos

| Método | Endpoint | Descrição |
|---|---|---|
| POST | `/api/agendamentos` | Criar agendamento |
| GET | `/api/agendamentos?data=2026-12-15` | Consultar agenda diária |
| PATCH | `/api/agendamentos/{id}/status` | Alterar status do agendamento |

### Faturamento

| Método | Endpoint | Descrição |
|---|---|---|
| GET | `/api/faturamento?ano=2026&mes=12` | Consultar faturamento mensal |

Consulte a [documentação completa da API](docs/api.md).

## Como testar a aplicação publicada

Acesse o [Swagger](https://3.145.16.28/swagger).

Para executar cada requisição, selecione o endpoint, clique em **Try it out**, preencha os dados e clique em **Execute**.

### 1. Cadastrar uma profissional

`POST /api/auth/cadastro`

Utilize um e-mail fictício exclusivo e uma senha própria para os testes.

```json
{
  "nome": "Profissional Teste",
  "email": "profissional4827@example.test",
  "senha": "TesteJwt123!"
}
```

Resultado esperado: `201 Created`.

Caso o e-mail já esteja cadastrado, utilize outro endereço fictício.

### 2. Realizar login

`POST /api/auth/login`

```json
{
  "email": "profissional4827@example.test",
  "senha": "TesteJwt123!"
}
```

Resultado esperado: `200 OK`.

A resposta contém o token JWT e sua data de expiração.

### 3. Autorizar o acesso no Swagger

1. Copie o valor da propriedade `token`, sem as aspas.
2. Clique em **Authorize**.
3. Cole somente o token, sem o prefixo `Bearer`.
4. Clique em **Authorize**.
5. Clique em **Close**.
6. Execute `GET /api/auth/profissional-autenticada`.

Com um token válido, a rota retorna `200 OK` com o identificador da profissional autenticada.

Sem token, com token expirado ou com assinatura inválida, retorna `401 Unauthorized`.

Para obter outro token após a expiração, realize o login novamente.

### 4. Configurar o expediente

`PUT /api/expediente/2`

O valor `2` representa terça-feira.

```json
{
  "inicio": "09:00:00",
  "fim": "18:00:00"
}
```

Resultado esperado: `200 OK`.

### 5. Cadastrar uma cliente

`POST /api/clientes`

```json
{
  "nome": "Lia",
  "telefone": "(51) 99999-0000"
}
```

Resultado esperado: `201 Created`.

Guarde o identificador retornado.

### 6. Cadastrar um serviço

`POST /api/servicos`

```json
{
  "nome": "Pé e mão",
  "duracaoMinutos": 60,
  "preco": 70.00
}
```

Resultado esperado: `201 Created`.

Guarde o identificador retornado.

### 7. Criar um agendamento

`POST /api/agendamentos`

Substitua os identificadores pelos valores retornados nos cadastros anteriores.

```json
{
  "clienteId": 1,
  "servicoId": 1,
  "inicio": "2026-12-15T10:00:00"
}
```

Resultado esperado: `201 Created`.

A aplicação calcula automaticamente o horário de término e registra o preço do serviço.

Exemplo de resposta:

```json
{
  "id": 1,
  "clienteId": 1,
  "nomeCliente": "Lia",
  "servicoId": 1,
  "nomeServico": "Pé e mão",
  "inicio": "2026-12-15T10:00:00",
  "fim": "2026-12-15T11:00:00",
  "precoAplicado": 70,
  "status": "Agendado"
}
```

### 8. Testar conflito de horários

Execute novamente a requisição anterior, mantendo os mesmos dados.

Resultado esperado: `409 Conflict`.

```json
{
  "title": "Conflito de horário.",
  "status": 409,
  "detail": "Já existe um agendamento nesse intervalo.",
  "instance": "/api/agendamentos"
}
```

### 9. Consultar a agenda diária

`GET /api/agendamentos?data=2026-12-15`

Resultado esperado: `200 OK`.

A resposta apresenta os agendamentos da profissional autenticada, ordenados pelo horário de início.

### 10. Concluir o atendimento

`PATCH /api/agendamentos/{id}/status`

Informe o identificador do agendamento criado.

```json
{
  "status": "Concluido"
}
```

Resultado esperado: `200 OK`.

### 11. Consultar o faturamento mensal

`GET /api/faturamento?ano=2026&mes=12`

Considerando apenas o atendimento concluído neste exemplo, o resultado esperado é:

```json
{
  "ano": 2026,
  "mes": 12,
  "quantidade": 1,
  "total": 70
}
```

Resultado esperado: `200 OK`.

### 12. Testar uma alteração de status inválida

Tente cancelar o atendimento já concluído.

`PATCH /api/agendamentos/{id}/status`

```json
{
  "status": "Cancelado"
}
```

Resultado esperado: `409 Conflict`.

### 13. Testar um retorno quinzenal

Cadastre o expediente de quarta-feira utilizando `PUT /api/expediente/3`.

```json
{
  "inicio": "09:00:00",
  "fim": "18:00:00"
}
```

Crie um novo agendamento para a mesma cliente e serviço, 15 dias após o atendimento anterior.

`POST /api/agendamentos`

```json
{
  "clienteId": 1,
  "servicoId": 1,
  "inicio": "2026-12-30T10:00:00"
}
```

Resultado esperado: `201 Created`, desde que o horário esteja disponível.

Cada agendamento possui seu próprio registro e suas próprias validações.

## Códigos de resposta HTTP

| Código | Significado |
|---|---|
| 200 OK | Operação realizada com sucesso |
| 201 Created | Registro criado com sucesso |
| 204 No Content | Registro removido com sucesso |
| 400 Bad Request | Dados inválidos ou incompletos |
| 401 Unauthorized | Credenciais inválidas ou ausência de autenticação válida |
| 404 Not Found | Recurso inexistente ou pertencente a outra profissional |
| 409 Conflict | Conflito com uma regra de negócio ou registro existente |
| 500 Internal Server Error | Erro inesperado no servidor |

## Como executar a aplicação localmente

### Pré-requisitos

- Git.
- .NET SDK 10.x.
- Visual Studio Code ou outra IDE de sua preferência.

O projeto utiliza SQLite, portanto não é necessário instalar um servidor de banco de dados separado.

### Clonar o repositório

```powershell
git clone --branch develop https://github.com/juliana-matias-it/agenda-de-atendimentos.git
cd agenda-de-atendimentos
```

### Restaurar as dependências

Na raiz do repositório, execute:

```powershell
dotnet restore
dotnet tool restore
```

### Configurar o banco de dados

Configure a conexão no User Secrets do seu computador.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=agenda.db" --project src/Agenda.Api
```

Cada pessoa deve configurar seus próprios User Secrets.

O projeto já possui um `UserSecretsId`, portanto não é necessário executar `dotnet user-secrets init`.

### Configurar a autenticação JWT

O arquivo `src/Agenda.Api/appsettings.json` contém as configurações públicas do JWT.

```json
{
  "Jwt": {
    "Issuer": "Agenda.Api",
    "Audience": "Agenda.Cliente",
    "ExpiracaoMinutos": 60
  }
}
```

A chave de assinatura deve ser armazenada no User Secrets, fora do repositório.

Para gerar uma chave aleatória e salvá-la, execute os comandos abaixo no mesmo terminal PowerShell.

```powershell
$jwtBytes = New-Object byte[] 32

$jwtGerador = [System.Security.Cryptography.RandomNumberGenerator]::Create()

$jwtGerador.GetBytes($jwtBytes)

$jwtGerador.Dispose()

$jwtChave = [Convert]::ToBase64String($jwtBytes)

dotnet user-secrets set "Jwt:Chave" "$jwtChave" --project src/Agenda.Api
```

A chave é armazenada em Base64. A aplicação realiza a conversão para os bytes originais ao gerar e validar os tokens.

Cada ambiente deve utilizar sua própria chave.

### Aplicar as migrations

Crie ou atualize o banco de dados utilizando as migrations versionadas.

```powershell
dotnet ef database update --project src/Agenda.Api -- --environment Development
```

O banco local é armazenado no arquivo `agenda.db`, ignorado pelo Git.

### Compilar a aplicação

```powershell
dotnet build
```

### Executar a aplicação

```powershell
dotnet run --project src/Agenda.Api
```

### Abrir o Swagger localmente

Com a API em execução, acesse o endereço exibido no terminal em `Now listening on`, acrescentando `/swagger`.

Exemplo:

http://localhost:5123/swagger

A porta pode variar conforme o arquivo `src/Agenda.Api/Properties/launchSettings.json`.

O Swagger está habilitado automaticamente no ambiente `Development`.

### Encerrar a aplicação

Pressione `Ctrl+C` no terminal.

## Testes automatizados

A aplicação possui testes automatizados desenvolvidos com xUnit e WebApplicationFactory.

### Resultado da última execução antes da publicação

| Resultado | Quantidade |
|---|---:|
| Total de testes | 187 |
| Aprovados | 187 |
| Falhas | 0 |
| Ignorados | 0 |

### Cenários testados

- Cadastro de profissionais.
- Validação de dados obrigatórios.
- Duplicidade de e-mail.
- Armazenamento e validação do hash da senha.
- Autenticação JWT.
- Rejeição de tokens inválidos, ausentes ou expirados.
- Controle de acesso entre profissionais.
- Cadastro e atualização de expediente.
- Gerenciamento de clientes.
- Gerenciamento de serviços.
- Criação de agendamentos.
- Validação dos limites do expediente.
- Prevenção de conflitos de horários.
- Requisições simultâneas.
- Alterações de status.
- Preservação do histórico de atendimentos.
- Consulta da agenda diária.
- Cálculo do faturamento mensal.
- Integridade referencial do banco de dados.
- Fluxo completo da aplicação.

### Executar os testes

Na raiz do repositório, execute:

```powershell
dotnet test
```

Os testes utilizam bancos SQLite isolados e aplicam as migrations automaticamente.

Os testes de integração utilizam SQLite em memória. Os testes de concorrência utilizam arquivos temporários com conexões independentes.

As configurações de autenticação são fictícias e independentes dos User Secrets locais e do banco de produção.

Consulte a [documentação dos testes](docs/testes.md) para conhecer os cenários, a matriz de isolamento e como interpretar os resultados.

## Publicação da aplicação

### Gerar os arquivos de publicação

Na raiz do projeto, execute:

```powershell
dotnet publish src/Agenda.Api -c Release -r linux-x64 --self-contained false -o ./publish
```

A publicação é realizada para Linux x64, utilizando o ASP.NET Core Runtime 10 instalado no servidor.

### Variáveis de ambiente

O ambiente de produção utiliza as seguintes configurações:

| Variável | Finalidade |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | Ambiente de execução |
| `ASPNETCORE_URLS` | Endereço interno da aplicação |
| `ConnectionStrings__DefaultConnection` | Conexão com o banco SQLite |
| `Jwt__Chave` | Chave de assinatura do JWT |
| `Jwt__Issuer` | Emissor do token |
| `Jwt__Audience` | Destinatário do token |
| `Jwt__ExpiracaoMinutos` | Tempo de validade do token |
| `Swagger__Habilitado` | Habilitação do Swagger em produção |

As configurações sensíveis são armazenadas fora do repositório.

### Aplicar migrations em produção

Após transferir os arquivos publicados e carregar as variáveis de ambiente no servidor, execute:

```bash
cd /var/www/agenda-api

set -a
source /etc/agenda-api.env
set +a

dotnet Agenda.Api.dll --MigrarBanco=true
```

O parâmetro `MigrarBanco` permite executar as migrations pendentes e encerrar o processo sem iniciar o servidor HTTP.

### Gerenciamento do serviço

Iniciar a aplicação:

```bash
sudo systemctl start agenda-api
```

Reiniciar a aplicação:

```bash
sudo systemctl restart agenda-api
```

Consultar o estado do serviço:

```bash
sudo systemctl status agenda-api --no-pager
```

Consultar os logs da aplicação:

```bash
sudo journalctl -u agenda-api -n 50 --no-pager
```

### Validações realizadas em produção

- [x] Acesso público ao Swagger.
- [x] Comunicação via HTTPS.
- [x] Simulação da renovação automática do certificado.
- [x] Cadastro de profissional.
- [x] Autenticação JWT.
- [x] Acesso a rotas protegidas.
- [x] Cadastro de expediente.
- [x] Cadastro de cliente.
- [x] Cadastro de serviço.
- [x] Criação de agendamento.
- [x] Validação de conflito de horários.
- [x] Consulta da agenda diária.
- [x] Alteração de status.
- [x] Consulta do faturamento mensal.
- [x] Persistência dos dados após reinicialização da aplicação.

O endereço público e o certificado HTTPS estão associados ao IP atual da instância. Caso o IP seja alterado, será necessário atualizar o certificado, a configuração do Nginx e os links de acesso.

## Boas práticas aplicadas

- Programação orientada a objetos.
- Separação de responsabilidades.
- Injeção de dependência.
- Repository Pattern.
- Utilização de DTOs.
- Programação assíncrona com async/await.
- Tratamento centralizado de exceções.
- Validação de dados de entrada.
- Autenticação e autorização.
- Versionamento do banco de dados com migrations.
- Testes automatizados.
- Controle de concorrência.
- Gerenciamento de configurações por ambiente.
- Versionamento de código com Git.
- Desenvolvimento utilizando branches e Pull Requests.

## Melhorias futuras

- Consulta de horários livres por período.
- Agendamentos recorrentes automáticos.
- Envio de lembretes de atendimento.
- Lista de espera para horários cancelados.
- Controle do tempo de deslocamento entre atendimentos.
- Dashboard com indicadores financeiros.
- Desenvolvimento de uma interface gráfica.
- Automatização do processo de deploy com CI/CD.

## Documentação complementar

- [Definição do MVP](docs/mvp.md)
- [Modelo de dados](docs/modelo.md)
- [Convenções e documentação da API](docs/api.md)
- [Documentação dos testes](docs/testes.md)
- [Roteiro de demonstração](docs/roteiro-demonstracao.md)