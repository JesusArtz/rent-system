# DOCUMENTO TÉCNICO DE ARQUITECTURA, INGENIERÍA Y DEFENSA FINAL
## Sistema Integral de Gestión para Renta de Maquinaria Ligera y Pesada, Mantenimiento e Inspección de Devoluciones (`MachineryRentalDB`)

---

## 1. PORTADA E IDENTIFICACIÓN DEL PROYECTO

### 1.1 Ficha General de Identificación
- **Nombre de la Base de Datos**: `MachineryRentalDB`
- **Nombre del Sistema de Software**: `MachineryRentalSystem` (C# .NET 10 Windows Forms)
- **Motor de Base de Datos**: Microsoft SQL Server 2019 / 2022 Developer / Standard Edition
- **Nivel de Compatibilidad SQL**: 150 / 160 (`SET COMPATIBILITY_LEVEL = 150`)
- **Arquitectura de Software**: Modelo en Capas Desacopladas (`Models`, `Data/Repositories`, `Services`, `Forms`, `Utils/Helpers`)
- **Duración del Ciclo de Vida**: 8 Semanas Académicas (Ciclo Completo de Análisis, Diseño, Implementación y Pruebas)
- **Repositorio y Directorio Raíz**: `/Users/ivandejesusmendozaolvera/Documents/taller-db-project`

### 1.2 Matriz Académica de Responsabilidades de los 3 Integrantes

En estricto cumplimiento de las Secciones 18 y 19 del Plan Maestro del Proyecto, los roles y alcances de defensa técnica ante el cuerpo docente se distribuyen entre los 3 integrantes del equipo:

| Integrante (Defensa Académica) | Perfil Técnico Especializado | Responsabilidad Principal (Sección 18) | Responsabilidad Cruzada (Sección 18) | Artefactos Técnicos Bajo su Custodia |
| :---: | :--- | :--- | :--- | :--- |
| **Integrante 1** | **DBA & Security Architect** | Diseño físico y lógico del modelo de 26 tablas, 48 llaves foráneas (`FK_`), catálogo de constraints (`PK_`, `CK_`, `UQ_`, `DF_`), evolución mediante 8 instrucciones `ALTER TABLE`, creación de 8 vistas (`06_Vistas.sql`), arquitectura de seguridad granular RBAC (`07_Seguridad.sql`), bitácora inmutable y seguridad a nivel de columna. | Capa de infraestructura de conexión C# (`DatabaseConnectionFactory`), sesión (`SessionContext`) y guarda de autorización (`PermissionGuardService`). | `01_CrearBase.sql`, `02_CrearTablas.sql`, `03_Alter_Constraints.sql`, `06_Vistas.sql`, `07_Seguridad.sql`, `DER.md`, `MatrizPermisos.md`. |
| **Integrante 2** | **WinForms UX & BI Engineer** | Desarrollo integral de los 19 formularios responsivos en C# Windows Forms, componentes visuales (`DataGridView`, `ComboBox`, `NumericUpDown`), validaciones de interfaz en tiempo real, CRUDs parametrizados y centro de analítica ejecutiva (`FrmReportsCenter`). | Programación de las 16 consultas avanzadas (`05_Consultas.sql`), diseño de los 5 reportes ejecutivos e integración de datos semilla de catálogos y flota. | `04_DatosDemo.sql` (Catálogos y Maestros), `05_Consultas.sql`, carpeta `Forms/`, `ReportRepository.cs`, `ManualUsuario.md`. |
| **Integrante 3** | **Transactional SQL & QA Lead** | Programación avanzada en T-SQL: 10 Stored Procedures con control de excepciones (`THROW`), 4 Funciones deterministas (escalares e Inline TVF), 4 Triggers multi-fila basados en conjuntos (`inserted`/`deleted`) y 4 Procesos Transaccionales (`TRY/CATCH`, `COMMIT`, `ROLLBACK`). Batería de 24 casos de prueba automatizados. | Pruebas integrales de estrés, validación de aislamiento de transacciones (`READ_COMMITTED_SNAPSHOT`), diccionario de datos y documento técnico general. | `04_DatosDemo.sql` (Procesos y Detalles), `08_StoredProcedures.sql`, `09_Functions.sql`, `10_Triggers.sql`, `11_Transacciones.sql`, `12_Pruebas.sql`, `DiccionarioDatos.md`, `CasosPrueba.md`, `DocumentoTecnico.md`. |

---

## 2. PLANTEAMIENTO DEL PROBLEMA Y JUSTIFICACIÓN OPERATIVA

### 2.1 Problemática Industrial del Sector de Renta de Maquinaria
Las empresas dedicadas al arrendamiento de maquinaria pesada (excavadoras, retroexcavadoras, motoniveladoras, rodillos compactadores) y equipo ligero (generadores eléctricos, torres de iluminación, cortadoras de concreto) enfrentan graves fugas de capital y riesgos operativos debido a:
1. **Pérdida de Trazabilidad en Despacho y Retorno**: Diferencias no cobradas en el desgaste de horómetros de motor (`h`) y kilometraje de transporte (`km`), así como discrepancias en el combustible devuelto (litros de diésel consumidos pero no facturados).
2. **Falta de Detección Inmediata de Averías**: Inspecciones de patio tardías que permiten que maquinaria con fisuras estructurales, sobrecalentamiento de bombas hidráulicas o desgaste severo vuelva a salir a obra sin pasar por mantenimiento correctivo, comprometiendo la vida humana y la integridad del activo.
3. **Sobrearrendamiento y Conflictos de Disponibilidad**: Ausencia de mecanismos en tiempo real que impidan rentar dos veces la misma unidad para fechas traslapadas o autorizar rentas a clientes con líneas de crédito vencidas o sobregiradas.
4. **Vulnerabilidad de Datos y Falta de Auditoría Forense**: Modificación no autorizada de tarifas de renta por personal de ventanilla o alteración deliberada de bitácoras históricas ante disputas contractuales.

### 2.2 Justificación de la Solución Propuesta
`MachineryRentalDB` y su suite cliente `MachineryRentalSystem` resuelven integralmente esta problemática mediante:
- **Estandarización Métrica Absoluta**: Control estricto en kilogramos (`kg`), metros (`m`), litros (`L`), kilómetros (`km`) y horas de uso (`h`), eliminando ambigüedades operativas.
- **Transacciones ACID Confiables**: Apertura y liquidación de contratos garantizando atomicidad entre encabezados y detalles; las unidades rentadas se bloquean inmediatamente y solo se liberan tras peritaje de retorno aprobado.
- **Canalización Automática de Mantenimiento**: Triggers y stored procedures que envían automáticamente a taller correctivo (`MAINT_CORR`) toda maquinaria devuelta con daño grave o que alcance el 80% de su intervalo de servicio preventivo.
- **Seguridad Infranqueable**: Bitácora de auditoría inmutable (`DENY UPDATE, DELETE ON dbo.AuditLogs`) y control granular de acceso basado en roles (RBAC).

---

## 3. ALCANCE DEL SISTEMA, ACTORES Y PERFILES DE USUARIO

### 3.1 Alcance Funcional
El sistema cubre el ciclo operativo de 7 dimensiones de negocio:
1. **Gestión de Catálogos**: Categorías de maquinaria, marcas, estados operativos, métodos de pago, tipos de mantenimiento y niveles de severidad de daños.
2. **Gestión de Entidades Maestras**: Sucursales y patios, colaboradores y puestos de trabajo, cartera de clientes corporativos e individuales, proveedores y talleres externos, modelos técnicos y parque de unidades físicas.
3. **Contratos de Renta Maestro-Detalle**: Cotización, apertura transaccional, cálculo de tarifas diarias, asignación de depósitos en garantía, verificación de seguro de obra y cobro de flete por kilómetro recorrido.
4. **Inspección Física de Retorno**: Peritaje técnico de horómetros, combustible en tanque, odómetro de transporte, evaluación de daños superficiales o estructurales y cálculo automatizado de recargos.
5. **Mantenimiento Preventivo y Correctivo**: Órdenes de trabajo para técnicos internos o talleres externos, registro de refacciones, lubricantes y horas-hombre de mano de obra.
6. **Abastecimiento y Órdenes de Compra**: Adquisición de flota y repuestos a proveedores certificados.
7. **Analítica, Auditoría y Reportes Ejecutivos**: Visualización en tiempo real de márgenes de utilidad por modelo, ingresos por sucursal, desempeño de personal y bitácora histórica.

### 3.2 Actores y Perfiles de Usuario

```mermaid
graph TD
    User([Usuarios del Sistema]) --> Admin[Administrador General: Role_Admin]
    User --> Sup[Supervisor de Sucursal: Role_Supervisor]
    User --> Oper[Operador de Ventanilla: Role_Operator]
    User --> Audit[Auditor / Consultor: Role_ReadOnly]
    
    Admin --> FrmAdmin[Configuración Global, Catálogos, Bajas y Tarifas]
    Sup --> FrmSup[Órdenes de Taller, Autorizaciones y Reportes]
    Oper --> FrmOper[Captura de Contratos, Devoluciones y Clientes]
    Audit --> FrmAudit[Consulta de Vistas Analíticas y Exportación CSV]
```

- **Administrador General (`Role_Admin`)**: Control total del catálogo de flota, asignación de roles, gestión de parámetros fiscales y de combustible, ajustes tarifarios y bajas de activos.
- **Supervisor de Operaciones (`Role_Supervisor`)**: Responsable de patios y talleres en sucursal. Valida aperturas de contratos, autoriza cancelaciones justificadas y supervisa reparaciones.
- **Operador de Ventanilla (`Role_Operator`)**: Atención directa en mostrador. Registra clientes, genera contratos de arrendamiento, asocia unidades y realiza la captura de inspecciones de devolución.
- **Auditor / Consultor (`Role_ReadOnly`)**: Evaluación financiera, auditoría contable y peritaje forense sin permisos de modificación de datos.

---

## 4. CATÁLOGO DE LAS 18 REGLAS DE NEGOCIO (`RN-01` A `RN-18`) Y SISTEMA MÉTRICO DECIMAL

Toda la lógica de persistencia y cálculo se rige por las siguientes 18 reglas de negocio cardinales:

| Regla ID | Nombre y Descripción Operativa | Expresión Técnica / Mecanismo de Control SQL |
| :---: | :--- | :--- |
| **`RN-01`** | **Métricas y Tarifas Estrictamente Positivas**: Ninguna máquina puede tener dimensiones, pesos o tarifas $\le 0$. | `OperatingWeightKg > 0`, `LengthMeters > 0`, `WidthMeters > 0`, `HeightMeters > 0`, `FuelTankCapacityLiters > 0`, `DailyRentalRate > 0`, `HourlyRentalRate > 0`, `SecurityDepositAmount >= 0`. Restricciones `CK_MachineryModels_MetricSpecs_Positive` y `CK_MachineryModels_Rates_Positive`. |
| **`RN-02`** | **Prohibición de Sobrerrenta y Doble Asignación**: Ninguna unidad puede ser rentada si no está en estado `AVAILABLE`, si tiene una orden de taller abierta o si su rango de fechas colisiona con otro contrato. | `ufn_GetAvailableMachineryByDateRange`, validación en `usp_RentalContractCreate` y disparo de guarda en `trg_RentalContractDetails_ValidateUnitEligibility` (`THROW 50012` y `50090`). |
| **`RN-03`** | **Unicidad Estricta de Identificadores Industriales**: Se prohíben duplicados en RFC (`TaxId`), correos, números de serie física de motor/chasis, códigos de modelo y folios de contrato. | Restricciones `UQ_Customers_TaxId`, `UQ_MachineryUnits_SerialNumber`, `UQ_MachineryModels_ModelCode`, `UQ_RentalContractHeaders_ContractFolio`. |
| **`RN-04`** | **Prohibición de Eliminación Física (`DELETE`) en Operaciones**: Los movimientos históricos, contratos, inspecciones y bitácoras nunca se borran físicamente de la base de datos. | Llaves foráneas con `ON DELETE NO ACTION`, permisos `DENY DELETE` en `07_Seguridad.sql` y campo `IsActive BIT` para bajas lógicas. |
| **`RN-05`** | **Transiciones Válidas de Estado y Trazabilidad Histórica**: Cada cambio de estado físico de una máquina genera obligatoriamente una fila en `UnitStatusHistory`. | Disparador multi-fila `trg_MachineryUnits_RecordStatusHistory` registrando horómetro, empleado, fecha y causa. |
| **`RN-06`** | **Coherencia Cronológica de Contratos**: La fecha de término programada debe ser estrictamente igual o posterior a la fecha inicial. | `ScheduledEndDate >= ScheduledStartDate`. Restricción `CK_RentalContractHeaders_Dates_Logical` y excepción `THROW 50011`. |
| **`RN-07`** | **Progresión Monotónica del Horómetro y Odómetro**: La lectura devuelta no puede ser inferior a la registrada al momento del despacho físico. | `ReturnedHourMeter >= StartHourMeter` y `ReturnedOdometerKm >= 0`. Restricción `CK_RentalContractDetails_DaysAndRates_Positive` y excepción `THROW 50021`. |
| **`RN-08`** | **Límite de Crédito y Cobro Preventivo**: Un cliente no puede abrir nuevos contratos si el importe proyectado supera su línea de crédito disponible restando contratos activos y vencidos. | Función `ufn_CalculateCustomerAvailableCredit` y validación en `usp_RentalContractCreate` (`THROW 50013`). |
| **`RN-09`** | **Restricción Jerárquica en Tarifas y Bajas**: Únicamente supervisores y administradores pueden modificar tarifas diarias o dictaminar la baja técnica definitiva de un activo. | Procedimiento `usp_MachineryRateOrDecommissionAdjust` validando rol de empleado (`THROW 50041`) y permiso `DENY EXECUTE` para `Role_Operator`. |
| **`RN-10`** | **Blindaje de Contratos Cerrados**: Es estrictamente imposible cancelar un contrato que ya se encuentre liquidado (`Completed`) o que tenga recepciones registradas. | Procedimiento `usp_RentalContractCancel` evaluando estatus previo (`THROW 50030`, `50031`). |
| **`RN-11`** | **Auditoría Automática Multi-Fila**: Toda alteración masiva o individual en tarifas de modelos o créditos de clientes debe quedar registrada en `AuditLogs`. | Triggers `trg_MachineryModels_AuditRateChanges` y `trg_Customers_AuditCreditAndStatusChanges`. |
| **`RN-12`** | **Topes Máximos de Descuento y Ajuste Tarifario**: Ningún cliente puede tener un descuento superior al 30.00% y ningún ajuste manual de tarifa puede exceder el $\pm 25\%$. | Restricción `CK_Customers_CreditAndDiscount_Range` y validación en `usp_MachineryRateOrDecommissionAdjust` (`THROW 50042`). |
| **`RN-13`** | **Inhabilitación de Operaciones con Entidades Inactivas**: Las máquinas, clientes o modelos con `IsActive = 0` no participan en contratos ni cotizaciones. | Filtro `WHERE IsActive = 1` en funciones de búsqueda y apertura de transacciones. |
| **`RN-14`** | **Parámetros Centralizados del Negocio**: La tasa de IVA ($16\%$), horas base por día ($8\text{ h}$), costo de flete ($\$45/\text{km}$) y precio del diésel ($\$26.50/\text{L}$) se leen desde `SystemConfigurations`. | Tabla `SystemConfigurations` consultada dinámicamente por la capa de lógica y servicios. |
| **`RN-15`** | **Atomicidad Transaccional Maestro-Detalle**: La creación de contratos, inspecciones y órdenes de taller opera bajo bloques atómicos; un error en cualquier renglón revierte la cabecera. | Bloques `BEGIN TRANSACTION`, `TRY/CATCH`, `COMMIT`, `ROLLBACK` y `XACT_STATE()`. |
| **`RN-16`** | **Canalización Automática a Taller Correctivo**: Si una máquina se devuelve con severidad 'Daño Mayor' o 'Daño Crítico', pasa forzosamente a estatus `MAINT_CORR` y se abre orden de trabajo. | Lógica interna del SP `usp_ReturnInspectionProcess` insertando en `MaintenanceOrderHeaders`. |
| **`RN-17`** | **Prohibición de Auto-Referencia en Paquetes y Aditamentos**: Un modelo de maquinaria no puede ser aditamento ni componente de kit de sí mismo. | `BaseModelId <> AttachmentModelId` y `KitModelId <> ComponentModelId`. Restricciones `CK_*_NoSelfReference`. |
| **`RN-18`** | **Segregación Integral de Funciones (RBAC + GUI)**: La seguridad se ejerce a nivel de motor de base de datos (`GRANT`/`DENY`) y se refleja en los formularios de la interfaz. | Roles SQL `Role_Admin`, `Role_Supervisor`, `Role_Operator`, `Role_ReadOnly` coordinados con `PermissionGuardService`. |

---

## 5. ARQUITECTURA DEL MODELO RELACIONAL DE 26 TABLAS EN 7 GRUPOS Y 48 LLAVES FORÁNEAS

El esquema físico de `MachineryRentalDB` está organizado en **7 grupos topológicos**, diseñados para permitir su creación y mantenimiento en estricto orden de dependencias referenciales sin ciclos bloqueantes:

```mermaid
graph TD
    subgraph G1 [Grupo 1: Catálogos Base - 6 Tablas]
        MC[MachineryCategories]
        BR[Brands]
        US[UnitStatuses]
        PM[PaymentMethods]
        MT[MaintenanceTypes]
        DSL[DamageSeverityLevels]
    end

    subgraph G2 [Grupo 2: Entidades Maestras - 6 Tablas]
        B[Branches]
        E[Employees]
        C[Customers]
        S[Suppliers]
        MM[MachineryModels]
        MU[MachineryUnits]
    end

    subgraph G3 [Grupo 3: Procesos Operativos - 4 Tablas]
        RCH[RentalContractHeaders]
        RIH[ReturnInspectionHeaders]
        MOH[MaintenanceOrderHeaders]
        POH[PurchaseOrderHeaders]
    end

    subgraph G4 [Grupo 4: Detalles de Procesos - 4 Tablas]
        RCD[RentalContractDetails]
        RID[ReturnInspectionDetails]
        MOD[MaintenanceOrderDetails]
        POD[PurchaseOrderDetails]
    end

    subgraph G5 [Grupo 5: Relaciones N:M y Kits - 3 Tablas]
        KMI[KitMachineryItems]
        MCA[ModelCompatibleAttachments]
        UR[UserRoles]
    end

    subgraph G6 [Grupo 6: Auditoría e Históricos - 2 Tablas]
        AL[AuditLogs]
        USH[UnitStatusHistory]
    end

    subgraph G7 [Grupo 7: Configuración - 1 Tabla]
        SC[SystemConfigurations]
    end

    G1 --> G2
    G2 --> G3
    G3 --> G4
    G2 --> G5
    G2 --> G6
    G1 --> G6
```

### 5.1 Desglose de Tablas por Grupo
1. **Grupo 1: Catálogos (6 Tablas)**: `MachineryCategories`, `Brands`, `UnitStatuses`, `PaymentMethods`, `MaintenanceTypes`, `DamageSeverityLevels`.
2. **Grupo 2: Entidades Maestras (6 Tablas)**: `Branches`, `Employees`, `Customers`, `Suppliers`, `MachineryModels`, `MachineryUnits`.
3. **Grupo 3: Procesos Operativos Cabeceras (4 Tablas)**: `RentalContractHeaders`, `ReturnInspectionHeaders`, `MaintenanceOrderHeaders`, `PurchaseOrderHeaders`.
4. **Grupo 4: Detalles de Procesos (4 Tablas)**: `RentalContractDetails`, `ReturnInspectionDetails`, `MaintenanceOrderDetails`, `PurchaseOrderDetails`.
5. **Grupo 5: Relaciones N:M y Kits (3 Tablas)**: `KitMachineryItems`, `ModelCompatibleAttachments`, `UserRoles`.
6. **Grupo 6: Auditoría e Historial (2 Tablas)**: `AuditLogs`, `UnitStatusHistory`.
7. **Grupo 7: Configuración y Soporte (1 Tabla)**: `SystemConfigurations`.

Total: **26 Tablas Físicas**.

### 5.2 Topología de las 48 Llaves Foráneas (`FK_`)
El modelo contiene exactamente **48 restricciones de llave foránea**, garantizando que ninguna entidad hija quede huérfana y que toda acción de cascada no controlada sea rechazada (`NO ACTION` por defecto):
- 47 llaves foráneas creadas inicialmente en `02_CrearTablas.sql`.
- 1 llave foránea evolutiva agregada en `03_Alter_Constraints.sql` (`FK_RentalContractHeaders_ApprovedByEmployees`).

---

## 6. JUSTIFICACIÓN DE NORMALIZACIÓN (1FN, 2FN Y 3FN) Y RELACIONES ESPECIALES

### 6.1 Demostración de Tercera Forma Normal (3FN)

#### Primera Forma Normal (1FN)
- **Atomicidad**: Cada columna almacena un único valor escalar indivisible. Los teléfonos, dimensiones (`LengthMeters`, `WidthMeters`, `HeightMeters`) y datos de contacto se descomponen en atributos simples.
- **Sin Grupos Repetitivos**: Múltiples máquinas arrendadas en un mismo contrato no se almacenan como columnas repetidas (`Unit1`, `Unit2`), sino en filas independientes en `RentalContractDetails`.
- **Clave Primaria**: Todas las 26 tablas cuentan con una clave primaria explícita (`PK_`) entera subrogada con propiedad `IDENTITY(1,1)`.

#### Segunda Forma Normal (2FN)
- Cumple 1FN y **todos los atributos que no forman parte de la clave primaria dependen por completo de la clave primaria completa**.
- En las tablas de intersección y detalles con claves compuestas o relaciones N:M (`KitMachineryItems`, `ModelCompatibleAttachments`, `UserRoles`), los atributos describen exclusivamente la intersección de ambas entidades (por ejemplo, `MaxHydraulicFlowLitersPerMin` depende de la pareja `BaseModelId` y `AttachmentModelId`).

#### Tercera Forma Normal (3FN)
- Cumple 2FN y **no existen dependencias funcionales transitivas entre atributos no clave**.
- Ejemplo: En `MachineryUnits` no se almacenan los datos de la marca ni de la categoría de la máquina; solo se referencia `ModelId`, el cual a su vez referencia a `CategoryId` y `BrandId`.
- Ejemplo: En `RentalContractDetails` no se almacena el nombre del cliente ni la dirección de la sucursal; estos se consultan transitando hacia `RentalContractHeaders`, `Customers` y `Branches`.

### 6.2 Relaciones Especiales

#### 1. Auto-referencia Jerárquica en Colaboradores
La tabla `dbo.Employees` modela la jerarquía de mando organizacional mediante un puntero auto-referencial opcional:
- `ReportsToEmployeeId INT NULL` vinculado mediante `FK_Employees_Managers` a `dbo.Employees(EmployeeId)`.
- Permite modelar al Director General (`ReportsToEmployeeId IS NULL`), gerentes de sucursal, supervisores de patio y operadores subordinados sin crear tablas redundantes.

#### 2. Relaciones Muchos a Muchos (N:M) y Composición de Kits
- **`dbo.KitMachineryItems`**: Modela paquetes de maquinaria para obra (ej. Kit de Pavimentación = Excavadora + Compactador + Camión Pluma). Prohíbe que un modelo se componga a sí mismo mediante `CK_KitMachineryItems_NoSelfReference`.
- **`dbo.ModelCompatibleAttachments`**: Modela compatibilidad entre máquinas base (retroexcavadoras) y aditamentos (martillos hidráulicos, zanjadoras). Incluye `CK_ModelCompatibleAttachments_NoSelfReference` y `UQ_ModelCompatibleAttachments_Pair`.
- **`dbo.UserRoles`**: Permite que un colaborador ostente múltiples perfiles de seguridad en la aplicación con fecha de expiración y estado de activación.

---

## 7. DICCIONARIO DE RESTRICCIONES EXPLÍCITAS Y EVOLUCIÓN `ALTER TABLE`

### 7.1 Catálogo de Restricciones del Esquema Físico

| Tipo de Restricción | Prefijo Estándar | Conteo Inicial (`02_CrearTablas.sql`) | Cambios Evolutivos (`03_Alter_Constraints.sql`) | Total Definitivo en Base de Datos |
| :--- | :---: | :---: | :---: | :---: |
| **Primary Keys** | `PK_` | 26 | 0 | **26** |
| **Foreign Keys** | `FK_` | 47 | +1 (`FK_RentalContractHeaders_ApprovedByEmployees`) | **48** |
| **Check Constraints** | `CK_` | 34 | +1 nuevo (`CK_MaxDiggingDepth`) y 1 evolucionado (`CK_Suppliers_Rating`) | **35** |
| **Unique Constraints** | `UQ_` | 25 | +1 (`UQ_KitMachineryItems_Kit_Component`) | **26** |
| **Default Constraints** | `DF_` | 72 | +2 (`DF_Customers_HasInsurancePolicyVerified`, `DF_MaintenanceOrderHeaders_OpenedDate`) | **74** |
| **TOTAL GENERAL** | — | **204** | **+5 netos (8 instrucciones ejecutadas)** | **209 Restricciones Físicas** |

### 7.2 Los 8 Cambios Evolutivos con `ALTER TABLE` (`03_Alter_Constraints.sql`)

El script `03_Alter_Constraints.sql` demuestra la gestión de evolución de esquemas relacionales en producción mediante 8 sentencias DDL idempotentes:

1. `ALTER TABLE dbo.MachineryModels ADD MaxDiggingDepthMeters DECIMAL(6,2) NULL;`: Incorpora la métrica de excavación a modelos industriales.
2. `ALTER TABLE dbo.Customers ADD HasInsurancePolicyVerified BIT NOT NULL CONSTRAINT DF_Customers_HasInsurancePolicyVerified DEFAULT (0) WITH VALUES;`: Incorpora verificación legal de póliza de seguro para clientes de alto tonelaje.
3. `ALTER TABLE dbo.RentalContractHeaders ALTER COLUMN DeliveryAddress NVARCHAR(350) NOT NULL;`: Amplía el espacio para descripciones detalladas de predios y frentes de obra.
4. `ALTER TABLE dbo.MachineryModels ADD CONSTRAINT CK_MachineryModels_MaxDiggingDepth_NonNegative CHECK (MaxDiggingDepthMeters IS NULL OR MaxDiggingDepthMeters >= 0);`: Asegura no negatividad en profundidad métrica.
5. `ALTER TABLE dbo.RentalContractHeaders ADD ApprovedBySupervisorId INT NULL;` + `ALTER TABLE dbo.RentalContractHeaders ADD CONSTRAINT FK_RentalContractHeaders_ApprovedByEmployees FOREIGN KEY (ApprovedBySupervisorId) REFERENCES dbo.Employees(EmployeeId);`: Enlaza la aprobación de contrato con un colaborador supervisor.
6. `ALTER TABLE dbo.KitMachineryItems ADD CONSTRAINT UQ_KitMachineryItems_Kit_Component UNIQUE (KitModelId, ComponentModelId);`: Previene duplicidad de una misma máquina componente dentro de un paquete.
7. `ALTER TABLE dbo.Suppliers DROP CONSTRAINT CK_Suppliers_RatingScore_Range;` + `ALTER TABLE dbo.Suppliers ADD CONSTRAINT CK_Suppliers_RatingScore_Range CHECK (RatingScore BETWEEN 1.00 AND 5.00);`: Ajusta la calificación técnica de proveedores a la escala internacional 1.0 a 5.0.
8. `ALTER TABLE dbo.MaintenanceOrderHeaders ADD CONSTRAINT DF_MaintenanceOrderHeaders_OpenedDate DEFAULT (SYSDATETIME()) FOR OpenedDate;`: Automatiza la captura del instante de ingreso a taller.

---

## 8. DISEÑO DE LAS 8 VISTAS Y 16 CONSULTAS ANALÍTICAS

### 8.1 Las 8 Vistas de Negocio (`06_Vistas.sql`)

1. **`dbo.vw_AvailableMachineryUnits` (Operativa 1)**: Proyecta unidades físicas con `IsRentable = 1` y estatus `AVAILABLE`, detallando marca, categoría, dimensiones (`m`), peso (`kg`), tanque (`L`), horómetro actual y tarifas diarias/por hora.
2. **`dbo.vw_CustomerCreditAndBalanceStatus` (Operativa 2)**: Consolida el saldo comprometido de los clientes, calculando dinámicamente el crédito disponible mediante `dbo.ufn_CalculateCustomerAvailableCredit` y su segmentación comercial mediante `dbo.ufn_GetCustomerTierClassification`.
3. **`dbo.vw_UnitsPendingPreventiveMaintenance` (Operativa 3)**: Semáforo preventivo que calcula `HoursSinceLastMaintenance = CurrentHourMeter - LastMaintenanceHourMeter` y filtra los activos que hayan superado el $80\%$ de su intervalo de servicio programado.
4. **`dbo.vw_RentalContractsFullSummary` (Relacional 1)**: Unión entre contratos, clientes, sucursales y personal comercial, incorporando cálculo de recargos consolidados mediante `dbo.ufn_CalculateContractTotalSurcharges`.
5. **`dbo.vw_ReturnInspectionsWithDamages` (Relacional 2)**: Auditoría de inspecciones de patio que une peritajes, descripciones de daños, severidades, combustible faltante y costo proyectado de reparación.
6. **`dbo.vw_MonthlyRevenueAndUtilizationByBranch` (Analítica 1)**: Agrupación temporal por año y mes con desglose de contratos cerrados, ingresos de renta, transporte, recargos, impuestos e ingreso bruto consolidado.
7. **`dbo.vw_TopMachineryModelsProfitability` (Analítica 2)**: Ranking de rentabilidad por modelo calculando `NetProfit = GrossRentalRevenue - TotalMaintenanceCost`.
8. **`dbo.vw_EmployeeOperationalPerformance` (Analítica 3)**: Métrica de productividad por colaborador integrando contratos generados, facturación comercial, inspecciones físicas y órdenes de taller gestionadas.

### 8.2 Las 16 Consultas Analíticas Avanzadas (`05_Consultas.sql`)
Cubren con rigor la totalidad de las directivas pedagógicas del curso:
- **Filtros Compuestos `WHERE` y Lógica Booleana**: Búsqueda multicriterio por rangos de peso operativo, marcas y capacidades.
- **Coincidencia de Patrones `LIKE`**: Búsqueda insensible a mayúsculas/minúsculas para localización de clientes, razones sociales y series de chasis.
- **Funciones Temporales y Aritmética de Fechas**: Cálculo de permanencia en faena mediante `DATEDIFF`, `DATEADD` y extracción con `YEAR()` y `MONTH()`.
- **Agrupación y Filtrado de Grupos (`GROUP BY` y `HAVING`)**: Identificación de sucursales con facturación neta superior al promedio y modelos con más de 100 horas de uso promedio.
- **Relaciones Multitabla (`INNER JOIN` y `LEFT JOIN`)**: Consultas complejas que enlazan hasta 8 entidades simultáneas sin degradación de rendimiento.
- **Subconsultas Normales y Correlacionadas**: Detección de contratos por encima de la media de facturación y unidades con tarifas mayores a la media de su categoría.
- **Operadores de Teoría de Conjuntos (`SET`)**: Demostración explícita de `UNION`, `UNION ALL`, `INTERSECT` y `EXCEPT` para segmentación de clientes y flota con actividad dual (renta y mantenimiento).

---

## 9. ARQUITECTURA DE SEGURIDAD SQL SERVER (RBAC, COLUMNAS Y BITÁCORA)

### 9.1 Matriz de Seguridad y Principio de Menor Privilegio (PoLP)

El script `07_Seguridad.sql` implementa la siguiente estructura RBAC con 4 roles y 4 usuarios portables de prueba creados `WITHOUT LOGIN`:

```text
[Instancia SQL Server]
  └── MachineryRentalDB
        ├── Roles de Base de Datos:
        │     ├── Role_Admin        (Asignado a: usr_admin_machinery)
        │     ├── Role_Supervisor   (Asignado a: usr_supervisor_branch)
        │     ├── Role_Operator     (Asignado a: usr_operator_desk)
        │     └── Role_ReadOnly     (Asignado a: usr_auditor_readonly)
        └── Políticas de Protección:
              ├── Bitácora Inmutable: DENY UPDATE, DELETE ON dbo.AuditLogs
              ├── Seguridad Columna:  DENY SELECT ON dbo.Employees (PasswordHash, MonthlySalary)
              └── Idempotencia:       Stubs de SPs pre-declarados (Regla 0.4)
```

### 9.2 Reglas Inmutables y Seguridad Granular
1. **Bitácora Inmutable**:
   ```sql
   DENY UPDATE, DELETE ON dbo.AuditLogs TO Role_Admin, Role_Supervisor, Role_Operator, Role_ReadOnly;
   ```
   En SQL Server, `DENY` tiene precedencia absoluta sobre cualquier `GRANT`. Ni siquiera el Administrador puede borrar trazas de auditoría.
2. **Seguridad a Nivel de Columna**:
   ```sql
   DENY SELECT ON dbo.Employees (PasswordHash, MonthlySalary) TO Role_Operator, Role_ReadOnly;
   ```
   Protección contra robo de credenciales y filtración de salarios en puestos operativos y auditorías externas.
3. **Demostración de `REVOKE`**: Demostrado formalmente en `07_Seguridad.sql` otorgando temporalmente `INSERT` en `AuditLogs` al operador y revocándolo de inmediato.

---

## 10. PROGRAMACIÓN SQL SERVER: PROCEDIMIENTOS, FUNCIONES Y TRIGGERS MULTI-FILA

### 10.1 Los 10 Stored Procedures (`08_StoredProcedures.sql`)

1. `dbo.usp_MachineryModelUpsert`: Alta y actualización de modelos técnicos validando peso y dimensiones estrictamente positivos (`THROW 50001`) y unicidad de código (`THROW 50002`).
2. `dbo.usp_CustomerUpsert`: Alta y edición de clientes con validación de RFC/Email duplicado (`THROW 50003`) y descuento máximo del 30% (`THROW 50004`).
3. `dbo.usp_MachineryUnitsSearch`: Búsqueda multicriterio parametrizada por peso (`kg`), estado, tarifa, categoría y texto libre.
4. `dbo.usp_RentalContractCreate` (Transacción 1): Creación transaccional de contrato, validación de disponibilidad y crédito, e inserción del primer renglón con bloqueo de la máquina a `RENTED`.
5. `dbo.usp_RentalContractAddUnitDetail`: Incorporación de unidades complementarias a contratos activos recalculando flete y depósitos.
6. `dbo.usp_ReturnInspectionProcess` (Transacción 2): Captura de inspección, cálculo de diésel y horas extras, liquidación de recargos y canalización a `AVAILABLE` o `MAINT_CORR`.
7. `dbo.usp_RentalContractCancel` (Transacción 3): Cancelación controlada de contratos activos liberando máquinas a patio y registrando causa en `AuditLogs`.
8. `dbo.usp_MachineryRateOrDecommissionAdjust` (Transacción 4): Modificación de tarifas diarias ($\le \pm 25\%$) y bajas definitivas de flota (`DECOMMISSIONED`) protegida para supervisión.
9. `dbo.usp_ReportRevenueByPeriodAndBranch`: Reporte financiero dinámico con desglose de renta, transporte, recargos e IVA por periodo.
10. `dbo.usp_ReportMaintenanceAlertsAndBacklog`: Reporte ejecutivo de semáforo preventivo y órdenes correctivas abiertas en taller.

### 10.2 Las 4 Functions Deterministas (`09_Functions.sql`)

1. `dbo.ufn_CalculateContractTotalSurcharges(@ContractId INT) RETURNS DECIMAL(18,2)`: Función escalar que suma recargos por diésel faltante, multas por daños y penalizaciones por días de mora.
2. `dbo.ufn_CalculateCustomerAvailableCredit(@CustomerId INT) RETURNS DECIMAL(18,2)`: Función escalar que calcula `CreditLimit - SaldoComprometido` de contratos activos y vencidos.
3. `dbo.ufn_GetAvailableMachineryByDateRange(@StartDate DATE, @EndDate DATE, @BranchId INT, @CategoryId INT) RETURNS TABLE`: Inline Table-Valued Function (TVF) altamente optimizada que entrega la maquinaria libre de traslapes en faena y sin órdenes abiertas de mantenimiento.
4. `dbo.ufn_GetCustomerTierClassification(@CustomerId INT) RETURNS NVARCHAR(30)`: Clasificación comercial de cartera en categorías (`Corporativo Platino`, `Constructor Oro`, `Contratista Plata`, `Riesgo Alto`, `Cliente Estándar`).

### 10.3 Los 4 Triggers Multi-Fila Basados en Conjuntos (`10_Triggers.sql`)

> [!IMPORTANT]
> Todos los disparadores del sistema están programados utilizando operaciones basadas en conjuntos (*Set-Based*), consumiendo las tablas pseudo-temporales `inserted` y `deleted` mediante `INNER JOIN` o `LEFT JOIN`. Ningún disparador asume la inserción o actualización de una sola fila.

1. `dbo.trg_MachineryModels_AuditRateChanges` (`AFTER UPDATE ON dbo.MachineryModels`): Audita en `AuditLogs` cualquier alteración en `DailyRentalRate`, `HourlyRentalRate` o `SecurityDepositAmount`.
2. `dbo.trg_Customers_AuditCreditAndStatusChanges` (`AFTER UPDATE ON dbo.Customers`): Registra en `AuditLogs` cambios en líneas de crédito, porcentaje de descuento o inhabilitación lógica.
3. `dbo.trg_MachineryUnits_RecordStatusHistory` (`AFTER INSERT, UPDATE ON dbo.MachineryUnits`): Inserta en `UnitStatusHistory` el historial completo de cada máquina cuando cambia su `UnitStatusId`.
4. `dbo.trg_RentalContractDetails_ValidateUnitEligibility` (`AFTER INSERT, UPDATE ON dbo.RentalContractDetails`):
   - **Regla Anti-Bloqueo**: Evalúa elegibilidad **únicamente cuando `i.IsReturned = 0` y la fila es nueva o modificó su máquina/horómetro de salida**. Permite el cierre e inspección de retorno sin falsos positivos.
   - Bloquea la transacción (`ROLLBACK` + `THROW 50090`) si la máquina está inactiva, tiene taller abierto o su horómetro inicial es inconsistente.

---

## 11. DISEÑO DE LOS 4 PROCESOS TRANSACCIONALES (ACID)

El script `11_Transacciones.sql` demuestra el comportamiento transaccional estricto en los 4 flujos operativos críticos del negocio:

```text
Flujo Transaccional Estándar en MachineryRentalDB:
  SET XACT_ABORT ON;
  BEGIN TRY
      BEGIN TRANSACTION;
          -- 1. Validaciones lógicas de negocio (crédito, disponibilidad)
          -- 2. DML en Cabecera (SCOPE_IDENTITY())
          -- 3. DML en Detalle(s)
          -- 4. Actualización de Estados e Inventario Físico
          -- 5. Disparo de Triggers de Auditoría
      COMMIT TRANSACTION;
  END TRY
  BEGIN CATCH
      IF XACT_STATE() <> 0
          ROLLBACK TRANSACTION;
      THROW; -- Propagación limpia a la capa C#
  END CATCH;
```

### 11.1 Proceso Transaccional 1: Apertura de Contrato de Renta y Bloqueo de Máquina
- **Operaciones Atómicas**: Inserción en `RentalContractHeaders`, captura de ID autogenerado con `SCOPE_IDENTITY()`, inserción en `RentalContractDetails`, cambio de estatus de la máquina a `RENTED` y registro automático en `UnitStatusHistory`.
- **Escenario de Fallo Verificado**: Intento de arrendar una máquina actualmente en mantenimiento abierto. El sistema aborta en el paso de validación y ejecuta `ROLLBACK`, garantizando cero contratos fantasma.

### 11.2 Proceso Transaccional 2: Inspección de Devolución y Derivación a Taller
- **Operaciones Atómicas**: Inserción en `ReturnInspectionHeaders` y `ReturnInspectionDetails`, marcado de la partida en el contrato (`IsReturned = 1`, captura de `EndHourMeter`), actualización del horómetro y combustible de la unidad, y si se detecta daño mayor o `@SendToMaintenance = 1`, inserción automática de orden en `MaintenanceOrderHeaders` y asignación de estatus `MAINT_CORR`. Si todas las unidades fueron devueltas, el contrato se marca como `Completed`.

### 11.3 Proceso Transaccional 3: Cancelación Controlada de Contratos
- **Operaciones Atómicas**: Validación de que el contrato no esté en estatus `Completed` ni tenga inspecciones asentadas (`THROW 50030`, `50031`), cambio de estado a `Cancelled`, liberación inmediata de todas sus máquinas asignadas a estatus `AVAILABLE` y registro del evento con justificación en `AuditLogs`.

### 11.4 Proceso Transaccional 4: Ajuste Tarifario y Baja Técnica Definitiva
- **Operaciones Atómicas**: Validación de permisos del empleado solicitante, comprobación de que el ajuste no supere $\pm 25\%$ o que la máquina a desincorporar no esté rentada en faena (`THROW 50043`), actualización de la tarifa o asignación de estatus `DECOMMISSIONED` con `IsActive = 0`, y registro del peritaje en `AuditLogs`.

---

## 12. ARQUITECTURA EN CAPAS DE LA APLICACIÓN C# WINDOWS FORMS Y MAPA DE 19 FORMULARIOS

### 12.1 Diagrama de Arquitectura en Capas

```mermaid
graph TD
    UI[Capa de Presentación: 19 Formularios Windows Forms en Español]
    Services[Capa de Servicios y Reglas de Negocio: Services/]
    Repos[Capa de Acceso a Datos: 12 Repositorios ADO.NET]
    Infra[Capa de Infraestructura: DatabaseConnectionFactory y SessionContext]
    DB[(Base de Datos: SQL Server MachineryRentalDB)]

    UI --> Services
    UI --> Repos
    Services --> Repos
    Repos --> Infra
    Infra --> DB
```

### 12.2 Organización del Proyecto Visual Studio (`MachineryRentalSystem.csproj`)
- **`Models/`**: Clases de dominio fuertemente tipadas (`Customer`, `MachineryModel`, `MachineryUnit`, `RentalContract`, `InspectionResult`, etc.).
- **`Data/DatabaseConnectionFactory.cs`**: Fábrica de conexiones de base de datos que lee de `App.config` con fallback seguro e implementa métodos deterministas `ExecuteDataTable`, `ExecuteScalar` y `ExecuteNonQuery` mediante comandos parametrizados (`SqlParameter`).
- **`Data/Repositories/`**: 12 repositorios especializados (`AuthRepository`, `CatalogRepository`, `CustomerRepository`, `SupplierRepository`, `EmployeeRepository`, `MachineryRepository`, `RentalContractRepository`, `ReturnInspectionRepository`, `MaintenanceRepository`, `PurchaseOrderRepository`, `ReportRepository`, `AdminAuditRepository`).
- **`Services/`**: Servicios de orquestación (`RentalBillingCalculatorService`, `RentalTransactionService`, `ReturnInspectionService`, `PermissionGuardService`, `SessionContext`).
- **`Utils/Helpers/`**: Utilidades de formato (`MetricUnitFormatter` para `kg`, `m`, `L`, `km`, `h`), validaciones de entrada (`ValidationHelper`), estilizado visual (`GridViewStyler`) y manejador de excepciones (`ErrorHandler`).

### 12.3 Catálogo y Mapa de los 19 Formularios

| # | Nombre de Clase C# | Carpeta | Título de Ventana (Español) | Controles y Enlace de Datos |
| :-: | :--- | :--- | :--- | :--- |
| **1** | `FrmLogin` | `Forms/Auth/` | Inicio de Sesión — Sistema de Renta de Maquinaria | Acceso por usuario/clave, selección de sucursal y 4 botones de acceso rápido demo por rol. |
| **2** | `FrmMainDashboard` | `Forms/Auth/` | Panel de Control Principal — MachineryRentalDB | Menú principal, tarjetas KPI, alertas de horómetro y control por `PermissionGuardService`. |
| **3** | `FrmMachineryCategories` | `Forms/Catalogs/` | Catálogo de Categorías de Maquinaria | `DataGridView`, campos de captura de código/nombre y flag de operador certificado. |
| **4** | `FrmBrands` | `Forms/Catalogs/` | Catálogo de Marcas y Fabricantes | Gestión de fabricantes de equipo y países de origen. |
| **5** | `FrmMaintenanceTypesAndSeverities` | `Forms/Catalogs/` | Tipos de Mantenimiento y Severidades de Daño | `TabControl` con intervalos de horómetro, costos base de mano de obra y penalizaciones. |
| **6** | `FrmCustomers` | `Forms/MasterEntities/` | Gestión de Clientes, Crédito y Clasificación | `SplitContainer` con cartera de clientes, visualizador de crédito y contratos activos. |
| **7** | `FrmSuppliers` | `Forms/MasterEntities/` | Gestión de Proveedores y Talleres Externos | Talleres mecánicos externos, plazos de entrega y calificación técnica `1-5`. |
| **8** | `FrmEmployees` | `Forms/MasterEntities/` | Gestión de Empleados y Puestos por Sucursal | Asignación de colaboradores, sucursales y supervisores. Ocultamiento de sueldos. |
| **9** | `FrmMachineryModels` | `Forms/MasterEntities/` | Modelos de Maquinaria, Métricas y Kits | Captura de especificaciones en `kg`, `m`, `L`, kits de obra y aditamentos compatibles. |
| **10** | `FrmMachineryUnits` | `Forms/MasterEntities/` | Inventario Físico de Unidades y Horómetros | Monitoreo por número de serie, horómetro (`h`), odómetro (`km`) y estado en patio. |
| **11** | `FrmRentalContractProcess` | `Forms/Operations/` | Apertura de Contratos de Renta (Maestro-Detalle) | Proceso transaccional de renta, cálculo de flete, validación de seguro y depósito. |
| **12** | `FrmReturnInspectionProcess` | `Forms/Operations/` | Inspección de Retorno y Recargos (Maestro-Detalle)| Peritaje técnico de horómetro devuelto, diésel faltante y derivación a taller. |
| **13** | `FrmMaintenanceOrders` | `Forms/Operations/` | Órdenes de Mantenimiento Preventivo y Correctivo | Asignación de órdenes de trabajo, registro de refacciones y horas de técnico. |
| **14** | `FrmPurchaseOrders` | `Forms/Operations/` | Órdenes de Compra a Proveedores | Adquisición de refacciones y maquinaria a proveedores autorizados. |
| **15** | `FrmContractCancellationAndAdjustments`| `Forms/Operations/` | Cancelación de Contratos y Ajustes de Tarifa | Cancelaciones justificadas y ajustes tarifarios protegidos por rol de supervisor. |
| **16** | `FrmOperationalHistorySearch` | `Forms/QueriesAndReports/`| Búsqueda Histórica de Contratos y Devoluciones | Consulta multicriterio con filtros temporales y exportación de resultados a CSV. |
| **17** | `FrmReportsCenter` | `Forms/QueriesAndReports/`| Centro de Reportes Ejecutivos e Indicadores | Pestañas con los 5 reportes gerenciales con gráficos tabulares y exportación a CSV. |
| **18** | `FrmAuditLogViewer` | `Forms/Administration/`| Bitácora de Auditoría Inmutable e Historial | Visor de solo lectura de `dbo.AuditLogs` y `dbo.UnitStatusHistory`. |
| **19** | `FrmSecurityAndSystemConfig` | `Forms/Administration/`| Configuración del Sistema y Parámetros Métricos | Administración de IVA, tarifa de diésel, flete por km y matriz de seguridad. |

---

## 13. ESPECIFICACIÓN DE LOS 5 REPORTES EJECUTIVOS (`FrmReportsCenter`)

1. **Reporte 1: Ingresos por Periodo, Flete y Recargos por Sucursal**
   - **Objeto SQL**: `dbo.usp_ReportRevenueByPeriodAndBranch`
   - **Parámetros**: `@StartDate DATE`, `@EndDate DATE`, `@BranchId INT = NULL`, `@CategoryId INT = NULL`.
   - **Indicadores Clave**: Importe de renta base, facturación por flete de transporte en cama baja, recargos de diésel/mora, IVA recaudado y gran total financiero.
2. **Reporte 2: Top Modelos Más Rentables vs Costo de Mantenimiento**
   - **Objeto SQL**: `dbo.vw_TopMachineryModelsProfitability`
   - **Indicadores Clave**: Días totales en renta, ingresos brutos devengados, gasto acumulado en órdenes de taller y utilidad neta real por modelo.
3. **Reporte 3: Productividad y Desempeño Operativo por Colaborador**
   - **Objeto SQL**: `dbo.vw_EmployeeOperationalPerformance`
   - **Indicadores Clave**: Número de contratos comercializados, ingresos generados, peritajes de retorno efectuados y órdenes de taller resueltas.
4. **Reporte 4: Alertas de Mantenimiento Preventivo y Backlog de Taller**
   - **Objeto SQL**: `dbo.usp_ReportMaintenanceAlertsAndBacklog` y `dbo.vw_UnitsPendingPreventiveMaintenance`
   - **Indicadores Clave**: Unidades con horómetro al $\ge 80\%$ de su ciclo de servicio, horas remanentes de vida de aceite/filtros y órdenes correctivas abiertas.
5. **Reporte 5: Utilización Mensual de Flota y Clasificación de Clientes**
   - **Objeto SQL**: `dbo.vw_MonthlyRevenueAndUtilizationByBranch` + `dbo.ufn_GetCustomerTierClassification`
   - **Indicadores Clave**: Índice de ocupación mensual de patios por sucursal y segmentación de clientes corporativos de alto valor vs riesgo crediticio.

---

## 14. ESTRATEGIA DE ASEGURAMIENTO DE CALIDAD Y RESUMEN DE LOS 24 CASOS DE PRUEBA (`CP-01` A `CP-24`)

La calidad del sistema se encuentra certificada al 100% mediante el script de pruebas automatizadas `02_SQL/12_Pruebas.sql`, cuyos resultados se consolidan en la tabla temporal `#TestResults`.

### 14.1 Distribución y Cobertura de los 24 Casos
- **Bloque 1: 9 Operaciones Correctas (`CP-01` a `CP-09`)**: Alta de modelo métrico, alta de cliente corporativo, apertura transaccional de contrato, adición de segunda máquina, devolución limpia, devolución con daño mayor y orden automática de taller, consulta TVF por fechas, ejecución de reportes ejecutivos y cancelación válida de contrato.
- **Bloque 2: 6 Validaciones de Dominio y Unicidad (`CP-10` a `CP-15`)**: Bloqueo de RFC duplicado, peso negativo en kg, fecha fin menor a inicio, auto-referencia en aditamentos, descuento superior al 30% y horómetro devuelto menor al despachado.
- **Bloque 3: 4 Transacciones Fallidas con ROLLBACK Demostrado (`CP-16` a `CP-19`)**: Bloqueo de renta de máquina en taller, bloqueo por sobregiro de crédito del cliente, bloqueo de cancelación sobre contrato cerrado y bloqueo de baja técnica sobre máquina en renta activa.
- **Bloque 4: 3 Pruebas de Seguridad con EXECUTE AS USER y REVERT (`CP-20` a `CP-22`)**: Bloqueo de `DELETE` en catálogos para operador, bloqueo de `INSERT` en clientes para auditor y bloqueo de `DELETE` en bitácora inmutable para el administrador.
- **Bloque 5: 2 Pruebas Multi-Fila en Disparadores Basados en Conjuntos (`CP-23` a `CP-24`)**: Actualización masiva de tarifas en 3 modelos generando 3 filas en `AuditLogs` y actualización masiva de estados en 4 unidades generando 4 filas en `UnitStatusHistory`.

### 14.2 Dictamen de Ejecución
Todos los 24 casos de prueba ejecutan de forma limpia arrojando **`24 de 24 PASSED (100% de éxito)`** sin falsos positivos ni contaminación de datos persistentes.

---

## 15. CRONOGRAMA DE 8 SEMANAS Y MATRIZ DE RESPONSABILIDADES (SECCIONES 18 Y 19)

| Semana | Hito y Peso Académico | Asignación Integrante 1 (DBA & Security) | Asignación Integrante 2 (WinForms UX & BI) | Asignación Integrante 3 (Transactional SQL & QA) | Entregables Clave | Verificación de Calidad |
| :---: | :---: | :--- | :--- | :--- | :--- | :--- |
| **S1** | Análisis y Alcance (**5%**) | Definición de las 26 tablas en 7 grupos, actores y roles SQL. | Mapa de navegación de los 19 formularios Windows Forms. | Catálogo de 18 reglas de negocio y procesos maestro-detalle. | `PLAN_MAESTRO_PROYECTO.md`, `TASK_BACKLOG.md`. | Estructura de carpetas creada. |
| **S2** | Modelo de Datos (**10%**) | Diagrama ER de 26 tablas y 48 FKs en estricta 3FN. | Diccionario de datos de Catálogos y Entidades Maestras. | Diccionario de Procesos, N:M, Auditoría y Configuración. | `DER.md`, `DiccionarioDatos.md`. | Validación de 26 tablas y 48 FKs. |
| **S3** | Esquema SQL y Semilla (**10%**) | Programación de `01_CrearBase.sql`, `02_CrearTablas.sql` y `03_Alter_Constraints.sql`. | Semilla de catálogos y flota métrica en `04_DatosDemo.sql`. | Semilla de 42 contratos, inspecciones y órdenes en `04_DatosDemo.sql`. | Scripts `01`, `02`, `03` y `04`. | Ejecución limpia de `01` a `04` con `sqlcmd`. |
| **S4** | Consultas, Vistas y Seguridad (**10%**) | Programación de `06_Vistas.sql` y `07_Seguridad.sql` (4 roles y usuarios). | Programación de filtros `WHERE`, `LIKE`, fechas y `JOIN` en `05_Consultas.sql`. | Subconsultas y operadores `SET` en `05_Consultas.sql`. | Scripts `05`, `06`, `07`, `MatrizPermisos.md`. | Pruebas `EXECUTE AS` / `REVERT`. |
| **S5** | Programación SQL y Transacciones (**15%**) | Auditoría de permisos de ejecución sobre SPs y funciones. | Validación de interfaces de datos para enlace con formularios. | Programación de `08_StoredProcedures.sql`, `09_Functions.sql`, `10_Triggers.sql` y `11_Transacciones.sql`. | Scripts `08`, `09`, `10` y `11`. | Verificación en `sys.objects` y `COMMIT`/`ROLLBACK`. |
| **S6** | Windows Forms I (**15%**) | Programación de `DatabaseConnectionFactory`, `SessionContext` y repositorios base. | Programación de `FrmLogin`, `FrmMainDashboard`, 3 de Catálogos y 5 Maestros. | Repositorios de Clientes, Modelos, Unidades y validaciones métricas. | Solución `.sln` y primeros 10 formularios funcionales. | `dotnet build` con 0 errores. |
| **S7** | Windows Forms II (**20%**) | Programación de `PermissionGuardService` y formularios de seguridad/auditoría. | Formularios transaccionales (`FrmRentalContractProcess`, `FrmReturnInspectionProcess`, reportes). | Repositorios de procesos transaccionales y enlace de SPs. | 9 formularios restantes y enlace de datos completo. | `dotnet build` con 0 errores y enlace verificado. |
| **S8** | Pruebas y Cierre (**15%**) | Revisión integral de scripts `01` a `12` en orden numérico. | Elaboración de `ManualUsuario.md` y capturas de pantalla. | Programación de `12_Pruebas.sql`, `CasosPrueba.md` y `DocumentoTecnico.md`. | Scripts `01` a `12`, documentación completa y ejecutables. | Batería `01` a `12` limpia + 24 PASSED + Build exitoso. |

---

## 16. GUION RESUELTO PASO A PASO PARA LOS 16 PUNTOS DE LA DEMOSTRACIÓN Y DEFENSA FINAL ANTE EL PROFESOR (SECCIÓN 24)

Este guion describe de forma secuencial y determinista las acciones exactas, comandos de terminal, pantallas de Windows Forms y resultados esperados para responder con éxito a cada uno de los 16 puntos de evaluación durante la defensa técnica:

---

### PUNTO 1: Creación Limpia e Idempotente de la Base de Datos
- **Responsable de Exposición**: Integrante 1 (DBA).
- **Acción Técnica**: Ejecutar en terminal `sqlcmd -S localhost -d master -E -i 02_SQL/01_CrearBase.sql`.
- **Explicación al Profesor**: Demostrar el cierre de conexiones abiertas con `ALTER DATABASE MachineryRentalDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;`, la recreación desde cero, el modo de recuperación `RECOVERY SIMPLE`, la verificación checksum de páginas y la activación de aislamiento por instantáneas (`READ_COMMITTED_SNAPSHOT ON` y `ALLOW_SNAPSHOT_ISOLATION ON`) para alta concurrencia.
- **Resultado Esperado**: Mensaje en consola `Base de datos MachineryRentalDB creada y configurada exitosamente.` con código de salida 0.

---

### PUNTO 2: Creación de las 26 Tablas en 7 Grupos y 48 Llaves Foráneas
- **Responsable de Exposición**: Integrante 1 (DBA).
- **Acción Técnica**: Ejecutar `sqlcmd -S localhost -d MachineryRentalDB -E -i 02_SQL/02_CrearTablas.sql` y `02_SQL/03_Alter_Constraints.sql`.
- **Explicación al Profesor**: Mostrar en SQL Server Management Studio (SSMS) el árbol de las 26 tablas organizadas en los 7 grupos lógicos. Ejecutar la consulta de verificación de constraints:
  ```sql
  SELECT type_desc, COUNT(*) AS TotalConstraints 
  FROM sys.objects 
  WHERE type IN ('PK', 'F', 'C', 'UQ', 'D') 
  GROUP BY type_desc;
  ```
- **Resultado Esperado**: Confirmación de 26 `PRIMARY KEY`, 48 `FOREIGN KEY`, 35 `CHECK`, 26 `UNIQUE` y 74 `DEFAULT` constraints.

---

### PUNTO 3: Demostración de los 8 Cambios Evolutivos con `ALTER TABLE`
- **Responsable de Exposición**: Integrante 1 (DBA).
- **Acción Técnica**: Abrir `02_SQL/03_Alter_Constraints.sql` y proyectar la definición de las columnas y constraints modificados:
  ```sql
  SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH 
  FROM INFORMATION_SCHEMA.COLUMNS 
  WHERE TABLE_NAME = 'RentalContractHeaders' AND COLUMN_NAME = 'DeliveryAddress';
  ```
- **Explicación al Profesor**: Justificar por qué `DeliveryAddress` se amplió a `NVARCHAR(350)` y cómo se agregaron `MaxDiggingDepthMeters`, la verificación de seguro en clientes y la calificación de proveedores en escala `1.00 - 5.00` sin pérdida de datos.
- **Resultado Esperado**: `DeliveryAddress` con tipo `nvarchar` y longitud 350; presencia de `ApprovedBySupervisorId` como llave foránea.

---

### PUNTO 4: Poblado Masivo y Consistencia Métrica de Datos Semilla
- **Responsable de Exposición**: Integrante 2 (WinForms UX & BI Engineer).
- **Acción Técnica**: Ejecutar `sqlcmd -S localhost -d MachineryRentalDB -E -i 02_SQL/04_DatosDemo.sql`.
- **Explicación al Profesor**: Demostrar que los datos semilla cubren 6 catálogos con 10 registros cada uno (60 en total), 5 sucursales, 25 clientes, 20 modelos, 35 unidades físicas, 42 contratos de renta y más de 110 partidas de detalle con unidades métricas explícitas (`kg`, `m`, `L`, `km`, `h`).
- **Resultado Esperado**: Ejecución sin violaciones de integridad referencial y reporte de `COUNT(*)` positivo en las 26 tablas.

---

### PUNTO 5: Ejecución de Consultas Analíticas Avanzadas
- **Responsable de Exposición**: Integrante 2 (WinForms UX & BI Engineer).
- **Acción Técnica**: Abrir `02_SQL/05_Consultas.sql` y ejecutar en vivo la Consulta 08 (Join de 8 tablas) y la Consulta 16 (Operadores de conjuntos `UNION` e `INTERSECT`).
- **Explicación al Profesor**: Desglosar la lógica de optimización del join múltiple entre contratos, clientes, sucursales, empleados, detalles, unidades, modelos y marcas, así como el uso de subconsultas correlacionadas para calcular desviaciones respecto a la tarifa promedio.
- **Resultado Esperado**: Tablas de resultados instantáneas sin bloqueos de tabla.

---

### PUNTO 6: Presentación de Vistas y Funciones Deterministas
- **Responsable de Exposición**: Integrante 1 (DBA) e Integrante 3 (Transactional SQL).
- **Acción Técnica**: Ejecutar en SSMS:
  ```sql
  SELECT * FROM dbo.vw_UnitsPendingPreventiveMaintenance;
  SELECT * FROM dbo.ufn_GetAvailableMachineryByDateRange('2026-11-01', '2026-11-15', 1, 1);
  ```
- **Explicación al Profesor**: Explicar la fórmula de semáforo preventivo que filtra unidades al $\ge 80\%$ de su intervalo de horómetro y la arquitectura de la Inline TVF que descarta máquinas ocupadas por solapamiento de fechas en contratos vigentes.
- **Resultado Esperado**: Retorno de registros clasificados con estatus de servicio y disponibilidad garantizada.

---

### PUNTO 7: Seguridad RBAC y Pruebas con `EXECUTE AS USER`
- **Responsable de Exposición**: Integrante 1 (DBA & Security Architect).
- **Acción Técnica**: Ejecutar el Bloque 5 de `02_SQL/07_Seguridad.sql`:
  ```sql
  EXECUTE AS USER = 'usr_operator_desk';
  DELETE FROM dbo.MachineryCategories WHERE CategoryId = 1;
  REVERT;
  ```
- **Explicación al Profesor**: Demostrar que el operador no tiene permisos de borrado físico sobre catálogos ni acceso de ejecución a procedimientos de modificación de tarifas (`usp_MachineryRateOrDecommissionAdjust`).
- **Resultado Esperado**: Captura del error de seguridad `229` (*DELETE permission was denied*) y retorno limpio con `REVERT`.

---

### PUNTO 8: Seguridad a Nivel de Columna y Bitácora Inmutable
- **Responsable de Exposición**: Integrante 1 (DBA & Security Architect).
- **Acción Técnica**: Ejecutar en SSMS:
  ```sql
  EXECUTE AS USER = 'usr_auditor_readonly';
  SELECT EmployeeId, FullName, MonthlySalary FROM dbo.Employees;
  REVERT;

  EXECUTE AS USER = 'usr_admin_machinery';
  DELETE FROM dbo.AuditLogs;
  REVERT;
  ```
- **Explicación al Profesor**: Evidenciar que la columna `MonthlySalary` está vedada al auditor por `DENY SELECT` y que ni siquiera el rol de administrador (`Role_Admin`) puede borrar filas en `dbo.AuditLogs`.
- **Resultado Esperado**: Error `229` en ambas sentencias, garantizando confidencialidad y no repudio forense.

---

### PUNTO 9: Triggers Multi-Fila Basados en Conjuntos (`SET-BASED`)
- **Responsable de Exposición**: Integrante 3 (Transactional SQL & QA Lead).
- **Acción Técnica**: Ejecutar una actualización simultánea de tarifas sobre 3 modelos en una sola sentencia:
  ```sql
  UPDATE dbo.MachineryModels SET DailyRentalRate = DailyRentalRate + 50.00 WHERE ModelId IN (1, 2, 3);
  SELECT TOP 3 * FROM dbo.AuditLogs WHERE TargetTable = 'MachineryModels' ORDER BY AuditLogId DESC;
  ```
- **Explicación al Profesor**: Mostrar cómo `dbo.trg_MachineryModels_AuditRateChanges` procesó el lote completo insertando exactamente 3 filas en la bitácora sin utilizar cursores ni bucles `WHILE`.
- **Resultado Esperado**: 3 registros generados simultáneamente con el mismo timestamp y los valores previos y nuevos correspondientes.

---

### PUNTO 10: Demostración de Transacción Exitosa de Apertura de Contrato
- **Responsable de Exposición**: Integrante 3 (Transactional SQL & QA Lead).
- **Acción Técnica**: Ejecutar la Sección 2.1 de `02_SQL/11_Transacciones.sql` invocando `dbo.usp_RentalContractCreate`.
- **Explicación al Profesor**: Detallar la creación atómica del contrato `CTR-TX-0001`, la reserva de la unidad 11, el cambio de estado físico a `RENTED` y el registro de la transición en `UnitStatusHistory`.
- **Resultado Esperado**: Salida en consola `TRANSACCIÓN 1 EXITOSA: Contrato creado y unidad 11 bloqueada en RENTED.`

---

### PUNTO 11: Demostración de Transacción Exitosa de Inspección con Daño Mayor
- **Responsable de Exposición**: Integrante 3 (Transactional SQL & QA Lead).
- **Acción Técnica**: Ejecutar la Sección 2.2 de `02_SQL/11_Transacciones.sql` invocando `dbo.usp_ReturnInspectionProcess`.
- **Explicación al Profesor**: Explicar la recepción de la máquina con fuga hidráulica, el cálculo del recargo por horas extras y diésel, el cierre automático del contrato y la apertura de una orden en `MaintenanceOrderHeaders` con paso de la máquina a `MAINT_CORR`.
- **Resultado Esperado**: Salida `TRANSACCIÓN 2 EXITOSA: Unidad canalizada a MAINT_CORR y orden de taller creada.`

---

### PUNTO 12: Demostración de Transacciones Fallidas con `ROLLBACK` Total
- **Responsable de Exposición**: Integrante 3 (Transactional SQL & QA Lead).
- **Acción Técnica**: Ejecutar las Secciones 3.1 y 3.2 de `02_SQL/11_Transacciones.sql` (intento de rentar máquina en taller preventivo e intento de exceder límite de crédito).
- **Explicación al Profesor**: Demostrar que ante el error `50012` o `50013`, el bloque `CATCH` ejecuta `ROLLBACK TRANSACTION` impidiendo la inserción de cabeceras huérfanas en `RentalContractHeaders`.
- **Resultado Esperado**: Mensajes de captura de excepción confirmando que no se crearon registros fantasmas.

---

### PUNTO 13: Batería Completa de los 24 Casos de Prueba Automatizados
- **Responsable de Exposición**: Integrante 3 (Transactional SQL & QA Lead).
- **Acción Técnica**: Ejecutar en terminal `sqlcmd -S localhost -d MachineryRentalDB -E -i 02_SQL/12_Pruebas.sql`.
- **Explicación al Profesor**: Proyectar la tabla resumen con los 24 casos evaluados (`CP-01` a `CP-24`) abarcando operaciones correctas, validaciones de dominio, transacciones fallidas, seguridad RBAC y disparadores multi-fila.
- **Resultado Esperado**: Tabla ejecutiva en consola con `24 de 24 Aprobadas (100% PASSED)`.

---

### PUNTO 14: Inicio de Sesión y Segregación de Roles en Windows Forms
- **Responsable de Exposición**: Integrante 2 (WinForms UX & BI Engineer).
- **Acción Técnica**: Iniciar la aplicación C# desde Visual Studio o ejecutando el binario compilado. En `FrmLogin`, presionar el botón de acceso rápido **'Operador Mostrador'**.
- **Explicación al Profesor**: Demostrar cómo `FrmMainDashboard` adapta sus menús dinámicamente mediante `PermissionGuardService`, deshabilitando el centro de reportes y las opciones de auditoría para el perfil operativo. Cerrar sesión y acceder como **'Administrador General'** para visualizar el acceso total.
- **Resultado Esperado**: Interfaz responsiva y bloqueo visual estricto en concordancia con el rol asignado.

---

### PUNTO 15: Flujo Operativo Maestro-Detalle en la Interfaz Gráfica
- **Responsable de Exposición**: Integrante 2 (WinForms UX & BI Engineer).
- **Acción Técnica**: Navegar a **Operaciones $\rightarrow$ Nuevo Contrato de Renta (`FrmRentalContractProcess`)**.
  - Seleccionar cliente `Constructora y Pavimentos Diamante`.
  - Definir fechas de inicio y término (10 días).
  - Seleccionar una excavadora hidráulica disponible del combo filtrado por fecha.
  - Presionar **'Agregar Unidad al Contrato'** y posteriormente **'Confirmar y Emitir Contrato'**.
- **Explicación al Profesor**: Mostrar el cálculo automático del subtotal, IVA del 16%, flete métrico por distancia y la inserción transaccional mediante el stored procedure.
- **Resultado Esperado**: Mensaje emergente de confirmación con el folio del contrato generado y actualización de la grilla de unidades en renta.

---

### PUNTO 16: Centro de Reportes Ejecutivos y Exportación a CSV
- **Responsable de Exposición**: Integrante 2 (WinForms UX & BI Engineer).
- **Acción Técnica**: Iniciar sesión como Supervisor o Administrador y abrir **Consultas y Reportes $\rightarrow$ Centro de Reportes Ejecutivos (`FrmReportsCenter`)**.
  - Seleccionar la pestaña **'Top Modelos Rentables'**.
  - Visualizar la grilla con ingresos brutos vs costos de taller.
  - Presionar el botón **'Exportar a CSV'** y guardar el archivo en disco. Abrir el archivo CSV generado.
- **Explicación al Profesor**: Explicar la agregación analítica realizada en la vista subyacente y la exportación estructurada con encabezados legibles para análisis contable en Microsoft Excel.
- **Resultado Esperado**: Archivo CSV generado correctamente con datos tabulares limpios y confirmación en pantalla.

---

## 17. ÍNDICE DE CAPTURAS PRINCIPALES (`04_Evidencias/capturas/`) Y CONCLUSIÓN TÉCNICA FINAL (SECCIONES 20.1 Y 25)

### 17.1 Catálogo de Evidencias Visuales en `04_Evidencias/capturas/`
En cumplimiento de la Sección 20 y 20.1 (Punto 15: *Capturas principales*) del documento rector del proyecto final, la carpeta `04_Evidencias/capturas/` incluye las siguientes 8 capturas de alta resolución listas para defensa:

| # | Archivo en `04_Evidencias/capturas/` | Módulo / Evidencia Representada |
| :---: | :--- | :--- |
| **1** | `01_FrmLogin_Autenticacion.png` | Pantalla de Inicio de Sesión (`FrmLogin`) con selector de sucursal y los 4 botones de acceso rápido por rol RBAC (`Role_Admin`, `Role_Supervisor`, `Role_Operator`, `Role_ReadOnly`). |
| **2** | `02_FrmMainDashboard_PanelPrincipal.png` | Panel de Control Principal (`FrmMainDashboard`) con tarjetas KPI en vivo y semáforo de mantenimiento preventivo por horómetro ($\ge 80\%$). |
| **3** | `03_FrmMachineryModels_EspecificacionesMetricas.png` | Catálogo Maestro de Modelos (`FrmMachineryModels`) con especificaciones métricas SI (`kg`, `m`, `L`, `h`) y tablas N:M (`KitMachineryItems`, `ModelCompatibleAttachments`). |
| **4** | `04_FrmRentalContractProcess_MaestroDetalle.png` | Proceso Transaccional Maestro-Detalle 1 (`FrmRentalContractProcess`): disponibilidad por rango de fechas (`TVF`), flete por `km`, crédito disponible y apertura ACID (`usp_RentalContractCreate`). |
| **5** | `05_FrmReturnInspectionProcess_DevolucionYRecargos.png` | Proceso Transaccional Maestro-Detalle 2 (`FrmReturnInspectionProcess`): lectura de horómetro (`h`), déficit de diésel (`L`), severidad de daño y envío automático a taller (`usp_ReturnInspectionProcess`). |
| **6** | `06_FrmReportsCenter_5ReportesEjecutivos.png` | Centro de los 5 Reportes Ejecutivos (`FrmReportsCenter`) con filtros dinámicos y exportación a CSV. |
| **7** | `07_FrmAuditLogViewer_BitacoraInmutable.png` | Visor de Bitácora Inmutable (`FrmAuditLogViewer`) mostrando eventos de triggers multi-fila en `dbo.AuditLogs` y `dbo.UnitStatusHistory`. |
| **8** | `08_SQL_24CasosPrueba_100PctPassed.png` | Evidencia de ejecución en consola de `02_SQL/12_Pruebas.sql` con los 24 casos de prueba aprobados (`24/24 PASSED - 100%`). |

### 17.2 Dictamen Técnico Final
El proyecto integrador `MachineryRentalDB` / `MachineryRentalSystem` satisface con excelencia académica e industrial la totalidad de los requerimientos especificados en el Plan Maestro de 8 Semanas:
1. **Rigor Relacional**: Modelo en Tercera Forma Normal (3FN) con 26 tablas, 48 llaves foráneas y 209 restricciones físicas explícitas.
2. **Robustez Transaccional**: Arquitectura ACID completa con stored procedures parametrizados, funciones deterministas y triggers multi-fila basados en conjuntos.
3. **Ciberseguridad y Auditoría**: Implementación nativa de RBAC, seguridad a nivel de columna y bitácora inmutable contra borrado o manipulación.
4. **Calidad Comprobada**: 100% de éxito en la suite automatizada de 24 casos de prueba y compilación limpia con 0 errores en C# Windows Forms.
