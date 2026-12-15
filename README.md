# MiniMarket Pro 🛒

**Software de escritorio para minimarkets, almacenes y negocios pequeños de Chile.**
Control de inventario, punto de venta, caja, clientes, proveedores, compras, reportes y respaldos.

---

## ⬇️ Descargar y usar (sin instalar nada)

**Opción más fácil — llegar y usar:** no necesitas Visual Studio ni .NET.

1. Descarga el ZIP: **[MiniMarketPro-1.0-win64-portable.zip](https://github.com/Pankypaul/MiniMarketPro/releases/latest/download/MiniMarketPro-1.0-win64-portable.zip)**
2. Extrae la carpeta
3. Abre **`MiniMarketPro.exe`**

> Funciona en cualquier Windows 10/11 de 64 bits. Credenciales iniciales: `admin` / `Admin.2026`.

Más versiones: [Releases](https://github.com/Pankypaul/MiniMarketPro/releases).

---

## 🧱 Tecnologías

| Componente | Tecnología |
|---|---|
| Interfaz | **C# · WPF · .NET 8** (`net8.0-windows`) |
| Base de datos | **SQLite** |
| ORM | **Entity Framework Core 8** (migrations + Code First) |
| Arquitectura | **MVVM** (CommunityToolkit.Mvvm) |
| Inyección de dependencias | Microsoft.Extensions.DependencyInjection |
| Excel | ClosedXML (importar/exportar `.xlsx`) |
| PDF | QuestPDF (reportes en PDF) |
| Tickets | Impresión nativa WPF para impresoras térmicas **80 mm** |
| Temas | Claro / Oscuro (dinámicos, estilo Microsoft Office) |

## 📁 Estructura de la solución

```
MiniMarketPro/
├── MiniMarketPro.sln
├── Directory.Build.props          # Permite compilar WPF desde Linux/WSL (validación)
└── src/
    ├── MiniMarketPro.Core/        # Núcleo multiplataforma (sin dependencias de UI)
    │   ├── Models/                # Entidades: User, Product, Sale, CashRegister, Customer…
    │   ├── Data/                  # AppDbContext, Configuraciones EF, DbSeeder, migración inicial
    │   ├── Repositories/          # Patrón repositorio genérico + repositorios por entidad
    │   ├── Services/              # Auth, Inventario, Ventas, Caja, Reportes, Compras, Respaldos, Log
    │   └── Helpers/               # Hash de contraseñas, RUT chileno, formato moneda, sesión
    └── MiniMarketPro/             # Aplicación WPF (interfaz)
        ├── ViewModels/            # Un ViewModel por pantalla (MVVM)
        ├── Views/                 # Ventanas y vistas XAML + diálogos (editores, tickets…)
        ├── Services/              # Diálogos, navegación, temas, impresión, Excel, PDF, DI
        ├── Converters/            # Convertidores de valor para XAML
        ├── Resources/Themes/      # Paleta clara/oscura + estilos de controles
        └── Assets/                # Logo e ícono de la aplicación
```

## 🚀 Cómo ejecutar

### Opción A — Lista para usar (recomendada, sin complicaciones)
1. Descarga **[MiniMarketPro-1.0-win64-portable.zip](https://github.com/Pankypaul/MiniMarketPro/releases/latest/download/MiniMarketPro-1.0-win64-portable.zip)**.
2. Extrae la carpeta.
3. Abre **`MiniMarketPro.exe`**. Listo.

> Si clonaste este repositorio, puedes hacer doble clic en **`Ejecutar MiniMarket Pro.bat`**: si falta el ejecutable, lo descargará automáticamente desde Releases la primera vez (necesita internet).

### Opción B — Desde el código fuente (desarrolladores)
**Requisitos:** Windows 10/11 + **.NET 8 SDK** + (opcional) Visual Studio 2022 con workload "Desarrollo de escritorio de .NET".

1. Abrir `MiniMarketPro.sln` en Visual Studio 2022.
2. Establecer `MiniMarketPro` como proyecto de inicio.
3. Compilar (`Ctrl+Shift+B`) y ejecutar (`F5`).
   - O por consola: `dotnet run --project src/MiniMarketPro/MiniMarketPro.csproj`
4. En la primera ejecución se crea automáticamente la base de datos con datos iniciales:
   - **Administrador:** `admin` / `Admin.2026`
   - **Cajero:** `cajero` / `Cajero.2026`
   - 6 categorías y 14 productos de ejemplo.

> La base se guarda en `%LOCALAPPDATA%\MiniMarketPro\minimarketpro.db`.
> Los respaldos van por defecto a `Documentos\MiniMarketPro\Backups`.

## 👥 Roles y permisos

| Función | Administrador | Cajero |
|---|:---:|:---:|
| Vender (punto de venta) | ✔ | ✔ |
| Caja (abrir/cerrar, movimientos) | ✔ | ✔ |
| Dashboard, inventario, reportes | ✔ | ✘ |
| Crear/editar productos | ✔ | ✘ |
| **Eliminar productos** | ✔ | ✘ |
| Clientes, proveedores, compras | ✔ | ✘ |
| Configuración, usuarios, respaldos | ✔ | ✘ |

## ✨ Funciones principales

- **Login** con contraseñas hasheadas (PBKDF2-SHA256, 100 000 iteraciones).
- **Dashboard** con KPIs del día, gráfico de ventas semanal, top de productos y alertas.
- **Inventario**: CRUD completo, búsqueda/filtros, duplicar, importar/exportar Excel y PDF.
- **Punto de venta**: escáner de código de barras, carrito, descuentos por línea y globales,
  métodos de pago (efectivo, débito, crédito, transferencia, QR), cálculo de vuelto y
  descuento automático de stock.
- **Caja**: apertura/cierre con cuadre (esperado vs contado), ingresos y retiros.
- **Historial** de ventas con filtros, reimpresión de tickets y anulación (devuelve stock).
- **Reportes**: diarios, mensuales, anuales, ganancias, más/menos vendidos, por categoría,
  por usuario y por método de pago — exportables a Excel y PDF.
- **Clientes y proveedores** con RUT validado (dígito verificador chileno).
- **Compras** a proveedores que actualizan stock y costos.
- **Tickets** de 80 mm con vista previa e impresión directa.
- **Respaldos** automáticos y restauración.
- **Registro de eventos (log)** en archivo y base de datos.
- **Tema claro/oscuro** conmutado en caliente y guardado por usuario.

## ⌨️ Atajos de teclado

| Atajo | Acción |
|---|---|
| `Enter` en código de barras | Agregar producto al carrito |
| `Enter` en buscador | Buscar / agregar producto |
| `Ctrl+N` | Enfocar el buscador del punto de venta |
| `F12` | Confirmar venta (botón) |

## 🗄️ Base de datos

- Code First con **Entity Framework Core**; la migración inicial se aplica automáticamente al
  iniciar (también puedes regenerarla con:
  `dotnet ef migrations add Nombre -p src/MiniMarketPro.Core -s src/MiniMarketPro.Core`).
- Esquema normalizado: `Users`, `Categories`, `Products`, `Sales`, `SaleItems`, `CashRegisters`,
  `CashMovements`, `Customers`, `Suppliers`, `Purchases`, `PurchaseItems`, `BusinessSettings`,
  `AuditLogs`.

## 🔧 Notas para desarrolladores

- La lógica de negocio vive en **MiniMarketPro.Core** (probable multiplataforma); la interfaz
  solo consume servicios por interfaz (inversión de dependencias).
- Diagrama de arranque: `App.xaml.cs` → construye el contenedor DI → migra la BD → aplica el
  tema guardado → muestra el login → al autenticar abre `MainWindow` (shell de navegación).
- `Directory.Build.props` habilita `EnableWindowsTargeting` en Linux para poder **compilar y
  validar** el proyecto WPF desde WSL sin abrir Windows.

---

## 📦 Distribución e instalación en otros PCs

Todo el material para instalar el programa en cualquier PC está en la carpeta
**`Distribucion/`**:

| Archivo | Para qué sirve |
|---|---|
| `Instalar.bat` | Instalador en un clic (no requiere administrador). Crea accesos directos y lo registra en "Agregar o quitar programas". |
| `Desinstalar.bat` / `Desinstalar.ps1` | Desinstala el programa (**conserva** tus ventas e inventario). |
| `MiniMarketPro-1.0-win64-portable.zip` | Versión portable: descomprimir y ejecutar (pendrive incluido). |
| `Instalador.iss` | Script para compilar un `Setup.exe` profesional con **Inno Setup** (gratis) desde un PC con Windows. |

**Requisitos del PC destino:** Windows 10/11 de 64 bits. Nada más: el paquete es
*autocontenido* (incluye el runtime de .NET 8, no hay que instalar nada).

**Datos por equipo:** cada PC guarda su propia base de datos en
`%LOCALAPPDATA%\MiniMarketPro\`. Para pasar los datos a un PC nuevo se usa
*Configuración → Crear respaldo* en el equipo origen y *Restaurar respaldo* en el destino.

> **Futuro (multi-caja):** esta versión funciona como equipo independiente. Para que
> varias cajas compartan el stock en tiempo real se necesita una versión con servidor
> central (BD en red o en la nube); el código ya está separado en capas para evolucionar a ello.

---

*MiniMarket Pro v1.0 — Hecho con cariño para los negocios de Chile.* 🇨🇱