# MATRIZ DE SEGURIDAD Y CONTROL DE ACCESO BASADO EN ROLES (RBAC)
## Sistema de Gestión y Renta de Maquinaria Pesada y Ligera (`MachineryRentalDB`)

---

### Control de Versiones del Documento
- **Proyecto**: Sistema de Renta de Maquinaria Pesada y Ligera
- **Base de Datos**: `MachineryRentalDB` (Microsoft SQL Server 2022)
- **Documento**: Matriz de Permisos, Arquitectura de Seguridad RBAC y Mapeo de Interfaz WinForms
- **Ruta de Archivo**: `01_Documentacion/MatrizPermisos.md`
- **Script SQL Vinculado**: `02_SQL/07_Seguridad.sql`
- **Fecha de Emisión**: Octubre 2026
- **Responsable Académico**: Subagente 1A (DBA & Security Architect) — Integrante 1

---

## 1. INTRODUCCIÓN Y POLÍTICA DE SEGURIDAD

El presente documento define formalmente la arquitectura de seguridad, la segregación de funciones y la Matriz de Control de Acceso Basado en Roles (**RBAC** — *Role-Based Access Control*) implementada en la base de datos `MachineryRentalDB`.

La infraestructura de seguridad ha sido diseñada bajo tres principios rectores de ciberseguridad industrial y gobernanza de datos:

1. **Principio de Privilegio Mínimo (*Principle of Least Privilege - PoLP*)**: Todo usuario, proceso o servicio del sistema opera únicamente con el conjunto más restrictivo de privilegios indispensables para el desempeño de sus funciones operativas o de supervisión.
2. **Defensa en Profundidad (*Defense-in-Depth*)**: La seguridad no descansa únicamente en la capa visual de la aplicación cliente (Windows Forms); se encuentra sellada y validada de forma nativa e infranqueable en el motor relacional de SQL Server mediante restricciones declarativas, permisos granulares a nivel de tabla, vista, columna y procedimiento almacenado, así como triggers de auditoría inmutables.
3. **Inmutabilidad y Trazabilidad Forense**: Ningún rol, sin excepción —incluyendo a la cuenta de Administrador de Negocio (`Role_Admin`)—, tiene concedido el privilegio de eliminar (`DELETE`) o alterar (`UPDATE`) los registros generados en la bitácora de auditoría transaccional (`dbo.AuditLogs`).

---

## 2. ARQUITECTURA DE ROLES Y USUARIOS PORTABLES DE PRUEBA

Para asegurar portabilidad absoluta entre entornos de desarrollo, integración continua y evaluación académica (cumpliendo con la **Regla 0.4** del proyecto), la seguridad se modela mediante **Roles de Base de Datos** asociados a **Usuarios de Base de Datos sin Login** (`WITHOUT LOGIN`). Esto permite ejecutar pruebas de penetración y verificación de permisos mediante `EXECUTE AS USER = '...'` y `REVERT` sin requerir credenciales maestras del sistema operativo o logins a nivel de instancia.

### 2.1 Definición de los 4 Roles de Base de Datos

| Rol de Base de Datos | Nombre Técnico | Descripción Funcional y Responsabilidades | Nivel de Riesgo Operativo |
| :--- | :--- | :--- | :---: |
| **Administrador Total de Negocio** | `Role_Admin` | Acceso integral de gestión, configuración del sistema, mantenimiento de catálogos base, gestión de personal, autorización de cancelaciones y ajustes tarifarios. Sujeto a la inmutabilidad de auditoría. | Alto |
| **Supervisor de Operaciones y Sucursal** | `Role_Supervisor` | Monitoreo operacional de patios y talleres, consulta de indicadores de rendimiento, autorización de contratos y cancelaciones, despacho y recepción, ajustes autorizados de tarifas. Prohibida la eliminación física de registros maestros. | Medio-Alto |
| **Operador de Mostrador y Ventanilla** | `Role_Operator` | Captura de contratos de renta, registro y actualización de cartera de clientes, ejecución de inspecciones de retorno, consulta de disponibilidad de flota. Restringido a procedimientos operativos y denegado en eliminación de datos y salarios. | Medio |
| **Auditor Externo / Sólo Lectura** | `Role_ReadOnly` | Inspección contable, fiscal y operativa. Acceso irrestricto de consulta (`SELECT`) sobre vistas analíticas, catálogos y reportes ejecutivos. Prohibida toda modificación de datos y restringido a nivel columna en datos confidenciales de nómina. | Mínimo |

