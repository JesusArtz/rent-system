# PLAN MAESTRO DE ARQUITECTURA E INGENIERÍA (OPTIMIZADO PARA EJECUCIÓN POR AGENTE DE IA)
## Sistema Integral de Gestión para Renta de Maquinaria Ligera y Pesada, Mantenimiento e Inspección de Devoluciones (`MachineryRentalDB`)

> [!IMPORTANT]
> **DIRECTIVA DE SISTEMA PARA EL AGENTE DE IA CODIFICADOR:**
> Este documento es la **Especificación Técnica Determinista (Single Source of Truth)** para que un Agente de IA construya, valide y documente de principio a fin el proyecto integrador de 8 semanas.
> - **Cero ambigüedad**: No inventes nombres de tablas, columnas, constraints, procedimientos, funciones, vistas, repositorios ni formularios distintos a los especificados en este plan.
> - **Ejecución iterativa controlada por estado**: Antes de escribir cualquier archivo, consulta [`TASK_BACKLOG.md`](./TASK_BACKLOG.md), toma la siguiente tarea pendiente `[ ]`, genera el código completo sin placeholders (`// TODO` prohibidos), ejecuta su comando de verificación (`sqlcmd` o `dotnet build`) y marca la tarea como `[x]`.

---

## 0. PROTOCOLO DE EJECUCIÓN AUTÓNOMA PARA EL AGENTE DE IA

1. **Regla de Idioma Dual Estricta**:
   - **Código e Identificadores (100% Inglés)**: Tablas, columnas (`PascalCase`), Stored Procedures (`usp_`), Functions (`ufn_`), Views (`vw_`), Triggers (`trg_`), clases C#, métodos, propiedades (`PascalCase`), variables locales y parámetros (`camelCase`) y campos privados (`_camelCase`).
   - **Interfaz de Usuario, Mensajes y Documentación (100% Español)**: Propiedades `.Text` de formularios, `Label`, `Button`, encabezados `.HeaderText` de `DataGridView`, mensajes de `MessageBox.Show`, mensajes de error lanzados con `THROW` en SQL Server y documentos en `01_Documentacion/`.
2. **Regla de Prefijos Explícitos de Constraints en SQL Server**:
   - Toda restricción debe tener nombre explícito: `PK_<Table>`, `FK_<ChildTable>_<ParentTable>[_<Context>]`, `CK_<Table>_<Rule>`, `UQ_<Table>_<Column>`, `DF_<Table>_<Column>`. Nunca usar constraints anónimos generados por el motor.
3. **Regla de Sistema Métrico Decimal y Tipos de Datos**:
   - Peso operativo y capacidad de carga: **kilogramos (`kg`)** o **toneladas (`t`)** (`DECIMAL(10,2)`).
   - Dimensiones físicas (largo, ancho, alto, excavación): **metros (`m`)** (`DECIMAL(6,2)`).
   - Capacidad de tanque y consumo de diésel/gasolina/aceite: **litros (`L`)** (`DECIMAL(8,2)`).
   - Distancia de traslado y odómetro: **kilómetros (`km`)** (`DECIMAL(8,2)` / `DECIMAL(10,2)`).
   - Uso de maquinaria: **horas (`h`)** en horómetro (`DECIMAL(10,2)`).
   - Importes monetarios, tarifas, depósitos, recargos e impuestos: **`DECIMAL(18,2)`**.
   - Fechas y marcas de tiempo: **`DATE`**, **`DATETIME`** o **`DATETIME2(0)`**.
4. **Regla de Idempotencia, Orden Numérico (`01` a `12`) y Portabilidad en SQL Server (`02_SQL/`)**:
   - Los 12 scripts deben poder ejecutarse en estricto orden numérico (`01` $\rightarrow$ `02` $\rightarrow$ `...` $\rightarrow$ `12`) mediante `sqlcmd` o SSMS desde una instancia limpia sin intervención humana, además de funcionar en el orden del DAG de desarrollo (`TASK_BACKLOG.md`).
   - Todo script (del `02` al `12`) debe iniciar con `USE MachineryRentalDB; GO` y `SET NOCOUNT ON; SET XACT_ABORT ON;`.
   - **Resolución de dependencia `06_Vistas.sql` vs `09_Functions.sql`**: Como algunas vistas en `06_Vistas.sql` invocan funciones definidas en `09_Functions.sql`, el inicio de `06_Vistas.sql` debe incluir las definiciones idempotentes `CREATE OR ALTER FUNCTION` de las 4 funciones antes de crear las vistas, y `09_Functions.sql` también debe usar `CREATE OR ALTER FUNCTION`.
   - **Resolución de dependencia `07_Seguridad.sql` vs `08_StoredProcedures.sql` y `09_Functions.sql`**: Si el evaluador corre `07_Seguridad.sql` antes de `08_StoredProcedures.sql`, un `GRANT EXECUTE ON dbo.usp_...` fallaría con `Msg 15151` si el SP aún no existe. Por tanto:
     1. Al inicio de `07_Seguridad.sql`, antes de los `GRANT/DENY EXECUTE`, incluir guardas `IF OBJECT_ID('dbo.usp_...', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.usp_... AS BEGIN SET NOCOUNT ON; END');` para los SPs referenciados.
     2. En `08_StoredProcedures.sql` y `09_Functions.sql`, usar siempre `CREATE OR ALTER PROCEDURE` / `CREATE OR ALTER FUNCTION` (lo cual preserva los permisos ya asignados en `07_Seguridad.sql`) e incluir al final de `08_StoredProcedures.sql` un bloque condicional `IF DATABASE_PRINCIPAL_ID('Role_Operator') IS NOT NULL` que reaplique los `GRANT/DENY EXECUTE`.
   - En `07_Seguridad.sql`, crear los usuarios de prueba con `CREATE USER [usr_...] WITHOUT LOGIN` para que el script nunca falle por políticas de complejidad de contraseñas a nivel servidor.
   - En `04_DatosDemo.sql`, usar sentencias `INSERT INTO ... VALUES (...), (...), (...);` multi-fila agrupadas por tabla para optimizar longitud y velocidad de ejecución, e incluir valores para las columnas agregadas en `03_Alter_Constraints.sql` (`MaxDiggingDepthMeters`, `HasInsurancePolicyVerified`, `ApprovedBySupervisorId`).
5. **Regla de Construcción Programática de Windows Forms para Agentes de IA (`03_WindowsForms/`)**:
   - Como el Agente de IA genera código por texto y no usa el diseñador visual de arrastrar y soltar de Visual Studio, cada formulario (`Frm*.cs`) debe instanciar, posicionar y estilizar sus controles de forma determinista en C# usando contenedores responsivos (`TableLayoutPanel`, `SplitContainer`, `FlowLayoutPanel`, `Panel` con `DockStyle.Fill` / `DockStyle.Top`).
   - **Prohibido concatenar SQL**: Todo comando SQL o llamada a Stored Procedure debe usar `using var connection = DatabaseConnectionFactory.CreateConnection();`, `using var command = new SqlCommand(...);` y `command.Parameters.Add("@Param", SqlDbType.X).Value = ...;`.
   - **Compilación incremental obligatoria**: El Agente de IA debe ejecutar `dotnet build` al finalizar cada tarea de los Sprints 3 y 4 antes de avanzar a la siguiente.

---

## 1. ESTRUCTURA DEL REPOSITORIO (SECCIÓN 20)

El Agente de IA debe crear y mantener exactamente el siguiente árbol de directorios y archivos:

```text
ProyectoFinal_MachineryRental/
├── PLAN_MAESTRO_PROYECTO.md
├── TASK_BACKLOG.md
├── README.txt
├── 01_Documentacion/
│   ├── DocumentoTecnico.md            -- Fuente Markdown
│   ├── DocumentoTecnico.pdf           -- Entregable final PDF (Sección 20)
│   ├── ManualUsuario.md               -- Fuente Markdown
│   ├── ManualUsuario.pdf              -- Entregable final PDF (Sección 20)
│   ├── DER.md                         -- Fuente Diagrama Mermaid ER
│   ├── DER.png                        -- Entregable final Imagen ER (Sección 20)
│   ├── DiccionarioDatos.md            -- Fuente Markdown de las 26 tablas
│   ├── DiccionarioDatos.xlsx          -- Entregable final Excel (Sección 20)
│   ├── MatrizPermisos.md              -- Fuente Markdown Matriz GRANT/DENY/REVOKE
│   ├── MatrizPermisos.pdf             -- Entregable final PDF (Sección 20)
│   ├── CasosPrueba.md                 -- Fuente Markdown de los 24 casos de prueba
│   └── CasosPrueba.pdf                -- Entregable final PDF (Sección 20)
├── 02_SQL/
│   ├── 01_CrearBase.sql               -- Creación idempotente de MachineryRentalDB
│   ├── 02_CrearTablas.sql             -- 26 tablas + 26 PK_ + 47 FK_ base + 34 CK_ base + 25 UQ_ base + 48 DF_ base
│   ├── 03_Alter_Constraints.sql       -- 8 cambios evolutivos con ALTER TABLE (suma FK #48, CK #35, UQ #26, DF #49-#50)
│   ├── 04_DatosDemo.sql               -- Semilla métrica: 60 catálogos, 25 clientes, 35 unidades, 42 encabezados, 110+ detalles
│   ├── 05_Consultas.sql               -- 15 consultas analíticas cubriendo todos los requisitos de la Sección 7.2
│   ├── 06_Vistas.sql                  -- 8 vistas (3 operativas, 2 relacionales, 3 analíticas) + pre-declaración de funciones
│   ├── 07_Seguridad.sql               -- 4 Roles SQL, 4 usuarios WITHOUT LOGIN, GRANT/DENY/REVOKE y bloque EXECUTE AS
│   ├── 08_StoredProcedures.sql        -- 10 Stored Procedures con validaciones THROW y transacciones
│   ├── 09_Functions.sql               -- 4 Functions (2 escalares, 1 TVF de disponibilidad por fechas, 1 clasificación)
│   ├── 10_Triggers.sql                -- 4 Triggers multi-fila basados en conjuntos (inserted / deleted)
│   ├── 11_Transacciones.sql           -- Demostración ejecutable de los 4 procesos transaccionales (COMMIT y ROLLBACK)
│   └── 12_Pruebas.sql                 -- Suite automatizada de los 24 casos de prueba (CP-01 a CP-24)
├── 03_WindowsForms/
│   └── SolucionVisualStudio/
│       ├── MachineryRentalSystem.sln
│       └── MachineryRentalSystem/
│           ├── MachineryRentalSystem.csproj
│           ├── App.config
│           ├── Program.cs
│           ├── Forms/
│           │   ├── Auth/
│           │   │   ├── FrmLogin.cs
│           │   │   └── FrmMainDashboard.cs
│           │   ├── Catalogs/
│           │   │   ├── FrmMachineryCategories.cs
│           │   │   ├── FrmBrands.cs
│           │   │   └── FrmMaintenanceTypesAndSeverities.cs
│           │   ├── MasterEntities/
│           │   │   ├── FrmCustomers.cs
│           │   │   ├── FrmSuppliers.cs
│           │   │   ├── FrmEmployees.cs
│           │   │   ├── FrmMachineryModels.cs
│           │   │   └── FrmMachineryUnits.cs
│           │   ├── Operations/
│           │   │   ├── FrmRentalContractProcess.cs
│           │   │   ├── FrmReturnInspectionProcess.cs
│           │   │   ├── FrmMaintenanceOrders.cs
│           │   │   ├── FrmPurchaseOrders.cs
│           │   │   └── FrmContractCancellationAndAdjustments.cs
│           │   ├── QueriesAndReports/
│           │   │   ├── FrmOperationalHistorySearch.cs
│           │   │   └── FrmReportsCenter.cs
│           │   └── Administration/
│           │       ├── FrmAuditLogViewer.cs
│           │       └── FrmSecurityAndSystemConfig.cs
│           ├── Models/
│           │   └── DomainModels.cs
│           ├── Data/
│           │   ├── DatabaseConnectionFactory.cs
│           │   └── Repositories/
│           │       ├── AuthRepository.cs
│           │       ├── CatalogRepository.cs
│           │       ├── CustomerRepository.cs
│           │       ├── SupplierRepository.cs
│           │       ├── EmployeeRepository.cs
│           │       ├── MachineryRepository.cs
│           │       ├── RentalContractRepository.cs
│           │       ├── ReturnInspectionRepository.cs
│           │       ├── MaintenanceRepository.cs
│           │       ├── PurchaseOrderRepository.cs
│           │       ├── ReportRepository.cs
│           │       └── AdminAuditRepository.cs
│           ├── Services/
│           │   ├── SessionContext.cs
│           │   ├── RentalBillingCalculatorService.cs
│           │   ├── RentalTransactionService.cs
│           │   ├── ReturnInspectionService.cs
│           │   └── PermissionGuardService.cs
│           └── Utils/
│               └── Helpers/
│                   ├── MetricUnitFormatter.cs
│                   ├── ValidationHelper.cs
│                   ├── GridViewStyler.cs
│                   └── ErrorHandler.cs
└── 04_Evidencias/
    ├── capturas/
    └── video_demo_opcional/
```

