# Sistema E-commerce Tienda

Sistema de e-commerce en .NET 8 con arquitectura en capas, implementando Repository Pattern, Saga Pattern, y Cache Redis.

## Tecnologías
- .NET 8 + Entity Framework Core
- PostgreSQL + Redis
- Docker & Docker Compose

## Funcionalidades
- **Productos**: CRUD con herencia (Libros/Electrónicos)
- **Inventario**: Control de stock con reservas
- **Pedidos**: Sistema completo de órdenes
- **Checkout**: Orquestador con compensaciones
- **Cache**: Redis para catálogo

## Endpoints Principales
```
GET/POST /productos         # Gestión de productos
GET/POST /stock            # Control de inventario
GET/POST /pedidos          # Sistema de pedidos
GET      /catalogo         # Productos + stock (cached)
POST     /checkout         # Proceso completo con saga
```

## Ejecución

### Con Docker (Recomendado)
```bash
docker-compose up --build
# API disponible en: http://localhost:8080
```

### Desarrollo Local
```bash
dotnet restore
dotnet ef database update --project Tienda.Infrastructure --startup-project Tienda.Api
dotnet run --project Tienda.Api
```

## Configuración
Variables de entorno definidas en `docker-compose.yml`:
- PostgreSQL: `db-postgres:5432`
- Redis: `db-redis:6379`


## Testing
- Swagger UI: `http://localhost:8080/swagger`
- Redis: `docker-compose exec db-redis redis-cli -a redispass`

## Estructura de Proyecto
```
Tienda.Api/          # Web API
Tienda.Application/  # DTOs y contratos
Tienda.Domain/       # Entidades
Tienda.Infrastructure/ # Repositorios y BD
```