### 2.2 Usuarios Portables de Prueba (`WITHOUT LOGIN`)

Los siguientes 4 usuarios han sido instanciados en `02_SQL/07_Seguridad.sql` para validación directa mediante cambio de contexto:

| Usuario Portable | Rol Asignado | Tipo de Cuenta | Propósito de Prueba y Validación |
| :--- | :--- | :--- | :--- |
| `usr_admin_machinery` | `Role_Admin` | `DATABASE USER WITHOUT LOGIN` | Validación de administración global, ajustes del sistema y verificación de inmutabilidad en bitácoras. |
| `usr_supervisor_branch` | `Role_Supervisor` | `DATABASE USER WITHOUT LOGIN` | Validación de supervisión de flota, órdenes de taller y bloqueo de sentencias `DELETE`. |
| `usr_operator_desk` | `Role_Operator` | `DATABASE USER WITHOUT LOGIN` | Validación de captura en ventanilla, ejecución de SPs transaccionales y bloqueo de acciones administrativas. |
| `usr_auditor_readonly` | `Role_ReadOnly` | `DATABASE USER WITHOUT LOGIN` | Validación de reportes, vistas analíticas y bloqueo de acceso a columnas de sueldos (`MonthlySalary`). |

---

## 3. MECANISMOS ESPECIALES DE SEGURIDAD EN SQL SERVER

### 3.1 Bitácora Inmutable (`dbo.AuditLogs`)
Para garantizar la integridad forense en litigios y auditorías de maquinaria pesada, se aplica una denegación explícita sobre todos los roles del sistema:

```sql
DENY UPDATE, DELETE ON dbo.AuditLogs TO Role_Admin, Role_Supervisor, Role_Operator, Role_ReadOnly;
```
> [!IMPORTANT]
> En Microsoft SQL Server, un permiso de denegación (`DENY`) tiene precedencia absoluta sobre cualquier concesión (`GRANT`) previa o heredada por pertenencia a grupos o roles. Esto asegura que la bitácora sea un registro estrictamente de inserción y lectura histórica (*Append-Only Log*).

### 3.2 Seguridad a Nivel de Columna (*Column-Level Security*)
Para proteger la privacidad laboral y cumplir con normativas de protección de datos personales, los campos que contienen la clave criptográfica y la remuneración salarial de los trabajadores son denegados a nivel granular para los roles de ventanilla y auditoría:

```sql
DENY SELECT ON dbo.Employees (PasswordHash, MonthlySalary) TO Role_Operator, Role_ReadOnly;
```

Si un usuario perteneciente a `Role_Operator` o `Role_ReadOnly` ejecuta `SELECT * FROM dbo.Employees;` o intenta proyectar `MonthlySalary`, el motor aborta la consulta inmediatamente devolviendo el error de seguridad `229` (*The SELECT permission was denied on the column 'MonthlySalary' of the object 'Employees'*).

### 3.3 Demostración Explícita de `REVOKE`
En estricto apego a las normas pedagógicas y los requerimientos de la Sección 7 del Plan Maestro, se incluye la demostración de revocación explícita de privilegios:

```sql
GRANT INSERT ON dbo.AuditLogs TO Role_Operator;
REVOKE INSERT ON dbo.AuditLogs FROM Role_Operator;
```

### 3.4 Idempotencia y Regla 0.4 (Stubs de Procedimientos)
Para evitar que `07_Seguridad.sql` falle si es ejecutado antes de la compilación de `08_StoredProcedures.sql`, el script pre-declara stubs vacíos con `IF OBJECT_ID(...) IS NULL EXEC('CREATE PROCEDURE ... AS BEGIN RETURN 0; END');`. Al ejecutarse posteriormente `08_StoredProcedures.sql`, la instrucción `CREATE OR ALTER PROCEDURE` reemplaza la lógica manteniendo intactos todos los permisos otorgados en la matriz.

---

## 4. MATRIZ EXHAUSTIVA DE PERMISOS CRUD SOBRE LAS 26 TABLAS

La siguiente matriz documenta el acceso de cada rol sobre la totalidad de las 26 tablas del sistema, categorizadas en sus 7 grupos funcionales.

**Convención de Símbolos**:
- **G** = Concedido (`GRANT`)
- **D** = Denegado Explícitamente (`DENY`)
- **—** = No Concedido / Sin Permiso Implícito

