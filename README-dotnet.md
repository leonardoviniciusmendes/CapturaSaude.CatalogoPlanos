# CapturaSaude.CatalogoPlanos (.NET 9)

Projetos: Api, Aplicacao, Dominio, Infra, Worker

Como executar localmente (pré-requisitos: dotnet 9 SDK, MySQL local ou Docker):

1. Ajuste a connection string em `src/CapturaSaude.CatalogoPlanos.Api/appsettings.json` se necessário.
2. Build e run API:

```bash
cd src/CapturaSaude.CatalogoPlanos.Api
dotnet run
```

3. Run Worker (em outra janela):

```bash
cd src/CapturaSaude.CatalogoPlanos.Worker
dotnet run
```

Usando Docker Compose:

```bash
docker-compose up --build
```

Endpoints principais:
- `POST /api/importacoes` -> corpo JSON `{ "url": "https://..." }`
- `GET /api/importacoes`
- `GET /api/importacoes/{id}`
- `GET /api/operadoras`
- `GET /api/operadoras/{id}`
- `GET /api/planos`
- `GET /api/planos/{id}`
- `GET /api/planos/{id}/precos`
- `GET /api/planos/{id}/redes`
- `GET /api/redes`
- `GET /api/dashboard`
