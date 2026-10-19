# COLA DE EJECUCIÓN SECUENCIAL PARA AGENTE DE IA (`TASK_BACKLOG.md`)
## Proyecto Final Integrador: `MachineryRentalDB` + `MachineryRentalSystem`

> [!IMPORTANT]
> **INSTRUCCIONES DE OPERACIÓN PARA EL AGENTE DE IA:**
> 1. Lee siempre [`PLAN_MAESTRO_PROYECTO.md`](./PLAN_MAESTRO_PROYECTO.md) antes de iniciar un bloque.
> 2. Ejecuta las tareas **en estricto orden secuencial** de arriba hacia abajo para respetar el grafo de dependencias (DAG) entre SQL Server y C# Windows Forms.
> 3. **Prohibido dejar código incompleto**: Nunca uses `// TODO`, `/* ... */` ni omitas columnas, validaciones o parámetros.
> 4. **Doble compatibilidad de orden en SQL Server**: Aunque en el Sprint 2 codifiques los objetos según su dependencia (`09` $\rightarrow$ `06` $\rightarrow$ `05` $\rightarrow$ `08` $\rightarrow$ `10` $\rightarrow$ `07` $\rightarrow$ `11` $\rightarrow$ `12`), incluye las pre-declaraciones idempotentes especificadas en la Sección 0.4 del Plan Maestro para que el evaluador también pueda correr los archivos en orden numérico estricto (`01` $\rightarrow$ `02` $\rightarrow$ `...` $\rightarrow$ `12`) sin errores.
> 5. Al terminar cada tarea, ejecuta su **Criterio de Verificación** y cambia `- [ ]` por `- [x]` en este archivo.

---

## SPRINT 0: ESTRUCTURA BASE DEL REPOSITORIO
- [x] **TAREA 0.1**: Generar `PLAN_MAESTRO_PROYECTO.md` optimizado para Agente de IA.
- [x] **TAREA 0.2**: Generar `TASK_BACKLOG.md` con cola de tareas determinista para Agente de IA.
- [x] **TAREA 0.3**: Crear las carpetas `01_Documentacion`, `02_SQL`, `03_WindowsForms/SolucionVisualStudio`, `04_Evidencias/capturas` y `04_Evidencias/video_demo_opcional`.
  - **Verificación**: `Test-Path` verdadero para las 5 rutas.

---

## SPRINT 1: SCRIPTS DE ESQUEMA, EVOLUCIÓN Y SEMILLA SQL (`02_SQL/01` a `04`)
*(Asignación Académica: Integrante 1 [Esquema] + Integrantes 2 y 3 [Datos Demo])*

- [x] **TAREA 1.1 — Crear `02_SQL/01_CrearBase.sql`**:
  - **Objetivo**: Script idempotente que desconecte sesiones activas (`ALTER DATABASE [MachineryRentalDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE`) si `MachineryRentalDB` existe, la elimine y recree limpia, configure opciones recomendadas y deje activa `USE MachineryRentalDB;`.
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/01_CrearBase.sql` con código de salida `0` y verificar existencia de `MachineryRentalDB` en `sys.databases`.

- [x] **TAREA 1.2 — Crear `02_SQL/02_CrearTablas.sql`**:
  - **Objetivo**: Crear en orden topológico las **26 tablas** en los 7 grupos (`MachineryCategories`, `Brands`, `UnitStatuses`, `PaymentMethods`, `MaintenanceTypes`, `DamageSeverityLevels`, `Branches`, `Customers`, `Employees`, `Suppliers`, `MachineryModels`, `MachineryUnits`, `RentalContractHeaders`, `ReturnInspectionHeaders`, `MaintenanceOrderHeaders`, `PurchaseOrderHeaders`, `RentalContractDetails`, `ReturnInspectionDetails`, `MaintenanceOrderDetails`, `PurchaseOrderDetails`, `KitMachineryItems`, `ModelCompatibleAttachments`, `UserRoles`, `AuditLogs`, `UnitStatusHistory`, `SystemConfigurations`).
  - **Reglas para el Agente**: Declarar explícitamente todos los nombres de constraints definidos en la Sección 3.1 del Plan Maestro: `26 PK_`, `47 FK_` iniciales, `34 CK_` iniciales, `25 UQ_` iniciales y `48 DF_` iniciales. Usar `DECIMAL(18,2)` para importes y unidades métricas (`kg`, `m`, `L`, `km`, `h`).
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/02_CrearTablas.sql` y comprobar `(SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0) = 26` y `(SELECT COUNT(*) FROM sys.foreign_keys) = 47`.