---

## 2. CRONOGRAMA TÉCNICO DE 8 SEMANAS, MATRIZ DE 3 INTEGRANTES Y PIPELINE DE EJECUCIÓN DEL AGENTE (SECCIONES 18 Y 19)

### 2.1 Matriz de Responsabilidades del Equipo Humano (Defensa Académica) vs Sub-Agentes / Fases de IA

Para cumplir con las Secciones 18 y 19 ante el profesor, toda la documentación e historial de entregas se organiza para los **3 Integrantes**, mientras que el **Agente de IA** ejecuta cada rol como un módulo especializado de generación:

| Integrante (Defensa Académica) | Perfil Especializado del Agente de IA | Responsabilidad Principal (Sección 18) | Responsabilidad Cruzada (Sección 18) | Artefactos que Genera el Agente de IA para este Integrante |
| :---: | :--- | :--- | :--- | :--- |
| **Integrante 1** | **Sub-Agente DBA & Security Architect** | Modelo SQL de 26 tablas, 48 FKs totales, constraints (`PK_`, `FK_`, `CK_`, `UQ_`, `DF_`), evolución `ALTER TABLE`, vistas y seguridad SQL. | Integración base WinForms (`DatabaseConnectionFactory`, `SessionContext`, `PermissionGuardService`). | `01_CrearBase.sql`, `02_CrearTablas.sql`, `03_Alter_Constraints.sql`, `06_Vistas.sql`, `07_Seguridad.sql`, `DER.md`/`DER.png`, `MatrizPermisos.md`/`.pdf`. |
| **Integrante 2** | **Sub-Agente WinForms UX & BI Engineer** | Windows Forms (19 formularios en español), controles (`DataGridView`, `ComboBox`, `DateTimePicker`, `NumericUpDown`), validaciones y CRUDs parametrizados. | Consultas analíticas (`05_Consultas.sql`) y los 5+ reportes ejecutivos en `FrmReportsCenter`. | `04_DatosDemo.sql` (Catálogos/Maestros), `05_Consultas.sql`, toda la carpeta `Forms/`, `ReportRepository.cs`, `ManualUsuario.md`/`.pdf`. |
| **Integrante 3** | **Sub-Agente Transactional SQL & QA Lead** | Programación SQL: 10 Stored Procedures, 4 Functions, 4 Triggers multi-fila y 4 Procesos Transaccionales (`TRY/CATCH`, `COMMIT`, `ROLLBACK`, `THROW`). | Pruebas ejecutables (`12_Pruebas.sql`), catálogo de 24 casos, diccionario de datos y documento técnico. | `04_DatosDemo.sql` (Procesos/Detalles), `08_StoredProcedures.sql`, `09_Functions.sql`, `10_Triggers.sql`, `11_Transacciones.sql`, `12_Pruebas.sql`, `CasosPrueba.md`/`.pdf`, `DiccionarioDatos.md`/`.xlsx`, `DocumentoTecnico.md`/`.pdf`. |

### 2.2 Cronograma de 8 Semanas Mapeado a Sprints de Ejecución del Agente de IA (Sección 19)

| Semana | Meta y Peso | Asignación Integrante 1 | Asignación Integrante 2 | Asignación Integrante 3 | Acción Determinista del Agente de IA | Verificación Automática del Agente |
| :---: | :--- | :--- | :--- | :--- | :--- | :--- |
| **Semana 1** | Análisis y Alcance (**5%**) | Definir las 26 tablas en 7 grupos, actores y 4 roles SQL. | Diseñar mapa de los 19 formularios WinForms en español. | Definir las 18 reglas de negocio y los 4 procesos maestro-detalle. | Generar `PLAN_MAESTRO_PROYECTO.md`, `TASK_BACKLOG.md` y estructura de carpetas. | Verificar existencia de directorios `01` a `04`. |
| **Semana 2** | Modelo de Datos (**10%**) | Diagrama ER de 26 tablas y 48 FKs en 3FN. | Diccionario de datos de Catálogos y Entidades Maestras (métrico). | Diccionario de datos de Procesos, Detalles, N:M, Auditoría y Configuración. | Generar `01_Documentacion/DER.md` (Mermaid ER) y `01_Documentacion/DiccionarioDatos.md` con las 26 tablas completas. | Validar que estén documentadas las 26 tablas y 48 FKs. |
| **Semana 3** | Esquema SQL y Semilla (**10%**) | Programar `01_CrearBase.sql`, `02_CrearTablas.sql` y `03_Alter_Constraints.sql` (8 `ALTER`). | Programar semilla de 6 catálogos (10 c/u), 5 sucursales, 25 clientes, 20 modelos y 35 unidades en `04_DatosDemo.sql`. | Programar semilla de 42 encabezados, 110+ detalles y relaciones N:M en `04_DatosDemo.sql`. | Escribir scripts `01`, `02`, `03` y `04` con unidades métricas (`kg`, `m`, `L`, `km`, `h`). | Ejecutar `01` a `04` con `sqlcmd`; verificar `COUNT(*)` en las 26 tablas. |
| **Semana 4** | Consultas, Vistas y Seguridad (**10%**) | Programar `06_Vistas.sql` (8 vistas) y `07_Seguridad.sql` (4 roles, `GRANT`/`DENY`/`REVOKE`). | Programar en `05_Consultas.sql` filtros `WHERE`, `LIKE`, fechas, `GROUP BY`, `HAVING` y `JOIN` de 5+ tablas. | Programar en `05_Consultas.sql` subconsultas normales, correlacionadas y 4 operadores `SET`. | Escribir scripts `05_Consultas.sql`, `06_Vistas.sql`, `07_Seguridad.sql` y `MatrizPermisos.md`. | Ejecutar `05`, `06`, `07` con `sqlcmd` y validar pruebas `EXECUTE AS USER` / `REVERT`. |
| **Semana 5** | Programación SQL y Transacciones (**15%**) | Auditar niveles de aislamiento y permisos `EXECUTE` sobre SPs y funciones. | Validar columnas devueltas por SPs y funciones para enlace con `DataGridView`. | Programar `08_StoredProcedures.sql` (10 SPs), `09_Functions.sql` (4 funciones), `10_Triggers.sql` (4 triggers) y `11_Transacciones.sql` (4 procesos). | Escribir scripts `08`, `09`, `10` y `11` asegurando triggers `SET-BASED` multi-fila y transacciones con `TRY/CATCH`. | Ejecutar `08` a `11` con `sqlcmd` y verificar creación en `sys.objects`. |
| **Semana 6** | Windows Forms I (**15%**) | Programar `DatabaseConnectionFactory`, `SessionContext`, `AuthRepository`, `CatalogRepository`. | Programar `FrmLogin`, `FrmMainDashboard`, 3 formularios de Catálogos y 5 de Entidades Maestras. | Programar `CustomerRepository`, `SupplierRepository`, `EmployeeRepository`, `MachineryRepository` y helpers métricos. | Crear proyecto `.csproj` y codificar la capa `Models`, `Utils`, `Data` base y primeros 10 formularios. | Ejecutar `dotnet build` con **0 errores** en cada subtarea. |
| **Semana 7** | Windows Forms II (**20%**) | Programar `FrmAuditLogViewer`, `FrmSecurityAndSystemConfig` y `PermissionGuardService`. | Programar `FrmRentalContractProcess`, `FrmReturnInspectionProcess`, `FrmMaintenanceOrders`, `FrmPurchaseOrders`, `FrmOperationalHistorySearch`, `FrmReportsCenter`. | Programar `FrmContractCancellationAndAdjustments`, `RentalTransactionService`, `ReturnInspectionService` y repositorios de procesos/reportes. | Codificar los 9 formularios operativos/administrativos restantes y conectar los SPs transaccionales, vistas y funciones SQL. | Ejecutar `dotnet build` con **0 errores** y validar enlace de datos. |
| **Semana 8** | Pruebas y Cierre (**15%**) | Revisión integral de scripts `01` a `12` desde cero en orden numérico. | Generar `ManualUsuario.md`/`.pdf` y evidencias de interfaz. | Programar `12_Pruebas.sql` (24 casos), `CasosPrueba.md`/`.pdf` y `DocumentoTecnico.md`/`.pdf` (con guion de 16 pasos). | Escribir `12_Pruebas.sql`, correr batería `01` a `12` en orden numérico y exportar entregables `.pdf`, `.xlsx` y `DER.png`. | Ejecución limpia `01` $\rightarrow$ `12` + `24 PASSED` en `12_Pruebas.sql` + `dotnet build` exitoso. |

---

## 3. MAPEO DETERMINISTA DE OBJETOS SQL SERVER (SECCIONES 3 A 12)

### 3.1 Especificación Exacta de las 26 Tablas en 7 Grupos (`02_CrearTablas.sql`)

> **Conteo exacto en `02_CrearTablas.sql`**: **26 Tablas (`PK_`)**, **47 `FK_` iniciales**, **34 `CK_` iniciales**, **25 `UQ_` iniciales** y **48 `DF_` iniciales**. (Más **1 `FK_`**, **1 `CK_` nuevo + 1 evolucionado**, **1 `UQ_`** y **2 `DF_`** en `03_Alter_Constraints.sql`, totalizando **48 FKs, 35 CKs, 26 UQs y 50 DFs**).

#### GRUPO 1: CATÁLOGOS (6 TABLAS)
1. **`dbo.MachineryCategories`**
   - `CategoryId INT IDENTITY(1,1) NOT NULL` (`PK_MachineryCategories`)
   - `CategoryCode VARCHAR(15) NOT NULL` (`UQ_MachineryCategories_CategoryCode`)
   - `CategoryName NVARCHAR(80) NOT NULL`
   - `Description NVARCHAR(250) NULL`
   - `RequiresCertifiedOperator BIT NOT NULL` (`DF_MachineryCategories_RequiresCertifiedOperator DEFAULT (0)`)
   - `IsActive BIT NOT NULL` (`DF_MachineryCategories_IsActive DEFAULT (1)`)
   - `CreatedAt DATETIME2(0) NOT NULL` (`DF_MachineryCategories_CreatedAt DEFAULT (SYSDATETIME())`)
2. **`dbo.Brands`**
   - `BrandId INT IDENTITY(1,1) NOT NULL` (`PK_Brands`)
   - `BrandName NVARCHAR(80) NOT NULL` (`UQ_Brands_BrandName`)
   - `CountryOfOrigin NVARCHAR(60) NOT NULL`
   - `SupportWebsite VARCHAR(150) NULL`
   - `IsActive BIT NOT NULL` (`DF_Brands_IsActive DEFAULT (1)`)
   - `CreatedAt DATETIME2(0) NOT NULL` (`DF_Brands_CreatedAt DEFAULT (SYSDATETIME())`)
3. **`dbo.UnitStatuses`**
   - `UnitStatusId INT IDENTITY(1,1) NOT NULL` (`PK_UnitStatuses`)
   - `StatusCode VARCHAR(20) NOT NULL` (`UQ_UnitStatuses_StatusCode`)
   - `StatusName NVARCHAR(60) NOT NULL`
   - `IsRentable BIT NOT NULL`
   - `RequiresMaintenanceOrder BIT NOT NULL`
   - `DisplayColorHex CHAR(7) NOT NULL`
   - `IsActive BIT NOT NULL` (`DF_UnitStatuses_IsActive DEFAULT (1)`)