| # | Tabla de Base de Datos | Grupo Funcional | Operación | `Role_Admin` | `Role_Supervisor` | `Role_Operator` | `Role_ReadOnly` | Justificación Operativa |
| :-: | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **1** | `dbo.MachineryCategories` | Catálogos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Operadores consultan categorías para rentar; supervisor edita pero no borra para preservar integridad referencial. |
| **2** | `dbo.Brands` | Catálogos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Marcas de fabricantes. Modificación reservada a supervisores y administradores. |
| **3** | `dbo.UnitStatuses` | Catálogos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Catálogo de estados operativos de maquinaria (`AVAILABLE`, `RENTED`, etc.). |
| **4** | `dbo.PaymentMethods` | Catálogos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Métodos de pago y plazos de crédito aplicables a clientes y compras. |
| **5** | `dbo.MaintenanceTypes` | Catálogos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | —<br>—<br>—<br>— | G<br>—<br>—<br>— | Tipos de mantenimiento e intervalos estándar de horómetro. |
| **6** | `dbo.DamageSeverityLevels` | Catálogos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | —<br>—<br>—<br>— | G<br>—<br>—<br>— | Niveles de daño, recargos porcentuales y multas fijas de devolución. |
| **7** | `dbo.Branches` | Entidades Maestras | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>— | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Sucursales y patios de maquinaria. Supervisor gestiona capacidad y patios. |
| **8** | `dbo.Employees` | Entidades Maestras | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | G (Parcial)<br>—<br>—<br>— | G (Parcial)<br>—<br>—<br>— | Nómina y usuarios. `PasswordHash` y `MonthlySalary` están denegados a Operador y Auditor. |
| **9** | `dbo.Customers` | Entidades Maestras | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | G<br>G<br>G<br>**D** | G<br>—<br>—<br>— | Cartera de clientes. Operador puede dar de alta y actualizar datos de contacto, pero nunca borrar. |
| **10** | `dbo.Suppliers` | Entidades Maestras | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | —<br>—<br>—<br>— | G<br>—<br>—<br>— | Talleres externos y proveedores de partes y combustible. |
| **11** | `dbo.MachineryModels` | Entidades Maestras | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Modelos y especificaciones técnicas (`kg`, `m`, `L`). Operador consulta para cotizar. |
| **12** | `dbo.MachineryUnits` | Entidades Maestras | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Activos individuales físicos por serie, horómetro y odómetro. |
| **13** | `dbo.RentalContractHeaders` | Procesos Operativos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Encabezados de contrato. El operador interactúa exclusivamente a través del SP transaccional `usp_RentalContractCreate`. |
| **14** | `dbo.ReturnInspectionHeaders` | Procesos Operativos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | —<br>—<br>—<br>— | G<br>—<br>—<br>— | Encabezados de inspección. Operaciones gestionadas por `usp_ReturnInspectionProcess`. |
| **15** | `dbo.MaintenanceOrderHeaders` | Procesos Operativos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | —<br>—<br>—<br>— | G<br>—<br>—<br>— | Órdenes de taller mecánico gestionadas por Supervisores y Administradores. |
| **16** | `dbo.PurchaseOrderHeaders` | Procesos Operativos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>— | —<br>—<br>—<br>— | G<br>—<br>—<br>— | Órdenes de compra a proveedores de maquinaria y repuestos. |
| **17** | `dbo.RentalContractDetails` | Detalles de Procesos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Unidades en renta asociadas al contrato. Modificaciones vía SPs transaccionales. |
| **18** | `dbo.ReturnInspectionDetails` | Detalles de Procesos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | —<br>—<br>—<br>— | G<br>—<br>—<br>— | Desglose métrico de horómetro, diésel faltante y daños por unidad devuelta. |
| **19** | `dbo.MaintenanceOrderDetails` | Detalles de Procesos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>**D** | —<br>—<br>—<br>— | G<br>—<br>—<br>— | Detalle de mano de obra y refacciones utilizadas en mantenimiento. |
| **20** | `dbo.PurchaseOrderDetails` | Detalles de Procesos | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>— | —<br>—<br>—<br>— | G<br>—<br>—<br>— | Partidas y modelos adquiridos mediante órdenes de compra. |
| **21** | `dbo.KitMachineryItems` | Relaciones N:M | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>— | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Paquetes de maquinaria por obra. Operador consulta compatibilidad. |
| **22** | `dbo.ModelCompatibleAttachments` | Relaciones N:M | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>— | G<br>—<br>—<br>— | G<br>—<br>—<br>— | Aditamentos hidráulicos y mecánicos compatibles entre modelos. |
| **23** | `dbo.UserRoles` | Relaciones N:M | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | —<br>—<br>—<br>— | —<br>—<br>—<br>— | —<br>—<br>—<br>— | Mapeo de credenciales y roles WinForms. Exclusivo de `Role_Admin`. |
| **24** | `dbo.AuditLogs` | Auditoría | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>**D**<br>**D** | G<br>G<br>**D**<br>**D** | **D**<br>—<br>**D**<br>**D** | G<br>—<br>**D**<br>**D** | Bitácora inmutable. DENY UPDATE/DELETE para todos; SELECT bloqueado para Operador. |
| **25** | `dbo.UnitStatusHistory` | Auditoría | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>— | —<br>—<br>—<br>— | G<br>—<br>—<br>— | Historial cronológico de cambios de estado de unidades. Alimentado por trigger. |
| **26** | `dbo.SystemConfigurations` | Configuración | SELECT<br>INSERT<br>UPDATE<br>DELETE | G<br>G<br>G<br>G | G<br>G<br>G<br>— | —<br>—<br>—<br>— | —<br>—<br>—<br>— | Parámetros globales del sistema (IVA, precio diésel, recargos). Restringido. |

