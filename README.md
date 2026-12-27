# ReadTrack

[![CI](https://github.com/ddcsilva/ReadTrack/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/ddcsilva/ReadTrack/actions/workflows/ci.yml)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-blue.svg)](LICENSE)

API REST em C# para catalogar autores e livros. Permite consultar a bibliografia de um autor, cadastrar obras e atualizar os dados do acervo. Para evitar exclusões acidentais, a API bloqueia a remoção de autores que ainda têm livros vinculados.

[Executar localmente](#execução-local) · [Rotas](#rotas) · [Exemplos HTTP](ReadTrack.Api/ReadTrack.Api.http) · [Testes](#testes)

![Documentação interativa do ReadTrack no Scalar com os filtros de livros e um exemplo de resposta para 1984](docs/images/livros.png)

## Execução local

Instale o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) e execute os comandos abaixo.

```bash
git clone https://github.com/ddcsilva/ReadTrack.git
cd ReadTrack
dotnet restore --locked-mode
dotnet run --project ReadTrack.Api
```

O perfil local inicia a API em [localhost:5070](http://localhost:5070) e cria o arquivo SQLite `ReadTrack.Api/readtrack.db` na primeira execução. O catálogo inicial contém George Orwell, J. R. R. Tolkien e três livros. Os dados persistem entre execuções.

Abra o [Scalar](http://localhost:5070/scalar/) para testar as rotas ou consulte o [documento OpenAPI](http://localhost:5070/openapi/v1.json). Para buscar os livros de George Orwell, execute em outro terminal.

```bash
curl "http://localhost:5070/api/books?authorId=c9d4c053-49b6-410c-bc78-2d54a9991870"
```

No catálogo inicial, a consulta retorna *1984* e *A Revolução dos Bichos*. O arquivo [ReadTrack.Api.http](ReadTrack.Api/ReadTrack.Api.http) também demonstra como cadastrar um autor, vincular um livro, atualizar o número de páginas e remover os dados de teste.

## Rotas

| Operação | Autores | Livros | Sucesso |
| --- | --- | --- | --- |
| Listar | `GET /api/authors` | `GET /api/books` | `200` |
| Consultar por ID | `GET /api/authors/{id}` | `GET /api/books/{id}` | `200` |
| Cadastrar | `POST /api/authors` | `POST /api/books` | `201` com `Location` |
| Substituir dados | `PUT /api/authors/{id}` | `PUT /api/books/{id}` | `204` |
| Excluir | `DELETE /api/authors/{id}` | `DELETE /api/books/{id}` | `204` |

- As listas usam `page=1` e `pageSize=20` por padrão, com até 100 itens por página. Os autores são ordenados por nome e os livros por título. O ID desempata resultados iguais.
- Em `GET /api/books`, o filtro opcional `authorId` é aplicado antes da paginação.
- O cadastro de autor exige `name` e `mainGenre` (até 60 caracteres cada). O campo `writingStyle` é opcional e aceita até 500 caracteres.
- Cada livro requer `title` (até 30 caracteres), `genre` (até 20), `pageCount` positivo e `authorId` de um autor existente. Um `PUT` pode transferir o livro para outro autor.

Os erros seguem o formato **Problem Details**. Dados inválidos retornam `400`, um recurso ausente retorna `404` e a tentativa de excluir um autor com livros retorna `409`. Nesse caso, transfira ou remova os livros antes de excluir o autor.

## Arquitetura e tecnologias

| Projetos | Responsabilidade |
| --- | --- |
| `Api` e `Presentation` | ASP.NET Core 10, controllers, injeção de dependências, tratamento de erros, NLog e documentação OpenAPI com Scalar |
| `Service` e `Service.Contracts` | Regras do catálogo e conversão explícita entre entidades e DTOs |
| `Repository` e `Contracts` | Entity Framework Core 10, consultas assíncronas, persistência e migrações do SQL Server |
| `Entities` e `Shared` | Modelos de domínio, contratos HTTP e validação de entrada |
| `Tests` | Testes de integração com xUnit, WebApplicationFactory e SQLite em memória |

## SQL Server

A API usa SQL Server quando a variável `ConnectionStrings__sqlConnection` está definida. O SQLite é uma alternativa local exclusiva do ambiente `Development` e usa `EnsureCreated`. As [migrações](ReadTrack.Repository/Migrations) se aplicam apenas ao SQL Server.

Para usar uma instância acessível do SQL Server, forneça a string de conexão no ambiente do processo. Em Bash, o comando abaixo permite inseri-la sem gravar o valor no histórico do terminal.

```bash
read -rsp "Conexão do SQL Server: " ConnectionStrings__sqlConnection
export ConnectionStrings__sqlConnection
dotnet tool restore
dotnet ef database update --project ReadTrack.Repository --startup-project ReadTrack.Api
dotnet run --project ReadTrack.Api
```

Confira o banco de destino antes de aplicar as migrações. Para voltar ao SQLite, encerre a API, execute `unset ConnectionStrings__sqlConnection` e reinicie o perfil local.

> **Uso em rede**
>
> A API não implementa autenticação nem autorização. Mantenha a demonstração em localhost. Antes de expor o serviço a terceiros, configure controle de acesso, HTTPS e armazenamento seguro das credenciais. Fora de `Development`, a conexão com o SQL Server é obrigatória e as rotas do Scalar e do OpenAPI ficam desativadas.

## Testes

```bash
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet test -c Release --no-build
dotnet list package --vulnerable --include-transitive
```

Cada teste cria seu próprio banco em memória. A suíte cobre as operações de escrita e leitura, filtros, paginação, validação, integridade dos vínculos, respostas de erro e disponibilidade da documentação por ambiente. O [GitHub Actions](.github/workflows/ci.yml) também verifica se o modelo do EF Core tem mudanças pendentes de migração.

## Histórico

Os [22 commits iniciais](https://github.com/ddcsilva/ReadTrack/commits/f96735e) registram Danilo Silva como autor entre 13 e 15 de abril de 2025. O histórico e os arquivos dessa versão não identificam curso, tutorial ou artigo de origem.

## Licença

O ReadTrack é distribuído sob a [licença MIT](LICENSE). As dependências mantêm suas respectivas licenças.