4. **`dbo.PaymentMethods`**
   - `PaymentMethodId INT IDENTITY(1,1) NOT NULL` (`PK_PaymentMethods`)
   - `MethodCode VARCHAR(20) NOT NULL` (`UQ_PaymentMethods_MethodCode`)
   - `MethodName NVARCHAR(60) NOT NULL`
   - `RequiresBankReference BIT NOT NULL`
   - `AllowsCreditTerm BIT NOT NULL`
   - `MaxCreditDays INT NOT NULL` (`CK_PaymentMethods_MaxCreditDays_NonNegative CHECK (MaxCreditDays >= 0)`)
   - `IsActive BIT NOT NULL` (`DF_PaymentMethods_IsActive DEFAULT (1)`)
5. **`dbo.MaintenanceTypes`**
   - `MaintenanceTypeId INT IDENTITY(1,1) NOT NULL` (`PK_MaintenanceTypes`)
   - `TypeCode VARCHAR(20) NOT NULL` (`UQ_MaintenanceTypes_TypeCode`)
   - `TypeName NVARCHAR(80) NOT NULL`
   - `IsPreventive BIT NOT NULL`
   - `StandardIntervalHours DECIMAL(10,2) NULL`
   - `EstimatedDurationHours DECIMAL(6,2) NOT NULL`
   - `BaseLaborCost DECIMAL(18,2) NOT NULL` (`CK_MaintenanceTypes_HoursAndCost_Positive CHECK (EstimatedDurationHours > 0 AND BaseLaborCost >= 0 AND (StandardIntervalHours IS NULL OR StandardIntervalHours > 0))`)
   - `IsActive BIT NOT NULL` (`DF_MaintenanceTypes_IsActive DEFAULT (1)`)
6. **`dbo.DamageSeverityLevels`**
   - `SeverityLevelId INT IDENTITY(1,1) NOT NULL` (`PK_DamageSeverityLevels`)
   - `SeverityCode VARCHAR(20) NOT NULL` (`UQ_DamageSeverityLevels_SeverityCode`)
   - `SeverityName NVARCHAR(60) NOT NULL`
   - `SurchargePercentage DECIMAL(5,2) NOT NULL`
   - `FixedPenaltyFee DECIMAL(18,2) NOT NULL` (`CK_DamageSeverityLevels_Charges_Valid CHECK (SurchargePercentage BETWEEN 0 AND 100.00 AND FixedPenaltyFee >= 0)`)
   - `RequiresImmediateMaintenance BIT NOT NULL`
   - `BlocksUnitAvailability BIT NOT NULL`
   - `IsActive BIT NOT NULL` (`DF_DamageSeverityLevels_IsActive DEFAULT (1)`)

#### GRUPO 2: ENTIDADES MAESTRAS (6 TABLAS)
7. **`dbo.Branches`**
   - `BranchId INT IDENTITY(1,1) NOT NULL` (`PK_Branches`)
   - `BranchCode VARCHAR(15) NOT NULL` (`UQ_Branches_BranchCode`)
   - `BranchName NVARCHAR(100) NOT NULL`
   - `City NVARCHAR(80) NOT NULL`
   - `StateName NVARCHAR(80) NOT NULL`
   - `AddressLine NVARCHAR(200) NOT NULL`
   - `Phone VARCHAR(20) NOT NULL`
   - `YardAreaSquareMeters DECIMAL(10,2) NOT NULL`
   - `MaxUnitCapacity INT NOT NULL` (`CK_Branches_AreaAndCapacity_Positive CHECK (YardAreaSquareMeters > 0 AND MaxUnitCapacity > 0)`)
   - `IsActive BIT NOT NULL` (`DF_Branches_IsActive DEFAULT (1)`)
   - `CreatedAt DATETIME2(0) NOT NULL` (`DF_Branches_CreatedAt DEFAULT (SYSDATETIME())`)
8. **`dbo.Customers`**
   - `CustomerId INT IDENTITY(1,1) NOT NULL` (`PK_Customers`)
   - `CustomerCode VARCHAR(20) NOT NULL` (`UQ_Customers_CustomerCode`)
   - `CustomerType VARCHAR(15) NOT NULL` (`CK_Customers_CustomerType_Domain CHECK (CustomerType IN ('Individual', 'Company'))`)
   - `LegalName NVARCHAR(150) NOT NULL`
   - `TaxId VARCHAR(20) NOT NULL` (`UQ_Customers_TaxId`)
   - `ContactName NVARCHAR(100) NOT NULL`
   - `Email VARCHAR(120) NOT NULL` (`UQ_Customers_Email`)
   - `Phone VARCHAR(20) NOT NULL`
   - `AddressLine NVARCHAR(200) NOT NULL`
   - `CreditLimit DECIMAL(18,2) NOT NULL` (`DF_Customers_CreditLimit DEFAULT (50000.00)`)
   - `DiscountPercentage DECIMAL(5,2) NOT NULL` (`DF_Customers_DiscountPercentage DEFAULT (0.00)`, `CK_Customers_CreditAndDiscount_Range CHECK (CreditLimit >= 0 AND DiscountPercentage BETWEEN 0.00 AND 30.00)`)
   - `PreferredPaymentMethodId INT NOT NULL` (`FK_Customers_PaymentMethods`)
   - `RegisteredBranchId INT NOT NULL` (`FK_Customers_Branches`)
   - `IsActive BIT NOT NULL` (`DF_Customers_IsActive DEFAULT (1)`)
   - `CreatedAt DATETIME2(0) NOT NULL` (`DF_Customers_CreatedAt DEFAULT (SYSDATETIME())`)
9. **`dbo.Employees`**
   - `EmployeeId INT IDENTITY(1,1) NOT NULL` (`PK_Employees`)
   - `EmployeeNumber VARCHAR(20) NOT NULL` (`UQ_Employees_EmployeeNumber`)
   - `FirstName NVARCHAR(80) NOT NULL`
   - `LastName NVARCHAR(80) NOT NULL`
   - `Email VARCHAR(120) NOT NULL` (`UQ_Employees_Email`)
   - `Phone VARCHAR(20) NOT NULL`
   - `JobTitle NVARCHAR(80) NOT NULL`
   - `BranchId INT NOT NULL` (`FK_Employees_Branches`)
   - `SupervisorId INT NULL` (`FK_Employees_Supervisors` -> `Employees(EmployeeId)`)
   - `HireDate DATE NOT NULL`
   - `MonthlySalary DECIMAL(18,2) NOT NULL` (`CK_Employees_MonthlySalary_Positive CHECK (MonthlySalary > 0)`)
   - `LoginUsername VARCHAR(50) NOT NULL` (`UQ_Employees_LoginUsername`)
   - `PasswordHash VARCHAR(256) NOT NULL`
   - `SqlRoleName VARCHAR(40) NOT NULL`
   - `IsActive BIT NOT NULL` (`DF_Employees_IsActive DEFAULT (1)`)
   - `CreatedAt DATETIME2(0) NOT NULL` (`DF_Employees_CreatedAt DEFAULT (SYSDATETIME())`)
10. **`dbo.Suppliers`**
    - `SupplierId INT IDENTITY(1,1) NOT NULL` (`PK_Suppliers`)
    - `SupplierCode VARCHAR(20) NOT NULL` (`UQ_Suppliers_SupplierCode`)
    - `CompanyName NVARCHAR(150) NOT NULL`
    - `TaxId VARCHAR(20) NOT NULL` (`UQ_Suppliers_TaxId`)
    - `ContactName NVARCHAR(100) NOT NULL`
    - `Email VARCHAR(120) NOT NULL`
    - `Phone VARCHAR(20) NOT NULL`
    - `AddressLine NVARCHAR(200) NOT NULL`
    - `PaymentMethodId INT NOT NULL` (`FK_Suppliers_PaymentMethods`)
    - `LeadTimeDays INT NOT NULL` (`CK_Suppliers_LeadTimeDays_NonNegative CHECK (LeadTimeDays >= 0)`)
    - `RatingScore DECIMAL(3,2) NOT NULL` (`DF_Suppliers_RatingScore DEFAULT (5.00)`, `CK_Suppliers_RatingScore_Range CHECK (RatingScore BETWEEN 0.00 AND 5.00)`) *(evolucionado en `03_Alter_Constraints.sql` a `1.00 AND 5.00`)*
    - `IsActive BIT NOT NULL` (`DF_Suppliers_IsActive DEFAULT (1)`)
    - `CreatedAt DATETIME2(0) NOT NULL` (`DF_Suppliers_CreatedAt DEFAULT (SYSDATETIME())`)
11. **`dbo.MachineryModels`**
    - `ModelId INT IDENTITY(1,1) NOT NULL` (`PK_MachineryModels`)
    - `ModelCode VARCHAR(25) NOT NULL` (`UQ_MachineryModels_ModelCode`)
    - `ModelName NVARCHAR(120) NOT NULL`
    - `CategoryId INT NOT NULL` (`FK_MachineryModels_MachineryCategories`)
    - `BrandId INT NOT NULL` (`FK_MachineryModels_Brands`)
    - `PowerSource VARCHAR(25) NOT NULL` (`CK_MachineryModels_PowerSource_Domain CHECK (PowerSource IN ('Diesel', 'Electric', 'Gasoline', 'Hybrid', 'Manual/Hydraulic'))`)
    - `OperatingWeightKg DECIMAL(10,2) NOT NULL`
    - `LengthMeters DECIMAL(6,2) NOT NULL`
    - `WidthMeters DECIMAL(6,2) NOT NULL`
    - `HeightMeters DECIMAL(6,2) NOT NULL`
    - `FuelTankCapacityLiters DECIMAL(8,2) NOT NULL`
    - `MaxLoadCapacityKg DECIMAL(10,2) NOT NULL` (`CK_MachineryModels_MetricSpecs_Positive CHECK (OperatingWeightKg > 0 AND LengthMeters > 0 AND WidthMeters > 0 AND HeightMeters > 0 AND FuelTankCapacityLiters >= 0 AND MaxLoadCapacityKg >= 0)`)
    - `DailyRentalRate DECIMAL(18,2) NOT NULL`
    - `HourlyRentalRate DECIMAL(18,2) NOT NULL`
    - `SecurityDepositAmount DECIMAL(18,2) NOT NULL` (`CK_MachineryModels_Rates_Positive CHECK (DailyRentalRate > 0 AND HourlyRentalRate > 0 AND SecurityDepositAmount >= 0)`)
    - `MaintenanceIntervalHours DECIMAL(10,2) NOT NULL` (`DF_MachineryModels_MaintenanceIntervalHours DEFAULT (250.00)`)
    - `IsAttachmentOrKit BIT NOT NULL` (`DF_MachineryModels_IsAttachmentOrKit DEFAULT (0)`)
    - `IsActive BIT NOT NULL` (`DF_MachineryModels_IsActive DEFAULT (1)`)
    - `CreatedAt DATETIME2(0) NOT NULL` (`DF_MachineryModels_CreatedAt DEFAULT (SYSDATETIME())`)