---

## 5. MATRIZ DE PERMISOS SOBRE VISTAS (`06_Vistas.sql`)

Las 8 vistas del sistema consolidan información operativa, relacional y analítica. Su asignación garantiza visibilidad adaptada al nivel de gestión:

| # | Vista SQL | Tipo de Vista | `Role_Admin` | `Role_Supervisor` | `Role_Operator` | `Role_ReadOnly` | Propósito Funcional |
| :-: | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **1** | `dbo.vw_AvailableMachineryUnits` | Operativa | **GRANT** | **GRANT** | **GRANT** | **GRANT** | Consulta de unidades listas para renta en patios con sus tarifas y métricas. |
| **2** | `dbo.vw_CustomerCreditAndBalanceStatus` | Operativa | **GRANT** | **GRANT** | **GRANT** | **GRANT** | Evaluación de crédito disponible, saldo comprometido y clasificación de cliente. |
| **3** | `dbo.vw_UnitsPendingPreventiveMaintenance` | Operativa | **GRANT** | **GRANT** | — | **GRANT** | Monitoreo de maquinaria al $\ge 80\%$ de su intervalo de servicio o vencida. |
| **4** | `dbo.vw_RentalContractsFullSummary` | Relacional | **GRANT** | **GRANT** | — | **GRANT** | Resumen financiero integral de contratos, depósitos, fletes y recargos. |
| **5** | `dbo.vw_ReturnInspectionsWithDamages` | Relacional | **GRANT** | **GRANT** | — | **GRANT** | Trazabilidad de devoluciones con daños detectados, severidad y costos de reparación. |
| **6** | `dbo.vw_MonthlyRevenueAndUtilizationByBranch` | Analítica | **GRANT** | **GRANT** | — | **GRANT** | Indicadores de facturación mensual, utilización de activos e IVA por sucursal. |
| **7** | `dbo.vw_TopMachineryModelsProfitability` | Analítica | **GRANT** | **GRANT** | — | **GRANT** | Ranking de modelos más rentables (Ingreso Bruto de Renta vs Gasto de Taller). |
| **8** | `dbo.vw_EmployeeOperationalPerformance` | Analítica | **GRANT** | **GRANT** | — | **GRANT** | Productividad de asesores comerciales, inspectores y personal técnico de taller. |

---

## 6. MATRIZ DE PERMISOS SOBRE PROCEDIMIENTOS ALMACENADOS Y FUNCIONES

La lógica de negocio transaccional se encuentra encapsulada en procedimientos almacenados con control estricto de ejecución (`EXECUTE`):

