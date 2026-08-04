# MEDTEC — SSI.API

API REST del **Sistema de Autorizaciones de Prestaciones de Salud (MEDTEC)**, desarrollada para el trabajo final de **Programación de Aplicaciones Móviles (PAM)**.

La API concentra la autenticación, autorización por roles, reglas de negocio, acceso a datos, gestión de catálogos, usuarios, solicitudes, auditoría, exportaciones y generación de tickets.

## URL pública

- API: `https://ssiapimedtec.somee.com`
- Swagger: `https://ssiapimedtec.somee.com/swagger`

> La disponibilidad depende del servicio de hosting Somee.

## Arquitectura

```text
Aplicación MAUI Blazor Hybrid
            │
            │ HTTP + JWT
            ▼
ASP.NET Core 8 Web API
            │
            ▼
Services / Repositories
            │
            ▼
Entity Framework Core 8
            │
            ▼
SQL Server 2022 — Somee
```

## Tecnologías

- .NET 8
- ASP.NET Core Web API
- Entity Framework Core 8
- SQL Server 2022
- ASP.NET Core Identity
- JWT Bearer Authentication
- Swagger / OpenAPI
- ClosedXML para exportaciones Excel
- QuestPDF para tickets PDF
- Somee para hosting de API y base de datos

## Funcionalidades principales

### Autenticación y seguridad

- Inicio de sesión mediante ASP.NET Core Identity.
- Emisión y validación de tokens JWT.
- Autorización por roles.
- Contraseñas almacenadas mediante hash de Identity.
- Cambio y restablecimiento de contraseña.
- Baja y reactivación de usuarios.

### Roles

- **Administrador:** gestión de usuarios, roles y catálogos.
- **Empleado:** gestión de catálogos, consulta y carga de solicitudes.
- **Auditor:** revisión clínica, ampliaciones, autorización y rechazo.
- **Prestador:** creación y consulta de solicitudes, respuesta de ampliaciones.
- **Afiliado:** consulta de sus propias autorizaciones.

### Catálogos

- Afiliados
- Prestadores
- Prestaciones
- Instituciones
- Planes
- CIE10
- Prestador–Prestación
- Prestador–Institución
- Afiliado–Plan

### Autorizaciones

- Solicitud de prestaciones médicas.
- Numeración automática de solicitud y autorización.
- Autorización automática según reglas de negocio.
- Revisión por Auditor.
- Solicitud y respuesta de ampliación de historia clínica.
- Modificación de plan y cobertura.
- Autorización, rechazo y anulación.
- Control de vigencias.
- Control de uso anual por afiliado y prestación.

### Exportaciones

- Exportación del listado de autorizaciones a Excel.
- Generación de ticket en PDF.
- Descarga del PDF para compartir desde la aplicación móvil.

## Reglas de negocio principales

- Cada prestación posee un `TopeAnual`.
- Una prestación por presupuesto siempre requiere revisión.
- Si el uso anual más la cantidad solicitada no supera el tope, la solicitud puede autorizarse automáticamente.
- Si supera el tope, queda en estado **En revisión**.
- El sistema selecciona el plan vigente más beneficioso para el afiliado.
- El Auditor puede definir un plan final y recalcular importes.
- La solicitud vence a los 30 días.
- Una autorización aprobada posee una nueva vigencia de 30 días.
- Cada autorización corresponde a una única prestación.

## Organización del proyecto

```text
SSI.API/
├── Controllers/        Endpoints HTTP de la API
├── Data/               DbContext y carga de datos iniciales
├── DTOs/               Objetos de entrada y salida
├── Interfaces/         Contratos de Services y Repositories
├── Migrations/         Historial de cambios del esquema
├── Models/             Entidades persistidas en SQL Server
├── Repositories/       Acceso a datos con Entity Framework Core
├── Services/           Lógica de negocio
├── Properties/         Configuración de ejecución local
├── Program.cs          Registro y configuración de la aplicación
├── appsettings.json    Conexión, JWT y configuración general
└── SSI.API.csproj      Dependencias y configuración del proyecto
```