12. **`dbo.MachineryUnits`**
    - `UnitId INT IDENTITY(1,1) NOT NULL` (`PK_MachineryUnits`)
    - `UnitInternalCode VARCHAR(25) NOT NULL` (`UQ_MachineryUnits_UnitInternalCode`)
    - `SerialNumber VARCHAR(50) NOT NULL` (`UQ_MachineryUnits_SerialNumber`)
    - `ModelId INT NOT NULL` (`FK_MachineryUnits_MachineryModels`)
    - `UnitStatusId INT NOT NULL` (`FK_MachineryUnits_UnitStatuses`)
    - `CurrentBranchId INT NOT NULL` (`FK_MachineryUnits_Branches`)
    - `ManufactureYear INT NOT NULL` (`CK_MachineryUnits_ManufactureYear_Valid CHECK (ManufactureYear BETWEEN 2000 AND 2030)`)
    - `AcquisitionDate DATE NOT NULL`
    - `AcquisitionCost DECIMAL(18,2) NOT NULL` (`CK_MachineryUnits_AcquisitionCost_Positive CHECK (AcquisitionCost > 0)`)
    - `CurrentHourMeter DECIMAL(10,2) NOT NULL` (`DF_MachineryUnits_CurrentHourMeter DEFAULT (0.00)`)
    - `LastMaintenanceHourMeter DECIMAL(10,2) NOT NULL` (`DF_MachineryUnits_LastMaintenanceHourMeter DEFAULT (0.00)`, `CK_MachineryUnits_HourMeter_Valid CHECK (CurrentHourMeter >= 0 AND LastMaintenanceHourMeter >= 0 AND CurrentHourMeter >= LastMaintenanceHourMeter)`)
    - `CurrentOdometerKm DECIMAL(10,2) NOT NULL` (`DF_MachineryUnits_CurrentOdometerKm DEFAULT (0.00)`)
    - `CurrentFuelLevelLiters DECIMAL(8,2) NOT NULL` (`DF_MachineryUnits_CurrentFuelLevelLiters DEFAULT (0.00)`, `CK_MachineryUnits_OdometerAndFuel_NonNegative CHECK (CurrentOdometerKm >= 0 AND CurrentFuelLevelLiters >= 0)`)
    - `GpsTrackerId VARCHAR(40) NULL`
    - `IsActive BIT NOT NULL` (`DF_MachineryUnits_IsActive DEFAULT (1)`)
    - `CreatedAt DATETIME2(0) NOT NULL` (`DF_MachineryUnits_CreatedAt DEFAULT (SYSDATETIME())`)

#### GRUPO 3: PROCESOS / ENCABEZADOS (4 TABLAS)
13. **`dbo.RentalContractHeaders`**
    - `ContractId INT IDENTITY(1,1) NOT NULL` (`PK_RentalContractHeaders`)
    - `ContractFolio VARCHAR(25) NOT NULL` (`UQ_RentalContractHeaders_ContractFolio`)
    - `CustomerId INT NOT NULL` (`FK_RentalContractHeaders_Customers`)
    - `BranchId INT NOT NULL` (`FK_RentalContractHeaders_Branches`)
    - `EmployeeId INT NOT NULL` (`FK_RentalContractHeaders_Employees`)
    - `PaymentMethodId INT NOT NULL` (`FK_RentalContractHeaders_PaymentMethods`)
    - `ContractDate DATETIME2(0) NOT NULL` (`DF_RentalContractHeaders_ContractDate DEFAULT (SYSDATETIME())`)
    - `ScheduledStartDate DATE NOT NULL`
    - `ScheduledEndDate DATE NOT NULL` (`CK_RentalContractHeaders_Dates_Logical CHECK (ScheduledEndDate >= ScheduledStartDate)`)
    - `ActualClosedDate DATETIME2(0) NULL`
    - `DeliveryAddress NVARCHAR(250) NOT NULL` *(ampliado a `NVARCHAR(350)` en `03_Alter_Constraints.sql`)*
    - `DeliveryDistanceKm DECIMAL(8,2) NOT NULL` (`DF_RentalContractHeaders_DeliveryDistanceKm DEFAULT (0.00)`)
    - `TransportFee DECIMAL(18,2) NOT NULL` (`DF_RentalContractHeaders_TransportFee DEFAULT (0.00)`)
    - `DepositAmount DECIMAL(18,2) NOT NULL` (`DF_RentalContractHeaders_DepositAmount DEFAULT (0.00)`)
    - `SubtotalAmount DECIMAL(18,2) NOT NULL` (`DF_RentalContractHeaders_SubtotalAmount DEFAULT (0.00)`)
    - `DiscountAmount DECIMAL(18,2) NOT NULL` (`DF_RentalContractHeaders_DiscountAmount DEFAULT (0.00)`)
    - `TaxAmount DECIMAL(18,2) NOT NULL` (`DF_RentalContractHeaders_TaxAmount DEFAULT (0.00)`)
    - `AdditionalChargesAmount DECIMAL(18,2) NOT NULL` (`DF_RentalContractHeaders_AdditionalChargesAmount DEFAULT (0.00)`)
    - `TotalAmount DECIMAL(18,2) NOT NULL` (`CK_RentalContractHeaders_Amounts_NonNegative CHECK (DeliveryDistanceKm >= 0 AND TransportFee >= 0 AND DepositAmount >= 0 AND SubtotalAmount >= 0 AND DiscountAmount >= 0 AND TaxAmount >= 0 AND AdditionalChargesAmount >= 0 AND TotalAmount >= 0)`)
    - `ContractStatus VARCHAR(20) NOT NULL` (`DF_RentalContractHeaders_ContractStatus DEFAULT ('Active')`, `CK_RentalContractHeaders_Status_Domain CHECK (ContractStatus IN ('Draft', 'Active', 'Completed', 'Cancelled', 'Overdue'))`)
    - `CancellationReason NVARCHAR(250) NULL`
    - `Notes NVARCHAR(300) NULL`
14. **`dbo.ReturnInspectionHeaders`**
    - `InspectionId INT IDENTITY(1,1) NOT NULL` (`PK_ReturnInspectionHeaders`)
    - `InspectionFolio VARCHAR(25) NOT NULL` (`UQ_ReturnInspectionHeaders_InspectionFolio`)
    - `ContractId INT NOT NULL` (`FK_ReturnInspectionHeaders_Contracts`)
    - `BranchId INT NOT NULL` (`FK_ReturnInspectionHeaders_Branches`)
    - `InspectorEmployeeId INT NOT NULL` (`FK_ReturnInspectionHeaders_Inspectors`)
    - `InspectionDate DATETIME2(0) NOT NULL` (`DF_ReturnInspectionHeaders_InspectionDate DEFAULT (SYSDATETIME())`)
    - `LateReturnDays INT NOT NULL` (`DF_ReturnInspectionHeaders_LateReturnDays DEFAULT (0)`)
    - `LateReturnPenaltyAmount DECIMAL(18,2) NOT NULL` (`DF_ReturnInspectionHeaders_LateReturnPenaltyAmount DEFAULT (0.00)`)
    - `TotalFuelDeficitLiters DECIMAL(8,2) NOT NULL` (`DF_ReturnInspectionHeaders_TotalFuelDeficitLiters DEFAULT (0.00)`)
    - `FuelRefillChargeAmount DECIMAL(18,2) NOT NULL` (`DF_ReturnInspectionHeaders_FuelRefillChargeAmount DEFAULT (0.00)`)
    - `TotalDamageChargeAmount DECIMAL(18,2) NOT NULL` (`DF_ReturnInspectionHeaders_TotalDamageChargeAmount DEFAULT (0.00)`)
    - `TotalExtraChargeAmount DECIMAL(18,2) NOT NULL` (`DF_ReturnInspectionHeaders_TotalExtraChargeAmount DEFAULT (0.00)`)
    - `DepositRefundedAmount DECIMAL(18,2) NOT NULL` (`DF_ReturnInspectionHeaders_DepositRefundedAmount DEFAULT (0.00)`, `CK_ReturnInspectionHeaders_Amounts_NonNegative CHECK (LateReturnDays >= 0 AND LateReturnPenaltyAmount >= 0 AND TotalFuelDeficitLiters >= 0 AND FuelRefillChargeAmount >= 0 AND TotalDamageChargeAmount >= 0 AND TotalExtraChargeAmount >= 0 AND DepositRefundedAmount >= 0)`)
    - `InspectionResultStatus VARCHAR(25) NOT NULL` (`CK_ReturnInspectionHeaders_Status_Domain CHECK (InspectionResultStatus IN ('ApprovedClean', 'ApprovedWithCharges', 'RequiresMaintenance'))`)
    - `InspectorComments NVARCHAR(300) NULL`
15. **`dbo.MaintenanceOrderHeaders`**
    - `MaintenanceOrderId INT IDENTITY(1,1) NOT NULL` (`PK_MaintenanceOrderHeaders`)
    - `OrderFolio VARCHAR(25) NOT NULL` (`UQ_MaintenanceOrderHeaders_OrderFolio`)
    - `UnitId INT NOT NULL` (`FK_MaintenanceOrderHeaders_MachineryUnits`)
    - `MaintenanceTypeId INT NOT NULL` (`FK_MaintenanceOrderHeaders_MaintenanceTypes`)
    - `TechnicianEmployeeId INT NOT NULL` (`FK_MaintenanceOrderHeaders_Technicians`)
    - `SupplierId INT NULL` (`FK_MaintenanceOrderHeaders_Suppliers`)
    - `OriginInspectionId INT NULL` (`FK_MaintenanceOrderHeaders_Inspections`)
    - `OpenedDate DATETIME2(0) NOT NULL` *(recibe `DF_MaintenanceOrderHeaders_OpenedDate` en `03_Alter_Constraints.sql`)*
    - `ScheduledCompletionDate DATE NOT NULL`
    - `ActualCompletionDate DATETIME2(0) NULL`
    - `HourMeterAtEntry DECIMAL(10,2) NOT NULL`
    - `HourMeterAtExit DECIMAL(10,2) NULL`
    - `LaborCost DECIMAL(18,2) NOT NULL` (`DF_MaintenanceOrderHeaders_LaborCost DEFAULT (0.00)`)
    - `PartsCost DECIMAL(18,2) NOT NULL` (`DF_MaintenanceOrderHeaders_PartsCost DEFAULT (0.00)`)
    - `TotalMaintenanceCost DECIMAL(18,2) NOT NULL` (`DF_MaintenanceOrderHeaders_TotalMaintenanceCost DEFAULT (0.00)`, `CK_MaintenanceOrderHeaders_HoursAndCosts_Valid CHECK (HourMeterAtEntry >= 0 AND (HourMeterAtExit IS NULL OR HourMeterAtExit >= HourMeterAtEntry) AND LaborCost >= 0 AND PartsCost >= 0 AND TotalMaintenanceCost >= 0)`)
    - `OrderStatus VARCHAR(20) NOT NULL` (`DF_MaintenanceOrderHeaders_OrderStatus DEFAULT ('Open')`, `CK_MaintenanceOrderHeaders_Status_Domain CHECK (OrderStatus IN ('Open', 'InProgress', 'Completed', 'Cancelled'))`)
    - `TechnicalDiagnosis NVARCHAR(300) NOT NULL`
16. **`dbo.PurchaseOrderHeaders`**
    - `PurchaseOrderId INT IDENTITY(1,1) NOT NULL` (`PK_PurchaseOrderHeaders`)
    - `PurchaseFolio VARCHAR(25) NOT NULL` (`UQ_PurchaseOrderHeaders_PurchaseFolio`)
    - `SupplierId INT NOT NULL` (`FK_PurchaseOrderHeaders_Suppliers`)
    - `BranchId INT NOT NULL` (`FK_PurchaseOrderHeaders_Branches`)
    - `BuyerEmployeeId INT NOT NULL` (`FK_PurchaseOrderHeaders_Buyers`)
    - `PaymentMethodId INT NOT NULL` (`FK_PurchaseOrderHeaders_PaymentMethods`)
    - `OrderDate DATETIME2(0) NOT NULL` (`DF_PurchaseOrderHeaders_OrderDate DEFAULT (SYSDATETIME())`)
    - `ExpectedDeliveryDate DATE NOT NULL`
    - `ReceivedDate DATE NULL`
    - `SubtotalAmount DECIMAL(18,2) NOT NULL`
    - `TaxAmount DECIMAL(18,2) NOT NULL`
    - `TotalPurchaseAmount DECIMAL(18,2) NOT NULL` (`CK_PurchaseOrderHeaders_Amounts_NonNegative CHECK (SubtotalAmount >= 0 AND TaxAmount >= 0 AND TotalPurchaseAmount >= 0)`)
    - `OrderStatus VARCHAR(20) NOT NULL` (`DF_PurchaseOrderHeaders_OrderStatus DEFAULT ('Pending')`, `CK_PurchaseOrderHeaders_Status_Domain CHECK (OrderStatus IN ('Pending', 'Approved', 'Received', 'Cancelled'))`)
    - `Notes NVARCHAR(250) NULL`