- [x] **TAREA 1.3 — Crear `02_SQL/03_Alter_Constraints.sql`**:
  - **Objetivo**: Implementar los **8 cambios evolutivos** con `ALTER TABLE` definidos en la Sección 3.2 del Plan Maestro (`MaxDiggingDepthMeters`, `HasInsurancePolicyVerified`, ampliación de `DeliveryAddress` a `350`, `CK_MachineryModels_MaxDiggingDepth_NonNegative`, `ApprovedBySupervisorId` + `FK_RentalContractHeaders_ApprovedByEmployees` [FK #48], `UQ_KitMachineryItems_Kit_Component` [UQ #26], reemplazo de `CK_Suppliers_RatingScore_Range` a `1.00 AND 5.00`, y `DF_MaintenanceOrderHeaders_OpenedDate`).
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/03_Alter_Constraints.sql` sin errores y verificar `(SELECT COUNT(*) FROM sys.foreign_keys) = 48`.

- [x] **TAREA 1.4 — Crear `02_SQL/04_DatosDemo.sql`**:
  - **Objetivo**: Poblar las 26 tablas usando sentencias `INSERT INTO ... VALUES (...), (...);` multi-fila con datos realistas en español y sistema métrico decimal, respetando los códigos exactos de la Sección 3.4 del Plan Maestro:
    - 10 registros en cada uno de los 6 catálogos (`60` filas), incluyendo los 10 `StatusCode` obligatorios en `UnitStatuses`.
    - 5 sucursales en `Branches`, 12 empleados en `Employees`, 12 proveedores en `Suppliers`.
    - 25 clientes en `Customers` (incluyendo clientes sin contratos e inactivos para pruebas `LEFT JOIN` y `EXCEPT`, poblando `HasInsurancePolicyVerified`).
    - 20 modelos en `MachineryModels` (pesos en `kg`, dimensiones en `m`, tanque en `L`, `MaxDiggingDepthMeters`) y 35 unidades en `MachineryUnits` (serie, horómetro en `h`, odómetro en `km`).
    - 10 filas en `KitMachineryItems`, 15 en `ModelCompatibleAttachments`, 12 en `UserRoles`, y los 10 parámetros exactos en `SystemConfigurations` (`TAX_RATE_PCT`, `DEFAULT_INCLUDED_HOURS_PER_DAY`, `DIESEL_REFILL_PRICE_PER_LITER`, etc.).
    - 42 encabezados distribuidos entre `RentalContractHeaders` (20, incluyendo `ApprovedBySupervisorId`), `ReturnInspectionHeaders` (8), `MaintenanceOrderHeaders` (8) y `PurchaseOrderHeaders` (6) en fechas de distintos meses.
    - 110+ filas distribuidas entre `RentalContractDetails`, `ReturnInspectionDetails`, `MaintenanceOrderDetails` y `PurchaseOrderDetails`, más historial inicial en `UnitStatusHistory` y `AuditLogs`.
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/04_DatosDemo.sql` con 0 violaciones de `CK_`, `UQ_` o `FK_`, verificando conteos mínimos por tabla.

---

## SPRINT 2: PROGRAMACIÓN SQL, VISTAS, CONSULTAS Y SEGURIDAD (`02_SQL/05` a `12`)
*(Asignación Académica: Integrante 1 [Vistas/Seguridad] + Integrante 2 [Consultas] + Integrante 3 [Functions/SPs/Triggers/Tx/Pruebas])*

- [x] **TAREA 2.1 — Crear `02_SQL/09_Functions.sql`**:
  - **Objetivo**: Programar con `CREATE OR ALTER FUNCTION` las 4 funciones (`ufn_CalculateContractTotalSurcharges`, `ufn_CalculateCustomerAvailableCredit`, `ufn_GetAvailableMachineryByDateRange`, `ufn_GetCustomerTierClassification`). Incluir al final un bloque condicional `IF DATABASE_PRINCIPAL_ID('Role_Operator') IS NOT NULL` que otorgue `GRANT SELECT` / `GRANT EXECUTE` sobre las funciones a los roles correspondientes.
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/09_Functions.sql` y comprobar que las 4 funciones existen en `sys.objects`.

- [x] **TAREA 2.2 — Crear `02_SQL/06_Vistas.sql`**:
  - **Objetivo**: Incluir al inicio la pre-declaración idempotente (`CREATE OR ALTER FUNCTION`) de las funciones requeridas para garantizar que correr `01` a `06` en orden numérico nunca falle, y programar con `CREATE OR ALTER VIEW` las 8 vistas (`vw_AvailableMachineryUnits`, `vw_CustomerCreditAndBalanceStatus`, `vw_UnitsPendingPreventiveMaintenance`, `vw_RentalContractsFullSummary`, `vw_ReturnInspectionsWithDamages`, `vw_MonthlyRevenueAndUtilizationByBranch`, `vw_TopMachineryModelsProfitability`, `vw_EmployeeOperationalPerformance`).
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/06_Vistas.sql` y ejecutar `SELECT TOP 1 *` sobre cada una de las 8 vistas sin errores.

- [x] **TAREA 2.3 — Crear `02_SQL/05_Consultas.sql`**:
  - **Objetivo**: Programar las 15+ consultas analíticas numeradas y comentadas que demuestren: 5 `WHERE` compuestos, 3 `LIKE`, 3 rangos de fecha, 4 `GROUP BY`, 2 `HAVING`, 4 funciones de fecha/texto/conversión, 5 `INNER JOIN`, 3 `LEFT JOIN`, 2 `JOIN` de 5+ tablas, 2 subconsultas normales, 2 subconsultas correlacionadas y 4 operadores `SET` (`UNION`, `UNION ALL`, `INTERSECT`, `EXCEPT`).
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/05_Consultas.sql` verificando código de salida `0`.

- [x] **TAREA 2.4 — Crear `02_SQL/08_StoredProcedures.sql`**:
  - **Objetivo**: Programar con `CREATE OR ALTER PROCEDURE` los 10 Stored Procedures (`usp_MachineryModelUpsert`, `usp_CustomerUpsert`, `usp_MachineryUnitsSearch`, `usp_RentalContractCreate`, `usp_RentalContractAddUnitDetail`, `usp_ReturnInspectionProcess`, `usp_RentalContractCancel`, `usp_MachineryRateOrDecommissionAdjust`, `usp_ReportRevenueByPeriodAndBranch`, `usp_ReportMaintenanceAlertsAndBacklog`) utilizando los `StatusCode` y `ConfigKey` de la Sección 3.4. Al final del script, incluir un bloque condicional `IF DATABASE_PRINCIPAL_ID('Role_Operator') IS NOT NULL` que reaplique los `GRANT/DENY EXECUTE` por si `07_Seguridad.sql` se ejecutó antes.
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/08_StoredProcedures.sql` y comprobar `(SELECT COUNT(*) FROM sys.procedures WHERE is_ms_shipped = 0) = 10`.

- [x] **TAREA 2.5 — Crear `02_SQL/10_Triggers.sql`**:
  - **Objetivo**: Programar con `CREATE OR ALTER TRIGGER` los 4 Triggers multi-fila basados en conjuntos (`trg_MachineryModels_AuditRateChanges`, `trg_Customers_AuditCreditAndStatusChanges`, `trg_MachineryUnits_RecordStatusHistory`, `trg_RentalContractDetails_ValidateUnitEligibility`), asegurando que `trg_RentalContractDetails_ValidateUnitEligibility` sólo valide elegibilidad cuando `i.IsReturned = 0` y no bloquee las actualizaciones de cierre (`IsReturned = 1`) en `usp_ReturnInspectionProcess`.
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/10_Triggers.sql` y comprobar `(SELECT COUNT(*) FROM sys.triggers WHERE is_ms_shipped = 0) = 4`.

- [x] **TAREA 2.6 — Crear `02_SQL/07_Seguridad.sql`**:
  - **Objetivo**: Crear de forma idempotente los 4 roles (`Role_Admin`, `Role_Supervisor`, `Role_Operator`, `Role_ReadOnly`), los 4 usuarios de prueba `WITHOUT LOGIN` (`usr_admin_machinery`, `usr_supervisor_branch`, `usr_operator_desk`, `usr_auditor_readonly`), incluir guardas `IF OBJECT_ID('dbo.usp_...', 'P') IS NULL EXEC('CREATE PROCEDURE ...')` para soportar ejecución en orden numérico `01 -> 07`, aplicar la matriz `GRANT`, `DENY` y `REVOKE` sobre tablas/vistas/columnas/SPs y demostrar su funcionamiento con `EXECUTE AS USER` y `REVERT`.
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/07_Seguridad.sql` verificando que las pruebas `EXECUTE AS USER` pasen y terminen con `REVERT`.

- [x] **TAREA 2.7 — Crear `02_SQL/11_Transacciones.sql`**:
  - **Objetivo**: Script demostrativo autónomo de los 4 procesos transaccionales con bloques `TRY/CATCH`, `BEGIN TRANSACTION`, `COMMIT`, `ROLLBACK`, `THROW` y `SCOPE_IDENTITY()`, incluyendo tanto la ejecución exitosa como la provocación controlada de fallo y `ROLLBACK`.
  - **Verificación**: Ejecutar `sqlcmd -S <InstanciaSQL> -E -b -i 02_SQL/11_Transacciones.sql` sin errores no controlados.

- [x] **TAREA 2.8 — Crear `02_SQL/12_Pruebas.sql` y Validar Orden Numérico `01` a `12`**:
  - **Objetivo**: Script automatizado que ejecuta los **24 Casos de Prueba (`CP-01` a `CP-24`)**, capturando errores esperados en bloques `TRY/CATCH` y generando al final una tabla resumen (`TestCaseId`, `Category`, `ExpectedOutcome`, `ActualOutcome`, `TestStatus = 'PASSED'`).
  - **Verificación Integral SQL**: Ejecutar en secuencia estricta `01_CrearBase.sql` $\rightarrow$ `02_CrearTablas.sql` $\rightarrow$ `03_Alter_Constraints.sql` $\rightarrow$ `04_DatosDemo.sql` $\rightarrow$ `05_Consultas.sql` $\rightarrow$ `06_Vistas.sql` $\rightarrow$ `07_Seguridad.sql` $\rightarrow$ `08_StoredProcedures.sql` $\rightarrow$ `09_Functions.sql` $\rightarrow$ `10_Triggers.sql` $\rightarrow$ `11_Transacciones.sql` $\rightarrow$ `12_Pruebas.sql` y verificar `24` filas con `TestStatus = 'PASSED'`.

---

## SPRINT 3: ARQUITECTURA BASE Y CAPA DE DATOS WINDOWS FORMS (`03_WindowsForms/`)
*(Asignación Académica: Integrante 1 [Conexión/Seguridad] + Integrante 3 [Repositorios/Servicios])*

- [x] **TAREA 3.1 — Crear Solución y Proyecto C# (`MachineryRentalSystem.sln` y `MachineryRentalSystem.csproj`)**:
  - **Objetivo**: Configurar proyecto Windows Forms (`net8.0-windows` o `.NET Framework 4.8` compatible con el SDK instalado) con paquete `Microsoft.Data.SqlClient` (o `System.Data.SqlClient`), `App.config` con cadena de conexión centralizada a `MachineryRentalDB` y `Program.cs`.
  - **Verificación**: Ejecutar `dotnet build` sobre `MachineryRentalSystem.sln` con `0` errores.

- [x] **TAREA 3.2 — Crear Modelos y Utilidades (`Models/DomainModels.cs` y `Utils/Helpers/*.cs`)**:
  - **Objetivo**: Codificar los modelos de dominio en `PascalCase`, `MetricUnitFormatter.cs` (`kg`, `m`, `L`, `km`, `h`, `$`), `ValidationHelper.cs`, `GridViewStyler.cs` y `ErrorHandler.cs`.
  - **Verificación**: Ejecutar `dotnet build` con `0` errores.

- [x] **TAREA 3.3A — Crear Infraestructura ADO.NET, Sesión, Permisos y Repositorios Base**:
  - **Objetivo**: Implementar `Data/DatabaseConnectionFactory.cs`, `Services/SessionContext.cs`, `Services/PermissionGuardService.cs`, `Data/Repositories/AuthRepository.cs` y `Data/Repositories/CatalogRepository.cs` siguiendo las firmas estándar de la Sección 4.1.1 del Plan Maestro (`DataTable` parametrizado con bloques `using`).
  - **Verificación**: Ejecutar `dotnet build` con `0` errores.

- [x] **TAREA 3.3B — Crear Repositorios de Entidades Maestras**:
  - **Objetivo**: Implementar `Data/Repositories/CustomerRepository.cs` (consumiendo `usp_CustomerUpsert`, `vw_CustomerCreditAndBalanceStatus` y `ufn_CalculateCustomerAvailableCredit`), `SupplierRepository.cs`, `EmployeeRepository.cs` y `MachineryRepository.cs` (consumiendo `usp_MachineryModelUpsert`, `usp_MachineryUnitsSearch`, `vw_AvailableMachineryUnits`, `KitMachineryItems` y `ModelCompatibleAttachments`).
  - **Verificación**: Ejecutar `dotnet build` con `0` errores.

- [x] **TAREA 3.3C — Crear Servicios Transaccionales y Repositorios Operativos, de Reportes y Auditoría**:
  - **Objetivo**: Implementar `Services/RentalBillingCalculatorService.cs`, `Services/RentalTransactionService.cs`, `Services/ReturnInspectionService.cs`, `Data/Repositories/RentalContractRepository.cs`, `ReturnInspectionRepository.cs`, `MaintenanceRepository.cs`, `PurchaseOrderRepository.cs`, `ReportRepository.cs` y `AdminAuditRepository.cs`.
  - **Verificación**: Ejecutar `dotnet build` con `0` errores.

---

## SPRINT 4: CONSTRUCCIÓN PROGRAMÁTICA DE LOS 19 FORMULARIOS WINDOWS FORMS (`Forms/`)
*(Asignación Académica: Integrante 2 [Líder UI/UX y Reportes] con apoyo de Integrantes 1 y 3)*

- [x] **TAREA 4.1 — Autenticación y Menú Principal (2 Formularios)**:
  - **Objetivo**: Codificar `Forms/Auth/FrmLogin.cs` y `Forms/Auth/FrmMainDashboard.cs` (con adaptación de menús según `Role_Admin`, `Role_Supervisor`, `Role_Operator`, `Role_ReadOnly`, tarjetas KPI y grilla de alertas de horómetro conectada a `vw_UnitsPendingPreventiveMaintenance`).
  - **Verificación**: Ejecutar `dotnet build` con `0` errores.

- [x] **TAREA 4.2 — Módulos de Catálogos (3 Formularios)**:
  - **Objetivo**: Codificar `Forms/Catalogs/FrmMachineryCategories.cs`, `Forms/Catalogs/FrmBrands.cs` y `Forms/Catalogs/FrmMaintenanceTypesAndSeverities.cs`.
  - **Verificación**: Ejecutar `dotnet build` con `0` errores.

- [x] **TAREA 4.3 — Módulos de Entidades Maestras y Relaciones N:M (5 Formularios)**:
  - **Objetivo**: Codificar `Forms/MasterEntities/FrmCustomers.cs`, `FrmSuppliers.cs`, `FrmEmployees.cs`, `FrmMachineryModels.cs` (con pestañas para `KitMachineryItems` y `ModelCompatibleAttachments`) y `FrmMachineryUnits.cs`.
  - **Verificación**: Ejecutar `dotnet build` con `0` errores.

- [x] **TAREA 4.4 — Módulos Operativos Maestro-Detalle y Transaccionales (5 Formularios)**:
  - **Objetivo**: Codificar `Forms/Operations/FrmRentalContractProcess.cs`, `FrmReturnInspectionProcess.cs`, `FrmMaintenanceOrders.cs`, `FrmPurchaseOrders.cs` y `FrmContractCancellationAndAdjustments.cs`.
  - **Verificación**: Ejecutar `dotnet build` con `0` errores.

- [x] **TAREA 4.5 — Módulos de Historial, 5 Reportes Ejecutivos, Auditoría y Configuración (4 Formularios)**:
  - **Objetivo**: Codificar `Forms/QueriesAndReports/FrmOperationalHistorySearch.cs`, `FrmReportsCenter.cs` (con los 5 reportes obligatorios y exportación a CSV), `Forms/Administration/FrmAuditLogViewer.cs` y `FrmSecurityAndSystemConfig.cs`, y enlazar todos los 19 formularios desde `FrmMainDashboard.cs` y `Program.cs`.
  - **Verificación**: Ejecutar `dotnet build` sobre `MachineryRentalSystem.sln` verificando **0 errores y 0 advertencias críticas**.

---

## SPRINT 5: DOCUMENTACIÓN TÉCNICA, DICCIONARIO, MANUAL, GUION Y EXPORTACIÓN FINAL (`01_Documentacion/`)
*(Asignación Académica: Integrante 1 [DER/Matriz] + Integrante 2 [Manual] + Integrante 3 [Doc Técnico/Casos Prueba])*

- [x] **TAREA 5.1 — Crear `01_Documentacion/DER.md` y `01_Documentacion/DiccionarioDatos.md`**:
  - **Objetivo**: Diagrama Entidad-Relación completo de las 26 tablas y 48 FKs en sintaxis Mermaid y diccionario exhaustivo columna por columna (tipo, tamaño, `NULL`, default, constraint, descripción y ejemplo métrico).
  - **Verificación**: Comprobar que las 26 tablas estén documentadas en ambos archivos.

- [x] **TAREA 5.2 — Crear `01_Documentacion/MatrizPermisos.md` y `01_Documentacion/CasosPrueba.md`**:
  - **Objetivo**: Matriz completa de los 4 roles (`GRANT`, `DENY`, `REVOKE`) y documentación detallada de los 24 casos de prueba (`CP-01` a `CP-24`).
  - **Verificación**: Comprobar los 4 roles y los 24 casos de prueba documentados.

- [x] **TAREA 5.3 — Crear `01_Documentacion/DocumentoTecnico.md`, `01_Documentacion/ManualUsuario.md` y `README.txt`**:
  - **Objetivo**: Documento técnico con las 16 secciones de la Sección 20.1, manual de usuario paso a paso en español, guion resuelto para los 16 puntos de la demostración final (Sección 24) y archivo `README.txt` en la raíz con instrucciones de instalación y ejecución.
  - **Verificación**: Verificar existencia y completitud de los 3 archivos.

- [x] **TAREA 5.4 — Exportar Entregables Binarios Oficiales (`.pdf`, `.xlsx` y `DER.png`) en `01_Documentacion/`**:
  - **Objetivo**: Generar automáticamente a partir de las fuentes Markdown/SQL los archivos exigidos por la Sección 20:
    - `01_Documentacion/DocumentoTecnico.pdf`
    - `01_Documentacion/ManualUsuario.pdf`
    - `01_Documentacion/DER.png`
    - `01_Documentacion/DiccionarioDatos.xlsx`
    - `01_Documentacion/MatrizPermisos.pdf`
    - `01_Documentacion/CasosPrueba.pdf`
  - **Verificación**: `Test-Path` verdadero y tamaño `> 0 bytes` para los 6 archivos binarios en `01_Documentacion/`.