| Objeto de Base de Datos | Tipo | `Role_Admin` | `Role_Supervisor` | `Role_Operator` | `Role_ReadOnly` | Justificación Operativa |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| `dbo.usp_MachineryModelUpsert` | SP | **GRANT** | **GRANT** | — | — | Alta y edición de especificaciones técnicas métricas de modelos de maquinaria. |
| `dbo.usp_CustomerUpsert` | SP | **GRANT** | **GRANT** | **GRANT** | — | Alta y actualización de clientes corporativos y particulares. |
| `dbo.usp_MachineryUnitsSearch` | SP | **GRANT** | **GRANT** | **GRANT** | — | Búsqueda multicriterio de unidades por peso (`kg`), estado, sucursal y tarifa. |
| `dbo.usp_RentalContractCreate` | SP | **GRANT** | **GRANT** | **GRANT** | — | Proceso transaccional de apertura de contrato de renta y reserva de unidad. |
| `dbo.usp_RentalContractAddUnitDetail` | SP | **GRANT** | **GRANT** | **GRANT** | — | Proceso transaccional de incorporación de maquinaria adicional a contrato. |
| `dbo.usp_ReturnInspectionProcess` | SP | **GRANT** | **GRANT** | **GRANT** | — | Proceso de inspección, liquidación de recargos y canalización preventiva a taller. |
| `dbo.usp_RentalContractCancel` | SP | **GRANT** | **GRANT** | — | — | Cancelación autorizada de contrato y liberación inmediata de unidades a patio. |
| `dbo.usp_MachineryRateOrDecommissionAdjust` | SP | **GRANT** | **GRANT** | **DENY** | — | Ajuste tarifario ($\le \pm 25\%$) y baja técnica definitiva (`DECOMMISSIONED`). |
| `dbo.usp_ReportRevenueByPeriodAndBranch` | SP | **GRANT** | **GRANT** | — | **GRANT** | Generación de reporte de facturación consolidada por periodo y sucursal. |
| `dbo.usp_ReportMaintenanceAlertsAndBacklog` | SP | **GRANT** | **GRANT** | — | **GRANT** | Reporte ejecutivo de alertas de servicio y carga de trabajo en talleres. |
| `dbo.ufn_CalculateContractTotalSurcharges` | UDF (Scalar) | **GRANT** | **GRANT** | **GRANT** | **GRANT** | Cálculo estandarizado de recargos por diésel faltante, mora y daños. |
| `dbo.ufn_CalculateCustomerAvailableCredit` | UDF (Scalar) | **GRANT** | **GRANT** | **GRANT** | **GRANT** | Cálculo dinámico de saldo y crédito disponible del cliente en tiempo real. |
| `dbo.ufn_GetCustomerTierClassification` | UDF (Scalar) | **GRANT** | **GRANT** | **GRANT** | **GRANT** | Segmentación comercial (`Corporativo Platino`, `Constructor Oro`, etc.). |
| `dbo.ufn_GetAvailableMachineryByDateRange` | UDF (Inline TVF) | **GRANT** | **GRANT** | **GRANT** | **GRANT** | Consulta tabular de maquinaria disponible sin traslape de fechas ni servicio. |

---

## 7. MAPEO CON LA APLICACIÓN CLIENTE WINDOWS FORMS (C#)

Para garantizar consistencia y desacoplamiento, la capa de presentación implementa el servicio `PermissionGuardService` y el contexto estático `SessionContext`. Al autenticarse el empleado en `FrmLogin`, se inicializan sus credenciales y rol de base de datos.

### 7.1 Métodos de `PermissionGuardService` y Evaluación de Roles

```csharp
public static class PermissionGuardService
{
    // Verifica si el rol actual puede editar o dar de alta catálogos maestros
    public static bool CanManageCatalogs()
    {
        return SessionContext.CurrentRoleName == "Role_Admin" || 
               SessionContext.CurrentRoleName == "Role_Supervisor";
    }

    // Verifica si el rol actual puede abrir y gestionar contratos de renta
    public static bool CanCreateContracts()
    {
        return SessionContext.CurrentRoleName == "Role_Admin" || 
               SessionContext.CurrentRoleName == "Role_Supervisor" || 
               SessionContext.CurrentRoleName == "Role_Operator";
    }

    // Verifica si el rol actual puede autorizar cancelaciones y ajustes tarifarios
    public static bool CanApproveAdjustments()
    {
        return SessionContext.CurrentRoleName == "Role_Admin" || 
               SessionContext.CurrentRoleName == "Role_Supervisor";
    }

    // Verifica si el rol actual tiene acceso a la bitácora de auditoría forense
    public static bool CanViewAuditLogs()
    {
        return SessionContext.CurrentRoleName == "Role_Admin" || 
               SessionContext.CurrentRoleName == "Role_Supervisor" || 
               SessionContext.CurrentRoleName == "Role_ReadOnly";
    }

    // Verifica si el usuario tiene privilegios para modificar parámetros del sistema
    public static bool CanManageSystemConfig()
    {
        return SessionContext.CurrentRoleName == "Role_Admin";
    }

    // Determina si la sesión debe operar en modalidad estrictamente de sólo lectura
    public static bool IsReadOnly()
    {
        return SessionContext.CurrentRoleName == "Role_ReadOnly";
    }
}
```

