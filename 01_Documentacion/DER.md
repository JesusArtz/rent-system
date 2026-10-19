# DIAGRAMA ENTIDAD-RELACIÓN (DER) Y ARQUITECTURA RELACIONAL
## Sistema Integral de Gestión para Renta de Maquinaria Ligera y Pesada (`MachineryRentalDB`)

> **Documento Técnico de Arquitectura de Datos**  
> **Proyecto Final Integrador — 8 Semanas**  
> **Autor Académico:** Integrante 1 (Subagente DBA & Security Architect)  
> **Base de Datos:** `MachineryRentalDB` | **Motor:** Microsoft SQL Server 2019 / 2022  
> **Total de Tablas:** 26 | **Total de Llaves Foráneas (FK):** 48 | **Forma Normal:** 3FN Estricta  

---

## 1. INTRODUCCIÓN Y METODOLOGÍA DE DISEÑO

El modelo relacional de `MachineryRentalDB` ha sido concebido bajo los principios de la **Tercera Forma Normal (3FN)**, garantizando que cada atributo dependa directa, completa y exclusivamente de la clave primaria de su entidad, eliminando redundancias y anomalías de inserción, actualización o eliminación.

El esquema cubre el ciclo de vida completo de la maquinaria industrial: desde su adquisición y catalogación métrica, pasando por la renta comercial maestro-detalle, la inspección física de retorno con evaluación de daños, hasta el mantenimiento preventivo y correctivo en taller central o talleres externos.

### Métricas y Unidades Estandarizadas en el Modelo:
- **Masa y Capacidad de Carga:** Kilogramos (`kg`) o Toneladas (`t`) en tipo `DECIMAL(10,2)`.
- **Dimensiones Espaciales:** Metros (`m`) para longitud, anchura, altura y profundidad de excavación en tipo `DECIMAL(6,2)`.
- **Fluidos y Tanques:** Litros (`L`) para capacidad de combustible y consumo en tipo `DECIMAL(8,2)`.
- **Horómetros de Operación:** Horas de motor (`h`) en odómetro u horómetro de maquinaria en tipo `DECIMAL(10,2)`.
- **Distancias de Traslado:** Kilómetros (`km`) para fletes en tipo `DECIMAL(8,2)` o `DECIMAL(10,2)`.
- **Importes Monetarios:** Moneda local (`MXN`) en tipo `DECIMAL(18,2)`.

---

## 2. DIAGRAMA ENTIDAD-RELACIÓN (MERMAID)

El siguiente diagrama formaliza las **26 tablas** y las **48 relaciones de llave foránea (FK)** del sistema:

