# CajaActopan — Sistema de Caja Web (ASP.NET Core 8.0)

Migración de CobroExpress 2020 (Windows Forms) a aplicación web.

## Módulos incluidos

| Módulo | URL |
|---|---|
| Login / Apertura | `/Account/Login` |
| Cobro (caja principal) | `/Caja` |
| Búsqueda de órdenes de ingreso | `/Ordenes` |
| Listado y reimpresión de recibos | `/Recibos` |
| Corte / Arqueo de caja | `/Corte` |
| Facturación SAT (CFDI 4.0) | `/Facturacion` |

## Configuración inicial

### 1. Cadena de conexión
Editar `appsettings.json`:
```json
"ConnectionStrings": {
  "CobroDefault": "Data Source=TU_SERVIDOR;Initial Catalog=db_a8c8a1_siaagg;User ID=usuario;Password=contrasena;MultipleActiveResultSets=True"
}
```

### 2. Logo
Copiar `Logo_Actopan.JPG` a la carpeta `wwwroot/images/`.

### 3. MultiFacturasSDK (timbrado SAT)
- Copiar `MultiFacturasSDK.dll` a la carpeta `Librerias/`.
- Descomenta `#define MULTIFACTURAS_AVAILABLE` al inicio de `Services/FacturacionService.cs`.
- Implementar la lógica CFDI 4.0 en el método `Timbrar()` siguiendo la documentación del SDK.
- Recompilar.

### 4. Tabla User
La tabla `[User]` debe tener la columna `IDDepartamento` (int).
Si aún no existe, ejecutar en SQL Server:
```sql
ALTER TABLE [dbo].[User] ADD IDDepartamento INT NOT NULL DEFAULT 1;
```

### 5. Compilar y publicar
```bash
dotnet restore
dotnet build
dotnet publish -c Release -o ./publish
```

## Dependencias NuGet
- `Microsoft.EntityFrameworkCore.SqlServer` 8.x
- `itext7` 8.x + `itext7.bouncy-castle-adapter`
- `Microsoft.AspNetCore.Authentication.Cookies`

## Notas
- Contraseñas en MD5 (igual que CobroExpress original).
- Los conceptos del carrito se guardan en Session HTTP (equivale al DataGridView de la app Windows).
- Los recibos PDF se generan con iText7 (equivalente a iTextSharp 5 del original).
- IDCaja se selecciona en el login (equivale a `Properties.Settings.Default.IDCaja`).
