# Agenda de Atendimentos

## Como executar a API

### Pré-requisito

.NET SDK 10.x instalado.

### Clonar o repositório

```powershell
git clone https://github.com/womakers-squad-jaqueline-goes/agenda-de-atendimentos.git
cd agenda-de-atendimentos
```

### Restaurar as dependências

Na raiz do repositório:

```powershell
dotnet restore
dotnet tool restore
```

### Configurar o banco de dados

O projeto utiliza SQLite. Configure a conexão no User Secrets do seu computador:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=agenda.db" --project src/Agenda.Api
```

Cada integrante deve configurar os próprios User Secrets. Não é necessário executar `dotnet user-secrets init`, pois o projeto já possui um `UserSecretsId`.

### Configurar a autenticação JWT

O arquivo `src/Agenda.Api/appsettings.json` contém as configurações públicas do JWT:

```json
"Jwt": {
  "Issuer": "Agenda.Api",
  "Audience": "Agenda.Cliente",
  "ExpiracaoMinutos": 60
}
```

A chave de assinatura deve ficar no User Secrets, fora do repositório.

Para gerar uma chave aleatória e salvá-la, execute estes comandos no mesmo terminal PowerShell:

```powershell
$jwtBytes = New-Object byte[] 32
$jwtGerador = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$jwtGerador.GetBytes($jwtBytes)
$jwtGerador.Dispose()
$jwtChave = [Convert]::ToBase64String($jwtBytes)

dotnet user-secrets set "Jwt:Chave" "$jwtChave" --project src/Agenda.Api
```

A chave fica armazenada em Base64. A aplicação a converte para os bytes originais ao gerar e validar os tokens.

Cada integrante pode utilizar uma chave própria em desenvolvimento. Não compartilhe nem versione a chave.

Na publicação, configure os valores por variáveis de ambiente:

- `ConnectionStrings__DefaultConnection`
- `Jwt__Chave`
- `Jwt__Issuer`
- `Jwt__Audience`
- `Jwt__ExpiracaoMinutos`

`Jwt__Chave` deve conter uma chave aleatória em Base64, gerada para o ambiente de publicação. O User Secrets é utilizado apenas em desenvolvimento.

### Aplicar as migrations

Crie ou atualize o banco com as migrations versionadas:

```powershell
dotnet ef database update --project src/Agenda.Api -- --environment Development
```

O banco local é armazenado em `agenda.db`, ignorado pelo Git. Cada integrante deve configurar a conexão e aplicar as migrations no próprio computador.

### Compilar e executar

Na raiz do repositório:

```powershell
dotnet build
dotnet run --project src/Agenda.Api
```

### Abrir o Swagger

Com a API em execução, acesse o endereço exibido no terminal em `Now listening on`, acrescentando `/swagger`.

Exemplo:

```text
http://localhost:5123/swagger
```

A porta pode variar conforme o arquivo `src/Agenda.Api/Properties/launchSettings.json`.

O Swagger está habilitado no ambiente `Development`.

### Fazer login e acessar uma rota protegida

1. No Swagger, abra `POST /api/auth/cadastro` e clique em **Try it out**.
2. Cadastre uma profissional com dados fictícios:

   ```json
   {
     "nome": "Profissional Teste",
     "email": "profissional@example.test",
     "senha": "TesteJwt123!"
   }
   ```

3. Execute `POST /api/auth/login` com o mesmo e-mail e senha:

   ```json
   {
     "email": "profissional@example.test",
     "senha": "TesteJwt123!"
   }
   ```

4. A resposta `200` contém `token` e `expiraEm`.
5. Copie apenas o valor de `token`, sem as aspas.
6. Clique em **Authorize** e cole o token, sem escrever o prefixo `Bearer`.
7. Confirme em **Authorize** e depois em **Close**.
8. Execute `GET /api/auth/profissional-autenticada`.

Com um token válido, a rota retorna `200` com o id da profissional autenticada. Sem token, com token expirado ou com assinatura inválida, retorna `401`.

Cadastro e login são públicos. As demais rotas exigem autenticação por padrão.

O JWT contém o id da profissional na claim `sub`. O `ProfissionalAutenticadaService` centraliza a leitura e a validação desse id. Nas funcionalidades de dados próprios, os Controllers devem obter esse id e passá-lo aos Services e Repositories para filtrar os registros da profissional.

O token não contém senha nem hash. Seu conteúdo pode ser lido, portanto não deve carregar informações secretas.

Para obter outro token após a expiração, faça login novamente.

Para remover o token do Swagger, clique em **Authorize** e depois em **Logout**. Isso remove o token do Swagger, mas não o invalida no servidor.

### Encerrar a API

Pressione `Ctrl+C` no terminal.

### Convenções

Consulte [as convenções da API](docs/api.md).

### Executar os testes

Na raiz do repositório:

```powershell
dotnet test
```

Os testes que utilizam banco de dados usam SQLite em memória e aplicam as migrations automaticamente. Cada teste utiliza um banco independente, descartado ao terminar.

Os testes de autenticação utilizam configurações e chave JWT fictícias, sem depender dos User Secrets locais.

Os cenários incluem:

- Cadastro e suas validações.
- Login válido com retorno de token e expiração.
- Senha incorreta e e-mail não cadastrado com resposta genérica `401`.
- Acesso à rota protegida com token válido.
- Rejeição de token ausente, com assinatura alterada ou expirado.

Consulte [a documentação dos testes](docs/testes.md) para ver a cobertura, a matriz de isolamento e como interpretar os resultados.