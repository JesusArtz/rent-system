# SISTEMA INTEGRAL DE GESTIÓN PARA RENTA DE MAQUINARIA PESADA Y LIGERA

**Base de Datos:** `MachineryRentalDB` | **Aplicación:** `MachineryRentalSystem` (C# .NET)  
**Proyecto Final Integrador — 8 Semanas** | *Octubre 2026*

---

## 1. DESCRIPCIÓN GENERAL DEL PROYECTO

`MachineryRentalSystem` es una solución de grado industrial diseñada para gestionar el ciclo operativo completo de arrendamiento de maquinaria para construcción y minería: cotización, contratos de renta maestro-detalle, cálculo de fletes por kilómetro ($\text{km}$), inspección técnica de retorno con evaluación de daños, control de horómetros de motor ($\text{h}$) y tanques de combustible ($\text{L}$), órdenes de mantenimiento preventivo/correctivo y centro de reportes analíticos.

El sistema se compone de dos subsistemas complementarios:

### a) Base de Datos Relacional: Microsoft SQL Server (`MachineryRentalDB`)
- **26 Tablas** en Tercera Forma Normal (3FN).
- **48 Llaves Foráneas (FK)** con integridad referencial estricta.
- **209 Restricciones físicas explícitas** (PK, FK, CK, UQ, DF).
- **8 Vistas de Negocio**, 16 Consultas Analíticas, 10 Stored Procedures, 4 Funciones Deterministas y 4 Triggers Multi-Fila basados en conjuntos.
- **Matriz de Seguridad RBAC** (4 Roles y Bitácora Inmutable).
- **Batería automatizada de 24 Casos de Prueba** (100% PASSED).

### b) Aplicación de Escritorio: C# .NET 10 Windows Forms (`MachineryRentalSystem`)
- **Arquitectura desacoplada en capas:** Models, Repositories, Services, Forms.
- **19 Formularios** en español con controles responsivos y validaciones métricas.
- **Enlace mediante ADO.NET** con comandos estrictamente parametrizados.

---

## 2. ESTRUCTURA DE DIRECTORIOS DEL REPOSITORIO

El repositorio se encuentra organizado estrictamente en las siguientes 4 carpetas:

```text
rent-system/
├── README.md                       -> Esta guía general de instalación y uso
├── 01_Documentacion/               -> Artefactos técnicos y manuales
│   ├── DocumentoTecnico.md         -> Documento técnico con las 16 secciones
│   ├── ManualUsuario.md            -> Manual oficial paso a paso para el usuario
│   ├── DER.md                      -> Diagrama Entidad-Relación (Mermaid ER)
│   ├── DiccionarioDatos.md         -> Diccionario exhaustivo de las 26 tablas
│   ├── MatrizPermisos.md           -> Matriz de roles RBAC, GRANT/DENY/REVOKE
│   └── CasosPrueba.md              -> Catálogo y trazabilidad de los 24 casos
├── 02_SQL/                         -> Scripts de base de datos SQL Server
│   ├── 01_CrearBase.sql            -> Creación de base de datos con aislamiento
│   ├── 02_CrearTablas.sql          -> 26 tablas + constraints iniciales
│   ├── 03_Alter_Constraints.sql    -> 8 cambios evolutivos con ALTER TABLE
│   ├── 04_DatosDemo.sql            -> Semilla métrica de catálogos y procesos
│   ├── 05_Consultas.sql            -> 16 consultas analíticas avanzadas
│   ├── 06_Vistas.sql               -> 8 vistas operativas, relacionales y BI
│   ├── 07_Seguridad.sql            -> 4 roles, 4 usuarios y bitácora inmutable
│   ├── 08_StoredProcedures.sql     -> 10 procedimientos con validaciones THROW
│   ├── 09_Functions.sql            -> 4 funciones (escalares e Inline TVF)
│   ├── 10_Triggers.sql             -> 4 disparadores multi-fila SET-BASED
│   ├── 11_Transacciones.sql        -> 4 procesos transaccionales (COMMIT/ROLLBACK)
│   ├── 12_Pruebas.sql              -> Suite automatizada de los 24 casos (CP)
│   └── Demo_Verificacion_Transacciones.sql -> Script opcional para demostración en vivo en SSMS (no forma parte de la secuencia 01–12)
├── 03_WindowsForms/                -> Solución de código fuente en C# .NET
│   └── SolucionVisualStudio/
│       ├── MachineryRentalSystem.sln
│       └── MachineryRentalSystem/
│           ├── App.config          -> Cadena de conexión SQL Server
│           ├── Program.cs          -> Punto de entrada del ejecutable
│           ├── Forms/              -> 19 formularios agrupados por módulo
│           ├── Models/             -> Entidades y modelos de datos de dominio
│           ├── Data/               -> DatabaseConnectionFactory y 12 repositorios
│           ├── Services/           -> Reglas de negocio y PermissionGuardService
│           └── Utils/              -> Formateadores métricos (kg, m, L, km, h)
└── 04_Evidencias/                  -> Capturas de pantalla y respaldos
```

---

## 3. GUÍA DE INSTALACIÓN Y EJECUCIÓN DE LA BASE DE DATOS (`02_SQL/`)

Los 12 scripts SQL están diseñados para ejecutarse en estricto orden numérico (del `01` al `12`), sin requerir ajustes manuales. Dado que `04_DatosDemo.sql` inserta datos semilla con `IDENTITY_INSERT ON`, si necesitas volver a ejecutar toda la carga desde cero deberás iniciar nuevamente desde `01_CrearBase.sql` (o recrear el esquema con `02_CrearTablas.sql` y `03_Alter_Constraints.sql`).

### Requisitos
- Microsoft SQL Server 2019, 2022 o 2025 en ejecución (instancia local o remota). En Windows, verifica que el servicio esté iniciado (por ejemplo, `Start-Service MSSQLSERVER` como administrador; si usas SQL Server Express, utiliza `localhost\SQLEXPRESS` como servidor).
- Herramienta de línea de comandos `sqlcmd` o SQL Server Management Studio (SSMS).

### Despliegue Automatizado (PowerShell / CMD)

Desde la raíz del repositorio clonado:

```powershell
cd 02_SQL

sqlcmd -S localhost -d master -E -C -b -f 65001 -i 01_CrearBase.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 02_CrearTablas.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 03_Alter_Constraints.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 04_DatosDemo.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 05_Consultas.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 06_Vistas.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 07_Seguridad.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 08_StoredProcedures.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 09_Functions.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 10_Triggers.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 11_Transacciones.sql
sqlcmd -S localhost -d MachineryRentalDB -E -C -b -f 65001 -i 12_Pruebas.sql
```

> **Nota sobre los parámetros de `sqlcmd`:** `-C` confía en el certificado autofirmado local (requerido en clientes ODBC 18 / SQL Server 2022–2025), `-b` detiene el flujo si ocurre algún error y `-f 65001` fuerza la lectura en UTF-8 para preservar acentos y caracteres en español. El script `Demo_Verificacion_Transacciones.sql` es opcional y está pensado para ejecutarse paso a paso en SSMS durante una demostración en vivo.

### Verificación de la Suite de Pruebas
Al finalizar la ejecución de `12_Pruebas.sql`, el motor presentará una tabla resumen con los 24 casos de prueba certificados:

> **ESTADO FINAL:** ¡TODAS LAS 24 PRUEBAS HAN PASADO SATISFACTORIAMENTE (100% PASSED)!

---

## 4. GUÍA DE COMPILACIÓN Y EJECUCIÓN DE WINDOWS FORMS (`03_WindowsForms/`)

### Requisitos
- .NET SDK 10.0 instalado (verificar ejecutando `dotnet --version`).
- Visual Studio 2026 o Visual Studio Code con C# Dev Kit.

### Paso 1: Configurar la Cadena de Conexión
Abra el archivo:
`03_WindowsForms/SolucionVisualStudio/MachineryRentalSystem/App.config`

Verifique que el atributo `connectionString` apunte a su instancia:
```xml
Server=localhost;Database=MachineryRentalDB;Integrated Security=True;TrustServerCertificate=True;Application Name=MachineryRentalSystem;
```

### Paso 2: Compilación de la Solución
Desde la línea de comandos, navegue a la carpeta de la solución y compile:

```powershell
cd 03_WindowsForms/SolucionVisualStudio
dotnet restore
dotnet build --configuration Release
```

> La salida debe reportar: *"Compilación correcta. 0 Errores. 0 Advertencias."*

### Paso 3: Ejecución de la Aplicación
Para lanzar la aplicación desde la terminal:

```powershell
dotnet run --configuration Release --project MachineryRentalSystem/MachineryRentalSystem.csproj
```

*O bien abra `MachineryRentalSystem.sln` en Visual Studio y presione **F5**.*

---

## 5. CREDENCIALES DE ACCESO DEMO POR ROL

La pantalla de inicio de sesión (`FrmLogin`) cuenta con 4 botones de acceso rápido que permiten autenticarse instantáneamente sin teclear credenciales. Si SQL Server no está disponible al momento de iniciar sesión, la aplicación cuenta con un modo fallback offline para evaluación visual; asegúrate de tener el servicio de SQL Server encendido al probar operaciones reales contra la base de datos. Si desea iniciar sesión de forma manual, utilice las siguientes cuentas:

| Perfil / Rol | Usuario (DatosDemo / Alias) | Contraseña | Sucursal Base |
| :--- | :--- | :--- | :--- |
| **1. Admin General** | `admin_roberto` / `admin.general` | `Admin2026*` | Matriz Vallejo (CDMX) |
| **2. Supervisor** | `sup_patricia` / `sup.queretaro` | `Super2026*` | Monterrey Apodaca |
| **3. Operador** | `op_hector` / `oper.mostrador1` | `Opera2026*` | Matriz Vallejo (CDMX) |
| **4. Auditor / Lectura** | `aud_ernesto` / `auditor.interno` | `Audit2026*` | Matriz Vallejo (CDMX) |

### Descripción de Privilegios:
- **Admin General:** Control absoluto, catálogos, bajas de flota y parámetros.
- **Supervisor:** Emisión y cancelación de contratos, órdenes de taller y reportes.
- **Operador:** Captura de contratos de renta, clientes e inspecciones de retorno.
- **Auditor:** Acceso de sólo lectura a vistas analíticas y exportación a CSV.

---

## 6. EQUIPO DE DESARROLLO Y RESPONSABILIDADES ACADÉMICAS

- **Integrante 1 (DBA & Security Architect):**  
  Modelo relacional, 26 tablas, 48 FKs, ALTERs, vistas, seguridad RBAC.
- **Integrante 2 (WinForms UX & BI Engineer):**  
  19 formularios Windows Forms, consultas analíticas, reportes y manuales.
- **Integrante 3 (Transactional SQL & QA Lead):**  
  Stored procedures, UDFs, triggers multi-fila, transacciones y 24 pruebas.