### 7.2 Matriz de Accesibilidad a los 19 Formularios de Windows Forms

| # | Formulario WinForms (`Forms/`) | `Role_Admin` | `Role_Supervisor` | `Role_Operator` | `Role_ReadOnly` | Comportamiento Visual y Restricción de Controles |
| :-: | :--- | :---: | :---: | :---: | :---: | :--- |
| **1** | `FrmLogin` | Habilitado | Habilitado | Habilitado | Habilitado | Autenticación con selección de sucursal y acceso rápido para pruebas. |
| **2** | `FrmMainDashboard` | Total | Total | Operativo | Sólo Lectura | Menús dinámicos; `Role_Operator` visualiza únicamente contratos y clientes. |
| **3** | `FrmMachineryCategories` | CRUD | CRUD sin Delete | Sólo Consulta | Sólo Consulta | Botón 'Eliminar' deshabilitado para Supervisor; campos de texto bloqueados para Operador y Auditor. |
| **4** | `FrmBrands` | CRUD | CRUD sin Delete | Sólo Consulta | Sólo Consulta | Bloqueo de controles de guardado si no es Admin o Supervisor. |
| **5** | `FrmMaintenanceTypesAndSeverities`| CRUD | CRUD sin Delete | Oculto | Sólo Consulta | Oculto en el menú para `Role_Operator` por regla de negocio. |
| **6** | `FrmCustomers` | CRUD | CRUD sin Delete | Alta / Edición | Sólo Consulta | Operador puede registrar y editar clientes; 'Eliminar' bloqueado para todos excepto Admin. |
| **7** | `FrmSuppliers` | CRUD | CRUD sin Delete | Oculto | Sólo Consulta | Gestión de compras y talleres externos reservada a mandos medios y directivos. |
| **8** | `FrmEmployees` | CRUD | Edición sin Sueldos| Oculto | Sólo Consulta | Columnas `MonthlySalary` y `PasswordHash` ocultas/inaccesibles por base de datos. |
| **9** | `FrmMachineryModels` | CRUD | CRUD sin Delete | Sólo Consulta | Sólo Consulta | Pestañas de kits y aditamentos en modo lectura para Operador. |
| **10**| `FrmMachineryUnits` | CRUD | CRUD sin Delete | Consulta Flota | Sólo Consulta | Consulta de disponibilidad en patio; botones de alta restringidos a supervisión. |
| **11**| `FrmRentalContractProcess` | Total | Total | Captura Completa| Deshabilitado | Interfaz maestro-detalle para emisión de contratos de renta y cálculo de flete. |
| **12**| `FrmReturnInspectionProcess` | Total | Total | Captura Completa| Deshabilitado | Inspección de patio, registro de horómetros, combustible y derivación a taller. |
| **13**| `FrmMaintenanceOrders` | Total | Total | Oculto | Sólo Consulta | Gestión y asignación de órdenes de trabajo a técnicos mecánicos. |
| **14**| `FrmPurchaseOrders` | Total | Total | Oculto | Sólo Consulta | Solicitud y recepción de maquinaria nueva y repuestos. |
| **15**| `FrmContractCancellationAndAdjustments` | Total | Total | **Bloqueado** | **Bloqueado** | Formulario protegido por `CanApproveAdjustments()`. Acceso denegado a ventanilla. |
| **16**| `FrmOperationalHistorySearch` | Total | Total | Historial Propio| Historial Total | Consulta y exportación a CSV de movimientos históricos de contratos e inspecciones. |
| **17**| `FrmReportsCenter` | Total | Total | Oculto | Total | Centro de 5 reportes ejecutivos. Operador de ventanilla no tiene acceso. |
| **18**| `FrmAuditLogViewer` | Total | Total | **Denegado** | Consulta Total | Visualizador de `dbo.AuditLogs`. Acceso estrictamente bloqueado para Operador. |
| **19**| `FrmSecurityAndSystemConfig` | Total | Lectura Parámetros| **Denegado** | **Denegado** | Modificación de valores globales en `SystemConfigurations` reservada a Admin. |

