# 🛍️ Tienda – Microservicios en .NET 8

Proyecto educativo para practicar **arquitectura de microservicios con .NET 8**, aplicando principios de **RESTful APIs, autenticación JWT, validación, manejo de errores, persistencia poliglota y orquestación**.

---

## 📦 Estructura de la solución

```
Tienda-Prueba/
│
├── Tienda.Domain/           # Entidades de dominio (Producto, Libro, Electrónico)
├── Tienda.Application/      # Contratos (IProductoRepository) y servicios (CarritoService)
├── Tienda.Infrastructure/   # Persistencia (EF Core, Mongo, Cosmos, Redis)
├── Tienda.Console/          # Cliente de consola (demo inicial)
├── Tienda.Api/              # API RESTful con JWT + Swagger
└── docker-compose.yml       # Orquestación local (Postgres, Mongo, Redis, RabbitMQ, etc.)
```

---

## 🔑 Características principales

- **Programación orientada a objetos**: Entidades y servicios con buenas prácticas.
- **Persistencia poliglota**:
  - PostgreSQL (EF Core 8)
  - MongoDB
  - Cosmos DB Emulator
  - Redis (cache)
- **API RESTful (Tienda.Api)**:
  - Endpoints CRUD de productos.
  - Validación de datos con `DataAnnotations`.
  - Manejo centralizado de errores (ProblemDetails).
  - Autenticación y autorización con **JWT**.
  - Documentación interactiva con **Swagger**.
- **Tests unitarios** con xUnit.
- **Reto práctico**: arquitectura extendida con Inventario, Pedidos, Orquestador (Saga) y Consulta/BFF.

---

## ⚙️ Requisitos

- .NET 8 SDK
- Docker & Docker Compose
- Visual Studio Code o Visual Studio 2022

---

## 🚀 Ejecución

### 1. Levantar infraestructura base
```bash
docker compose up -d
```

Servicios incluidos:
- PostgreSQL → `localhost:5432`
- MongoDB → `localhost:27017`
- Redis → `localhost:6379`
- RabbitMQ (para orquestador) → `localhost:5672`, UI en `localhost:15672`

### 2. Ejecutar la API
```bash
dotnet run --project Tienda.Api
```


---

## 🔐 Autenticación JWT

- Endpoint de login: `POST /auth/token`
- Usuarios de demo:
  - `admin / P@ssw0rd` → rol admin (CRUD completo)
  - `reader / P@ssw0rd` → rol reader (solo lectura)

Usa el token en los demás endpoints:
```http
Authorization: Bearer <token>
```

---

## 📡 Endpoints principales

### Productos
- `GET /productos`
- `GET /productos/{id}`
- `POST /productos` *(solo admin)*
- `PUT /productos/{id}` *(solo admin)*
- `PATCH /productos/{id}` *(solo admin)*
- `DELETE /productos/{id}` *(solo admin)*

---

## 🧪 Ejemplos rápidos (curl)

```bash
# Obtener token admin
curl -X POST http://localhost:5000/auth/token \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"P@ssw0rd"}'

# Crear producto
curl -X POST http://localhost:5000/productos \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"Tipo":"libro","Nombre":"DDD Hecho Fácil","PrecioBase":120000,"Autor":"Juan Pérez"}'
```

---

---

✍️ **Autor**: Juan Carlos León Cifuentes  
📅 **Diplomado FullStack en Desarrollo de Aplicaciones Modernas con IA y Cloud**