```mermaid
erDiagram

    %% ========================================================================
    %% GRUPO 1: CATÁLOGOS (6 TABLAS)
    %% ========================================================================

    MachineryCategories {
        int CategoryId PK
        varchar CategoryCode UK
        nvarchar CategoryName
        nvarchar Description
        bit RequiresCertifiedOperator
        bit IsActive
        datetime2 CreatedAt
    }

    Brands {
        int BrandId PK
        nvarchar BrandName UK
        nvarchar CountryOfOrigin
        varchar SupportWebsite
        bit IsActive
        datetime2 CreatedAt
    }

    UnitStatuses {
        int UnitStatusId PK
        varchar StatusCode UK
        nvarchar StatusName
        bit IsRentable
        bit RequiresMaintenanceOrder
        char DisplayColorHex
        bit IsActive
    }

    PaymentMethods {
        int PaymentMethodId PK
        varchar MethodCode UK
        nvarchar MethodName
        bit RequiresBankReference
        bit AllowsCreditTerm
        int MaxCreditDays
        bit IsActive
    }

    MaintenanceTypes {
        int MaintenanceTypeId PK
        varchar TypeCode UK
        nvarchar TypeName
        bit IsPreventive
        decimal StandardIntervalHours
        decimal EstimatedDurationHours
        decimal BaseLaborCost
        bit IsActive
    }

    DamageSeverityLevels {
        int SeverityLevelId PK
        varchar SeverityCode UK
        nvarchar SeverityName
        decimal SurchargePercentage
        decimal FixedPenaltyFee
        bit RequiresImmediateMaintenance
        bit BlocksUnitAvailability
        bit IsActive
    }

    %% ========================================================================
    %% GRUPO 2: ENTIDADES MAESTRAS (6 TABLAS)
    %% ========================================================================

    Branches {
        int BranchId PK
        varchar BranchCode UK
        nvarchar BranchName
        nvarchar City
        nvarchar StateName
        nvarchar AddressLine
        varchar Phone
        decimal YardAreaSquareMeters
        int MaxUnitCapacity
        bit IsActive
        datetime2 CreatedAt
    }

    Employees {
        int EmployeeId PK
        varchar EmployeeNumber UK
        nvarchar FirstName
        nvarchar LastName
        varchar Email UK
        varchar Phone
        nvarchar JobTitle
        int BranchId FK
        int SupervisorId FK
        date HireDate
        decimal MonthlySalary
        varchar LoginUsername UK
        varchar PasswordHash
        varchar SqlRoleName
        bit IsActive
        datetime2 CreatedAt
    }

    Customers {
        int CustomerId PK
        varchar CustomerCode UK
        varchar CustomerType
        nvarchar LegalName
        varchar TaxId UK
        nvarchar ContactName
        varchar Email UK
        varchar Phone
        nvarchar AddressLine
        decimal CreditLimit
        decimal DiscountPercentage
        int PreferredPaymentMethodId FK
        int RegisteredBranchId FK
        bit HasInsurancePolicyVerified
        bit IsActive
        datetime2 CreatedAt
    }

    Suppliers {
        int SupplierId PK
        varchar SupplierCode UK
        nvarchar CompanyName
        varchar TaxId UK
        nvarchar ContactName
        varchar Email
        varchar Phone
        nvarchar AddressLine
        int PaymentMethodId FK
        int LeadTimeDays
        decimal RatingScore
        bit IsActive
        datetime2 CreatedAt
    }

    MachineryModels {
        int ModelId PK
        varchar ModelCode UK
        nvarchar ModelName
        int CategoryId FK
        int BrandId FK
        varchar PowerSource
        decimal OperatingWeightKg
        decimal LengthMeters
        decimal WidthMeters
        decimal HeightMeters
        decimal FuelTankCapacityLiters
        decimal MaxLoadCapacityKg
        decimal MaxDiggingDepthMeters
        decimal DailyRentalRate
        decimal HourlyRentalRate
        decimal SecurityDepositAmount
        decimal MaintenanceIntervalHours
        bit IsAttachmentOrKit
        bit IsActive
        datetime2 CreatedAt
    }

    MachineryUnits {
        int UnitId PK
        varchar UnitInternalCode UK
        varchar SerialNumber UK
        int ModelId FK
        int UnitStatusId FK
        int CurrentBranchId FK
        int ManufactureYear
        date AcquisitionDate
        decimal AcquisitionCost
        decimal CurrentHourMeter
        decimal LastMaintenanceHourMeter
        decimal CurrentOdometerKm
        decimal CurrentFuelLevelLiters
        varchar GpsTrackerId
        bit IsActive
        datetime2 CreatedAt
    }

    %% ========================================================================
    %% GRUPO 3: ENCABEZADOS DE PROCESOS (4 TABLAS)
    %% ========================================================================

    RentalContractHeaders {
        int ContractId PK
        varchar ContractFolio UK
        int CustomerId FK
        int BranchId FK
        int EmployeeId FK
        int PaymentMethodId FK
        datetime2 ContractDate
        date ScheduledStartDate
        date ScheduledEndDate
        datetime2 ActualClosedDate
        nvarchar DeliveryAddress
        decimal DeliveryDistanceKm
        decimal TransportFee
        decimal DepositAmount
        decimal SubtotalAmount
        decimal DiscountAmount
        decimal TaxAmount
        decimal AdditionalChargesAmount
        decimal TotalAmount
        varchar ContractStatus
        int ApprovedBySupervisorId FK
        nvarchar CancellationReason
        nvarchar Notes
    }

    ReturnInspectionHeaders {
        int InspectionId PK
        varchar InspectionFolio UK
        int ContractId FK
        int BranchId FK
        int InspectorEmployeeId FK
        datetime2 InspectionDate
        int LateReturnDays
        decimal LateReturnPenaltyAmount
        decimal TotalFuelDeficitLiters
        decimal FuelRefillChargeAmount
        decimal TotalDamageChargeAmount
        decimal TotalExtraChargeAmount
        decimal DepositRefundedAmount
        varchar InspectionResultStatus
        nvarchar InspectorComments
    }

    MaintenanceOrderHeaders {
        int MaintenanceOrderId PK
        varchar OrderFolio UK
        int UnitId FK
        int MaintenanceTypeId FK
        int TechnicianEmployeeId FK
        int SupplierId FK
        int OriginInspectionId FK
        datetime2 OpenedDate
        date ScheduledCompletionDate
        datetime2 ActualCompletionDate
        decimal HourMeterAtEntry
        decimal HourMeterAtExit
        decimal LaborCost
        decimal PartsCost
        decimal TotalMaintenanceCost
        varchar OrderStatus
        nvarchar TechnicalDiagnosis
    }

    PurchaseOrderHeaders {
        int PurchaseOrderId PK
        varchar PurchaseFolio UK
        int SupplierId FK
        int BranchId FK
        int BuyerEmployeeId FK
        int PaymentMethodId FK
        datetime2 OrderDate
        date ExpectedDeliveryDate
        date ReceivedDate
        decimal SubtotalAmount
        decimal TaxAmount
        decimal TotalPurchaseAmount
        varchar OrderStatus
        nvarchar Notes
    }

    %% ========================================================================
    %% GRUPO 4: DETALLES DE PROCESOS (4 TABLAS)
    %% ========================================================================

    RentalContractDetails {
        int ContractDetailId PK
        int ContractId FK
        int UnitId FK
        int RentalDays
        decimal AppliedDailyRate
        decimal IncludedHoursPerDay
        decimal StartHourMeter
        decimal EndHourMeter
        decimal DispatchedFuelLiters
        decimal LineDepositAmount
        decimal LineSubtotal
        bit IsReturned
    }

    ReturnInspectionDetails {
        int InspectionDetailId PK
        int InspectionId FK
        int UnitId FK
        int SeverityLevelId FK
        decimal ReturnedHourMeter
        decimal HoursUsed
        decimal ExcessHours
        decimal ExcessHoursCharge
        decimal ReturnedFuelLiters
        decimal FuelDeficitLiters
        decimal ReturnedOdometerKm
        nvarchar DamageDescription
        decimal EstimatedRepairCost
        decimal TotalLineExtraCharge
        bit SendToMaintenance
    }

    MaintenanceOrderDetails {
        int MaintenanceDetailId PK
        int MaintenanceOrderId FK
        nvarchar TaskOrPartDescription
        varchar ItemType
        decimal Quantity
        varchar MetricUnitCode
        decimal UnitCost
        decimal LineTotalCost
        bit IsCompleted
    }

    PurchaseOrderDetails {
        int PurchaseDetailId PK
        int PurchaseOrderId FK
        int ModelId FK
        int OrderedQuantity
        int ReceivedQuantity
        decimal UnitCost
        decimal TaxRatePercentage
        decimal LineSubtotal
        decimal LineTotal
    }

    %% ========================================================================
    %% GRUPO 5: RELACIONES N:M Y COMBOS (3 TABLAS)
    %% ========================================================================

    KitMachineryItems {
        int KitItemId PK
        int KitModelId FK
        int ComponentModelId FK
        int ComponentQuantity
        decimal BundleDiscountPercentage
        bit IsMandatoryComponent
        datetime2 CreatedAt
    }

    ModelCompatibleAttachments {
        int CompatibilityId PK
        int BaseModelId FK
        int AttachmentModelId FK
        decimal MaxHydraulicFlowLitersPerMin
        int InstallationTimeMinutes
        nvarchar SafetyNotes
        bit IsVerified
    }

    UserRoles {
        int UserRoleId PK
        int EmployeeId FK
        int BranchId FK
        varchar RoleName
        bit CanApproveDiscounts
        decimal MaxAllowedDiscountPct
        int GrantedByEmployeeId FK
        datetime2 AssignedAt
        bit IsActive
    }

    %% ========================================================================
    %% GRUPO 6: AUDITORÍA E HISTORIAL (2 TABLAS)
    %% ========================================================================

    AuditLogs {
        bigint AuditLogId PK
        datetime2 EventDateTime
        nvarchar SqlLoginName
        int EmployeeId FK
        nvarchar TargetTable
        varchar OperationType
        varchar AffectedRecordId
        nvarchar OldValues
        nvarchar NewValues
        nvarchar HostName
    }

    UnitStatusHistory {
        bigint StatusHistoryId PK
        int UnitId FK
        int PreviousStatusId FK
        int NewStatusId FK
        int ChangedByEmployeeId FK
        datetime2 ChangedAt
        decimal HourMeterSnapshot
        nvarchar ChangeReason
    }

    %% ========================================================================
    %% GRUPO 7: CONFIGURACIÓN (1 TABLA)
    %% ========================================================================

    SystemConfigurations {
        int ConfigId PK
        varchar ConfigKey UK
        nvarchar ConfigValue
        varchar DataType
        varchar MetricUnit
        nvarchar Description
        int UpdatedByEmployeeId FK
        datetime2 UpdatedAt
    }

    %% ========================================================================
    %% RELACIONES FORMALES (48 FOREIGN KEYS)
    %% ========================================================================

    %% Grupo 2 -> Catálogos y Maestros
    Branches ||--o{ Employees : "FK_Employees_Branches"
    Employees ||--o{ Employees : "FK_Employees_Supervisors"
    PaymentMethods ||--o{ Customers : "FK_Customers_PaymentMethods"
    Branches ||--o{ Customers : "FK_Customers_Branches"
    PaymentMethods ||--o{ Suppliers : "FK_Suppliers_PaymentMethods"
    MachineryCategories ||--o{ MachineryModels : "FK_MachineryModels_MachineryCategories"
    Brands ||--o{ MachineryModels : "FK_MachineryModels_Brands"
    MachineryModels ||--o{ MachineryUnits : "FK_MachineryUnits_MachineryModels"
    UnitStatuses ||--o{ MachineryUnits : "FK_MachineryUnits_UnitStatuses"
    Branches ||--o{ MachineryUnits : "FK_MachineryUnits_Branches"

    %% Grupo 3 -> Encabezados de Procesos
    Customers ||--o{ RentalContractHeaders : "FK_RentalContractHeaders_Customers"
    Branches ||--o{ RentalContractHeaders : "FK_RentalContractHeaders_Branches"
    Employees ||--o{ RentalContractHeaders : "FK_RentalContractHeaders_Employees"
    PaymentMethods ||--o{ RentalContractHeaders : "FK_RentalContractHeaders_PaymentMethods"
    Employees ||--o{ RentalContractHeaders : "FK_RentalContractHeaders_ApprovedByEmployees"

    RentalContractHeaders ||--o{ ReturnInspectionHeaders : "FK_ReturnInspectionHeaders_Contracts"
    Branches ||--o{ ReturnInspectionHeaders : "FK_ReturnInspectionHeaders_Branches"
    Employees ||--o{ ReturnInspectionHeaders : "FK_ReturnInspectionHeaders_Inspectors"

    MachineryUnits ||--o{ MaintenanceOrderHeaders : "FK_MaintenanceOrderHeaders_MachineryUnits"
    MaintenanceTypes ||--o{ MaintenanceOrderHeaders : "FK_MaintenanceOrderHeaders_MaintenanceTypes"
    Employees ||--o{ MaintenanceOrderHeaders : "FK_MaintenanceOrderHeaders_Technicians"
    Suppliers ||--o{ MaintenanceOrderHeaders : "FK_MaintenanceOrderHeaders_Suppliers"
    ReturnInspectionHeaders ||--o{ MaintenanceOrderHeaders : "FK_MaintenanceOrderHeaders_Inspections"

    Suppliers ||--o{ PurchaseOrderHeaders : "FK_PurchaseOrderHeaders_Suppliers"
    Branches ||--o{ PurchaseOrderHeaders : "FK_PurchaseOrderHeaders_Branches"
    Employees ||--o{ PurchaseOrderHeaders : "FK_PurchaseOrderHeaders_Buyers"
    PaymentMethods ||--o{ PurchaseOrderHeaders : "FK_PurchaseOrderHeaders_PaymentMethods"

    %% Grupo 4 -> Detalles de Procesos
    RentalContractHeaders ||--o{ RentalContractDetails : "FK_RentalContractDetails_ContractHeaders"
    MachineryUnits ||--o{ RentalContractDetails : "FK_RentalContractDetails_MachineryUnits"

    ReturnInspectionHeaders ||--o{ ReturnInspectionDetails : "FK_ReturnInspectionDetails_Inspections"
    MachineryUnits ||--o{ ReturnInspectionDetails : "FK_ReturnInspectionDetails_MachineryUnits"
    DamageSeverityLevels ||--o{ ReturnInspectionDetails : "FK_ReturnInspectionDetails_SeverityLevels"

    MaintenanceOrderHeaders ||--o{ MaintenanceOrderDetails : "FK_MaintenanceOrderDetails_Orders"

    PurchaseOrderHeaders ||--o{ PurchaseOrderDetails : "FK_PurchaseOrderDetails_Orders"
    MachineryModels ||--o{ PurchaseOrderDetails : "FK_PurchaseOrderDetails_MachineryModels"

    %% Grupo 5 -> Relaciones N:M y Roles
    MachineryModels ||--o{ KitMachineryItems : "FK_KitMachineryItems_KitModels"
    MachineryModels ||--o{ KitMachineryItems : "FK_KitMachineryItems_ComponentModels"

    MachineryModels ||--o{ ModelCompatibleAttachments : "FK_ModelCompatibleAttachments_BaseModels"
    MachineryModels ||--o{ ModelCompatibleAttachments : "FK_ModelCompatibleAttachments_AttachmentModels"

    Employees ||--o{ UserRoles : "FK_UserRoles_Employees"
    Branches ||--o{ UserRoles : "FK_UserRoles_Branches"
    Employees ||--o{ UserRoles : "FK_UserRoles_GrantedByEmployees"

    %% Grupo 6 -> Auditoría e Historial
    Employees ||--o{ AuditLogs : "FK_AuditLogs_Employees"
    MachineryUnits ||--o{ UnitStatusHistory : "FK_UnitStatusHistory_MachineryUnits"
    UnitStatuses ||--o{ UnitStatusHistory : "FK_UnitStatusHistory_PreviousStatuses"
    UnitStatuses ||--o{ UnitStatusHistory : "FK_UnitStatusHistory_NewStatuses"
    Employees ||--o{ UnitStatusHistory : "FK_UnitStatusHistory_ChangedByEmployees"

    %% Grupo 7 -> Configuración
    Employees ||--o{ SystemConfigurations : "FK_SystemConfigurations_Employees"
```