### Controllers

Los controladores reciben las solicitudes HTTP, validan los permisos mediante atributos de autorización, llaman a los Services y devuelven respuestas HTTP.

Controladores principales:

- `AuthController`: login y datos de autenticación.
- `AutorizacionesController`: creación, consulta y acciones principales.
- `AutorizacionRequerimientosController`: ampliaciones clínicas.
- `AutorizacionesExportController`: exportación Excel.
- `AutorizacionesTicketController`: ticket PDF.
- `UsuariosController`: alta, edición, baja y reactivación.
- `UsuariosRolesController`: asignación o cambio de rol.
- `UsuariosPasswordsController`: cambio y reset de contraseña.
- Controladores de catálogos y relaciones.

### Services

Contienen la lógica de negocio. Aquí se resuelven las validaciones, reglas de autorización, topes, planes, coberturas, estados, vigencias, numeración, usuarios, roles y generación de archivos.

### Repositories

Encapsulan el acceso a SQL Server mediante Entity Framework Core. Consultan, agregan y actualizan datos, pero no deberían contener reglas de negocio.

### DTOs

Los DTO separan el modelo de base de datos del contrato público de la API. Existen DTO específicos para alta, modificación, listado, detalle y operaciones especiales.

### Data

- `SsiContext.cs`: configura entidades, relaciones, claves, índices y tipos de datos.
- `DataSeeder.cs`: crea roles, usuarios y datos iniciales cuando no existen.

### Program.cs

Configura:

- conexión a SQL Server;
- Entity Framework Core;
- ASP.NET Core Identity;
- JWT;
- Swagger;
- Controllers;
- inyección de dependencias;
- autenticación y autorización;
- carga inicial de datos;
- pipeline HTTP.

## Modelo de datos funcional

Tablas principales:

- `Afiliados`
- `AfiliadosPlanes`
- `AfiliadosPrestacionesUsos`
- `Prestaciones`
- `Prestadores`
- `PrestadoresPrestaciones`
- `PrestadorInstitucion`
- `Instituciones`
- `Planes`
- `Cie10`
- `Autorizaciones`
- `AutorizacionesRequerimientos`
- `AspNetUsers`
- `AspNetRoles`
- `AspNetUserRoles`

## Ejecución local

### Requisitos

- Visual Studio 2022 actualizado.
- SDK de .NET 8.
- SQL Server o acceso a una base SQL Server remota.

### Pasos

1. Clonar el repositorio.
2. Abrir `SSI.API.csproj` o la solución correspondiente.
3. Configurar `ConnectionStrings:DefaultConnection`.
4. Configurar `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` y duración.
5. Aplicar migraciones si se utiliza una base nueva.
6. Ejecutar la API.
7. Abrir Swagger desde la URL local indicada por Visual Studio.

## Configuración y secretos

No deben publicarse credenciales reales dentro del repositorio.

Antes de subir el proyecto a GitHub:

- reemplazar la contraseña SQL por un valor de ejemplo;
- reemplazar `Jwt:Key` por un valor de ejemplo;
- utilizar variables de entorno o secretos locales;
- no subir archivos con credenciales de Somee.

Ejemplo seguro:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=SERVIDOR;Database=BASE;User Id=USUARIO;Password=CLAVE;TrustServerCertificate=True"
  },
  "Jwt": {
    "Key": "CLAVE-JWT-DE-EJEMPLO",
    "Issuer": "SSI.API",
    "Audience": "SSI.PAM",
    "DurationInMinutes": 60
  }
}
```

## Publicación

La API fue publicada en Somee mediante FTP y utiliza una base SQL Server 2022 alojada en la misma plataforma.

## Proyecto académico

- Proyecto: Sistema de Autorizaciones de Prestaciones de Salud
- Nombre comercial: MEDTEC
- Materia: Programación de Aplicaciones Móviles
- Autor: Jonatan Milanese Druille
