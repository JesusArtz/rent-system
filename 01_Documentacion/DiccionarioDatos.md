# DICCIONARIO DE DATOS TÉCNICO Y ESPECIFICACIÓN DE CAMPOS
## Base de Datos Central: `MachineryRentalDB`

> **Documento Técnico de Ingeniería de Software**  
> **Proyecto Final Integrador — 8 Semanas**  
> **Autor Académico:** Integrante 1 (Subagente DBA & Security Architect)  
> **Versión del Esquema:** 2.0 (Incluye 8 modificaciones evolutivas de `03_Alter_Constraints.sql`)  
> **Total de Tablas Documentadas:** 26  

---

## ÍNDICE DE TABLAS POR GRUPO FUNCIONAL

1. **Grupo 1: Catálogos (6 Tablas)**
   - [1.1 dbo.MachineryCategories](#11-dbomachinerycategories)
   - [1.2 dbo.Brands](#12-dbobrands)
   - [1.3 dbo.UnitStatuses](#13-dbounitstatuses)
   - [1.4 dbo.PaymentMethods](#14-dbopaymentmethods)
   - [1.5 dbo.MaintenanceTypes](#15-dbomaintenancetypes)
   - [1.6 dbo.DamageSeverityLevels](#16-dbodamageseveritylevels)
2. **Grupo 2: Entidades Maestras (6 Tablas)**
   - [2.1 dbo.Branches](#21-dbobranches)
   - [2.2 dbo.Employees](#22-dboemployees)
   - [2.3 dbo.Customers](#23-dbocustomers)
   - [2.4 dbo.Suppliers](#24-dbosuppliers)
   - [2.5 dbo.MachineryModels](#25-dbomachinerymodels)
   - [2.6 dbo.MachineryUnits](#26-dbomachineryunits)
3. **Grupo 3: Encabezados de Procesos (4 Tablas)**
   - [3.1 dbo.RentalContractHeaders](#31-dborentalcontractheaders)
   - [3.2 dbo.ReturnInspectionHeaders](#32-dboreturninspectionheaders)
   - [3.3 dbo.MaintenanceOrderHeaders](#33-dbomaintenanceorderheaders)
   - [3.4 dbo.PurchaseOrderHeaders](#34-dbopurchaseorderheaders)
4. **Grupo 4: Detalles de Procesos (4 Tablas)**
   - [4.1 dbo.RentalContractDetails](#41-dborentalcontractdetails)
   - [4.2 dbo.ReturnInspectionDetails](#42-dboreturninspectiondetails)
   - [4.3 dbo.MaintenanceOrderDetails](#43-dbomaintenanceorderdetails)
   - [4.4 dbo.PurchaseOrderDetails](#44-dbopurchaseorderdetails)
5. **Grupo 5: Relaciones N:M y Soporte (3 Tablas)**
   - [5.1 dbo.KitMachineryItems](#51-dbokitmachineryitems)
   - [5.2 dbo.ModelCompatibleAttachments](#52-dbomodelcompatibleattachments)
   - [5.3 dbo.UserRoles](#53-dbouserroles)
6. **Grupo 6: Auditoría e Historial (2 Tablas)**
   - [6.1 dbo.AuditLogs](#61-dboauditlogs)
   - [6.2 dbo.UnitStatusHistory](#62-dbounitstatushistory)
7. **Grupo 7: Configuración del Sistema (1 Tabla)**
   - [7.1 dbo.SystemConfigurations](#71-dbosystemconfigurations)

---

## 1. GRUPO 1: CATÁLOGOS MAESTROS (6 TABLAS)

### 1.1 `dbo.MachineryCategories`
Catálogo de familias operativas y grupos de maquinaria de la flota.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `CategoryId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_MachineryCategories` | Identificador único autoincremental de categoría | `1`, `2`, `3` |
| `CategoryCode` | `VARCHAR(15)` | NOT NULL | Ninguno | `UQ_MachineryCategories_CategoryCode` | Código alfanumérico único estandarizado | `'CAT-EXCAV'`, `'CAT-COMPACT'` |
| `CategoryName` | `NVARCHAR(80)` | NOT NULL | Ninguno | Ninguno | Nombre comercial y técnico de la familia de equipo | `N'Excavación y Movimiento de Tierras'` |
| `Description` | `NVARCHAR(250)` | NULL | Ninguno | Ninguno | Alcance operativo y tipo de aplicaciones recomendadas | `N'Maquinaria pesada para desmonte y zanjado'` |
| `RequiresCertifiedOperator` | `BIT` | NOT NULL | `DF_MachineryCategories_RequiresCertifiedOperator (0)` | Ninguno | Indica si la maquinaria exige operador con certificación DC-3 | `1` (Verdadero), `0` (Falso) |
| `IsActive` | `BIT` | NOT NULL | `DF_MachineryCategories_IsActive (1)` | Ninguno | Bandera de activación lógica para bajas lógicas | `1` (Activo), `0` (Inactivo) |
| `CreatedAt` | `DATETIME2(0)` | NOT NULL | `DF_MachineryCategories_CreatedAt (SYSDATETIME())` | Ninguno | Marca temporal exacta de registro del registro | `'2026-01-01 08:00:00'` |

---

### 1.2 `dbo.Brands`
Catálogo de fabricantes y marcas globales de maquinaria industrial y ligera.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `BrandId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_Brands` | Identificador único del fabricante | `1`, `2` |
| `BrandName` | `NVARCHAR(80)` | NOT NULL | Ninguno | `UQ_Brands_BrandName` | Nombre registrado del fabricante comercial | `N'Caterpillar'`, `N'Komatsu'` |
| `CountryOfOrigin` | `NVARCHAR(60)` | NOT NULL | Ninguno | Ninguno | País de origen de la matriz del fabricante | `N'Estados Unidos'`, `N'Japón'` |
| `SupportWebsite` | `VARCHAR(150)` | NULL | Ninguno | Ninguno | Enlace al portal técnico de servicio y garantías | `'https://www.cat.com'` |
| `IsActive` | `BIT` | NOT NULL | `DF_Brands_IsActive (1)` | Ninguno | Estado lógico del catálogo | `1` (Activo), `0` (Inactivo) |
| `CreatedAt` | `DATETIME2(0)` | NOT NULL | `DF_Brands_CreatedAt (SYSDATETIME())` | Ninguno | Fecha y hora de alta en catálogo | `'2026-01-01 08:00:00'` |

---

### 1.3 `dbo.UnitStatuses`
Estados finitos del ciclo operativo de las máquinas individuales.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `UnitStatusId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_UnitStatuses` | Identificador único del estado | `1`, `2`, `3` |
| `StatusCode` | `VARCHAR(20)` | NOT NULL | Ninguno | `UQ_UnitStatuses_StatusCode` | Código inmutable consumido en lógica de negocio | `'AVAILABLE'`, `'RENTED'`, `'MAINT_CORR'` |
| `StatusName` | `NVARCHAR(60)` | NOT NULL | Ninguno | Ninguno | Descripción en español para visualización en UI | `N'Disponible en Patio'`, `N'En Renta Activa'` |
| `IsRentable` | `BIT` | NOT NULL | Ninguno | Ninguno | Determina si la unidad es elegible para nuevo contrato | `1` (Disponible), `0` (No disponible) |
| `RequiresMaintenanceOrder`| `BIT` | NOT NULL | Ninguno | Ninguno | Indica si el estado exige apertura de orden de taller | `1` (Requiere orden), `0` (No requiere) |
| `DisplayColorHex` | `CHAR(7)` | NOT NULL | Ninguno | Ninguno | Código hexadecimal de color para semáforo visual en grillas | `'#28A745'` (Verde), `'#DC3545'` (Rojo) |
| `IsActive` | `BIT` | NOT NULL | `DF_UnitStatuses_IsActive (1)` | Ninguno | Estado del registro en catálogo | `1` (Activo) |

---

### 1.4 `dbo.PaymentMethods`
Modalidades de pago admitidas en contratos comerciales y compras.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `PaymentMethodId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_PaymentMethods` | Identificador único del método de pago | `1`, `2`, `3` |
| `MethodCode` | `VARCHAR(20)` | NOT NULL | Ninguno | `UQ_PaymentMethods_MethodCode` | Clave interna del método de pago | `'TRANSFER'`, `'CREDIT_30'`, `'CASH'` |
| `MethodName` | `NVARCHAR(60)` | NOT NULL | Ninguno | Ninguno | Nombre descriptivo del método de pago | `N'Transferencia Interbancaria SPEI'` |
| `RequiresBankReference`| `BIT` | NOT NULL | Ninguno | Ninguno | Obligatoriedad de capturar folio o rastreo bancario | `1` (Obligatorio), `0` (No aplica) |
| `AllowsCreditTerm` | `BIT` | NOT NULL | Ninguno | Ninguno | Indica si otorga plazo de crédito comercial | `1` (Acepta crédito), `0` (Contado) |
| `MaxCreditDays` | `INT` | NOT NULL | Ninguno | `CK_PaymentMethods_MaxCreditDays_NonNegative` | Plazo máximo de crédito comercial en días naturales | `0` (Contado), `30`, `60` días ($\ge 0$) |
| `IsActive` | `BIT` | NOT NULL | `DF_PaymentMethods_IsActive (1)` | Ninguno | Vigencia del método de pago | `1` (Activo) |

---

### 1.5 `dbo.MaintenanceTypes`
Catálogo de servicios de mantenimiento preventivo, correctivo y overhaul.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `MaintenanceTypeId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_MaintenanceTypes` | Identificador del tipo de mantenimiento | `1`, `2` |
| `TypeCode` | `VARCHAR(20)` | NOT NULL | Ninguno | `UQ_MaintenanceTypes_TypeCode` | Clave alfanumérica del servicio | `'PM-250'`, `'CORR-HIDR'`, `'OVERHAUL'` |
| `TypeName` | `NVARCHAR(80)` | NOT NULL | Ninguno | Ninguno | Título técnico del servicio | `N'Mantenimiento Preventivo 250 Horas'` |
| `IsPreventive` | `BIT` | NOT NULL | Ninguno | Ninguno | `1` si es rutinario por horómetro, `0` si es correctivo | `1` (Preventivo), `0` (Correctivo) |
| `StandardIntervalHours`| `DECIMAL(10,2)` | NULL | Ninguno | `CK_MaintenanceTypes_HoursAndCost_Positive` | Intervalo de disparo en horas de motor (h) | `250.00` h, `500.00` h, `NULL` |
| `EstimatedDurationHours`| `DECIMAL(6,2)` | NOT NULL | Ninguno | `CK_MaintenanceTypes_HoursAndCost_Positive` | Duración estimada de estancia en taller en horas (h) | `4.50` h, `12.00` h ($> 0$) |
| `BaseLaborCost` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_MaintenanceTypes_HoursAndCost_Positive` | Costo base tarifado de mano de obra técnica (MXN) | `$1,800.00`, `$4,500.00` ($\ge 0$) |
| `IsActive` | `BIT` | NOT NULL | `DF_MaintenanceTypes_IsActive (1)` | Ninguno | Disponibilidad del servicio en catálogo | `1` (Activo) |

---

### 1.6 `dbo.DamageSeverityLevels`
Niveles de peritaje y tabulador de penalizaciones por averías en devoluciones.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `SeverityLevelId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_DamageSeverityLevels` | Identificador del nivel de daño | `1`, `2`, `3` |
| `SeverityCode` | `VARCHAR(20)` | NOT NULL | Ninguno | `UQ_DamageSeverityLevels_SeverityCode` | Clave única del nivel de peritaje | `'CLEAN'`, `'MINOR_DAMAGE'`, `'MAJOR_DAMAGE'` |
| `SeverityName` | `NVARCHAR(60)` | NOT NULL | Ninguno | Ninguno | Nombre formal del nivel de daño | `N'Sin Daños (Retorno Limpio)'`, `N'Daño Mayor'` |
| `SurchargePercentage` | `DECIMAL(5,2)` | NOT NULL | Ninguno | `CK_DamageSeverityLevels_Charges_Valid` | Recargo porcentual sobre fianza o tarifa diaria | `0.00%`, `15.00%`, `30.00%` ($[0, 100]$) |
| `FixedPenaltyFee` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_DamageSeverityLevels_Charges_Valid` | Penalización fija administrativa por gestión de siniestro | `$0.00`, `$2,500.00`, `$10,000.00` ($\ge 0$) |
| `RequiresImmediateMaintenance` | `BIT` | NOT NULL | Ninguno | Ninguno | Dispara internamiento automático en taller correctivo | `1` (Sí), `0` (No) |
| `BlocksUnitAvailability` | `BIT` | NOT NULL | Ninguno | Ninguno | Impide que la unidad vuelva a ser rentada de inmediato | `1` (Bloqueada), `0` (Libre) |
| `IsActive` | `BIT` | NOT NULL | `DF_DamageSeverityLevels_IsActive (1)` | Ninguno | Estado del registro | `1` (Activo) |

---

## 2. GRUPO 2: ENTIDADES MAESTRAS (6 TABLAS)

### 2.1 `dbo.Branches`
Sucursales y patios de operación física de la empresa.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `BranchId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_Branches` | Identificador de sucursal | `1`, `2` |
| `BranchCode` | `VARCHAR(15)` | NOT NULL | Ninguno | `UQ_Branches_BranchCode` | Clave operativa de sucursal | `'SUC-VAL'`, `'SUC-MTY'`, `'SUC-GDL'` |
| `BranchName` | `NVARCHAR(100)` | NOT NULL | Ninguno | Ninguno | Nombre comercial de la sucursal | `N'Sucursal Central Vallejo'` |
| `City` | `NVARCHAR(80)` | NOT NULL | Ninguno | Ninguno | Ciudad de ubicación | `N'Ciudad de México'`, `N'Monterrey'` |
| `StateName` | `NVARCHAR(80)` | NOT NULL | Ninguno | Ninguno | Entidad federativa o estado | `N'CDMX'`, `N'Nuevo León'` |
| `AddressLine` | `NVARCHAR(200)` | NOT NULL | Ninguno | Ninguno | Dirección completa del patio | `N'Calzada Vallejo 1020, Col. Industrial Vallejo'` |
| `Phone` | `VARCHAR(20)` | NOT NULL | Ninguno | Ninguno | Teléfono de conmutador | `'5557478000'` |
| `YardAreaSquareMeters` | `DECIMAL(10,2)` | NOT NULL | Ninguno | `CK_Branches_AreaAndCapacity_Positive` | Área física del patio de maquinaria en metros cuadrados ($m^2$) | `8500.00` $m^2$ ($> 0$) |
| `MaxUnitCapacity` | `INT` | NOT NULL | Ninguno | `CK_Branches_AreaAndCapacity_Positive` | Capacidad máxima de resguardo simultáneo de unidades | `120` máquinas ($> 0$) |
| `IsActive` | `BIT` | NOT NULL | `DF_Branches_IsActive (1)` | Ninguno | Estado de la sucursal | `1` (Operativa) |
| `CreatedAt` | `DATETIME2(0)` | NOT NULL | `DF_Branches_CreatedAt (SYSDATETIME())` | Ninguno | Fecha de apertura en sistema | `'2026-01-01 08:00:00'` |

---

### 2.2 `dbo.Employees`
Personal de la organización, roles jerárquicos y credenciales.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `EmployeeId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_Employees` | Clave primaria del empleado | `1`, `2` |
| `EmployeeNumber` | `VARCHAR(20)` | NOT NULL | Ninguno | `UQ_Employees_EmployeeNumber` | Número de nómina o expediente de empleado | `'EMP-2026-001'`, `'EMP-2026-002'` |
| `FirstName` | `NVARCHAR(80)` | NOT NULL | Ninguno | Ninguno | Nombres del empleado | `N'Roberto'`, `N'Carlos'` |
| `LastName` | `NVARCHAR(80)` | NOT NULL | Ninguno | Ninguno | Apellidos completos | `N'Hernández Ruiz'` |
| `Email` | `VARCHAR(120)` | NOT NULL | Ninguno | `UQ_Employees_Email` | Correo institucional único | `'rhernandez@machineryrental.com'` |
| `Phone` | `VARCHAR(20)` | NOT NULL | Ninguno | Ninguno | Teléfono móvil corporativo | `'5551234567'` |
| `JobTitle` | `NVARCHAR(80)` | NOT NULL | Ninguno | Ninguno | Cargo funcional asignado | `N'Gerente General'`, `N'Técnico Mecánico'` |
| `BranchId` | `INT` | NOT NULL | Ninguno | `FK_Employees_Branches` | Sucursal física de adscripción | Referencia a `Branches(BranchId)` |
| `SupervisorId` | `INT` | NULL | Ninguno | `FK_Employees_Supervisors` | Llave foránea auto-referencial a su jefe inmediato | Referencia a `Employees(EmployeeId)` |
| `HireDate` | `DATE` | NOT NULL | Ninguno | Ninguno | Fecha formal de contratación | `'2021-03-15'` |
| `MonthlySalary` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_Employees_MonthlySalary_Positive` | Sueldo mensual bruto (protegido por seguridad a nivel columna) | `$35,000.00` ($> 0$) |
| `LoginUsername` | `VARCHAR(50)` | NOT NULL | Ninguno | `UQ_Employees_LoginUsername` | Nombre de usuario para autenticación en WinForms | `'usr_admin_roberto'`, `'usr_operator_carlos'` |
| `PasswordHash` | `VARCHAR(256)` | NOT NULL | Ninguno | Ninguno | Hash criptográfico de contraseña (SHA-256) | Hash hexadecimal de 64 caracteres |
| `SqlRoleName` | `VARCHAR(40)` | NOT NULL | Ninguno | Ninguno | Rol de base de datos asignado | `'Role_Admin'`, `'Role_Operator'` |
| `IsActive` | `BIT` | NOT NULL | `DF_Employees_IsActive (1)` | Ninguno | Estado de actividad laboral | `1` (Activo), `0` (Baja) |
| `CreatedAt` | `DATETIME2(0)` | NOT NULL | `DF_Employees_CreatedAt (SYSDATETIME())` | Ninguno | Marca temporal de alta | `'2026-01-01 08:00:00'` |

---

### 2.3 `dbo.Customers`
Clientes arrendatarios (empresas constructoras, mineras y contratistas individuales).

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `CustomerId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_Customers` | Clave primaria del cliente | `1`, `2` |
| `CustomerCode` | `VARCHAR(20)` | NOT NULL | Ninguno | `UQ_Customers_CustomerCode` | Código alfanumérico único de cliente | `'CLI-001'`, `'CLI-002'` |
| `CustomerType` | `VARCHAR(15)` | NOT NULL | Ninguno | `CK_Customers_CustomerType_Domain` | Tipo de entidad jurídica | `'Individual'`, `'Company'` |
| `LegalName` | `NVARCHAR(150)` | NOT NULL | Ninguno | Ninguno | Razón social o nombre legal completo | `N'Constructora e Inmobiliaria del Centro S.A.'` |
| `TaxId` | `VARCHAR(20)` | NOT NULL | Ninguno | `UQ_Customers_TaxId` | Registro Federal de Contribuyentes (RFC) único | `'CIC210315AB1'` |
| `ContactName` | `NVARCHAR(100)` | NOT NULL | Ninguno | Ninguno | Representante legal o encargado de compras | `N'Ing. Miguel Ángel Morales'` |
| `Email` | `VARCHAR(120)` | NOT NULL | Ninguno | `UQ_Customers_Email` | Correo corporativo para envío de contratos | `'compras@constructoradelcentro.com.mx'` |
| `Phone` | `VARCHAR(20)` | NOT NULL | Ninguno | Ninguno | Teléfono de contacto comercial | `'5558963214'` |
| `AddressLine` | `NVARCHAR(200)` | NOT NULL | Ninguno | Ninguno | Domicilio fiscal completo | `N'Av. Insurgentes Sur 1602, Piso 4, Benito Juárez'` |
| `CreditLimit` | `DECIMAL(18,2)` | NOT NULL | `DF_Customers_CreditLimit (50000.00)` | `CK_Customers_CreditAndDiscount_Range` | Línea de crédito comercial autorizada (MXN) | `$50,000.00`, `$500,000.00` ($\ge 0$) |
| `DiscountPercentage` | `DECIMAL(5,2)` | NOT NULL | `DF_Customers_DiscountPercentage (0.00)` | `CK_Customers_CreditAndDiscount_Range` | Porcentaje de descuento comercial pactado | `0.00%`, `15.00%` ($[0.00, 30.00]$) |
| `PreferredPaymentMethodId` | `INT` | NOT NULL | Ninguno | `FK_Customers_PaymentMethods` | Método de pago habitual preferido | Referencia a `PaymentMethods(PaymentMethodId)` |
| `RegisteredBranchId` | `INT` | NOT NULL | Ninguno | `FK_Customers_Branches` | Sucursal que gestionó la apertura de la cuenta | Referencia a `Branches(BranchId)` |
| `HasInsurancePolicyVerified`| `BIT` | NOT NULL | `DF_Customers_HasInsurancePolicyVerified (0)` | Ninguno | *(Evolución 03)* Valida póliza de seguro contra siniestros | `1` (Verificada), `0` (Sin verificar) |
| `IsActive` | `BIT` | NOT NULL | `DF_Customers_IsActive (1)` | Ninguno | Estatus comercial de la cuenta | `1` (Activo) |
| `CreatedAt` | `DATETIME2(0)` | NOT NULL | `DF_Customers_CreatedAt (SYSDATETIME())` | Ninguno | Fecha de registro | `'2026-01-01 08:00:00'` |

---

### 2.4 `dbo.Suppliers`
Proveedores de insumos, refacciones, combustible y talleres externos certificados.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `SupplierId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_Suppliers` | Clave primaria del proveedor | `1`, `2` |
| `SupplierCode` | `VARCHAR(20)` | NOT NULL | Ninguno | `UQ_Suppliers_SupplierCode` | Código interno de proveedor | `'PROV-001'`, `'PROV-002'` |
| `CompanyName` | `NVARCHAR(150)` | NOT NULL | Ninguno | Ninguno | Razón social de la empresa proveedora | `N'Distribuidora de Refacciones Diésel S.A.'` |
| `TaxId` | `VARCHAR(20)` | NOT NULL | Ninguno | `UQ_Suppliers_TaxId` | RFC fiscal del proveedor | `'DRD180512KL9'` |
| `ContactName` | `NVARCHAR(100)` | NOT NULL | Ninguno | Ninguno | Ejecutivo de cuenta asignado | `N'Lic. Patricia Valdés'` |
| `Email` | `VARCHAR(120)` | NOT NULL | Ninguno | Ninguno | Correo para órdenes de compra | `'ventas@refaccionesdiesel.com'` |
| `Phone` | `VARCHAR(20)` | NOT NULL | Ninguno | Ninguno | Teléfono de pedidos | `'5554321987'` |
| `AddressLine` | `NVARCHAR(200)` | NOT NULL | Ninguno | Ninguno | Dirección del almacén o taller | `N'Eje Central Lázaro Cárdenas 890, CDMX'` |
| `PaymentMethodId` | `INT` | NOT NULL | Ninguno | `FK_Suppliers_PaymentMethods` | Modalidad de liquidación pactada | Referencia a `PaymentMethods(PaymentMethodId)` |
| `LeadTimeDays` | `INT` | NOT NULL | Ninguno | `CK_Suppliers_LeadTimeDays_NonNegative` | Tiempo promedio de entrega en días naturales | `3` días, `7` días ($\ge 0$) |
| `RatingScore` | `DECIMAL(3,2)` | NOT NULL | `DF_Suppliers_RatingScore (5.00)` | `CK_Suppliers_RatingScore_Range` | *(Evolución 03)* Calificación de servicio | `4.85`, `5.00` ($[1.00, 5.00]$) |
| `IsActive` | `BIT` | NOT NULL | `DF_Suppliers_IsActive (1)` | Ninguno | Estatus operativo del proveedor | `1` (Activo) |
| `CreatedAt` | `DATETIME2(0)` | NOT NULL | `DF_Suppliers_CreatedAt (SYSDATETIME())` | Ninguno | Fecha de registro | `'2026-01-01 08:00:00'` |

---

### 2.5 `dbo.MachineryModels`
Ficha técnica, especificaciones métricas estandarizadas y tarifas por modelo.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `ModelId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_MachineryModels` | Identificador de modelo | `1`, `2` |
| `ModelCode` | `VARCHAR(25)` | NOT NULL | Ninguno | `UQ_MachineryModels_ModelCode` | Código comercial de ingeniería | `'CAT-320D3'`, `'BOB-S650'` |
| `ModelName` | `NVARCHAR(120)` | NOT NULL | Ninguno | Ninguno | Nombre comercial completo | `N'Excavadora Hidráulica sobre Orugas 320D3'` |
| `CategoryId` | `INT` | NOT NULL | Ninguno | `FK_MachineryModels_MachineryCategories` | Familia de maquinaria | Referencia a `MachineryCategories(CategoryId)` |
| `BrandId` | `INT` | NOT NULL | Ninguno | `FK_MachineryModels_Brands` | Marca fabricante | Referencia a `Brands(BrandId)` |
| `PowerSource` | `VARCHAR(25)` | NOT NULL | Ninguno | `CK_MachineryModels_PowerSource_Domain` | Fuente de energía motriz | `'Diesel'`, `'Electric'`, `'Gasoline'`, `'Hybrid'`, `'Manual/Hydraulic'` |
| `OperatingWeightKg` | `DECIMAL(10,2)` | NOT NULL | Ninguno | `CK_MachineryModels_MetricSpecs_Positive` | Masa y peso en orden de trabajo en kilogramos (kg) | `21800.00` kg ($> 0$) |
| `LengthMeters` | `DECIMAL(6,2)` | NOT NULL | Ninguno | `CK_MachineryModels_MetricSpecs_Positive` | Longitud total en metros (m) | `9.53` m ($> 0$) |
| `WidthMeters` | `DECIMAL(6,2)` | NOT NULL | Ninguno | `CK_MachineryModels_MetricSpecs_Positive` | Ancho total de transporte en metros (m) | `3.17` m ($> 0$) |
| `HeightMeters` | `DECIMAL(6,2)` | NOT NULL | Ninguno | `CK_MachineryModels_MetricSpecs_Positive` | Altura al techo de cabina en metros (m) | `2.96` m ($> 0$) |
| `FuelTankCapacityLiters`| `DECIMAL(8,2)` | NOT NULL | Ninguno | `CK_MachineryModels_MetricSpecs_Positive` | Capacidad del depósito de combustible en litros (L) | `410.00` L ($\ge 0$) |
| `MaxLoadCapacityKg` | `DECIMAL(10,2)` | NOT NULL | Ninguno | `CK_MachineryModels_MetricSpecs_Positive` | Capacidad de carga o carga útil máxima en kg | `12500.00` kg ($\ge 0$) |
| `MaxDiggingDepthMeters` | `DECIMAL(6,2)` | NULL | Ninguno | `CK_MachineryModels_MaxDiggingDepth_NonNegative` | *(Evolución 03)* Profundidad de excavación (m) | `6.72` m, `NULL` ($\ge 0$) |
| `DailyRentalRate` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_MachineryModels_Rates_Positive` | Tarifa base diaria de renta (MXN) | `$7,800.00` ($> 0$) |
| `HourlyRentalRate` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_MachineryModels_Rates_Positive` | Tarifa base por hora de uso en horómetro (MXN) | `$975.00` ($> 0$) |
| `SecurityDepositAmount` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_MachineryModels_Rates_Positive` | Fianza o depósito en garantía requerido por unidad | `$50,000.00` ($\ge 0$) |
| `MaintenanceIntervalHours`| `DECIMAL(10,2)` | NOT NULL | `DF_MachineryModels_MaintenanceIntervalHours (250.00)` | Ninguno | Intervalo cíclico de servicio en horas (h) | `250.00` h ($> 0$) |
| `IsAttachmentOrKit` | `BIT` | NOT NULL | `DF_MachineryModels_IsAttachmentOrKit (0)` | Ninguno | Distingue máquinas principales de aditamentos/combos | `0` (Máquina base), `1` (Aditamento) |
| `IsActive` | `BIT` | NOT NULL | `DF_MachineryModels_IsActive (1)` | Ninguno | Estatus en catálogo | `1` (Activo) |
| `CreatedAt` | `DATETIME2(0)` | NOT NULL | `DF_MachineryModels_CreatedAt (SYSDATETIME())` | Ninguno | Fecha de registro | `'2026-01-01 08:00:00'` |

---

### 2.6 `dbo.MachineryUnits`
Inventario de unidades físicas serializadas y monitoreo de horómetros.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `UnitId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_MachineryUnits` | Identificador de activo fijo | `1`, `2` |
| `UnitInternalCode` | `VARCHAR(25)` | NOT NULL | Ninguno | `UQ_MachineryUnits_UnitInternalCode` | Código económico interno rotulado en la unidad | `'UNI-VAL-001'`, `'UNI-MTY-002'` |
| `SerialNumber` | `VARCHAR(50)` | NOT NULL | Ninguno | `UQ_MachineryUnits_SerialNumber` | Número de serie troquelado en chasis (VIN) | `'CAT320D3-MX-2022-001'` |
| `ModelId` | `INT` | NOT NULL | Ninguno | `FK_MachineryUnits_MachineryModels` | Modelo de maquinaria al que pertenece | Referencia a `MachineryModels(ModelId)` |
| `UnitStatusId` | `INT` | NOT NULL | Ninguno | `FK_MachineryUnits_UnitStatuses` | Estatus operativo actual de la unidad | Referencia a `UnitStatuses(UnitStatusId)` |
| `CurrentBranchId` | `INT` | NOT NULL | Ninguno | `FK_MachineryUnits_Branches` | Sucursal o patio donde se ubica físicamente | Referencia a `Branches(BranchId)` |
| `ManufactureYear` | `INT` | NOT NULL | Ninguno | `CK_MachineryUnits_ManufactureYear_Valid` | Año de fabricación del equipo | `2022` ($[2000, 2030]$) |
| `AcquisitionDate` | `DATE` | NOT NULL | Ninguno | Ninguno | Fecha de compra o ingreso a la flota | `'2022-03-10'` |
| `AcquisitionCost` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_MachineryUnits_AcquisitionCost_Positive` | Costo de adquisición original (MXN) | `$3,200,000.00` ($> 0$) |
| `CurrentHourMeter` | `DECIMAL(10,2)` | NOT NULL | `DF_MachineryUnits_CurrentHourMeter (0.00)` | `CK_MachineryUnits_HourMeter_Valid` | Lectura acumulada actual de horas en horómetro (h) | `340.00` h ($\ge 0$) |
| `LastMaintenanceHourMeter`| `DECIMAL(10,2)`| NOT NULL | `DF_MachineryUnits_LastMaintenanceHourMeter (0.00)` | `CK_MachineryUnits_HourMeter_Valid` | Horómetro en el último servicio preventivo (h) | `300.00` h ($\le \text{CurrentHourMeter}$) |
| `CurrentOdometerKm` | `DECIMAL(10,2)` | NOT NULL | `DF_MachineryUnits_CurrentOdometerKm (0.00)` | `CK_MachineryUnits_OdometerAndFuel_NonNegative` | Kilómetros recorridos acumulados en odómetro (km) | `3200.00` km ($\ge 0$) |
| `CurrentFuelLevelLiters` | `DECIMAL(8,2)` | NOT NULL | `DF_MachineryUnits_CurrentFuelLevelLiters (0.00)` | `CK_MachineryUnits_OdometerAndFuel_NonNegative` | Nivel actual medido de diésel en tanque (L) | `350.00` L ($\ge 0$) |
| `GpsTrackerId` | `VARCHAR(40)` | NULL | Ninguno | Ninguno | Identificador de módem telemático satelital | `'GPS-VAL-001'` |
| `IsActive` | `BIT` | NOT NULL | `DF_MachineryUnits_IsActive (1)` | Ninguno | Bandera de estado del activo | `1` (Activo en flota), `0` (Baja definitiva) |
| `CreatedAt` | `DATETIME2(0)` | NOT NULL | `DF_MachineryUnits_CreatedAt (SYSDATETIME())` | Ninguno | Fecha de alta en inventario | `'2022-03-10 09:00:00'` |

---

## 3. GRUPO 3: ENCABEZADOS DE PROCESOS (4 TABLAS)

### 3.1 `dbo.RentalContractHeaders`
Encabezado maestro de contratos mercantiles de arrendamiento de maquinaria.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `ContractId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_RentalContractHeaders` | Identificador de contrato | `1`, `2` |
| `ContractFolio` | `VARCHAR(25)` | NOT NULL | Ninguno | `UQ_RentalContractHeaders_ContractFolio` | Folio oficial del contrato | `'CTR-2026-0001'` |
| `CustomerId` | `INT` | NOT NULL | Ninguno | `FK_RentalContractHeaders_Customers` | Cliente contratante | Referencia a `Customers(CustomerId)` |
| `BranchId` | `INT` | NOT NULL | Ninguno | `FK_RentalContractHeaders_Branches` | Sucursal emisora | Referencia a `Branches(BranchId)` |
| `EmployeeId` | `INT` | NOT NULL | Ninguno | `FK_RentalContractHeaders_Employees` | Ejecutivo responsable del contrato | Referencia a `Employees(EmployeeId)` |
| `PaymentMethodId` | `INT` | NOT NULL | Ninguno | `FK_RentalContractHeaders_PaymentMethods` | Método de cobro pactado | Referencia a `PaymentMethods(PaymentMethodId)` |
| `ContractDate` | `DATETIME2(0)` | NOT NULL | `DF_RentalContractHeaders_ContractDate (SYSDATETIME())` | Ninguno | Fecha y hora formal de expedición | `'2026-01-15 09:00:00'` |
| `ScheduledStartDate` | `DATE` | NOT NULL | Ninguno | `CK_RentalContractHeaders_Dates_Logical` | Fecha comprometida de entrega en obra | `'2026-01-16'` |
| `ScheduledEndDate` | `DATE` | NOT NULL | Ninguno | `CK_RentalContractHeaders_Dates_Logical` | Fecha programada de retorno de la maquinaria | `'2026-01-26'` ($\ge \text{StartDate}$) |
| `ActualClosedDate` | `DATETIME2(0)` | NULL | Ninguno | Ninguno | Fecha y hora real de cierre y finiquito | `'2026-01-26 17:00:00'`, `NULL` |
| `DeliveryAddress` | `NVARCHAR(350)` | NOT NULL | Ninguno | Ninguno | *(Evolución 03)* Dirección de obra ampliada | `N'Autopista Urbana Sur Tramo 3, Tlalpan, CDMX'` |
| `DeliveryDistanceKm` | `DECIMAL(8,2)` | NOT NULL | `DF_RentalContractHeaders_DeliveryDistanceKm (0.00)` | `CK_RentalContractHeaders_Amounts_NonNegative` | Distancia de traslado de cama baja en km | `35.00` km ($\ge 0$) |
| `TransportFee` | `DECIMAL(18,2)` | NOT NULL | `DF_RentalContractHeaders_TransportFee (0.00)` | `CK_RentalContractHeaders_Amounts_NonNegative` | Cargo por flete de traslado foráneo (MXN) | `$1,575.00` ($\ge 0$) |
| `DepositAmount` | `DECIMAL(18,2)` | NOT NULL | `DF_RentalContractHeaders_DepositAmount (0.00)` | `CK_RentalContractHeaders_Amounts_NonNegative` | Depósito en garantía total retenido (MXN) | `$95,000.00` ($\ge 0$) |
| `SubtotalAmount` | `DECIMAL(18,2)` | NOT NULL | `DF_RentalContractHeaders_SubtotalAmount (0.00)` | `CK_RentalContractHeaders_Amounts_NonNegative` | Importe antes de descuentos e impuestos (MXN) | `$141,000.00` ($\ge 0$) |
| `DiscountAmount` | `DECIMAL(18,2)` | NOT NULL | `DF_RentalContractHeaders_DiscountAmount (0.00)` | `CK_RentalContractHeaders_Amounts_NonNegative` | Deducción comercial autorizada (MXN) | `$21,150.00` ($\ge 0$) |
| `TaxAmount` | `DECIMAL(18,2)` | NOT NULL | `DF_RentalContractHeaders_TaxAmount (0.00)` | `CK_RentalContractHeaders_Amounts_NonNegative` | Impuesto al Valor Agregado (IVA 16%) (MXN) | `$19,428.00` ($\ge 0$) |
| `AdditionalChargesAmount`| `DECIMAL(18,2)`| NOT NULL | `DF_RentalContractHeaders_AdditionalChargesAmount (0.00)`| `CK_RentalContractHeaders_Amounts_NonNegative` | Cargos extras por fletes adicionales | `$0.00` ($\ge 0$) |
| `TotalAmount` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_RentalContractHeaders_Amounts_NonNegative` | Monto total final facturable del contrato (MXN) | `$140,853.00` ($\ge 0$) |
| `ContractStatus` | `VARCHAR(20)` | NOT NULL | `DF_RentalContractHeaders_ContractStatus ('Active')` | `CK_RentalContractHeaders_Status_Domain` | Estado administrativo del contrato | `'Draft'`, `'Active'`, `'Completed'`, `'Cancelled'`, `'Overdue'` |
| `ApprovedBySupervisorId`| `INT` | NULL | Ninguno | `FK_RentalContractHeaders_ApprovedByEmployees` | *(Evolución 03)* Supervisor que autorizó crédito/descuento | Referencia a `Employees(EmployeeId)` |
| `CancellationReason` | `NVARCHAR(250)` | NULL | Ninguno | Ninguno | Motivo justificado si el contrato es cancelado | `N'Suspensión temporal de obra por lluvia'` |
| `Notes` | `NVARCHAR(300)` | NULL | Ninguno | Ninguno | Observaciones especiales de logística | `N'Entregar antes de las 08:00 AM'` |

---

### 3.2 `dbo.ReturnInspectionHeaders`
Encabezado de actas de peritaje y recepción de maquinaria devuelta.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `InspectionId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_ReturnInspectionHeaders` | Identificador de inspección | `1`, `2` |
| `InspectionFolio` | `VARCHAR(25)` | NOT NULL | Ninguno | `UQ_ReturnInspectionHeaders_InspectionFolio` | Folio del peritaje de devolución | `'INS-2026-0001'` |
| `ContractId` | `INT` | NOT NULL | Ninguno | `FK_ReturnInspectionHeaders_Contracts` | Contrato liquidado | Referencia a `RentalContractHeaders(ContractId)` |
| `BranchId` | `INT` | NOT NULL | Ninguno | `FK_ReturnInspectionHeaders_Branches` | Sucursal que recibe físicamente el equipo | Referencia a `Branches(BranchId)` |
| `InspectorEmployeeId` | `INT` | NOT NULL | Ninguno | `FK_ReturnInspectionHeaders_Inspectors` | Empleado certificado que realiza el peritaje | Referencia a `Employees(EmployeeId)` |
| `InspectionDate` | `DATETIME2(0)` | NOT NULL | `DF_ReturnInspectionHeaders_InspectionDate (SYSDATETIME())`| Ninguno | Marca temporal del peritaje | `'2026-01-26 17:00:00'` |
| `LateReturnDays` | `INT` | NOT NULL | `DF_ReturnInspectionHeaders_LateReturnDays (0)` | `CK_ReturnInspectionHeaders_Amounts_NonNegative` | Días naturales de atraso en entrega | `0`, `3` días ($\ge 0$) |
| `LateReturnPenaltyAmount`| `DECIMAL(18,2)`| NOT NULL | `DF_ReturnInspectionHeaders_LateReturnPenaltyAmount (0.00)`| `CK_ReturnInspectionHeaders_Amounts_NonNegative`| Recargo moratorio por entrega tardía (MXN) | `$0.00`, `$4,500.00` ($\ge 0$) |
| `TotalFuelDeficitLiters` | `DECIMAL(8,2)`| NOT NULL | `DF_ReturnInspectionHeaders_TotalFuelDeficitLiters (0.00)`| `CK_ReturnInspectionHeaders_Amounts_NonNegative`| Faltante acumulado de diésel en litros (L) | `0.00` L, `45.00` L ($\ge 0$) |
| `FuelRefillChargeAmount` | `DECIMAL(18,2)`| NOT NULL | `DF_ReturnInspectionHeaders_FuelRefillChargeAmount (0.00)`| `CK_ReturnInspectionHeaders_Amounts_NonNegative`| Cargo por recarga de combustible ($26.50/L) | `$0.00`, `$1,192.50` ($\ge 0$) |
| `TotalDamageChargeAmount`| `DECIMAL(18,2)`| NOT NULL | `DF_ReturnInspectionHeaders_TotalDamageChargeAmount (0.00)`| `CK_ReturnInspectionHeaders_Amounts_NonNegative`| Costo total estimado por reparaciones (MXN) | `$0.00`, `$15,000.00` ($\ge 0$) |
| `TotalExtraChargeAmount` | `DECIMAL(18,2)`| NOT NULL | `DF_ReturnInspectionHeaders_TotalExtraChargeAmount (0.00)`| `CK_ReturnInspectionHeaders_Amounts_NonNegative`| Suma de mora + combustible + daños | `$0.00`, `$16,192.50` ($\ge 0$) |
| `DepositRefundedAmount` | `DECIMAL(18,2)`| NOT NULL | `DF_ReturnInspectionHeaders_DepositRefundedAmount (0.00)`| `CK_ReturnInspectionHeaders_Amounts_NonNegative`| Saldo devuelto de la fianza tras deducciones | `$95,000.00`, `$78,807.50` ($\ge 0$) |
| `InspectionResultStatus` | `VARCHAR(25)` | NOT NULL | Ninguno | `CK_ReturnInspectionHeaders_Status_Domain` | Conclusión del peritaje técnico | `'ApprovedClean'`, `'ApprovedWithCharges'`, `'RequiresMaintenance'` |
| `InspectorComments` | `NVARCHAR(300)` | NULL | Ninguno | Ninguno | Dictamen pericial detallado | `N'Se detecta fuga de fluido en conexión rápida'` |

---

### 3.3 `dbo.MaintenanceOrderHeaders`
Encabezado de órdenes de taller preventivas y correctivas.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `MaintenanceOrderId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_MaintenanceOrderHeaders` | Clave primaria de la orden | `1`, `2` |
| `OrderFolio` | `VARCHAR(25)` | NOT NULL | Ninguno | `UQ_MaintenanceOrderHeaders_OrderFolio` | Folio único de taller | `'ORD-2026-0001'` |
| `UnitId` | `INT` | NOT NULL | Ninguno | `FK_MaintenanceOrderHeaders_MachineryUnits` | Unidad internada en servicio | Referencia a `MachineryUnits(UnitId)` |
| `MaintenanceTypeId` | `INT` | NOT NULL | Ninguno | `FK_MaintenanceOrderHeaders_MaintenanceTypes`| Servicio programado | Referencia a `MaintenanceTypes(MaintenanceTypeId)` |
| `TechnicianEmployeeId` | `INT` | NOT NULL | Ninguno | `FK_MaintenanceOrderHeaders_Technicians`| Mecánico líder asignado | Referencia a `Employees(EmployeeId)` |
| `SupplierId` | `INT` | NULL | Ninguno | `FK_MaintenanceOrderHeaders_Suppliers` | Taller externo especializado contratado | Referencia a `Suppliers(SupplierId)` |
| `OriginInspectionId` | `INT` | NULL | Ninguno | `FK_MaintenanceOrderHeaders_Inspections`| Inspección causante de la reparación | Referencia a `ReturnInspectionHeaders(InspectionId)` |
| `OpenedDate` | `DATETIME2(0)` | NOT NULL | `DF_MaintenanceOrderHeaders_OpenedDate (SYSDATETIME())`| *(Evolución 03)* | Fecha y hora de ingreso al patio de taller | `'2026-01-27 08:30:00'` |
| `ScheduledCompletionDate`| `DATE` | NOT NULL | Ninguno | Ninguno | Fecha límite estimada de entrega | `'2026-01-30'` |
| `ActualCompletionDate` | `DATETIME2(0)` | NULL | Ninguno | Ninguno | Fecha y hora de liberación del servicio | `'2026-01-30 16:00:00'`, `NULL` |
| `HourMeterAtEntry` | `DECIMAL(10,2)` | NOT NULL | Ninguno | `CK_MaintenanceOrderHeaders_HoursAndCosts_Valid` | Horómetro registrado al ingresar al taller (h) | `340.00` h ($\ge 0$) |
| `HourMeterAtExit` | `DECIMAL(10,2)` | NULL | Ninguno | `CK_MaintenanceOrderHeaders_HoursAndCosts_Valid` | Horómetro tras pruebas dinámicas en patio (h) | `342.00` h ($\ge \text{AtEntry}$) |
| `LaborCost` | `DECIMAL(18,2)` | NOT NULL | `DF_MaintenanceOrderHeaders_LaborCost (0.00)` | `CK_MaintenanceOrderHeaders_HoursAndCosts_Valid` | Importe total de mano de obra (MXN) | `$3,500.00` ($\ge 0$) |
| `PartsCost` | `DECIMAL(18,2)` | NOT NULL | `DF_MaintenanceOrderHeaders_PartsCost (0.00)` | `CK_MaintenanceOrderHeaders_HoursAndCosts_Valid` | Suma de refacciones y fluidos consumidos | `$15,000.00` ($\ge 0$) |
| `TotalMaintenanceCost` | `DECIMAL(18,2)` | NOT NULL | `DF_MaintenanceOrderHeaders_TotalMaintenanceCost (0.00)`| `CK_MaintenanceOrderHeaders_HoursAndCosts_Valid` | Costo consolidado del mantenimiento (MXN) | `$18,500.00` ($\ge 0$) |
| `OrderStatus` | `VARCHAR(20)` | NOT NULL | `DF_MaintenanceOrderHeaders_OrderStatus ('Open')` | `CK_MaintenanceOrderHeaders_Status_Domain` | Estado del trabajo en taller | `'Open'`, `'InProgress'`, `'Completed'`, `'Cancelled'` |
| `TechnicalDiagnosis` | `NVARCHAR(300)` | NOT NULL | Ninguno | Ninguno | Diagnóstico de falla y reporte de reparación | `N'Cambio de empaques en cilindro de cuchara'` |

---

### 3.4 `dbo.PurchaseOrderHeaders`
Encabezado de compras de unidades y refacciones a proveedores.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `PurchaseOrderId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_PurchaseOrderHeaders` | Clave primaria de orden de compra | `1`, `2` |
| `PurchaseFolio` | `VARCHAR(25)` | NOT NULL | Ninguno | `UQ_PurchaseOrderHeaders_PurchaseFolio` | Folio oficial de compra | `'OC-2026-0001'` |
| `SupplierId` | `INT` | NOT NULL | Ninguno | `FK_PurchaseOrderHeaders_Suppliers` | Proveedor seleccionado | Referencia a `Suppliers(SupplierId)` |
| `BranchId` | `INT` | NOT NULL | Ninguno | `FK_PurchaseOrderHeaders_Branches` | Sucursal de destino del almacén | Referencia a `Branches(BranchId)` |
| `BuyerEmployeeId` | `INT` | NOT NULL | Ninguno | `FK_PurchaseOrderHeaders_Buyers` | Comprador responsable | Referencia a `Employees(EmployeeId)` |
| `PaymentMethodId` | `INT` | NOT NULL | Ninguno | `FK_PurchaseOrderHeaders_PaymentMethods`| Condiciones de pago acordadas | Referencia a `PaymentMethods(PaymentMethodId)` |
| `OrderDate` | `DATETIME2(0)` | NOT NULL | `DF_PurchaseOrderHeaders_OrderDate (SYSDATETIME())`| Ninguno | Fecha de colocación de la orden | `'2026-01-10 10:00:00'` |
| `ExpectedDeliveryDate` | `DATE` | NOT NULL | Ninguno | Ninguno | Fecha comprometida por el proveedor | `'2026-01-20'` |
| `ReceivedDate` | `DATE` | NULL | Ninguno | Ninguno | Fecha real de recepción en almacén | `'2026-01-19'`, `NULL` |
| `SubtotalAmount` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_PurchaseOrderHeaders_Amounts_NonNegative` | Importe antes de impuestos (MXN) | `$85,000.00` ($\ge 0$) |
| `TaxAmount` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_PurchaseOrderHeaders_Amounts_NonNegative` | Impuesto al Valor Agregado (16%) (MXN) | `$13,600.00` ($\ge 0$) |
| `TotalPurchaseAmount` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_PurchaseOrderHeaders_Amounts_NonNegative` | Total consolidado de la compra (MXN) | `$98,600.00` ($\ge 0$) |
| `OrderStatus` | `VARCHAR(20)` | NOT NULL | `DF_PurchaseOrderHeaders_OrderStatus ('Pending')`| `CK_PurchaseOrderHeaders_Status_Domain` | Estado de la adquisición | `'Pending'`, `'Approved'`, `'Received'`, `'Cancelled'` |
| `Notes` | `NVARCHAR(250)` | NULL | Ninguno | Ninguno | Observaciones para almacén | `N'Entrega con factura y certificado de calidad'` |

---

## 4. GRUPO 4: DETALLES DE PROCESOS (4 TABLAS)

### 4.1 `dbo.RentalContractDetails`
Desglose de máquinas asignadas a cada contrato de renta.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `ContractDetailId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_RentalContractDetails` | Clave primaria de línea | `1`, `2` |
| `ContractId` | `INT` | NOT NULL | Ninguno | `FK_RentalContractDetails_ContractHeaders` | Contrato al que pertenece | Referencia a `RentalContractHeaders` |
| `UnitId` | `INT` | NOT NULL | Ninguno | `FK_RentalContractDetails_MachineryUnits` | Máquina física asignada | Referencia a `MachineryUnits` |
| `RentalDays` | `INT` | NOT NULL | Ninguno | `CK_RentalContractDetails_DaysAndRates_Positive` | Días facturados de renta | `10` días ($> 0$) |
| `AppliedDailyRate` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_RentalContractDetails_DaysAndRates_Positive` | Tarifa diaria pactada en contrato (MXN) | `$7,800.00` ($> 0$) |
| `IncludedHoursPerDay` | `DECIMAL(6,2)` | NOT NULL | `DF_RentalContractDetails_IncludedHoursPerDay (8.00)` | `CK_RentalContractDetails_DaysAndRates_Positive` | Horas de horómetro incluidas por día (h) | `8.00` h ($> 0$) |
| `StartHourMeter` | `DECIMAL(10,2)` | NOT NULL | Ninguno | `CK_RentalContractDetails_DaysAndRates_Positive` | Horómetro de salida del patio (h) | `100.00` h ($\ge 0$) |
| `EndHourMeter` | `DECIMAL(10,2)` | NULL | Ninguno | `CK_RentalContractDetails_DaysAndRates_Positive` | Horómetro final registrado a la devolución (h) | `180.00` h, `NULL` ($\ge \text{Start}$) |
| `DispatchedFuelLiters` | `DECIMAL(8,2)` | NOT NULL | `DF_RentalContractDetails_DispatchedFuelLiters (0.00)`| Ninguno | Combustible entregado con tanque lleno (L) | `350.00` L ($\ge 0$) |
| `LineDepositAmount` | `DECIMAL(18,2)` | NOT NULL | Ninguno | Ninguno | Depósito individual asignado a la línea (MXN) | `$50,000.00` ($\ge 0$) |
| `LineSubtotal` | `DECIMAL(18,2)` | NOT NULL | Ninguno | Ninguno | Subtotal de la línea ($\text{Days} \times \text{Rate}$) | `$78,000.00` ($\ge 0$) |
| `IsReturned` | `BIT` | NOT NULL | `DF_RentalContractDetails_IsReturned (0)` | Ninguno | Indica si la máquina ya fue devuelta | `1` (Devuelta), `0` (En obra) |

---

### 4.2 `dbo.ReturnInspectionDetails`
Peritaje individual y cálculo de recargos por unidad devuelta.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `InspectionDetailId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_ReturnInspectionDetails` | Clave primaria de línea de peritaje | `1`, `2` |
| `InspectionId` | `INT` | NOT NULL | Ninguno | `FK_ReturnInspectionDetails_Inspections` | Acta de inspección | Referencia a `ReturnInspectionHeaders` |
| `UnitId` | `INT` | NOT NULL | Ninguno | `FK_ReturnInspectionDetails_MachineryUnits` | Máquina evaluada | Referencia a `MachineryUnits` |
| `SeverityLevelId` | `INT` | NOT NULL | Ninguno | `FK_ReturnInspectionDetails_SeverityLevels` | Nivel de daño pericial determinado | Referencia a `DamageSeverityLevels` |
| `ReturnedHourMeter` | `DECIMAL(10,2)` | NOT NULL | Ninguno | `CK_ReturnInspectionDetails_Metrics_Valid` | Horómetro leído en campo a la recepción (h) | `180.00` h ($\ge 0$) |
| `HoursUsed` | `DECIMAL(10,2)` | NOT NULL | Ninguno | `CK_ReturnInspectionDetails_Metrics_Valid` | Horas totales consumidas ($\text{Ret} - \text{Start}$) | `80.00` h ($\ge 0$) |
| `ExcessHours` | `DECIMAL(10,2)` | NOT NULL | Ninguno | `CK_ReturnInspectionDetails_Metrics_Valid` | Horas de uso por encima del límite incluido (h) | `0.00` h, `12.50` h ($\ge 0$) |
| `ExcessHoursCharge` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_ReturnInspectionDetails_Metrics_Valid` | Cargo económico por sobreuso de motor (MXN) | `$0.00`, `$12,187.50` ($\ge 0$) |
| `ReturnedFuelLiters` | `DECIMAL(8,2)` | NOT NULL | Ninguno | `CK_ReturnInspectionDetails_Metrics_Valid` | Nivel físico de combustible a la entrega (L) | `300.00` L ($\ge 0$) |
| `FuelDeficitLiters` | `DECIMAL(8,2)` | NOT NULL | Ninguno | `CK_ReturnInspectionDetails_Metrics_Valid` | Litros faltantes respecto a la entrega inicial (L) | `50.00` L ($\ge 0$) |
| `ReturnedOdometerKm` | `DECIMAL(10,2)` | NOT NULL | Ninguno | `CK_ReturnInspectionDetails_Metrics_Valid` | Odómetro leído en el equipo rodante (km) | `3450.00` km ($\ge 0$) |
| `DamageDescription` | `NVARCHAR(250)` | NULL | Ninguno | Ninguno | Descripción específica de abolladuras o fallas | `N'Fisura en manguera de alta presión'` |
| `EstimatedRepairCost` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_ReturnInspectionDetails_Metrics_Valid` | Presupuesto preliminar de refacciones y mano de obra | `$4,500.00` ($\ge 0$) |
| `TotalLineExtraCharge` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_ReturnInspectionDetails_Metrics_Valid` | Total de cargos de la línea (Horas + Diésel + Daño) | `$5,825.00` ($\ge 0$) |
| `SendToMaintenance` | `BIT` | NOT NULL | `DF_ReturnInspectionDetails_SendToMaintenance (0)` | Ninguno | Solicita internamiento inmediato a taller | `1` (Enviar), `0` (Apto patio) |

---

### 4.3 `dbo.MaintenanceOrderDetails`
Líneas de insumos, refacciones y mano de obra de mantenimiento.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `MaintenanceDetailId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_MaintenanceOrderDetails` | Clave de línea | `1`, `2` |
| `MaintenanceOrderId` | `INT` | NOT NULL | Ninguno | `FK_MaintenanceOrderDetails_Orders` | Orden de mantenimiento padre | Referencia a `MaintenanceOrderHeaders` |
| `TaskOrPartDescription`| `NVARCHAR(150)`| NOT NULL | Ninguno | Ninguno | Descripción de la refacción o tarea | `N'Filtro de aceite primario 1R-1808'` |
| `ItemType` | `VARCHAR(20)` | NOT NULL | Ninguno | `CK_MaintenanceOrderDetails_ItemType_Domain` | Clasificación del concepto | `'SparePart'`, `'LubricantLiters'`, `'LaborHours'`, `'ExternalService'` |
| `Quantity` | `DECIMAL(10,2)` | NOT NULL | Ninguno | `CK_MaintenanceOrderDetails_QuantityAndCost_Positive`| Cantidad consumida | `2.00`, `28.00` ($> 0$) |
| `MetricUnitCode` | `VARCHAR(10)` | NOT NULL | Ninguno | `CK_MaintenanceOrderDetails_QuantityAndCost_Positive`| Unidad métrica de despacho | `'PZA'`, `'L'`, `'KG'`, `'M'`, `'H'` |
| `UnitCost` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_MaintenanceOrderDetails_QuantityAndCost_Positive`| Costo unitario sin impuestos (MXN) | `$450.00`, `$120.00` ($\ge 0$) |
| `LineTotalCost` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_MaintenanceOrderDetails_QuantityAndCost_Positive`| Importe de la partida ($\text{Qty} \times \text{Cost}$) | `$900.00`, `$3,360.00` ($\ge 0$) |
| `IsCompleted` | `BIT` | NOT NULL | `DF_MaintenanceOrderDetails_IsCompleted (1)`| Ninguno | Bandera de conclusión de la tarea técnica | `1` (Completada), `0` (Pendiente) |

---

### 4.4 `dbo.PurchaseOrderDetails`
Partidas de compra de modelos o aditamentos nuevos.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `PurchaseDetailId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_PurchaseOrderDetails` | Clave primaria de línea de compra | `1`, `2` |
| `PurchaseOrderId` | `INT` | NOT NULL | Ninguno | `FK_PurchaseOrderDetails_Orders` | Orden de compra a la que pertenece | Referencia a `PurchaseOrderHeaders` |
| `ModelId` | `INT` | NOT NULL | Ninguno | `FK_PurchaseOrderDetails_MachineryModels` | Modelo de maquinaria adquirido | Referencia a `MachineryModels(ModelId)` |
| `OrderedQuantity` | `INT` | NOT NULL | Ninguno | `CK_PurchaseOrderDetails_Quantities_Valid` | Unidades solicitadas en el pedido | `2`, `5` ($> 0$) |
| `ReceivedQuantity` | `INT` | NOT NULL | `DF_PurchaseOrderDetails_ReceivedQuantity (0)` | `CK_PurchaseOrderDetails_Quantities_Valid` | Unidades recibidas físicamente en almacén | `0`, `2` ($0 \le \text{Rec} \le \text{Ord}$) |
| `UnitCost` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_PurchaseOrderDetails_Quantities_Valid` | Costo unitario de adquisición (MXN) | `$2,850,000.00` ($> 0$) |
| `TaxRatePercentage` | `DECIMAL(5,2)` | NOT NULL | `DF_PurchaseOrderDetails_TaxRatePercentage (16.00)`| Ninguno | Tasa de IVA aplicable | `16.00%` |
| `LineSubtotal` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_PurchaseOrderDetails_Quantities_Valid` | Subtotal sin IVA | `$5,700,000.00` ($\ge 0$) |
| `LineTotal` | `DECIMAL(18,2)` | NOT NULL | Ninguno | `CK_PurchaseOrderDetails_Quantities_Valid` | Total neto con IVA | `$6,612,000.00` ($\ge 0$) |

---

## 5. GRUPO 5: RELACIONES N:M Y SOPORTE (3 TABLAS)

### 5.1 `dbo.KitMachineryItems`
Paquetes comerciales y combos de maquinaria (e.g., Excavadora + Martillo Demoledor).

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `KitItemId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_KitMachineryItems` | Clave de enlace de combo | `1`, `2` |
| `KitModelId` | `INT` | NOT NULL | Ninguno | `FK_KitMachineryItems_KitModels`, `UQ_KitMachineryItems_Kit_Component` *(Evolución 03)* | Modelo base que lidera el combo | Referencia a `MachineryModels(ModelId)` |
| `ComponentModelId` | `INT` | NOT NULL | Ninguno | `FK_KitMachineryItems_ComponentModels`, `UQ_KitMachineryItems_Kit_Component` *(Evolución 03)* | Aditamento o máquina componente | Referencia a `MachineryModels(ModelId)` |
| `ComponentQuantity` | `INT` | NOT NULL | Ninguno | `CK_KitMachineryItems_NoSelfReference` | Piezas del componente incluidas en el combo | `1`, `2` ($> 0$) |
| `BundleDiscountPercentage`| `DECIMAL(5,2)` | NOT NULL | Ninguno | `CK_KitMachineryItems_NoSelfReference` | Descuento comercial por renta en combo | `10.00%`, `20.00%` ($[0, 50]$) |
| `IsMandatoryComponent` | `BIT` | NOT NULL | `DF_KitMachineryItems_IsMandatoryComponent (1)` | Ninguno | Obligatoriedad de incluir el componente al rentar el combo | `1` (Obligatorio), `0` (Opcional) |
| `CreatedAt` | `DATETIME2(0)` | NOT NULL | `DF_KitMachineryItems_CreatedAt (SYSDATETIME())`| Ninguno | Fecha de registro | `'2026-01-01 08:00:00'` |

---

### 5.2 `dbo.ModelCompatibleAttachments`
Matriz de compatibilidad física e hidráulica entre máquinas base y aditamentos.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `CompatibilityId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_ModelCompatibleAttachments` | Identificador de compatibilidad | `1`, `2` |
| `BaseModelId` | `INT` | NOT NULL | Ninguno | `FK_ModelCompatibleAttachments_BaseModels`, `UQ_ModelCompatibleAttachments_Pair` | Modelo de máquina portadora | Referencia a `MachineryModels(ModelId)` |
| `AttachmentModelId` | `INT` | NOT NULL | Ninguno | `FK_ModelCompatibleAttachments_AttachmentModels`, `UQ_ModelCompatibleAttachments_Pair` | Modelo de aditamento hidráulico | Referencia a `MachineryModels(ModelId)` |
| `MaxHydraulicFlowLitersPerMin`| `DECIMAL(8,2)`| NOT NULL | Ninguno | `CK_ModelCompatibleAttachments_NoSelfReference`| Requerimiento hidráulico máximo en L/min | `150.00` L/min ($\ge 0$) |
| `InstallationTimeMinutes`| `INT` | NOT NULL | Ninguno | `CK_ModelCompatibleAttachments_NoSelfReference`| Tiempo promedio estimado de acople rápido en minutos | `30` min ($> 0$) |
| `SafetyNotes` | `NVARCHAR(200)` | NULL | Ninguno | Ninguno | Instrucciones de seguridad de presión hidráulica | `N'Verificar acoples de 3/4 pulg'` |
| `IsVerified` | `BIT` | NOT NULL | `DF_ModelCompatibleAttachments_IsVerified (1)` | Ninguno | Certificación por ingeniero de taller | `1` (Verificado) |

---

### 5.3 `dbo.UserRoles`
Matriz RBAC de asignación de roles a empleados por sucursal.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `UserRoleId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_UserRoles` | Identificador de rol asignado | `1`, `2` |
| `EmployeeId` | `INT` | NOT NULL | Ninguno | `FK_UserRoles_Employees`, `UQ_UserRoles_Employee_Branch_Role` | Empleado al que se otorga el perfil | Referencia a `Employees(EmployeeId)` |
| `BranchId` | `INT` | NOT NULL | Ninguno | `FK_UserRoles_Branches`, `UQ_UserRoles_Employee_Branch_Role` | Sucursal sobre la que aplica la delegación | Referencia a `Branches(BranchId)` |
| `RoleName` | `VARCHAR(40)` | NOT NULL | Ninguno | `CK_UserRoles_RoleName_Domain`, `UQ_UserRoles_Employee_Branch_Role` | Perfil de seguridad otorgado | `'Role_Admin'`, `'Role_Supervisor'`, `'Role_Operator'`, `'Role_ReadOnly'` |
| `CanApproveDiscounts` | `BIT` | NOT NULL | `DF_UserRoles_CanApproveDiscounts (0)` | Ninguno | Atribución para autorizar descuentos especiales | `1` (Autorizado), `0` (Denegado) |
| `MaxAllowedDiscountPct` | `DECIMAL(5,2)` | NOT NULL | `DF_UserRoles_MaxAllowedDiscountPct (0.00)` | Ninguno | Límite máximo de descuento que puede autorizar | `0.00%`, `15.00%`, `30.00%` |
| `GrantedByEmployeeId` | `INT` | NOT NULL | Ninguno | `FK_UserRoles_GrantedByEmployees` | Administrador que delegó el rol | Referencia a `Employees(EmployeeId)` |
| `AssignedAt` | `DATETIME2(0)` | NOT NULL | `DF_UserRoles_AssignedAt (SYSDATETIME())`| Ninguno | Fecha y hora de otorgamiento del privilegio | `'2026-01-01 08:00:00'` |
| `IsActive` | `BIT` | NOT NULL | `DF_UserRoles_IsActive (1)` | Ninguno | Vigencia del rol | `1` (Activo) |

---

## 6. GRUPO 6: AUDITORÍA E HISTORIAL (2 TABLAS)

### 6.1 `dbo.AuditLogs`
Bitácora inmutable de auditoría forense y seguridad de datos.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `AuditLogId` | `BIGINT IDENTITY(1,1)`| NOT NULL | Ninguno | `PK_AuditLogs` | Clave primaria autonumérica de evento | `1`, `2`, `10052` |
| `EventDateTime` | `DATETIME2(0)` | NOT NULL | `DF_AuditLogs_EventDateTime (SYSDATETIME())`| Ninguno | Marca temporal exacta del servidor al ocurrir el evento | `'2026-10-18 21:00:00'` |
| `SqlLoginName` | `NVARCHAR(128)` | NOT NULL | `DF_AuditLogs_SqlLoginName (SUSER_SNAME())` | Ninguno | Login de autenticación de SQL Server ejecutor | `'sa'`, `'usr_operator_desk'` |
| `EmployeeId` | `INT` | NULL | Ninguno | `FK_AuditLogs_Employees` | Empleado de sesión identificado en aplicación | Referencia a `Employees(EmployeeId)` |
| `TargetTable` | `NVARCHAR(80)` | NOT NULL | Ninguno | Ninguno | Nombre de la tabla afectada por la operación | `'MachineryModels'`, `'Customers'` |
| `OperationType` | `VARCHAR(20)` | NOT NULL | Ninguno | `CK_AuditLogs_OperationType_Domain` | Tipo de transacción registrada | `'INSERT'`, `'UPDATE'`, `'DELETE'`, `'ADJUSTMENT'`, `'CANCELLATION'` |
| `AffectedRecordId` | `VARCHAR(50)` | NOT NULL | Ninguno | Ninguno | Clave primaria o folio del registro modificado | `'1'`, `'CTR-2026-0001'` |
| `OldValues` | `NVARCHAR(MAX)` | NULL | Ninguno | Ninguno | Estado anterior de las columnas auditadas | `'DailyRentalRate=7800.00'` |
| `NewValues` | `NVARCHAR(MAX)` | NULL | Ninguno | Ninguno | Nuevo estado registrado tras la transacción | `'DailyRentalRate=8580.00'` |
| `HostName` | `NVARCHAR(128)` | NULL | `DF_AuditLogs_HostName (HOST_NAME())` | Ninguno | Nombre de red de la estación de trabajo cliente | `'DESKTOP-SUC-01'` |

---

### 6.2 `dbo.UnitStatusHistory`
Historial cronológico de cambios de estado de cada máquina y horómetro asociado.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `StatusHistoryId` | `BIGINT IDENTITY(1,1)`| NOT NULL | Ninguno | `PK_UnitStatusHistory` | Clave primaria de evento de transición | `1`, `2` |
| `UnitId` | `INT` | NOT NULL | Ninguno | `FK_UnitStatusHistory_MachineryUnits` | Máquina que sufrió el cambio | Referencia a `MachineryUnits(UnitId)` |
| `PreviousStatusId` | `INT` | NULL | Ninguno | `FK_UnitStatusHistory_PreviousStatuses` | Estado previo de la unidad | Referencia a `UnitStatuses(UnitStatusId)` |
| `NewStatusId` | `INT` | NOT NULL | Ninguno | `FK_UnitStatusHistory_NewStatuses` | Nuevo estado asumido | Referencia a `UnitStatuses(UnitStatusId)` |
| `ChangedByEmployeeId`| `INT` | NULL | Ninguno | `FK_UnitStatusHistory_ChangedByEmployees`| Empleado que autorizó el cambio | Referencia a `Employees(EmployeeId)` |
| `ChangedAt` | `DATETIME2(0)` | NOT NULL | `DF_UnitStatusHistory_ChangedAt (SYSDATETIME())`| Ninguno | Fecha y hora de la transición | `'2026-01-16 09:30:00'` |
| `HourMeterSnapshot` | `DECIMAL(10,2)` | NOT NULL | Ninguno | Ninguno | Lectura del horómetro congelada al cambiar de estado | `100.00` h ($\ge 0$) |
| `ChangeReason` | `NVARCHAR(250)` | NOT NULL | Ninguno | Ninguno | Justificación del cambio de estatus | `N'Despacho formal por inicio de renta CTR-001'` |

---

## 7. GRUPO 7: CONFIGURACIÓN Y SOPORTE (1 TABLA)

### 7.1 `dbo.SystemConfigurations`
Parámetros globales operativos, tarifas estandarizadas y políticas fiscales.

| Columna | Tipo de Dato SQL | Nulabilidad | Default (DF_) | Restricciones | Descripción Funcional | Ejemplo Métrico / Dominio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `ConfigId` | `INT IDENTITY(1,1)` | NOT NULL | Ninguno | `PK_SystemConfigurations` | Clave primaria de parámetro | `1`, `2` |
| `ConfigKey` | `VARCHAR(60)` | NOT NULL | Ninguno | `UQ_SystemConfigurations_ConfigKey` | Clave única inmutable leída por el sistema | `'TAX_RATE_PCT'`, `'TRANSPORT_COST_PER_KM'` |
| `ConfigValue` | `NVARCHAR(150)` | NOT NULL | Ninguno | Ninguno | Valor textual o numérico del parámetro | `'16.00'`, `'45.00'`, `'26.50'` |
| `DataType` | `VARCHAR(20)` | NOT NULL | Ninguno | Ninguno | Tipo de dato esperado para casteo | `'DECIMAL'`, `'STRING'`, `'INT'` |
| `MetricUnit` | `VARCHAR(15)` | NULL | Ninguno | Ninguno | Unidad física o financiera del parámetro | `'%'`, `'MXN/km'`, `'MXN/L'`, `'h'` |
| `Description` | `NVARCHAR(250)` | NOT NULL | Ninguno | Ninguno | Explicación detallada de la política de negocio | `N'Tasa vigente de IVA aplicable'` |
| `UpdatedByEmployeeId`| `INT` | NULL | Ninguno | `FK_SystemConfigurations_Employees` | Administrador que modificó el parámetro | Referencia a `Employees(EmployeeId)` |
| `UpdatedAt` | `DATETIME2(0)` | NOT NULL | `DF_SystemConfigurations_UpdatedAt (SYSDATETIME())`| Ninguno | Fecha y hora de última modificación | `'2026-01-01 08:00:00'` |