---

## 3. ARQUITECTURA DE LAS 26 TABLAS EN 7 GRUPOS FUNCIONALES

El modelo se descompone en 7 subsistemas acoplados holísticamente:

### 3.1 Grupo 1: Catálogos Maestros Paramétricos (6 Tablas)
Tablas base que definen taxonomías y reglas de operación:
1. `MachineryCategories`: Familias de equipo (Excavación, Compactación, Elevación, etc.) y flag de requerimiento de operador certificado.
2. `Brands`: Fabricantes globales de maquinaria (Caterpillar, Komatsu, Bobcat, etc.) y portal web de soporte.
3. `UnitStatuses`: Estados finitos de las unidades físicas (`AVAILABLE`, `RENTED`, `MAINT_PREV`, `MAINT_CORR`, `DECOMMISSIONED`, etc.).
4. `PaymentMethods`: Medios de cobro y pago (Transferencia, Tarjeta, Cheque, Crédito Comercial) y plazos máximos.
5. `MaintenanceTypes`: Tipos de servicio mecánico (Preventivo 250h, Correctivo Mayor, Overhaul de Motor) y costo base de mano de obra.
6. `DamageSeverityLevels`: Catálogo pericial de severidad de daños (Sin Daño, Menor, Mayor, Pérdida Total), porcentaje de recargo y multas fijas.