#### GRUPO 4: DETALLES DE PROCESOS (4 TABLAS)
17. **`dbo.RentalContractDetails`**
    - `ContractDetailId INT IDENTITY(1,1) NOT NULL` (`PK_RentalContractDetails`)
    - `ContractId INT NOT NULL` (`FK_RentalContractDetails_ContractHeaders`)
    - `UnitId INT NOT NULL` (`FK_RentalContractDetails_MachineryUnits`)
    - `RentalDays INT NOT NULL`
    - `AppliedDailyRate DECIMAL(18,2) NOT NULL`
    - `IncludedHoursPerDay DECIMAL(6,2) NOT NULL` (`DF_RentalContractDetails_IncludedHoursPerDay DEFAULT (8.00)`)
    - `StartHourMeter DECIMAL(10,2) NOT NULL`
    - `EndHourMeter DECIMAL(10,2) NULL` (`CK_RentalContractDetails_DaysAndRates_Positive CHECK (RentalDays > 0 AND AppliedDailyRate > 0 AND IncludedHoursPerDay > 0 AND StartHourMeter >= 0 AND (EndHourMeter IS NULL OR EndHourMeter >= StartHourMeter))`)
    - `DispatchedFuelLiters DECIMAL(8,2) NOT NULL` (`DF_RentalContractDetails_DispatchedFuelLiters DEFAULT (0.00)`)
    - `LineDepositAmount DECIMAL(18,2) NOT NULL`
    - `LineSubtotal DECIMAL(18,2) NOT NULL`
    - `IsReturned BIT NOT NULL` (`DF_RentalContractDetails_IsReturned DEFAULT (0)`)
18. **`dbo.ReturnInspectionDetails`**
    - `InspectionDetailId INT IDENTITY(1,1) NOT NULL` (`PK_ReturnInspectionDetails`)
    - `InspectionId INT NOT NULL` (`FK_ReturnInspectionDetails_Inspections`)
    - `UnitId INT NOT NULL` (`FK_ReturnInspectionDetails_MachineryUnits`)
    - `SeverityLevelId INT NOT NULL` (`FK_ReturnInspectionDetails_SeverityLevels`)
    - `ReturnedHourMeter DECIMAL(10,2) NOT NULL`
    - `HoursUsed DECIMAL(10,2) NOT NULL`
    - `ExcessHours DECIMAL(10,2) NOT NULL`
    - `ExcessHoursCharge DECIMAL(18,2) NOT NULL`
    - `ReturnedFuelLiters DECIMAL(8,2) NOT NULL`
    - `FuelDeficitLiters DECIMAL(8,2) NOT NULL`
    - `ReturnedOdometerKm DECIMAL(10,2) NOT NULL`
    - `DamageDescription NVARCHAR(250) NULL`
    - `EstimatedRepairCost DECIMAL(18,2) NOT NULL`
    - `TotalLineExtraCharge DECIMAL(18,2) NOT NULL` (`CK_ReturnInspectionDetails_Metrics_Valid CHECK (ReturnedHourMeter >= 0 AND HoursUsed >= 0 AND ExcessHours >= 0 AND ExcessHoursCharge >= 0 AND ReturnedFuelLiters >= 0 AND FuelDeficitLiters >= 0 AND ReturnedOdometerKm >= 0 AND EstimatedRepairCost >= 0 AND TotalLineExtraCharge >= 0)`)
    - `SendToMaintenance BIT NOT NULL` (`DF_ReturnInspectionDetails_SendToMaintenance DEFAULT (0)`)
19. **`dbo.MaintenanceOrderDetails`**
    - `MaintenanceDetailId INT IDENTITY(1,1) NOT NULL` (`PK_MaintenanceOrderDetails`)
    - `MaintenanceOrderId INT NOT NULL` (`FK_MaintenanceOrderDetails_Orders`)
    - `TaskOrPartDescription NVARCHAR(150) NOT NULL`
    - `ItemType VARCHAR(20) NOT NULL` (`CK_MaintenanceOrderDetails_ItemType_Domain CHECK (ItemType IN ('SparePart', 'LubricantLiters', 'LaborHours', 'ExternalService'))`)
    - `Quantity DECIMAL(10,2) NOT NULL`
    - `MetricUnitCode VARCHAR(10) NOT NULL`
    - `UnitCost DECIMAL(18,2) NOT NULL`
    - `LineTotalCost DECIMAL(18,2) NOT NULL` (`CK_MaintenanceOrderDetails_QuantityAndCost_Positive CHECK (Quantity > 0 AND UnitCost >= 0 AND LineTotalCost >= 0 AND MetricUnitCode IN ('PZA', 'L', 'KG', 'M', 'H'))`)
    - `IsCompleted BIT NOT NULL` (`DF_MaintenanceOrderDetails_IsCompleted DEFAULT (1)`)
20. **`dbo.PurchaseOrderDetails`**
    - `PurchaseDetailId INT IDENTITY(1,1) NOT NULL` (`PK_PurchaseOrderDetails`)
    - `PurchaseOrderId INT NOT NULL` (`FK_PurchaseOrderDetails_Orders`)
    - `ModelId INT NOT NULL` (`FK_PurchaseOrderDetails_MachineryModels`)
    - `OrderedQuantity INT NOT NULL`
    - `ReceivedQuantity INT NOT NULL` (`DF_PurchaseOrderDetails_ReceivedQuantity DEFAULT (0)`)
    - `UnitCost DECIMAL(18,2) NOT NULL`
    - `TaxRatePercentage DECIMAL(5,2) NOT NULL` (`DF_PurchaseOrderDetails_TaxRatePercentage DEFAULT (16.00)`)
    - `LineSubtotal DECIMAL(18,2) NOT NULL`
    - `LineTotal DECIMAL(18,2) NOT NULL` (`CK_PurchaseOrderDetails_Quantities_Valid CHECK (OrderedQuantity > 0 AND ReceivedQuantity >= 0 AND ReceivedQuantity <= OrderedQuantity AND UnitCost > 0 AND LineSubtotal >= 0 AND LineTotal >= 0)`)

#### GRUPO 5: RELACIONES N:M (3 TABLAS INTERMEDIAS)
21. **`dbo.KitMachineryItems`**
    - `KitItemId INT IDENTITY(1,1) NOT NULL` (`PK_KitMachineryItems`)
    - `KitModelId INT NOT NULL` (`FK_KitMachineryItems_KitModels` -> `MachineryModels(ModelId)`)
    - `ComponentModelId INT NOT NULL` (`FK_KitMachineryItems_ComponentModels` -> `MachineryModels(ModelId)`)
    - `ComponentQuantity INT NOT NULL`
    - `BundleDiscountPercentage DECIMAL(5,2) NOT NULL` (`CK_KitMachineryItems_NoSelfReference CHECK (KitModelId <> ComponentModelId AND ComponentQuantity > 0 AND BundleDiscountPercentage BETWEEN 0.00 AND 50.00)`)
    - `IsMandatoryComponent BIT NOT NULL` (`DF_KitMachineryItems_IsMandatoryComponent DEFAULT (1)`)
    - `CreatedAt DATETIME2(0) NOT NULL` (`DF_KitMachineryItems_CreatedAt DEFAULT (SYSDATETIME())`)
22. **`dbo.ModelCompatibleAttachments`**
    - `CompatibilityId INT IDENTITY(1,1) NOT NULL` (`PK_ModelCompatibleAttachments`)
    - `BaseModelId INT NOT NULL` (`FK_ModelCompatibleAttachments_BaseModels` -> `MachineryModels(ModelId)`)
    - `AttachmentModelId INT NOT NULL` (`FK_ModelCompatibleAttachments_AttachmentModels` -> `MachineryModels(ModelId)`)
    - `MaxHydraulicFlowLitersPerMin DECIMAL(8,2) NOT NULL`
    - `InstallationTimeMinutes INT NOT NULL` (`CK_ModelCompatibleAttachments_NoSelfReference CHECK (BaseModelId <> AttachmentModelId AND MaxHydraulicFlowLitersPerMin >= 0 AND InstallationTimeMinutes > 0)`)
    - `SafetyNotes NVARCHAR(200) NULL`
    - `IsVerified BIT NOT NULL` (`DF_ModelCompatibleAttachments_IsVerified DEFAULT (1)`)
    - `UQ_ModelCompatibleAttachments_Pair UNIQUE (BaseModelId, AttachmentModelId)`
23. **`dbo.UserRoles`**
    - `UserRoleId INT IDENTITY(1,1) NOT NULL` (`PK_UserRoles`)
    - `EmployeeId INT NOT NULL` (`FK_UserRoles_Employees`)
    - `BranchId INT NOT NULL` (`FK_UserRoles_Branches`)
    - `RoleName VARCHAR(40) NOT NULL` (`CK_UserRoles_RoleName_Domain CHECK (RoleName IN ('Role_Admin', 'Role_Supervisor', 'Role_Operator', 'Role_ReadOnly'))`)
    - `CanApproveDiscounts BIT NOT NULL` (`DF_UserRoles_CanApproveDiscounts DEFAULT (0)`)
    - `MaxAllowedDiscountPct DECIMAL(5,2) NOT NULL` (`DF_UserRoles_MaxAllowedDiscountPct DEFAULT (0.00)`)
    - `GrantedByEmployeeId INT NOT NULL` (`FK_UserRoles_GrantedByEmployees` -> `Employees(EmployeeId)`)
    - `AssignedAt DATETIME2(0) NOT NULL` (`DF_UserRoles_AssignedAt DEFAULT (SYSDATETIME())`)
    - `IsActive BIT NOT NULL` (`DF_UserRoles_IsActive DEFAULT (1)`)
    - `UQ_UserRoles_Employee_Branch_Role UNIQUE (EmployeeId, BranchId, RoleName)`

#### GRUPO 6: AUDITORÍA E HISTORIAL (2 TABLAS)
24. **`dbo.AuditLogs`**
    - `AuditLogId BIGINT IDENTITY(1,1) NOT NULL` (`PK_AuditLogs`)
    - `EventDateTime DATETIME2(0) NOT NULL` (`DF_AuditLogs_EventDateTime DEFAULT (SYSDATETIME())`)
    - `SqlLoginName NVARCHAR(128) NOT NULL` (`DF_AuditLogs_SqlLoginName DEFAULT (SUSER_SNAME())`)
    - `EmployeeId INT NULL` (`FK_AuditLogs_Employees`)
    - `TargetTable NVARCHAR(80) NOT NULL`
    - `OperationType VARCHAR(20) NOT NULL` (`CK_AuditLogs_OperationType_Domain CHECK (OperationType IN ('INSERT', 'UPDATE', 'DELETE', 'ADJUSTMENT', 'CANCELLATION'))`)
    - `AffectedRecordId VARCHAR(50) NOT NULL`
    - `OldValues NVARCHAR(MAX) NULL`
    - `NewValues NVARCHAR(MAX) NULL`
    - `HostName NVARCHAR(128) NULL` (`DF_AuditLogs_HostName DEFAULT (HOST_NAME())`)
25. **`dbo.UnitStatusHistory`**
    - `StatusHistoryId BIGINT IDENTITY(1,1) NOT NULL` (`PK_UnitStatusHistory`)
    - `UnitId INT NOT NULL` (`FK_UnitStatusHistory_MachineryUnits`)
    - `PreviousStatusId INT NULL` (`FK_UnitStatusHistory_PreviousStatuses` -> `UnitStatuses(UnitStatusId)`)
    - `NewStatusId INT NOT NULL` (`FK_UnitStatusHistory_NewStatuses` -> `UnitStatuses(UnitStatusId)`)
    - `ChangedByEmployeeId INT NULL` (`FK_UnitStatusHistory_ChangedByEmployees` -> `Employees(EmployeeId)`)
    - `ChangedAt DATETIME2(0) NOT NULL` (`DF_UnitStatusHistory_ChangedAt DEFAULT (SYSDATETIME())`)
    - `HourMeterSnapshot DECIMAL(10,2) NOT NULL`
    - `ChangeReason NVARCHAR(250) NOT NULL`

