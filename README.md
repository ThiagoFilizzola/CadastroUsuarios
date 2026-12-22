# CadastroUsuarios API

API REST desenvolvida com **ASP.NET Core e C#**, com foco em desenvolvimento backend, integração entre serviços e implementação de conceitos utilizados em sistemas distribuídos.

O projeto utiliza PostgreSQL para persistência, Redis para cache, RabbitMQ para mensageria e o Outbox Pattern para processamento confiável de eventos.

Também conta com testes automatizados, logging estruturado e observabilidade distribuída.

## Tecnologias utilizadas

- **Linguagem:** C#
- **Framework:** .NET 10 / ASP.NET Core Web API
- **Banco de dados:** PostgreSQL
- **Acesso a dados:** Dapper / Npgsql
- **Cache:** Redis
- **Mensageria:** RabbitMQ
- **Observabilidade:** OpenTelemetry / Jaeger
- **Logging:** Serilog
- **Testes:** xUnit / Moq
- **Containerização:** Docker / Docker Compose
- **Documentação:** Swagger / OpenAPI

## Funcionalidades

- Gerenciamento de usuários com operações CRUD.
- Validação de dados e tratamento de CPF duplicado.
- Cache de dados utilizando Redis.
- Circuit Breaker para resiliência nas operações de cache.
- Comunicação assíncrona utilizando RabbitMQ.
- Outbox Pattern com controle de tentativas e bloqueio de mensagens.
- Serviço independente para processamento e envio de e-mails.
- Testes automatizados com xUnit e Moq.
- Logging estruturado com Serilog.
- Rastreamento distribuído com OpenTelemetry e Jaeger.
- Containerização dos serviços com Docker Compose.

## Arquitetura e fluxo de comunicação

A API REST recebe as requisições de gerenciamento de usuários e coordena as operações com os serviços de infraestrutura.

### Diagrama da arquitetura

```mermaid
flowchart TB
    Client["Cliente / Swagger"]

    subgraph API["CadastroUsuarios API"]
        Controller["ASP.NET Core Web API"]
        Worker["Outbox Worker"]
    end

    DB[("PostgreSQL")]
    Redis[("Redis Cache")]
    Rabbit["RabbitMQ"]
    Email["EmailService"]
    SMTP["Servidor SMTP"]
    Jaeger["Jaeger / OpenTelemetry"]

    Client --> Controller
    Controller <--> Redis
    Controller --> DB
    Worker <--> DB
    Worker --> Rabbit
    Rabbit --> Email
    Email --> SMTP
    Controller -. "Traces OTLP" .-> Jaeger
```

### Fluxo de criação de usuário

1. A API recebe a requisição e valida os dados.
2. O usuário é persistido no PostgreSQL.
3. Na mesma transação, um evento é registrado na tabela Outbox.
4. O Outbox Worker identifica eventos pendentes e os publica no RabbitMQ.
5. O EmailService consome as mensagens da fila.
6. O serviço processa o evento e realiza o envio do e-mail.

O Redis é utilizado para cache, enquanto o Circuit Breaker controla falhas nas operações de cache. O OpenTelemetry permite acompanhar traces da API e das operações no banco de dados através do Jaeger.

## Como executar o projeto

### Pré-requisitos

- Git
- Docker Desktop
- Docker Compose

### Clonar o repositório

```bash
git clone https://github.com/ThiagoFilizzola/CadastroUsuarios.git
cd CadastroUsuarios
```

### Configurar variáveis de ambiente

Entre na pasta da API, onde está localizado o `docker-compose.yml`:

```bash
cd CadastroUsuarios
```

Crie um arquivo `.env` nessa pasta:

```env
POSTGRES_PASSWORD=sua_senha_postgres

RABBITMQ_DEFAULT_USER=seu_usuario
RABBITMQ_DEFAULT_PASS=sua_senha_rabbitmq

SMTP_USERNAME=seu_email
SMTP_PASSWORD=sua_senha_de_app
SMTP_FROM_EMAIL=seu_email
```

Configure suas próprias credenciais. Para SMTP, utilize uma conta autorizada a enviar e-mails.

**Importante:** nunca publique credenciais reais no repositório.

### Executar os serviços

```bash
docker compose up -d --build
```

### Acompanhar os logs

```bash
docker compose logs -f
```

### Encerrar os serviços

```bash
docker compose down
```

### Acessos locais

| Serviço | Endereço |
|---|---|
| API / Swagger | http://localhost:8080/swagger |
| RabbitMQ Management | http://localhost:15672 |
| Jaeger UI | http://localhost:16686 |
| PostgreSQL | localhost:5433 |
| Redis | localhost:6379 |

## Objetivo do projeto

Projeto desenvolvido com o objetivo de aprofundar conhecimentos em desenvolvimento backend com .NET, explorando persistência de dados, cache, mensageria, resiliência, testes automatizados e observabilidade.