### 3.2 Grupo 2: Entidades Maestras del Negocio (6 Tablas)
Actores operativos e inventario central de la empresa:
7. `Branches`: Sucursales físicas, patios de resguardo, capacidad física de almacenamiento y superficie en $m^2$.
8. `Employees`: Personal de la compañía (técnicos, inspectores, ejecutivos de venta, supervisores y administradores).
9. `Customers`: Personas físicas y morales arrendatarias, límite de crédito comercial, descuento asignado y verificación de póliza de seguro.
10. `Suppliers`: Fabricantes de refacciones, distribuidores de combustible y talleres externos certificados con calificación de 1.00 a 5.00.
11. `MachineryModels`: Especificaciones técnicas de ingeniería por modelo (peso operativo en `kg`, dimensiones en `m`, capacidad de combustible en `L`, tarifas diarias y depósito en garantía).
12. `MachineryUnits`: Activos fijos serializados individuales con número de serie único, código interno, horómetro en `h`, odómetro en `km`, combustible actual y rastreador GPS.

### 3.3 Grupo 3: Encabezados de Procesos Transaccionales (4 Tablas)
Documentos maestros que registran las cabeceras de transacciones operativas:
13. `RentalContractHeaders`: Contratos de arrendamiento comercial, clientes, fechas programadas, tarifas de flete, depósito y estatus (`Draft`, `Active`, `Completed`, `Cancelled`, `Overdue`).
14. `ReturnInspectionHeaders`: Actas de inspección física y peritaje de devolución, retrasos en días, combustible faltante, daños y liquidación de fianza.
15. `MaintenanceOrderHeaders`: Órdenes de trabajo para mantenimiento preventivo o correctivo derivadas de inspección o ciclo de horómetro.
16. `PurchaseOrderHeaders`: Órdenes de abastecimiento y adquisición de maquinaria o refacciones a proveedores.