#### GRUPO 7: CONFIGURACIÓN Y SOPORTE (1 TABLA)
26. **`dbo.SystemConfigurations`**
    - `ConfigId INT IDENTITY(1,1) NOT NULL` (`PK_SystemConfigurations`)
    - `ConfigKey VARCHAR(60) NOT NULL` (`UQ_SystemConfigurations_ConfigKey`)
    - `ConfigValue NVARCHAR(150) NOT NULL`
    - `DataType VARCHAR(20) NOT NULL`
    - `MetricUnit VARCHAR(15) NULL`
    - `Description NVARCHAR(250) NOT NULL`
    - `UpdatedByEmployeeId INT NULL` (`FK_SystemConfigurations_Employees`)
    - `UpdatedAt DATETIME2(0) NOT NULL` (`DF_SystemConfigurations_UpdatedAt DEFAULT (SYSDATETIME())`)

---

### 3.2 Los 8 Cambios Evolutivos con `ALTER TABLE` (`03_Alter_Constraints.sql`)

El Agente de IA debe programar exactamente estas 8 instrucciones evolutivas documentadas:
1. `ALTER TABLE dbo.MachineryModels ADD MaxDiggingDepthMeters DECIMAL(6,2) NULL;`
2. `ALTER TABLE dbo.Customers ADD HasInsurancePolicyVerified BIT NOT NULL CONSTRAINT DF_Customers_HasInsurancePolicyVerified DEFAULT (0) WITH VALUES;`
3. `ALTER TABLE dbo.RentalContractHeaders ALTER COLUMN DeliveryAddress NVARCHAR(350) NOT NULL;`
4. `ALTER TABLE dbo.MachineryModels ADD CONSTRAINT CK_MachineryModels_MaxDiggingDepth_NonNegative CHECK (MaxDiggingDepthMeters IS NULL OR MaxDiggingDepthMeters >= 0);`
5. `ALTER TABLE dbo.RentalContractHeaders ADD ApprovedBySupervisorId INT NULL;` + `ALTER TABLE dbo.RentalContractHeaders ADD CONSTRAINT FK_RentalContractHeaders_ApprovedByEmployees FOREIGN KEY (ApprovedBySupervisorId) REFERENCES dbo.Employees(EmployeeId);`
6. `ALTER TABLE dbo.KitMachineryItems ADD CONSTRAINT UQ_KitMachineryItems_Kit_Component UNIQUE (KitModelId, ComponentModelId);`
7. `ALTER TABLE dbo.Suppliers DROP CONSTRAINT CK_Suppliers_RatingScore_Range;` + `ALTER TABLE dbo.Suppliers ADD CONSTRAINT CK_Suppliers_RatingScore_Range CHECK (RatingScore BETWEEN 1.00 AND 5.00);`
8. `ALTER TABLE dbo.MaintenanceOrderHeaders ADD CONSTRAINT DF_MaintenanceOrderHeaders_OpenedDate DEFAULT (SYSDATETIME()) FOR OpenedDate;`

---

### 3.3 Especificación de las 8 Vistas (`06_Vistas.sql`), 4 Roles (`07_Seguridad.sql`), 10 SPs (`08_StoredProcedures.sql`), 4 Functions (`09_Functions.sql`), 4 Triggers (`10_Triggers.sql`) y 4 Transacciones (`11_Transacciones.sql`)

#### A. Las 8 Vistas (`06_Vistas.sql`)
1. `dbo.vw_AvailableMachineryUnits` (**Operativa 1**): Unidades activas con `IsRentable = 1`, mostrando `UnitId`, `UnitInternalCode`, `SerialNumber`, `ModelCode`, `ModelName`, `CategoryName`, `BrandName`, `OperatingWeightKg`, `LengthMeters`, `WidthMeters`, `HeightMeters`, `FuelTankCapacityLiters`, `CurrentHourMeter`, `CurrentOdometerKm`, `DailyRentalRate`, `HourlyRentalRate`, `SecurityDepositAmount`, `BranchId`, `BranchName`, `StatusCode`, `StatusName`.
2. `dbo.vw_CustomerCreditAndBalanceStatus` (**Operativa 2**): Clientes con `CustomerId`, `CustomerCode`, `LegalName`, `TaxId`, `CreditLimit`, `ActiveContractsCount`, `CommittedBalance`, `AvailableCredit` (invocando `dbo.ufn_CalculateCustomerAvailableCredit`), `CustomerTier` (invocando `dbo.ufn_GetCustomerTierClassification`), `IsActive`.
3. `dbo.vw_UnitsPendingPreventiveMaintenance` (**Operativa 3**): Unidades con `HoursSinceLastMaintenance = (CurrentHourMeter - LastMaintenanceHourMeter)`, `MaintenanceIntervalHours`, `RemainingHoursBeforeService`, filtrando aquellas al $\ge 80\%$ de su intervalo o con mantenimiento vencido.
4. `dbo.vw_RentalContractsFullSummary` (**Relacional 1**): Unión de `RentalContractHeaders`, `Customers`, `Branches`, `Employees`, `PaymentMethods` y conteo/suma de `RentalContractDetails` + `dbo.ufn_CalculateContractTotalSurcharges(ContractId)`.
5. `dbo.vw_ReturnInspectionsWithDamages` (**Relacional 2**): Unión de `ReturnInspectionHeaders`, `ReturnInspectionDetails`, `RentalContractHeaders`, `Customers`, `MachineryUnits`, `MachineryModels`, `DamageSeverityLevels` y `Employees`.
6. `dbo.vw_MonthlyRevenueAndUtilizationByBranch` (**Analítica 1**): Agrupación por `YEAR(ContractDate)`, `MONTH(ContractDate)`, `BranchId`, `BranchName` con `ContractsCount`, `BaseRentalRevenue`, `TransportRevenue`, `SurchargesRevenue`, `TaxTotal`, `GrandTotalRevenue`.
7. `dbo.vw_TopMachineryModelsProfitability` (**Analítica 2**): Agrupación por `ModelId`, `ModelCode`, `ModelName`, `CategoryName`, `BrandName` calculando `TotalDaysRented`, `GrossRentalRevenue`, `TotalMaintenanceCost` y `NetProfit = (GrossRentalRevenue - TotalMaintenanceCost)`.
8. `dbo.vw_EmployeeOperationalPerformance` (**Analítica 3**): Agrupación por `EmployeeId`, `EmployeeNumber`, `FullName`, `JobTitle`, `BranchName` con `ContractsCreatedCount`, `TotalContractRevenue`, `InspectionsPerformedCount`, `MaintenanceOrdersHandledCount`.

#### B. Los 4 Roles de SQL Server y Matriz de Permisos (`07_Seguridad.sql`)
- Roles: `Role_Admin`, `Role_Supervisor`, `Role_Operator`, `Role_ReadOnly`.
- Usuarios de prueba portables (`WITHOUT LOGIN`): `usr_admin_machinery`, `usr_supervisor_branch`, `usr_operator_desk`, `usr_auditor_readonly`.
- Reglas obligatorias que el Agente debe codificar en `07_Seguridad.sql`:
  - Pre-declarar stubs vacíos `IF OBJECT_ID('dbo.usp_...', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.usp_... AS RETURN 0;')` al inicio de `07_Seguridad.sql` para que los comandos `GRANT EXECUTE` y `DENY EXECUTE` nunca fallen si `07_Seguridad.sql` se ejecuta antes que `08_StoredProcedures.sql`.
  - `GRANT SELECT, INSERT, UPDATE, DELETE` a `Role_Admin` en catálogos y maestros; `DENY UPDATE, DELETE ON dbo.AuditLogs TO Role_Admin, Role_Supervisor, Role_Operator, Role_ReadOnly;` (bitácora inmutable).
  - `GRANT SELECT, INSERT, UPDATE` a `Role_Supervisor` en catálogos y maestros, pero `DENY DELETE` en catálogos y tablas de procesos.
  - `GRANT SELECT` a `Role_Operator` en catálogos, `GRANT SELECT, INSERT, UPDATE` en `Customers`, `GRANT EXECUTE` en SPs operativos (`usp_RentalContractCreate`, `usp_RentalContractAddUnitDetail`, `usp_ReturnInspectionProcess`, `usp_CustomerUpsert`, `usp_MachineryUnitsSearch`), y `DENY EXECUTE ON dbo.usp_MachineryRateOrDecommissionAdjust TO Role_Operator;` + `DENY SELECT ON dbo.AuditLogs TO Role_Operator;`.
  - `GRANT SELECT` a `Role_ReadOnly` en vistas y reportes, `DENY SELECT ON dbo.Employees (PasswordHash, MonthlySalary) TO Role_ReadOnly, Role_Operator;`, y `REVOKE` demostrado explícitamente.

#### C. Las 4 Functions (`09_Functions.sql`)
1. `dbo.ufn_CalculateContractTotalSurcharges(@ContractId INT) RETURNS DECIMAL(18,2)`: Suma recargos de `ReturnInspectionHeaders` (`TotalExtraChargeAmount`) o calcula recargo estimado por días de mora si sigue vencido.
2. `dbo.ufn_CalculateCustomerAvailableCredit(@CustomerId INT) RETURNS DECIMAL(18,2)`: Retorna `CreditLimit - ISNULL(SUM(TotalAmount), 0)` de contratos en `'Active'` u `'Overdue'`.
3. `dbo.ufn_GetAvailableMachineryByDateRange(@StartDate DATE, @EndDate DATE, @BranchId INT = NULL, @CategoryId INT = NULL) RETURNS TABLE`: Inline TVF que retorna unidades activas y rentables sin traslape en `RentalContractHeaders`/`RentalContractDetails` (`ScheduledStartDate <= @EndDate AND ScheduledEndDate >= @StartDate AND ContractStatus IN ('Active', 'Overdue', 'Draft') AND IsReturned = 0`) ni órdenes abiertas en `MaintenanceOrderHeaders`.
4. `dbo.ufn_GetCustomerTierClassification(@CustomerId INT) RETURNS NVARCHAR(30)`: Clasifica al cliente en `'Corporativo Platino'` ($\ge \$250,000$), `'Constructor Oro'` ($\ge \$100,000$), `'Contratista Plata'` ($\ge \$30,000$), `'Riesgo Alto'` (si tiene contratos `'Overdue'`) o `'Cliente Estándar'`.

#### D. Los 10 Stored Procedures (`08_StoredProcedures.sql`) y 4 Procesos Transaccionales (`11_Transacciones.sql`)
1. `dbo.usp_MachineryModelUpsert`: Alta/edición de `MachineryModels` con validaciones métricas (`THROW 50001` si peso/dimensiones $\le 0$, `THROW 50002` si `ModelCode` duplicado).
2. `dbo.usp_CustomerUpsert`: Alta/edición de `Customers` con parámetros opcionales (`@CustomerId INT = NULL`, `@DiscountPercentage DECIMAL(5,2) = 0.00`) y validación de `TaxId`/`Email` (`THROW 50003`).
3. `dbo.usp_MachineryUnitsSearch`: Consulta filtrada con 6 parámetros opcionales (`@BranchId`, `@CategoryId`, `@UnitStatusId`, `@MinWeightKg`, `@MaxDailyRate`, `@SearchText`).
4. `dbo.usp_RentalContractCreate` (**Transacción 1**): Crea contrato en `RentalContractHeaders` (`SCOPE_IDENTITY()`), inserta primera unidad en `RentalContractDetails`, actualiza `MachineryUnits.UnitStatusId` al estado con `StatusCode = 'RENTED'`, valida disponibilidad y crédito (`THROW 50010` a `50015`).
5. `dbo.usp_RentalContractAddUnitDetail` (**Transacción Auxiliar Maestro-Detalle**): Añade una unidad adicional a un contrato activo/borrador, actualiza totales del encabezado y cambia el estado de la unidad a `StatusCode = 'RENTED'`.
6. `dbo.usp_ReturnInspectionProcess` (**Transacción 2**): Inserta `ReturnInspectionHeaders` y `ReturnInspectionDetails`, marca `RentalContractDetails.IsReturned = 1` y `EndHourMeter = @ReturnedHourMeter`, cierra `RentalContractHeaders` (`ContractStatus = 'Completed'`) si todas las unidades fueron devueltas, actualiza `CurrentHourMeter`, `CurrentFuelLevelLiters` y `CurrentOdometerKm` en `MachineryUnits`, y si `@SendToMaintenance = 1` o la severidad tiene `RequiresImmediateMaintenance = 1`, inserta orden en `MaintenanceOrderHeaders` y pasa la unidad a `StatusCode = 'MAINT_CORR'`; de lo contrario, la pasa a `StatusCode = 'AVAILABLE'`.
7. `dbo.usp_RentalContractCancel` (**Transacción 3**): Valida que el contrato esté en `'Draft'` o `'Active'` sin devoluciones (`THROW 50031`), cambia estado a `'Cancelled'`, libera todas sus unidades a `StatusCode = 'AVAILABLE'` y registra evento `'CANCELLATION'` en `AuditLogs`.
8. `dbo.usp_MachineryRateOrDecommissionAdjust` (**Transacción 4 / Administrativo**): Valida que `@EmployeeId` tenga rol `Role_Admin` o `Role_Supervisor` (`THROW 50041`), valida que el ajuste de tarifa no exceda $\pm 25\%$ (`THROW 50042`) o que la unidad a dar de baja no esté en `StatusCode = 'RENTED'` (`THROW 50043`), aplica el cambio (o asigna `StatusCode = 'DECOMMISSIONED'` e `IsActive = 0`) y escribe en `AuditLogs`.
9. `dbo.usp_ReportRevenueByPeriodAndBranch`: Reporte agregando ingresos por rango `@StartDate`, `@EndDate` y parámetros opcionales `@BranchId`, `@CategoryId`.
10. `dbo.usp_ReportMaintenanceAlertsAndBacklog`: Reporte de órdenes de taller abiertas y alertas preventivas por horómetro.