---

## 8. EVIDENCIA DE PRUEBAS DE SEGURIDAD CON `EXECUTE AS USER` Y `REVERT`

En el script `02_SQL/07_Seguridad.sql` (Sección 5) y en la suite de pruebas `02_SQL/12_Pruebas.sql` (Bloque 4, casos `CP-20` a `CP-22`), se programaron pruebas ejecutables que demuestran la efectividad de las restricciones:

### 8.1 Caso `PRUEBA SEG-01` / `CP-20`: Intento de `DELETE` en Catálogo por `Role_Operator`
- **Usuario Evaluado**: `usr_operator_desk`
- **Instrucción Ejecutada**: `DELETE FROM dbo.MachineryCategories WHERE CategoryId = 999;`
- **Resultado Obtenido**: Bloqueado por el motor relacional.
- **Mensaje de Error SQL**: `Msg 229, Level 14, State 5: The DELETE permission was denied on the object 'MachineryCategories', database 'MachineryRentalDB', schema 'dbo'.`
- **Evaluación**: **APROBADO (`PASSED`)**.

### 8.2 Caso `PRUEBA SEG-02`: Intento de Ajuste Tarifario por `Role_Operator`
- **Usuario Evaluado**: `usr_operator_desk`
- **Instrucción Ejecutada**: `EXEC dbo.usp_MachineryRateOrDecommissionAdjust @EmployeeId = 1, @AdjustmentType = 'RATE_CHANGE', @ModelId = 1, @NewDailyRate = 2000.00, @Reason = N'Intento no autorizado';`
- **Resultado Obtenido**: Bloqueado de forma inmediata antes de ejecutar cualquier sentencia interna.
- **Mensaje de Error SQL**: `Msg 229, Level 14, State 7: The EXECUTE permission was denied on the object 'usp_MachineryRateOrDecommissionAdjust', database 'MachineryRentalDB', schema 'dbo'.`
- **Evaluación**: **APROBADO (`PASSED`)**.

### 8.3 Caso `PRUEBA SEG-03` / `CP-21`: Intento de Violación de Seguridad a Nivel de Columna por `Role_ReadOnly`
- **Usuario Evaluado**: `usr_auditor_readonly`
- **Instrucción Ejecutada**: `SELECT TOP 1 MonthlySalary FROM dbo.Employees;`
- **Resultado Obtenido**: Acceso denegado a nivel columna.
- **Mensaje de Error SQL**: `Msg 229, Level 14, State 5: The SELECT permission was denied on the column 'MonthlySalary' of the object 'Employees', database 'MachineryRentalDB', schema 'dbo'.`
- **Evaluación**: **APROBADO (`PASSED`)**.

### 8.4 Caso `PRUEBA SEG-04` / `CP-22`: Intento de Alteración de Bitácora por `Role_Admin`
- **Usuario Evaluado**: `usr_admin_machinery`
- **Instrucción Ejecutada**: `DELETE FROM dbo.AuditLogs WHERE AuditLogId = 999;`
- **Resultado Obtenido**: Bloqueado a pesar de contar con privilegios administrativos en el resto de las tablas.
- **Mensaje de Error SQL**: `Msg 229, Level 14, State 5: The DELETE permission was denied on the object 'AuditLogs', database 'MachineryRentalDB', schema 'dbo'.`
- **Evaluación**: **APROBADO (`PASSED`)**. La bitácora permanece 100% inmutable.

---

## 9. CONCLUSIÓN Y DICTAMEN TÉCNICO

La arquitectura de seguridad implementada en `MachineryRentalDB` cumple exhaustivamente con los estándares académicos y profesionales más rigurosos:
1. Asegura la segregación efectiva de funciones entre perfiles operativos, administrativos y de auditoría.
2. Garantiza la confidencialidad de la nómina y credenciales de acceso mediante seguridad de nivel de columna.
3. Protege la verdad histórica del negocio al blindar las bitácoras transaccionales y de cambio de estado de maquinaria frente a intentos de borrado malicioso.
4. Establece un acoplamiento limpio y determinista con los controles y servicios de autorización en la aplicación cliente Windows Forms.