### 3.4 Grupo 4: Detalles de Procesos Transaccionales (4 Tablas)
Tablas dependientes que desglosan líneas específicas por unidad, tarea o refacción:
17. `RentalContractDetails`: Unidades individuales asignadas al contrato, días de renta, tarifa pactada, horas diarias incluidas, horómetro inicial y de cierre.
18. `ReturnInspectionDetails`: Diagnóstico pericial por unidad devuelta, horómetro final, horas de sobreuso, déficit de diésel en litros y evaluación de averías.
19. `MaintenanceOrderDetails`: Refacciones, lubricantes (litros) y mano de obra (horas) consumidas en cada orden de taller.
20. `PurchaseOrderDetails`: Líneas de compra de modelos o aditamentos con cantidad ordenada, recibida, costo unitario e IVA.

### 3.5 Grupo 5: Relaciones Muchos a Muchos (N:M) y Paquetes de Obra (3 Tablas)
Modelado de compatibilidades, paquetes comerciales y roles de usuario:
21. `KitMachineryItems`: Combos de obra civil donde un modelo principal empaqueta aditamentos u otros modelos con descuento en paquete.
22. `ModelCompatibleAttachments`: Matriz de compatibilidad física entre máquinas base y aditamentos hidráulicos (flujo en L/min y tiempo de montaje).
23. `UserRoles`: Matriz de segregación de funciones asignando roles de seguridad (`Role_Admin`, `Role_Supervisor`, etc.) a empleados por sucursal.