#### E. Los 4 Triggers Multi-Fila (`10_Triggers.sql`)
1. `dbo.trg_MachineryModels_AuditRateChanges` (`AFTER UPDATE ON dbo.MachineryModels`): Inserta en `AuditLogs` usando `FROM inserted i INNER JOIN deleted d ON i.ModelId = d.ModelId WHERE i.DailyRentalRate <> d.DailyRentalRate OR i.HourlyRentalRate <> d.HourlyRentalRate OR i.SecurityDepositAmount <> d.SecurityDepositAmount`.
2. `dbo.trg_Customers_AuditCreditAndStatusChanges` (`AFTER UPDATE ON dbo.Customers`): Inserta en `AuditLogs` para todas las filas donde cambie `CreditLimit`, `DiscountPercentage` o `IsActive`.
3. `dbo.trg_MachineryUnits_RecordStatusHistory` (`AFTER INSERT, UPDATE ON dbo.MachineryUnits`): Inserta en `UnitStatusHistory` para todas las filas insertadas o cuyo `UnitStatusId` haya cambiado (`LEFT JOIN deleted d ON i.UnitId = d.UnitId WHERE d.UnitStatusId IS NULL OR i.UnitStatusId <> d.UnitStatusId`).
4. `dbo.trg_RentalContractDetails_ValidateUnitEligibility` (`AFTER INSERT, UPDATE ON dbo.RentalContractDetails`):
   - **Regla anti-bloqueo en devoluciones**: Este trigger evalúa elegibilidad **únicamente cuando se inserta una línea nueva o se modifica `UnitId`/`StartHourMeter` mientras `i.IsReturned = 0`** (`LEFT JOIN deleted d ON i.ContractDetailId = d.ContractDetailId WHERE i.IsReturned = 0 AND (d.ContractDetailId IS NULL OR i.UnitId <> d.UnitId OR i.StartHourMeter <> d.StartHourMeter)`). Cuando `usp_ReturnInspectionProcess` actualiza `IsReturned = 1` y `EndHourMeter`, el trigger permite el cierre sin lanzar falso positivo.
   - Si para esas filas nuevas/modificadas con `i.IsReturned = 0` la unidad tiene `u.IsActive = 0`, tiene una orden abierta en `MaintenanceOrderHeaders` (`OrderStatus IN ('Open', 'InProgress')`), o `i.StartHourMeter < u.CurrentHourMeter`, ejecuta `ROLLBACK TRANSACTION;` y `THROW 50090, 'Operación bloqueada por trigger: unidad no elegible o con horómetro menor al actual.', 1;`.

---

### 3.4 Códigos Semilla Deterministas Obligatorios (`UnitStatuses` y `SystemConfigurations`)

Para evitar cualquier discrepancia entre `04_DatosDemo.sql`, `06_Vistas.sql`, `08_StoredProcedures.sql`, `12_Pruebas.sql` y C#, el Agente de IA debe utilizar exactamente estos códigos en `dbo.UnitStatuses` y `dbo.SystemConfigurations`:

#### A. Los 10 Registros de `dbo.UnitStatuses`
| `UnitStatusId` | `StatusCode` | `StatusName` | `IsRentable` | `RequiresMaintenanceOrder` | `DisplayColorHex` |
| :-: | :--- | :--- | :-: | :-: | :---: |
| `1` | `'AVAILABLE'` | `N'Disponible en Patio'` | `1` | `0` | `'#28A745'` |
| `2` | `'RESERVED'` | `N'Reservada en Borrador'` | `0` | `0` | `'#17A2B8'` |
| `3` | `'RENTED'` | `N'En Renta Activa'` | `0` | `0` | `'#007BFF'` |
| `4` | `'IN_INSPECTION'` | `N'En Inspección de Retorno'` | `0` | `0` | `'#FFC107'` |
| `5` | `'MAINT_PREV'` | `N'En Mantenimiento Preventivo'` | `0` | `1` | `'#FD7E14'` |
| `6` | `'MAINT_CORR'` | `N'En Mantenimiento Correctivo'` | `0` | `1` | `'#DC3545'` |
| `7` | `'CLEANING'` | `N'En Lavado y Descontaminación'` | `0` | `0` | `'#20C997'` |
| `8` | `'IN_TRANSIT'` | `N'En Traslado entre Sucursales'` | `0` | `0` | `'#6F42C1'` |
| `9` | `'QUARANTINE'` | `N'Retenida por Peritaje de Daños'` | `0` | `1` | `'#E83E8C'` |
| `10` | `'DECOMMISSIONED'` | `N'Baja Técnica Definitiva'` | `0` | `0` | `'#6C757D'` |

#### B. Los 10 Parámetros de `dbo.SystemConfigurations`
| `ConfigId` | `ConfigKey` | `ConfigValue` | `DataType` | `MetricUnit` | `Description` |
| :-: | :--- | :--- | :--- | :---: | :--- |
| `1` | `'TAX_RATE_PCT'` | `'16.00'` | `'DECIMAL'` | `'%'` | `N'Tasa vigente de IVA aplicable a contratos y compras'` |
| `2` | `'DEFAULT_INCLUDED_HOURS_PER_DAY'` | `'8.00'` | `'DECIMAL'` | `'h'` | `N'Horas de horómetro incluidas por cada día de renta'` |
| `3` | `'DIESEL_REFILL_PRICE_PER_LITER'` | `'26.50'` | `'DECIMAL'` | `'MXN/L'` | `N'Cargo por litro de diésel faltante al devolver maquinaria'` |
| `4` | `'LATE_RETURN_DAILY_SURCHARGE_PCT'` | `'15.00'` | `'DECIMAL'` | `'%'` | `N'Porcentaje de recargo adicional sobre tarifa diaria por día de atraso'` |
| `5` | `'MAX_RATE_ADJUSTMENT_PCT'` | `'25.00'` | `'DECIMAL'` | `'%'` | `N'Porcentaje máximo permitido en ajuste manual de tarifa diaria'` |
| `6` | `'PREVENTIVE_MAINT_WARNING_PCT'` | `'80.00'` | `'DECIMAL'` | `'%'` | `N'Porcentaje del intervalo de horómetro para disparar alerta preventiva'` |
| `7` | `'TRANSPORT_COST_PER_KM'` | `'45.00'` | `'DECIMAL'` | `'MXN/km'` | `N'Tarifa base de flete con cama baja por kilómetro de distancia'` |
| `8` | `'MAX_CUSTOMER_DISCOUNT_PCT'` | `'30.00'` | `'DECIMAL'` | `'%'` | `N'Tope máximo de descuento comercial asignable a un cliente'` |
| `9` | `'DEFAULT_CREDIT_LIMIT'` | `'50000.00'` | `'DECIMAL'` | `'MXN'` | `N'Límite de crédito inicial por defecto para clientes nuevos'` |
| `10` | `'COMPANY_LEGAL_NAME'` | `'Maquinaria Pesada y Ligera del Centro S.A. de C.V.'` | `'STRING'` | `NULL` | `N'Razón social impresa en contratos y reportes ejecutivos'` |

---

## 4. MAPEO DE LOS 19 FORMULARIOS DE WINDOWS FORMS, CONTRATOS DE REPOSITORIOS, 5 REPORTES, 18 REGLAS Y 24 CASOS DE PRUEBA (SECCIONES 13 A 17)

### 4.1 Tabla Maestra de los 19 Formularios a Codificar por el Agente de IA (`03_WindowsForms/`)

