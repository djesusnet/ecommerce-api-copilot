# E-commerce API

Uma API completa de E-commerce construída com .NET 9 e RavenDB.

## Características

- **Autenticação JWT**: Sistema seguro de autenticação com tokens JWT
- **Gerenciamento de Produtos**: CRUD completo para produtos
- **Carrinho de Compras**: Adicionar, remover e atualizar itens no carrinho
- **Sistema de Pedidos**: Criação e rastreamento de pedidos
- **Gerenciamento de Clientes**: Registro e atualização de perfis
- **Documentação Swagger**: Interface interativa para testar a API
- **RavenDB**: Banco de dados NoSQL de alta performance

## Tecnologias Utilizadas

- .NET 9
- RavenDB
- JWT Authentication
- Swagger/OpenAPI
- ASP.NET Core Web API

## Estrutura do Projeto

```
EcommerceAPI/
├── Controllers/          # Controladores da API
├── Models/              # Modelos de dados
├── DTOs/                # Data Transfer Objects
├── Services/            # Lógica de negócio
├── Configuration/       # Configurações (RavenDB, etc.)
├── .github/            # Instruções do GitHub Copilot
└── README.md           # Este arquivo
```

## Pré-requisitos

- .NET 9 SDK
- RavenDB Server (pode ser executado via Docker)

## Instalação e Configuração

### 1. Clonar o repositório
```bash
git clone <url-do-repositorio>
cd ExampleAPI
```

### 2. Configurar RavenDB

#### Opção A: Docker (Recomendado)
```bash
docker run -d --name ravendb -p 8080:8080 ravendb/ravendb:latest
```

#### Opção B: Download direto
Baixe e execute o RavenDB de https://ravendb.net/download

### 3. Configurar a aplicação

Edite o arquivo `appsettings.json` se necessário:
```json
{
  "RavenDB": {
    "Urls": [ "http://localhost:8080" ],
    "DatabaseName": "EcommerceDB"
  }
}
```

### 4. Executar a aplicação
```bash
dotnet restore
dotnet run
```

A API estará disponível em:
- HTTPS: https://localhost:7000
- HTTP: http://localhost:5000
- Swagger UI: https://localhost:7000 (raiz da aplicação)

## Endpoints da API

### Autenticação
- `POST /api/auth/register` - Registrar novo cliente
- `POST /api/auth/login` - Login de cliente

### Produtos
- `GET /api/products` - Listar todos os produtos
- `GET /api/products/{id}` - Obter produto por ID
- `POST /api/products` - Criar produto (requer autenticação)
- `PUT /api/products/{id}` - Atualizar produto (requer autenticação)
- `DELETE /api/products/{id}` - Excluir produto (requer autenticação)
- `GET /api/products/category/{categoryId}` - Produtos por categoria
- `GET /api/products/search?searchTerm={term}` - Buscar produtos

### Carrinho de Compras
- `GET /api/cart` - Obter carrinho do cliente (requer autenticação)
- `POST /api/cart/items` - Adicionar item ao carrinho (requer autenticação)
- `PUT /api/cart/items` - Atualizar quantidade do item (requer autenticação)
- `DELETE /api/cart/items/{productId}` - Remover item do carrinho (requer autenticação)
- `DELETE /api/cart` - Limpar carrinho (requer autenticação)

### Pedidos
- `GET /api/orders` - Listar pedidos do cliente (requer autenticação)
- `GET /api/orders/{id}` - Obter pedido por ID (requer autenticação)
- `POST /api/orders` - Criar novo pedido (requer autenticação)
- `PUT /api/orders/{id}/status` - Atualizar status do pedido (admin)
- `PUT /api/orders/{id}/payment-status` - Atualizar status do pagamento (admin)

### Clientes
- `GET /api/customers/profile` - Obter perfil do cliente (requer autenticação)
- `PUT /api/customers/profile` - Atualizar perfil do cliente (requer autenticação)

## Autenticação

A API utiliza JWT (JSON Web Tokens) para autenticação. Para acessar endpoints protegidos:

1. Registre-se ou faça login via `/api/auth/register` ou `/api/auth/login`
2. Use o token retornado no header `Authorization: Bearer {token}`

## Exemplos de Uso

### Registrar um cliente
```json
POST /api/auth/register
{
  "firstName": "João",
  "lastName": "Silva",
  "email": "joao@email.com",
  "password": "senha123",
  "phoneNumber": "+5511999999999",
  "dateOfBirth": "1990-01-01"
}
```

### Criar um produto
```json
POST /api/products
Authorization: Bearer {token}
{
  "name": "Smartphone XYZ",
  "description": "Smartphone com 128GB",
  "price": 899.99,
  "stockQuantity": 50,
  "categoryId": "electronics",
  "brand": "TechBrand",
  "imageUrl": "https://example.com/image.jpg",
  "tags": ["smartphone", "electronics", "mobile"]
}
```

### Adicionar item ao carrinho
```json
POST /api/cart/items
Authorization: Bearer {token}
{
  "productId": "products/1-A",
  "quantity": 2
}
```

## Contribuição

1. Fork o projeto
2. Crie uma branch para sua feature (`git checkout -b feature/AmazingFeature`)
3. Commit suas mudanças (`git commit -m 'Add some AmazingFeature'`)
4. Push para a branch (`git push origin feature/AmazingFeature`)
5. Abra um Pull Request

## Licença

Este projeto está sob a licença MIT. Veja o arquivo `LICENSE` para mais detalhes.

## Suporte

Para suporte, abra uma issue no GitHub ou entre em contato através do email.