### 3.6 Grupo 6: Auditoría Forense e Historial de Estados (2 Tablas)
Rastreo inmutable de transacciones y estados:
24. `AuditLogs`: Bitácora inmutable del sistema que registra de forma forense eventos `INSERT`, `UPDATE`, `DELETE`, `ADJUSTMENT` y `CANCELLATION`.
25. `UnitStatusHistory`: Historial cronológico de cambios de estado de cada unidad física con captura del horómetro al momento de la transición.

### 3.7 Grupo 7: Configuración Global del Sistema (1 Tabla)
26. `SystemConfigurations`: Parámetros operativos y fiscales del negocio (IVA 16%, horas incluidas 8h/día, precio de diésel por litro, flete por km).

---

## 4. ANÁLISIS DE CARDINALIDADES Y RELACIONES CRÍTICAS

### 4.1 Cardinalidades 1:N (Uno a Varios)
- Un **Cliente** (`Customers`) puede poseer múltiples **Contratos de Renta** (`RentalContractHeaders`), pero cada contrato pertenece a un único cliente.
- Una **Sucursal** (`Branches`) resguarda múltiples **Unidades** (`MachineryUnits`) y empleados.
- Un **Contrato de Renta** (`RentalContractHeaders`) contiene de 1 a N líneas de detalle (`RentalContractDetails`), conformando una relación compuesta indivisible.