| # | Clase C# (`Forms/`) | Título de Ventana (Español) | Controles Obligatorios | Objetos SQL / Repositorios Consumidos |
| :-: | :--- | :--- | :--- | :--- |
| 1 | `FrmLogin` | Inicio de Sesión — Sistema de Renta de Maquinaria | `TextBox` (Usuario, Clave), `ComboBox` (Sucursal), `Button` (Iniciar Sesión, Acceso Rápido Demo por Rol) | `Employees` + `UserRoles` (`AuthRepository`) |
| 2 | `FrmMainDashboard` | Panel de Control Principal — `MachineryRentalDB` | `MenuStrip`, `StatusStrip`, Tarjetas KPI, `DataGridView` (Alertas de Horómetro) | `vw_UnitsPendingPreventiveMaintenance`, `PermissionGuardService` |
| 3 | `FrmMachineryCategories` | Catálogo de Categorías de Maquinaria | `DataGridView`, `TextBox`, `CheckBox`, Botones CRUD | `MachineryCategories` (`CatalogRepository`) |
| 4 | `FrmBrands` | Catálogo de Marcas y Fabricantes | `DataGridView`, `TextBox`, `CheckBox`, Filtro `LIKE` | `Brands` (`CatalogRepository`) |
| 5 | `FrmMaintenanceTypesAndSeverities` | Catálogo de Tipos de Mantenimiento y Severidades de Daño | `TabControl`, 2 `DataGridView`, `NumericUpDown` (`h`, `$`, `%`) | `MaintenanceTypes`, `DamageSeverityLevels` (`CatalogRepository`) |
| 6 | `FrmCustomers` | Gestión de Clientes, Crédito y Clasificación | `SplitContainer`, 2 `DataGridView` (Clientes + Contratos), `ComboBox`, `NumericUpDown` | `usp_CustomerUpsert`, `vw_CustomerCreditAndBalanceStatus`, `ufn_CalculateCustomerAvailableCredit` (`CustomerRepository`) |
| 7 | `FrmSuppliers` | Gestión de Proveedores y Talleres Externos | `DataGridView`, `ComboBox` (Método Pago), `NumericUpDown` (Días entrega, Calificación `1-5`) | `Suppliers` (`SupplierRepository`) |
| 8 | `FrmEmployees` | Gestión de Empleados y Roles por Sucursal | `DataGridView`, `ComboBox` (Sucursal, Supervisor, Rol SQL), `DateTimePicker`, `NumericUpDown` | `Employees`, `UserRoles` (`EmployeeRepository`) |
| 9 | `FrmMachineryModels` | Modelos de Maquinaria, Especificaciones Métricas (`kg`, `m`, `L`) y Kits | `TabControl` (Modelos / Kits `KitMachineryItems` / Aditamentos `ModelCompatibleAttachments`), `NumericUpDown` | `usp_MachineryModelUpsert`, `KitMachineryItems`, `ModelCompatibleAttachments` (`MachineryRepository`) |
| 10 | `FrmMachineryUnits` | Inventario de Unidades por Serie, Horómetro (`h`) y Odómetro (`km`) | `DataGridView`, Filtros `ComboBox` (Sucursal, Categoría, Estado), `NumericUpDown` (`h`, `km`, `L`) | `usp_MachineryUnitsSearch`, `vw_AvailableMachineryUnits`, `UnitStatusHistory` (`MachineryRepository`) |
| 11 | `FrmRentalContractProcess` | Apertura de Contratos de Renta (Maestro-Detalle Transaccional) | `ComboBox` (Cliente, Sucursal, Pago), `DateTimePicker` (Inicio/Fin), `NumericUpDown` (`km`, `h`, `L`), 2 `DataGridView` | `ufn_GetAvailableMachineryByDateRange`, `usp_RentalContractCreate`, `usp_RentalContractAddUnitDetail` (`RentalContractRepository`) |
| 12 | `FrmReturnInspectionProcess` | Inspección de Devolución y Cálculo de Recargos (Maestro-Detalle) | `ComboBox` (Contrato, Inspector, Severidad), `NumericUpDown` (`ReturnedHourMeter`, `ReturnedFuelLiters`, `ReturnedOdometerKm`), `CheckBox` (Enviar a Taller), `DataGridView` | `usp_ReturnInspectionProcess`, `vw_ReturnInspectionsWithDamages`, `ufn_CalculateContractTotalSurcharges` (`ReturnInspectionRepository`) |
| 13 | `FrmMaintenanceOrders` | Órdenes de Mantenimiento Preventivo y Correctivo (Maestro-Detalle) | `ComboBox` (Unidad, Tipo, Técnico, Proveedor), `DateTimePicker`, `NumericUpDown` (`h`, cantidad en `L`/`PZA`/`KG`), 2 `DataGridView` | `MaintenanceOrderHeaders`, `MaintenanceOrderDetails` (`MaintenanceRepository`) |
| 14 | `FrmPurchaseOrders` | Órdenes de Compra a Proveedores (Maestro-Detalle) | `ComboBox` (Proveedor, Sucursal, Comprador, Modelo), `DateTimePicker`, `NumericUpDown`, 2 `DataGridView` | `PurchaseOrderHeaders`, `PurchaseOrderDetails` (`PurchaseOrderRepository`) |
| 15 | `FrmContractCancellationAndAdjustments` | Cancelación de Contratos, Ajuste de Tarifas y Bajas Técnicas | `TabControl` (Cancelación / Ajuste de Tarifa y Baja), `ComboBox`, `NumericUpDown`, `TextBox` (Justificación) | `usp_RentalContractCancel`, `usp_MachineryRateOrDecommissionAdjust` (`RentalContractRepository`, `MachineryRepository`) |
| 16 | `FrmOperationalHistorySearch` | Consulta Histórica Multicriterio de Contratos y Devoluciones | `DateTimePicker` (Rango), `ComboBox` (Sucursal, Estado), `TextBox` (Búsqueda), `DataGridView`, Botón Exportar CSV | `vw_RentalContractsFullSummary`, `vw_ReturnInspectionsWithDamages` (`ReportRepository`) |
| 17 | `FrmReportsCenter` | Centro de 5 Reportes Ejecutivos e Indicadores | `TabControl` (5 Reportes), `DateTimePicker` (Desde/Hasta), `ComboBox` (Sucursal/Categoría), 5 `DataGridView`, Botón Exportar CSV | `usp_ReportRevenueByPeriodAndBranch`, `usp_ReportMaintenanceAlertsAndBacklog`, `vw_MonthlyRevenueAndUtilizationByBranch`, `vw_TopMachineryModelsProfitability`, `vw_EmployeeOperationalPerformance` (`ReportRepository`) |
| 18 | `FrmAuditLogViewer` | Bitácora de Auditoría Inmutable e Historial de Estados | `TabControl` (Bitácora `AuditLogs` / Historial `UnitStatusHistory`), Filtros por Tabla/Operación/Fecha, `DataGridView` sólo lectura | `AuditLogs`, `UnitStatusHistory` (`AdminAuditRepository`) |
| 19 | `FrmSecurityAndSystemConfig` | Administración de Parámetros Métricos y Matriz de Roles | `TabControl` (Parámetros `SystemConfigurations` / Matriz de Roles y Usuarios), `DataGridView`, `TextBox`, Botón Guardar Parámetro | `SystemConfigurations`, `UserRoles` (`AdminAuditRepository`) |

### 4.1.1 Convención de Contratos de Repositorios y Servicios (`Data/` y `Services/`)
Para garantizar que los Sprints 3 y 4 compilen sin errores de tipos entre sí:
- **Retorno estándar para grillas y combos**: Todos los métodos de consulta en los 12 repositorios deben retornar `DataTable` (usando `using var reader = command.ExecuteReader(); var table = new DataTable(); table.Load(reader); return table;`) para enlazarse directamente a `DataGridView.DataSource` y `ComboBox.DataSource` (`DisplayMember` / `ValueMember`).
- **Infraestructura Central (`DatabaseConnectionFactory`)**:
  - `public static SqlConnection CreateConnection()`: Lee la cadena `"MachineryRentalDB"` de `ConfigurationManager.ConnectionStrings` (con fallback seguro a `Server=localhost;Database=MachineryRentalDB;Integrated Security=True;TrustServerCertificate=True;`).
  - `public static DataTable ExecuteDataTable(string sqlOrSp, CommandType commandType, params SqlParameter[] parameters)`
  - `public static object? ExecuteScalar(string sqlOrSp, CommandType commandType, params SqlParameter[] parameters)`
  - `public static int ExecuteNonQuery(string sqlOrSp, CommandType commandType, params SqlParameter[] parameters)`
- **Contexto de Sesión (`SessionContext`)**:
  - Propiedades estáticas: `CurrentEmployeeId`, `CurrentUsername`, `CurrentFullName`, `CurrentRoleName`, `CurrentBranchId`, `CurrentBranchName`, `CanApproveDiscounts`, `MaxAllowedDiscountPct`, `IsAuthenticated`.
- **Guarda de Permisos (`PermissionGuardService`)**:
  - `CanManageCatalogs()`, `CanCreateContracts()`, `CanApproveAdjustments()`, `CanViewAuditLogs()`, `CanManageSystemConfig()`, `IsReadOnly()`.

### 4.2 Los 5 Reportes Ejecutivos (`FrmReportsCenter`)
1. **Reporte 1 (Por Periodo — SP con filtro de fechas)**: Ingresos por Renta, Transporte, Recargos e IVA por Sucursal (`usp_ReportRevenueByPeriodAndBranch`).
2. **Reporte 2 (Top Entidades — Vista)**: Top 10 Modelos de Maquinaria Más Rentables vs Costo de Mantenimiento (`vw_TopMachineryModelsProfitability`).
3. **Reporte 3 (Actividad por Empleado — Vista + filtro de fechas)**: Desempeño Operativo de Empleados, Inspectores y Técnicos (`vw_EmployeeOperationalPerformance`).
4. **Reporte 4 (Disponibilidad y Alertas — SP/Vista)**: Alertas de Mantenimiento Preventivo por Horómetro (`h`) y Backlog de Taller (`usp_ReportMaintenanceAlertsAndBacklog`).
5. **Reporte 5 (Comparativo Mensual — Vista + Función)**: Comparativo Mensual de Utilización por Sucursal y Clasificación de Cartera de Clientes (`vw_MonthlyRevenueAndUtilizationByBranch` + `ufn_GetCustomerTierClassification`).

### 4.3 Las 18 Reglas de Negocio (`RN-01` a `RN-18`) y 24 Casos de Prueba (`CP-01` a `CP-24`)
- **18 Reglas de Negocio**:
  - `RN-01`: Especificaciones métricas (`kg`, `m`, `L`) y tarifas estrictamente positivas (`CK_MachineryModels_MetricSpecs_Positive`, `CK_MachineryModels_Rates_Positive`).
  - `RN-02`: Prohibido rentar unidades no disponibles, con traslape de fechas o en taller (`ufn_GetAvailableMachineryByDateRange`, `usp_RentalContractCreate`, `trg_RentalContractDetails_ValidateUnitEligibility`).
  - `RN-03`: Unicidad de RFC (`TaxId`), email, número de serie (`SerialNumber`), código de modelo y folios (`UQ_*`).
  - `RN-04`: Prohibición de `DELETE` físico sobre movimientos históricos y auditoría (`DENY DELETE`, `FK_` con `NO ACTION`).
  - `RN-05`: Transiciones válidas de estado de unidad y registro automático en `UnitStatusHistory` (`trg_MachineryUnits_RecordStatusHistory`).
  - `RN-06`: Coherencia de fechas (`ScheduledEndDate >= ScheduledStartDate`, `CK_RentalContractHeaders_Dates_Logical`).
  - `RN-07`: Progresión monotónica del horómetro (`h`) y odómetro (`km`) (`ReturnedHourMeter >= StartHourMeter >= LastMaintenanceHourMeter`).
  - `RN-08`: Validación de crédito disponible del cliente antes de abrir contrato (`ufn_CalculateCustomerAvailableCredit`).
  - `RN-09`: Restricción de ajustes de tarifa y bajas técnicas a `Role_Supervisor` y `Role_Admin` (`usp_MachineryRateOrDecommissionAdjust`).
  - `RN-10`: Bloqueo de cancelación en contratos ya completados o con inspección registrada (`usp_RentalContractCancel`).
  - `RN-11`: Auditoría automática multi-fila de cambios en tarifas y límites de crédito (`trg_MachineryModels_AuditRateChanges`, `trg_Customers_AuditCreditAndStatusChanges`).
  - `RN-12`: Tope máximo de $\pm 25\%$ en ajustes de tarifa diaria y máximo $30\%$ de descuento comercial (`CK_Customers_CreditAndDiscount_Range`).
  - `RN-13`: Bloqueo de operaciones sobre clientes, modelos o unidades inactivas (`IsActive = 0`).
  - `RN-14`: Cálculo estandarizado de IVA ($16\%$), horas incluidas por día ($8\text{ h}$) y recargo por litro de diésel faltante (`SystemConfigurations`).
  - `RN-15`: Atomicidad transaccional entre encabezado y detalle (`TRY/CATCH` + `COMMIT`/`ROLLBACK`).
  - `RN-16`: Apertura automática de orden de mantenimiento correctivo cuando la inspección reporta daño grave (`usp_ReturnInspectionProcess`).
  - `RN-17`: Prohibición de auto-referencia en paquetes de obra (`KitMachineryItems`) y aditamentos (`ModelCompatibleAttachments`).
  - `RN-18`: Segregación de permisos en base de datos (`GRANT`/`DENY`/`REVOKE`) y en interfaz (`PermissionGuardService`).
- **24 Casos de Prueba Automatizados en `12_Pruebas.sql` (`CP-01` a `CP-24`)**:
  - `CP-01` a `CP-09`: **9 Operaciones Correctas** (Alta de modelo métrico, edición de cliente, apertura de contrato maestro-detalle, adición de segunda máquina, devolución limpia, devolución con daño y orden automática de taller, consulta TVF por fechas, ejecución de reportes y cancelación válida).
  - `CP-10` a `CP-15`: **6 Validaciones de Dominio y Unicidad** (RFC duplicado, peso negativo en `kg`, fecha final menor a inicial, auto-referencia en aditamento, descuento $>30\%$, horómetro de retorno menor al de salida).
  - `CP-16` a `CP-19`: **4 Transacciones Fallidas con `ROLLBACK` Demostrado** (Renta de máquina en taller, exceso de límite de crédito, cancelación de contrato ya completado, baja técnica de máquina actualmente en renta).
  - `CP-20` a `CP-22`: **3 Pruebas de Seguridad con `EXECUTE AS USER`** (`Role_Operator` intentando borrar catálogo o ajustar tarifas, `Role_ReadOnly` intentando insertar cliente, intento de `DELETE` sobre `AuditLogs`).
  - `CP-23` a `CP-24`: **2 Pruebas Multi-Fila de Triggers y Auditoría** (`UPDATE` simultáneo de tarifas en 3 modelos verificando 3 filas en `AuditLogs`, y cambio masivo de estado en 4 unidades verificando 4 filas en `UnitStatusHistory`).