### 4.2 Cardinalidades N:M Resueltas Mediante Tablas Intermedias
- **Modelos y Componentes de Kit (`KitMachineryItems`):** Un modelo de maquinaria puede empaquetar múltiples modelos componentes, y un componente puede pertenecer a varios kits. Se resuelve mediante la tabla intermedia con clave compuesta única `(KitModelId, ComponentModelId)`.
- **Modelos y Aditamentos (`ModelCompatibleAttachments`):** Un modelo base puede aceptar múltiples aditamentos, y un aditamento puede montarse en diversos modelos base. Resuelto mediante la intermedia con clave compuesta única `(BaseModelId, AttachmentModelId)`.
- **Empleados y Sucursales (`UserRoles`):** Un empleado puede desempeñar diferentes roles de gestión en distintas sucursales. Resuelto mediante `(EmployeeId, BranchId, RoleName)`.

### 4.3 Relaciones Auto-Referenciales (Jerarquías Unarias)
- **Estructura Organizacional de Empleados:** `Employees.SupervisorId` es una llave foránea que apunta a `Employees.EmployeeId`, permitiendo modelar árboles jerárquicos de subordinación dentro de la misma tabla.
- **Prohibición de Auto-Referencia en Kits y Aditamentos:** En `KitMachineryItems` y `ModelCompatibleAttachments`, las restricciones `CK_KitMachineryItems_NoSelfReference` y `CK_ModelCompatibleAttachments_NoSelfReference` prohíben estrictamente que un modelo sea componente o aditamento de sí mismo (`KitModelId <> ComponentModelId` y `BaseModelId <> AttachmentModelId`).

---

## 5. CUMPLIMIENTO DE FORMAS NORMALES (1FN, 2FN Y 3FN)

### 5.1 Primera Forma Normal (1FN)
- **Atomicidad de Atributos:** Todas las columnas contienen valores escalares indivisibles. No existen grupos repetitivos ni listas concatenadas (e.g., nombres y apellidos se encuentran separados en `FirstName` y `LastName`, teléfonos y correos en campos atómicos).
- **Existencia de Clave Primaria:** Cada una de las 26 tablas posee una clave primaria formal explícita (`PK_`) con índice agrupado (`CLUSTERED`).

### 5.2 Segunda Forma Normal (2FN)
- **Dependencia Funcional Completa:** Cumplida la 1FN, ningún atributo no clave depende de un subconjunto de una clave primaria compuesta. En tablas intermedias como `RentalContractDetails`, `ReturnInspectionDetails` y `KitMachineryItems`, se optó por claves primarias subrogadas (`IDENTITY(1,1)`) reforzadas con restricciones `UNIQUE` sobre el par de negocio, garantizando que todos los atributos dependan exclusivamente de la clave.

### 5.3 Tercera Forma Normal (3FN)
- **Ausencia de Dependencias Transitivas:** Ninguna columna no clave depende funcionalmente de otra columna no clave. Por ejemplo:
  - Los datos del fabricante (`CountryOfOrigin`, `SupportWebsite`) no se repiten en `MachineryModels`, sino que se aíslan en `Brands`.
  - Los datos de tarifas y especificaciones físicas no se duplican en las unidades serializadas (`MachineryUnits`), sino que residen en `MachineryModels`.
  - Las penalizaciones y cargos adicionales en contratos no se calculan de manera inconsistente en la cabecera, sino que derivan de las líneas periciales de `ReturnInspectionDetails` mediante procedimientos y funciones normalizadas (`ufn_CalculateContractTotalSurcharges`).

---

## 6. SÍNTESIS DE INTEGRIDAD REFERENCIAL Y EVOLUCIÓN DEL ESQUEMA

- **Llaves Foráneas Base (47 FK):** Inicialmente establecidas en `02_CrearTablas.sql`.
- **Llave Foránea Evolutiva (#48):** Incorporada en `03_Alter_Constraints.sql` mediante:
  ```sql
  ALTER TABLE dbo.RentalContractHeaders 
      ADD CONSTRAINT FK_RentalContractHeaders_ApprovedByEmployees 
      FOREIGN KEY (ApprovedBySupervisorId) REFERENCES dbo.Employees(EmployeeId);
  ```
- **Integridad y Políticas de Eliminación:** Todas las llaves foráneas operan bajo la política de restricción estricta (`NO ACTION` por defecto de SQL Server), impidiendo la eliminación física accidental de catálogos o entidades maestras que cuenten con referencias vivas o históricas, reforzado por el rol `DENY DELETE` en el subsistema de seguridad.
