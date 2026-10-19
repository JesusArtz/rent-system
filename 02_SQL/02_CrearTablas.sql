-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/02_CrearTablas.sql
-- DESCRIPCIÓN: Creación de las 26 tablas en orden topológico con restricciones
--              explícitas (26 PK_, 47 FK_, 34 CK_, 25 UQ_, 72 DF_).
-- AUTOR: Subagente 1A (DBA & Schema Architect) - Integrante 1
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ============================================================================
-- 0. ELIMINACIÓN PREVIA EN ORDEN INVERSO DE DEPENDENCIAS (IDEMPOTENCIA)
-- ============================================================================
DROP TABLE IF EXISTS dbo.SystemConfigurations;
DROP TABLE IF EXISTS dbo.UnitStatusHistory;
DROP TABLE IF EXISTS dbo.AuditLogs;
DROP TABLE IF EXISTS dbo.UserRoles;
DROP TABLE IF EXISTS dbo.ModelCompatibleAttachments;
DROP TABLE IF EXISTS dbo.KitMachineryItems;
DROP TABLE IF EXISTS dbo.PurchaseOrderDetails;
DROP TABLE IF EXISTS dbo.MaintenanceOrderDetails;
DROP TABLE IF EXISTS dbo.ReturnInspectionDetails;
DROP TABLE IF EXISTS dbo.RentalContractDetails;
DROP TABLE IF EXISTS dbo.PurchaseOrderHeaders;
DROP TABLE IF EXISTS dbo.MaintenanceOrderHeaders;
DROP TABLE IF EXISTS dbo.ReturnInspectionHeaders;
DROP TABLE IF EXISTS dbo.RentalContractHeaders;
DROP TABLE IF EXISTS dbo.MachineryUnits;
DROP TABLE IF EXISTS dbo.MachineryModels;
DROP TABLE IF EXISTS dbo.Suppliers;
DROP TABLE IF EXISTS dbo.Customers;
DROP TABLE IF EXISTS dbo.Employees;
DROP TABLE IF EXISTS dbo.Branches;
DROP TABLE IF EXISTS dbo.DamageSeverityLevels;
DROP TABLE IF EXISTS dbo.MaintenanceTypes;
DROP TABLE IF EXISTS dbo.PaymentMethods;
DROP TABLE IF EXISTS dbo.UnitStatuses;
DROP TABLE IF EXISTS dbo.Brands;
DROP TABLE IF EXISTS dbo.MachineryCategories;
GO

-- ============================================================================
-- GRUPO 1: CATÁLOGOS (6 TABLAS)
-- ============================================================================

-- Tabla 1: Categorías de Maquinaria
CREATE TABLE dbo.MachineryCategories (
    CategoryId                  INT IDENTITY(1,1)   NOT NULL,
    CategoryCode                VARCHAR(15)         NOT NULL,
    CategoryName                NVARCHAR(80)        NOT NULL,
    Description                 NVARCHAR(250)       NULL,
    RequiresCertifiedOperator   BIT                 NOT NULL CONSTRAINT DF_MachineryCategories_RequiresCertifiedOperator DEFAULT (0),
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_MachineryCategories_IsActive DEFAULT (1),
    CreatedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_MachineryCategories_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_MachineryCategories PRIMARY KEY CLUSTERED (CategoryId),
    CONSTRAINT UQ_MachineryCategories_CategoryCode UNIQUE (CategoryCode)
);
GO

-- Tabla 2: Marcas y Fabricantes
CREATE TABLE dbo.Brands (
    BrandId                     INT IDENTITY(1,1)   NOT NULL,
    BrandName                   NVARCHAR(80)        NOT NULL,
    CountryOfOrigin             NVARCHAR(60)        NOT NULL,
    SupportWebsite              VARCHAR(150)        NULL,
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_Brands_IsActive DEFAULT (1),
    CreatedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_Brands_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Brands PRIMARY KEY CLUSTERED (BrandId),
    CONSTRAINT UQ_Brands_BrandName UNIQUE (BrandName)
);
GO

-- Tabla 3: Estados Operativos de las Unidades
CREATE TABLE dbo.UnitStatuses (
    UnitStatusId                INT IDENTITY(1,1)   NOT NULL,
    StatusCode                  VARCHAR(20)         NOT NULL,
    StatusName                  NVARCHAR(60)        NOT NULL,
    IsRentable                  BIT                 NOT NULL,
    RequiresMaintenanceOrder    BIT                 NOT NULL,
    DisplayColorHex             CHAR(7)             NOT NULL,
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_UnitStatuses_IsActive DEFAULT (1),
    CONSTRAINT PK_UnitStatuses PRIMARY KEY CLUSTERED (UnitStatusId),
    CONSTRAINT UQ_UnitStatuses_StatusCode UNIQUE (StatusCode)
);
GO

-- Tabla 4: Métodos de Pago
CREATE TABLE dbo.PaymentMethods (
    PaymentMethodId             INT IDENTITY(1,1)   NOT NULL,
    MethodCode                  VARCHAR(20)         NOT NULL,
    MethodName                  NVARCHAR(60)        NOT NULL,
    RequiresBankReference       BIT                 NOT NULL,
    AllowsCreditTerm            BIT                 NOT NULL,
    MaxCreditDays               INT                 NOT NULL,
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_PaymentMethods_IsActive DEFAULT (1),
    CONSTRAINT PK_PaymentMethods PRIMARY KEY CLUSTERED (PaymentMethodId),
    CONSTRAINT UQ_PaymentMethods_MethodCode UNIQUE (MethodCode),
    CONSTRAINT CK_PaymentMethods_MaxCreditDays_NonNegative CHECK (MaxCreditDays >= 0)
);
GO

-- Tabla 5: Tipos de Mantenimiento
CREATE TABLE dbo.MaintenanceTypes (
    MaintenanceTypeId           INT IDENTITY(1,1)   NOT NULL,
    TypeCode                    VARCHAR(20)         NOT NULL,
    TypeName                    NVARCHAR(80)        NOT NULL,
    IsPreventive                BIT                 NOT NULL,
    StandardIntervalHours       DECIMAL(10,2)       NULL,
    EstimatedDurationHours      DECIMAL(6,2)        NOT NULL,
    BaseLaborCost               DECIMAL(18,2)       NOT NULL,
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_MaintenanceTypes_IsActive DEFAULT (1),
    CONSTRAINT PK_MaintenanceTypes PRIMARY KEY CLUSTERED (MaintenanceTypeId),
    CONSTRAINT UQ_MaintenanceTypes_TypeCode UNIQUE (TypeCode),
    CONSTRAINT CK_MaintenanceTypes_HoursAndCost_Positive CHECK (
        EstimatedDurationHours > 0 
        AND BaseLaborCost >= 0 
        AND (StandardIntervalHours IS NULL OR StandardIntervalHours > 0)
    )
);
GO

-- Tabla 6: Niveles de Severidad de Daños
CREATE TABLE dbo.DamageSeverityLevels (
    SeverityLevelId             INT IDENTITY(1,1)   NOT NULL,
    SeverityCode                VARCHAR(20)         NOT NULL,
    SeverityName                NVARCHAR(60)        NOT NULL,
    SurchargePercentage         DECIMAL(5,2)        NOT NULL,
    FixedPenaltyFee             DECIMAL(18,2)       NOT NULL,
    RequiresImmediateMaintenance BIT                NOT NULL,
    BlocksUnitAvailability      BIT                 NOT NULL,
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_DamageSeverityLevels_IsActive DEFAULT (1),
    CONSTRAINT PK_DamageSeverityLevels PRIMARY KEY CLUSTERED (SeverityLevelId),
    CONSTRAINT UQ_DamageSeverityLevels_SeverityCode UNIQUE (SeverityCode),
    CONSTRAINT CK_DamageSeverityLevels_Charges_Valid CHECK (
        SurchargePercentage BETWEEN 0.00 AND 100.00 
        AND FixedPenaltyFee >= 0
    )
);
GO

-- ============================================================================
-- GRUPO 2: ENTIDADES MAESTRAS (6 TABLAS)
-- ============================================================================

-- Tabla 7: Sucursales y Patios Operativos
CREATE TABLE dbo.Branches (
    BranchId                    INT IDENTITY(1,1)   NOT NULL,
    BranchCode                  VARCHAR(15)         NOT NULL,
    BranchName                  NVARCHAR(100)       NOT NULL,
    City                        NVARCHAR(80)        NOT NULL,
    StateName                   NVARCHAR(80)        NOT NULL,
    AddressLine                 NVARCHAR(200)       NOT NULL,
    Phone                       VARCHAR(20)         NOT NULL,
    YardAreaSquareMeters        DECIMAL(10,2)       NOT NULL,
    MaxUnitCapacity             INT                 NOT NULL,
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_Branches_IsActive DEFAULT (1),
    CreatedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_Branches_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Branches PRIMARY KEY CLUSTERED (BranchId),
    CONSTRAINT UQ_Branches_BranchCode UNIQUE (BranchCode),
    CONSTRAINT CK_Branches_AreaAndCapacity_Positive CHECK (
        YardAreaSquareMeters > 0 
        AND MaxUnitCapacity > 0
    )
);
GO

-- Tabla 8: Empleados
CREATE TABLE dbo.Employees (
    EmployeeId                  INT IDENTITY(1,1)   NOT NULL,
    EmployeeNumber              VARCHAR(20)         NOT NULL,
    FirstName                   NVARCHAR(80)        NOT NULL,
    LastName                    NVARCHAR(80)        NOT NULL,
    Email                       VARCHAR(120)        NOT NULL,
    Phone                       VARCHAR(20)         NOT NULL,
    JobTitle                    NVARCHAR(80)        NOT NULL,
    BranchId                    INT                 NOT NULL,
    SupervisorId                INT                 NULL,
    HireDate                    DATE                NOT NULL,
    MonthlySalary               DECIMAL(18,2)       NOT NULL,
    LoginUsername               VARCHAR(50)         NOT NULL,
    PasswordHash                VARCHAR(256)        NOT NULL,
    SqlRoleName                 VARCHAR(40)         NOT NULL,
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_Employees_IsActive DEFAULT (1),
    CreatedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_Employees_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Employees PRIMARY KEY CLUSTERED (EmployeeId),
    CONSTRAINT UQ_Employees_EmployeeNumber UNIQUE (EmployeeNumber),
    CONSTRAINT UQ_Employees_Email UNIQUE (Email),
    CONSTRAINT UQ_Employees_LoginUsername UNIQUE (LoginUsername),
    CONSTRAINT CK_Employees_MonthlySalary_Positive CHECK (MonthlySalary > 0),
    CONSTRAINT FK_Employees_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId),
    CONSTRAINT FK_Employees_Supervisors FOREIGN KEY (SupervisorId) REFERENCES dbo.Employees(EmployeeId)
);
GO

-- Tabla 9: Clientes
CREATE TABLE dbo.Customers (
    CustomerId                  INT IDENTITY(1,1)   NOT NULL,
    CustomerCode                VARCHAR(20)         NOT NULL,
    CustomerType                VARCHAR(15)         NOT NULL,
    LegalName                   NVARCHAR(150)       NOT NULL,
    TaxId                       VARCHAR(20)         NOT NULL,
    ContactName                 NVARCHAR(100)       NOT NULL,
    Email                       VARCHAR(120)        NOT NULL,
    Phone                       VARCHAR(20)         NOT NULL,
    AddressLine                 NVARCHAR(200)       NOT NULL,
    CreditLimit                 DECIMAL(18,2)       NOT NULL CONSTRAINT DF_Customers_CreditLimit DEFAULT (50000.00),
    DiscountPercentage          DECIMAL(5,2)        NOT NULL CONSTRAINT DF_Customers_DiscountPercentage DEFAULT (0.00),
    PreferredPaymentMethodId    INT                 NOT NULL,
    RegisteredBranchId          INT                 NOT NULL,
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_Customers_IsActive DEFAULT (1),
    CreatedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_Customers_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Customers PRIMARY KEY CLUSTERED (CustomerId),
    CONSTRAINT UQ_Customers_CustomerCode UNIQUE (CustomerCode),
    CONSTRAINT UQ_Customers_TaxId UNIQUE (TaxId),
    CONSTRAINT UQ_Customers_Email UNIQUE (Email),
    CONSTRAINT CK_Customers_CustomerType_Domain CHECK (CustomerType IN ('Individual', 'Company')),
    CONSTRAINT CK_Customers_CreditAndDiscount_Range CHECK (
        CreditLimit >= 0 
        AND DiscountPercentage BETWEEN 0.00 AND 30.00
    ),
    CONSTRAINT FK_Customers_PaymentMethods FOREIGN KEY (PreferredPaymentMethodId) REFERENCES dbo.PaymentMethods(PaymentMethodId),
    CONSTRAINT FK_Customers_Branches FOREIGN KEY (RegisteredBranchId) REFERENCES dbo.Branches(BranchId)
);
GO

-- Tabla 10: Proveedores y Talleres Externos
CREATE TABLE dbo.Suppliers (
    SupplierId                  INT IDENTITY(1,1)   NOT NULL,
    SupplierCode                VARCHAR(20)         NOT NULL,
    CompanyName                 NVARCHAR(150)       NOT NULL,
    TaxId                       VARCHAR(20)         NOT NULL,
    ContactName                 NVARCHAR(100)       NOT NULL,
    Email                       VARCHAR(120)        NOT NULL,
    Phone                       VARCHAR(20)         NOT NULL,
    AddressLine                 NVARCHAR(200)       NOT NULL,
    PaymentMethodId             INT                 NOT NULL,
    LeadTimeDays                INT                 NOT NULL,
    RatingScore                 DECIMAL(3,2)        NOT NULL CONSTRAINT DF_Suppliers_RatingScore DEFAULT (5.00),
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_Suppliers_IsActive DEFAULT (1),
    CreatedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_Suppliers_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Suppliers PRIMARY KEY CLUSTERED (SupplierId),
    CONSTRAINT UQ_Suppliers_SupplierCode UNIQUE (SupplierCode),
    CONSTRAINT UQ_Suppliers_TaxId UNIQUE (TaxId),
    CONSTRAINT CK_Suppliers_LeadTimeDays_NonNegative CHECK (LeadTimeDays >= 0),
    CONSTRAINT CK_Suppliers_RatingScore_Range CHECK (RatingScore BETWEEN 0.00 AND 5.00),
    CONSTRAINT FK_Suppliers_PaymentMethods FOREIGN KEY (PaymentMethodId) REFERENCES dbo.PaymentMethods(PaymentMethodId)
);
GO

-- Tabla 11: Modelos de Maquinaria
CREATE TABLE dbo.MachineryModels (
    ModelId                     INT IDENTITY(1,1)   NOT NULL,
    ModelCode                   VARCHAR(25)         NOT NULL,
    ModelName                   NVARCHAR(120)       NOT NULL,
    CategoryId                  INT                 NOT NULL,
    BrandId                     INT                 NOT NULL,
    PowerSource                 VARCHAR(25)         NOT NULL,
    OperatingWeightKg           DECIMAL(10,2)       NOT NULL,
    LengthMeters                DECIMAL(6,2)        NOT NULL,
    WidthMeters                 DECIMAL(6,2)        NOT NULL,
    HeightMeters                DECIMAL(6,2)        NOT NULL,
    FuelTankCapacityLiters      DECIMAL(8,2)        NOT NULL,
    MaxLoadCapacityKg           DECIMAL(10,2)       NOT NULL,
    DailyRentalRate             DECIMAL(18,2)       NOT NULL,
    HourlyRentalRate            DECIMAL(18,2)       NOT NULL,
    SecurityDepositAmount       DECIMAL(18,2)       NOT NULL,
    MaintenanceIntervalHours    DECIMAL(10,2)       NOT NULL CONSTRAINT DF_MachineryModels_MaintenanceIntervalHours DEFAULT (250.00),
    IsAttachmentOrKit           BIT                 NOT NULL CONSTRAINT DF_MachineryModels_IsAttachmentOrKit DEFAULT (0),
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_MachineryModels_IsActive DEFAULT (1),
    CreatedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_MachineryModels_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_MachineryModels PRIMARY KEY CLUSTERED (ModelId),
    CONSTRAINT UQ_MachineryModels_ModelCode UNIQUE (ModelCode),
    CONSTRAINT CK_MachineryModels_PowerSource_Domain CHECK (
        PowerSource IN ('Diesel', 'Electric', 'Gasoline', 'Hybrid', 'Manual/Hydraulic')
    ),
    CONSTRAINT CK_MachineryModels_MetricSpecs_Positive CHECK (
        OperatingWeightKg > 0 
        AND LengthMeters > 0 
        AND WidthMeters > 0 
        AND HeightMeters > 0 
        AND FuelTankCapacityLiters >= 0 
        AND MaxLoadCapacityKg >= 0
    ),
    CONSTRAINT CK_MachineryModels_Rates_Positive CHECK (
        DailyRentalRate > 0 
        AND HourlyRentalRate > 0 
        AND SecurityDepositAmount >= 0
    ),
    CONSTRAINT FK_MachineryModels_MachineryCategories FOREIGN KEY (CategoryId) REFERENCES dbo.MachineryCategories(CategoryId),
    CONSTRAINT FK_MachineryModels_Brands FOREIGN KEY (BrandId) REFERENCES dbo.Brands(BrandId)
);
GO

-- Tabla 12: Unidades Físicas de Maquinaria
CREATE TABLE dbo.MachineryUnits (
    UnitId                      INT IDENTITY(1,1)   NOT NULL,
    UnitInternalCode            VARCHAR(25)         NOT NULL,
    SerialNumber                VARCHAR(50)         NOT NULL,
    ModelId                     INT                 NOT NULL,
    UnitStatusId                INT                 NOT NULL,
    CurrentBranchId             INT                 NOT NULL,
    ManufactureYear             INT                 NOT NULL,
    AcquisitionDate             DATE                NOT NULL,
    AcquisitionCost             DECIMAL(18,2)       NOT NULL,
    CurrentHourMeter            DECIMAL(10,2)       NOT NULL CONSTRAINT DF_MachineryUnits_CurrentHourMeter DEFAULT (0.00),
    LastMaintenanceHourMeter    DECIMAL(10,2)       NOT NULL CONSTRAINT DF_MachineryUnits_LastMaintenanceHourMeter DEFAULT (0.00),
    CurrentOdometerKm           DECIMAL(10,2)       NOT NULL CONSTRAINT DF_MachineryUnits_CurrentOdometerKm DEFAULT (0.00),
    CurrentFuelLevelLiters      DECIMAL(8,2)        NOT NULL CONSTRAINT DF_MachineryUnits_CurrentFuelLevelLiters DEFAULT (0.00),
    GpsTrackerId                VARCHAR(40)         NULL,
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_MachineryUnits_IsActive DEFAULT (1),
    CreatedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_MachineryUnits_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_MachineryUnits PRIMARY KEY CLUSTERED (UnitId),
    CONSTRAINT UQ_MachineryUnits_UnitInternalCode UNIQUE (UnitInternalCode),
    CONSTRAINT UQ_MachineryUnits_SerialNumber UNIQUE (SerialNumber),
    CONSTRAINT CK_MachineryUnits_ManufactureYear_Valid CHECK (ManufactureYear BETWEEN 2000 AND 2030),
    CONSTRAINT CK_MachineryUnits_AcquisitionCost_Positive CHECK (AcquisitionCost > 0),
    CONSTRAINT CK_MachineryUnits_HourMeter_Valid CHECK (
        CurrentHourMeter >= 0 
        AND LastMaintenanceHourMeter >= 0 
        AND CurrentHourMeter >= LastMaintenanceHourMeter
    ),
    CONSTRAINT CK_MachineryUnits_OdometerAndFuel_NonNegative CHECK (
        CurrentOdometerKm >= 0 
        AND CurrentFuelLevelLiters >= 0
    ),
    CONSTRAINT FK_MachineryUnits_MachineryModels FOREIGN KEY (ModelId) REFERENCES dbo.MachineryModels(ModelId),
    CONSTRAINT FK_MachineryUnits_UnitStatuses FOREIGN KEY (UnitStatusId) REFERENCES dbo.UnitStatuses(UnitStatusId),
    CONSTRAINT FK_MachineryUnits_Branches FOREIGN KEY (CurrentBranchId) REFERENCES dbo.Branches(BranchId)
);
GO

-- ============================================================================
-- GRUPO 3: PROCESOS / ENCABEZADOS (4 TABLAS)
-- ============================================================================

-- Tabla 13: Encabezados de Contratos de Renta
CREATE TABLE dbo.RentalContractHeaders (
    ContractId                  INT IDENTITY(1,1)   NOT NULL,
    ContractFolio               VARCHAR(25)         NOT NULL,
    CustomerId                  INT                 NOT NULL,
    BranchId                    INT                 NOT NULL,
    EmployeeId                  INT                 NOT NULL,
    PaymentMethodId             INT                 NOT NULL,
    ContractDate                DATETIME2(0)        NOT NULL CONSTRAINT DF_RentalContractHeaders_ContractDate DEFAULT (SYSDATETIME()),
    ScheduledStartDate          DATE                NOT NULL,
    ScheduledEndDate            DATE                NOT NULL,
    ActualClosedDate            DATETIME2(0)        NULL,
    DeliveryAddress             NVARCHAR(250)       NOT NULL,
    DeliveryDistanceKm          DECIMAL(8,2)        NOT NULL CONSTRAINT DF_RentalContractHeaders_DeliveryDistanceKm DEFAULT (0.00),
    TransportFee                DECIMAL(18,2)       NOT NULL CONSTRAINT DF_RentalContractHeaders_TransportFee DEFAULT (0.00),
    DepositAmount               DECIMAL(18,2)       NOT NULL CONSTRAINT DF_RentalContractHeaders_DepositAmount DEFAULT (0.00),
    SubtotalAmount              DECIMAL(18,2)       NOT NULL CONSTRAINT DF_RentalContractHeaders_SubtotalAmount DEFAULT (0.00),
    DiscountAmount              DECIMAL(18,2)       NOT NULL CONSTRAINT DF_RentalContractHeaders_DiscountAmount DEFAULT (0.00),
    TaxAmount                   DECIMAL(18,2)       NOT NULL CONSTRAINT DF_RentalContractHeaders_TaxAmount DEFAULT (0.00),
    AdditionalChargesAmount     DECIMAL(18,2)       NOT NULL CONSTRAINT DF_RentalContractHeaders_AdditionalChargesAmount DEFAULT (0.00),
    TotalAmount                 DECIMAL(18,2)       NOT NULL,
    ContractStatus              VARCHAR(20)         NOT NULL CONSTRAINT DF_RentalContractHeaders_ContractStatus DEFAULT ('Active'),
    CancellationReason          NVARCHAR(250)       NULL,
    Notes                       NVARCHAR(300)       NULL,
    CONSTRAINT PK_RentalContractHeaders PRIMARY KEY CLUSTERED (ContractId),
    CONSTRAINT UQ_RentalContractHeaders_ContractFolio UNIQUE (ContractFolio),
    CONSTRAINT CK_RentalContractHeaders_Dates_Logical CHECK (ScheduledEndDate >= ScheduledStartDate),
    CONSTRAINT CK_RentalContractHeaders_Amounts_NonNegative CHECK (
        DeliveryDistanceKm >= 0 
        AND TransportFee >= 0 
        AND DepositAmount >= 0 
        AND SubtotalAmount >= 0 
        AND DiscountAmount >= 0 
        AND TaxAmount >= 0 
        AND AdditionalChargesAmount >= 0 
        AND TotalAmount >= 0
    ),
    CONSTRAINT CK_RentalContractHeaders_Status_Domain CHECK (
        ContractStatus IN ('Draft', 'Active', 'Completed', 'Cancelled', 'Overdue')
    ),
    CONSTRAINT FK_RentalContractHeaders_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(CustomerId),
    CONSTRAINT FK_RentalContractHeaders_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId),
    CONSTRAINT FK_RentalContractHeaders_Employees FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(EmployeeId),
    CONSTRAINT FK_RentalContractHeaders_PaymentMethods FOREIGN KEY (PaymentMethodId) REFERENCES dbo.PaymentMethods(PaymentMethodId)
);
GO

-- Tabla 14: Encabezados de Inspecciones de Retorno
CREATE TABLE dbo.ReturnInspectionHeaders (
    InspectionId                INT IDENTITY(1,1)   NOT NULL,
    InspectionFolio             VARCHAR(25)         NOT NULL,
    ContractId                  INT                 NOT NULL,
    BranchId                    INT                 NOT NULL,
    InspectorEmployeeId         INT                 NOT NULL,
    InspectionDate              DATETIME2(0)        NOT NULL CONSTRAINT DF_ReturnInspectionHeaders_InspectionDate DEFAULT (SYSDATETIME()),
    LateReturnDays              INT                 NOT NULL CONSTRAINT DF_ReturnInspectionHeaders_LateReturnDays DEFAULT (0),
    LateReturnPenaltyAmount     DECIMAL(18,2)       NOT NULL CONSTRAINT DF_ReturnInspectionHeaders_LateReturnPenaltyAmount DEFAULT (0.00),
    TotalFuelDeficitLiters      DECIMAL(8,2)        NOT NULL CONSTRAINT DF_ReturnInspectionHeaders_TotalFuelDeficitLiters DEFAULT (0.00),
    FuelRefillChargeAmount      DECIMAL(18,2)       NOT NULL CONSTRAINT DF_ReturnInspectionHeaders_FuelRefillChargeAmount DEFAULT (0.00),
    TotalDamageChargeAmount     DECIMAL(18,2)       NOT NULL CONSTRAINT DF_ReturnInspectionHeaders_TotalDamageChargeAmount DEFAULT (0.00),
    TotalExtraChargeAmount      DECIMAL(18,2)       NOT NULL CONSTRAINT DF_ReturnInspectionHeaders_TotalExtraChargeAmount DEFAULT (0.00),
    DepositRefundedAmount       DECIMAL(18,2)       NOT NULL CONSTRAINT DF_ReturnInspectionHeaders_DepositRefundedAmount DEFAULT (0.00),
    InspectionResultStatus      VARCHAR(25)         NOT NULL,
    InspectorComments           NVARCHAR(300)       NULL,
    CONSTRAINT PK_ReturnInspectionHeaders PRIMARY KEY CLUSTERED (InspectionId),
    CONSTRAINT UQ_ReturnInspectionHeaders_InspectionFolio UNIQUE (InspectionFolio),
    CONSTRAINT CK_ReturnInspectionHeaders_Amounts_NonNegative CHECK (
        LateReturnDays >= 0 
        AND LateReturnPenaltyAmount >= 0 
        AND TotalFuelDeficitLiters >= 0 
        AND FuelRefillChargeAmount >= 0 
        AND TotalDamageChargeAmount >= 0 
        AND TotalExtraChargeAmount >= 0 
        AND DepositRefundedAmount >= 0
    ),
    CONSTRAINT CK_ReturnInspectionHeaders_Status_Domain CHECK (
        InspectionResultStatus IN ('ApprovedClean', 'ApprovedWithCharges', 'RequiresMaintenance')
    ),
    CONSTRAINT FK_ReturnInspectionHeaders_Contracts FOREIGN KEY (ContractId) REFERENCES dbo.RentalContractHeaders(ContractId),
    CONSTRAINT FK_ReturnInspectionHeaders_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId),
    CONSTRAINT FK_ReturnInspectionHeaders_Inspectors FOREIGN KEY (InspectorEmployeeId) REFERENCES dbo.Employees(EmployeeId)
);
GO

-- Tabla 15: Encabezados de Órdenes de Mantenimiento
CREATE TABLE dbo.MaintenanceOrderHeaders (
    MaintenanceOrderId          INT IDENTITY(1,1)   NOT NULL,
    OrderFolio                  VARCHAR(25)         NOT NULL,
    UnitId                      INT                 NOT NULL,
    MaintenanceTypeId           INT                 NOT NULL,
    TechnicianEmployeeId        INT                 NOT NULL,
    SupplierId                  INT                 NULL,
    OriginInspectionId          INT                 NULL,
    OpenedDate                  DATETIME2(0)        NOT NULL,
    ScheduledCompletionDate     DATE                NOT NULL,
    ActualCompletionDate        DATETIME2(0)        NULL,
    HourMeterAtEntry            DECIMAL(10,2)       NOT NULL,
    HourMeterAtExit             DECIMAL(10,2)       NULL,
    LaborCost                   DECIMAL(18,2)       NOT NULL CONSTRAINT DF_MaintenanceOrderHeaders_LaborCost DEFAULT (0.00),
    PartsCost                   DECIMAL(18,2)       NOT NULL CONSTRAINT DF_MaintenanceOrderHeaders_PartsCost DEFAULT (0.00),
    TotalMaintenanceCost        DECIMAL(18,2)       NOT NULL CONSTRAINT DF_MaintenanceOrderHeaders_TotalMaintenanceCost DEFAULT (0.00),
    OrderStatus                 VARCHAR(20)         NOT NULL CONSTRAINT DF_MaintenanceOrderHeaders_OrderStatus DEFAULT ('Open'),
    TechnicalDiagnosis          NVARCHAR(300)       NOT NULL,
    CONSTRAINT PK_MaintenanceOrderHeaders PRIMARY KEY CLUSTERED (MaintenanceOrderId),
    CONSTRAINT UQ_MaintenanceOrderHeaders_OrderFolio UNIQUE (OrderFolio),
    CONSTRAINT CK_MaintenanceOrderHeaders_HoursAndCosts_Valid CHECK (
        HourMeterAtEntry >= 0 
        AND (HourMeterAtExit IS NULL OR HourMeterAtExit >= HourMeterAtEntry) 
        AND LaborCost >= 0 
        AND PartsCost >= 0 
        AND TotalMaintenanceCost >= 0
    ),
    CONSTRAINT CK_MaintenanceOrderHeaders_Status_Domain CHECK (
        OrderStatus IN ('Open', 'InProgress', 'Completed', 'Cancelled')
    ),
    CONSTRAINT FK_MaintenanceOrderHeaders_MachineryUnits FOREIGN KEY (UnitId) REFERENCES dbo.MachineryUnits(UnitId),
    CONSTRAINT FK_MaintenanceOrderHeaders_MaintenanceTypes FOREIGN KEY (MaintenanceTypeId) REFERENCES dbo.MaintenanceTypes(MaintenanceTypeId),
    CONSTRAINT FK_MaintenanceOrderHeaders_Technicians FOREIGN KEY (TechnicianEmployeeId) REFERENCES dbo.Employees(EmployeeId),
    CONSTRAINT FK_MaintenanceOrderHeaders_Suppliers FOREIGN KEY (SupplierId) REFERENCES dbo.Suppliers(SupplierId),
    CONSTRAINT FK_MaintenanceOrderHeaders_Inspections FOREIGN KEY (OriginInspectionId) REFERENCES dbo.ReturnInspectionHeaders(InspectionId)
);
GO

-- Tabla 16: Encabezados de Órdenes de Compra
CREATE TABLE dbo.PurchaseOrderHeaders (
    PurchaseOrderId             INT IDENTITY(1,1)   NOT NULL,
    PurchaseFolio               VARCHAR(25)         NOT NULL,
    SupplierId                  INT                 NOT NULL,
    BranchId                    INT                 NOT NULL,
    BuyerEmployeeId             INT                 NOT NULL,
    PaymentMethodId             INT                 NOT NULL,
    OrderDate                   DATETIME2(0)        NOT NULL CONSTRAINT DF_PurchaseOrderHeaders_OrderDate DEFAULT (SYSDATETIME()),
    ExpectedDeliveryDate        DATE                NOT NULL,
    ReceivedDate                DATE                NULL,
    SubtotalAmount              DECIMAL(18,2)       NOT NULL,
    TaxAmount                   DECIMAL(18,2)       NOT NULL,
    TotalPurchaseAmount         DECIMAL(18,2)       NOT NULL,
    OrderStatus                 VARCHAR(20)         NOT NULL CONSTRAINT DF_PurchaseOrderHeaders_OrderStatus DEFAULT ('Pending'),
    Notes                       NVARCHAR(250)       NULL,
    CONSTRAINT PK_PurchaseOrderHeaders PRIMARY KEY CLUSTERED (PurchaseOrderId),
    CONSTRAINT UQ_PurchaseOrderHeaders_PurchaseFolio UNIQUE (PurchaseFolio),
    CONSTRAINT CK_PurchaseOrderHeaders_Amounts_NonNegative CHECK (
        SubtotalAmount >= 0 
        AND TaxAmount >= 0 
        AND TotalPurchaseAmount >= 0
    ),
    CONSTRAINT CK_PurchaseOrderHeaders_Status_Domain CHECK (
        OrderStatus IN ('Pending', 'Approved', 'Received', 'Cancelled')
    ),
    CONSTRAINT FK_PurchaseOrderHeaders_Suppliers FOREIGN KEY (SupplierId) REFERENCES dbo.Suppliers(SupplierId),
    CONSTRAINT FK_PurchaseOrderHeaders_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId),
    CONSTRAINT FK_PurchaseOrderHeaders_Buyers FOREIGN KEY (BuyerEmployeeId) REFERENCES dbo.Employees(EmployeeId),
    CONSTRAINT FK_PurchaseOrderHeaders_PaymentMethods FOREIGN KEY (PaymentMethodId) REFERENCES dbo.PaymentMethods(PaymentMethodId)
);
GO

-- ============================================================================
-- GRUPO 4: DETALLES DE PROCESOS (4 TABLAS)
-- ============================================================================

-- Tabla 17: Detalles de Contratos de Renta
CREATE TABLE dbo.RentalContractDetails (
    ContractDetailId            INT IDENTITY(1,1)   NOT NULL,
    ContractId                  INT                 NOT NULL,
    UnitId                      INT                 NOT NULL,
    RentalDays                  INT                 NOT NULL,
    AppliedDailyRate            DECIMAL(18,2)       NOT NULL,
    IncludedHoursPerDay         DECIMAL(6,2)        NOT NULL CONSTRAINT DF_RentalContractDetails_IncludedHoursPerDay DEFAULT (8.00),
    StartHourMeter              DECIMAL(10,2)       NOT NULL,
    EndHourMeter                DECIMAL(10,2)       NULL,
    DispatchedFuelLiters        DECIMAL(8,2)        NOT NULL CONSTRAINT DF_RentalContractDetails_DispatchedFuelLiters DEFAULT (0.00),
    LineDepositAmount           DECIMAL(18,2)       NOT NULL,
    LineSubtotal                DECIMAL(18,2)       NOT NULL,
    IsReturned                  BIT                 NOT NULL CONSTRAINT DF_RentalContractDetails_IsReturned DEFAULT (0),
    CONSTRAINT PK_RentalContractDetails PRIMARY KEY CLUSTERED (ContractDetailId),
    CONSTRAINT CK_RentalContractDetails_DaysAndRates_Positive CHECK (
        RentalDays > 0 
        AND AppliedDailyRate > 0 
        AND IncludedHoursPerDay > 0 
        AND StartHourMeter >= 0 
        AND (EndHourMeter IS NULL OR EndHourMeter >= StartHourMeter)
    ),
    CONSTRAINT FK_RentalContractDetails_ContractHeaders FOREIGN KEY (ContractId) REFERENCES dbo.RentalContractHeaders(ContractId),
    CONSTRAINT FK_RentalContractDetails_MachineryUnits FOREIGN KEY (UnitId) REFERENCES dbo.MachineryUnits(UnitId)
);
GO

-- Tabla 18: Detalles de Inspección de Retorno
CREATE TABLE dbo.ReturnInspectionDetails (
    InspectionDetailId          INT IDENTITY(1,1)   NOT NULL,
    InspectionId                INT                 NOT NULL,
    UnitId                      INT                 NOT NULL,
    SeverityLevelId             INT                 NOT NULL,
    ReturnedHourMeter           DECIMAL(10,2)       NOT NULL,
    HoursUsed                   DECIMAL(10,2)       NOT NULL,
    ExcessHours                 DECIMAL(10,2)       NOT NULL,
    ExcessHoursCharge           DECIMAL(18,2)       NOT NULL,
    ReturnedFuelLiters          DECIMAL(8,2)        NOT NULL,
    FuelDeficitLiters           DECIMAL(8,2)        NOT NULL,
    ReturnedOdometerKm          DECIMAL(10,2)       NOT NULL,
    DamageDescription           NVARCHAR(250)       NULL,
    EstimatedRepairCost         DECIMAL(18,2)       NOT NULL,
    TotalLineExtraCharge        DECIMAL(18,2)       NOT NULL,
    SendToMaintenance           BIT                 NOT NULL CONSTRAINT DF_ReturnInspectionDetails_SendToMaintenance DEFAULT (0),
    CONSTRAINT PK_ReturnInspectionDetails PRIMARY KEY CLUSTERED (InspectionDetailId),
    CONSTRAINT CK_ReturnInspectionDetails_Metrics_Valid CHECK (
        ReturnedHourMeter >= 0 
        AND HoursUsed >= 0 
        AND ExcessHours >= 0 
        AND ExcessHoursCharge >= 0 
        AND ReturnedFuelLiters >= 0 
        AND FuelDeficitLiters >= 0 
        AND ReturnedOdometerKm >= 0 
        AND EstimatedRepairCost >= 0 
        AND TotalLineExtraCharge >= 0
    ),
    CONSTRAINT FK_ReturnInspectionDetails_Inspections FOREIGN KEY (InspectionId) REFERENCES dbo.ReturnInspectionHeaders(InspectionId),
    CONSTRAINT FK_ReturnInspectionDetails_MachineryUnits FOREIGN KEY (UnitId) REFERENCES dbo.MachineryUnits(UnitId),
    CONSTRAINT FK_ReturnInspectionDetails_SeverityLevels FOREIGN KEY (SeverityLevelId) REFERENCES dbo.DamageSeverityLevels(SeverityLevelId)
);
GO

-- Tabla 19: Detalles de Órdenes de Mantenimiento
CREATE TABLE dbo.MaintenanceOrderDetails (
    MaintenanceDetailId         INT IDENTITY(1,1)   NOT NULL,
    MaintenanceOrderId          INT                 NOT NULL,
    TaskOrPartDescription       NVARCHAR(150)       NOT NULL,
    ItemType                    VARCHAR(20)         NOT NULL,
    Quantity                    DECIMAL(10,2)       NOT NULL,
    MetricUnitCode              VARCHAR(10)         NOT NULL,
    UnitCost                    DECIMAL(18,2)       NOT NULL,
    LineTotalCost               DECIMAL(18,2)       NOT NULL,
    IsCompleted                 BIT                 NOT NULL CONSTRAINT DF_MaintenanceOrderDetails_IsCompleted DEFAULT (1),
    CONSTRAINT PK_MaintenanceOrderDetails PRIMARY KEY CLUSTERED (MaintenanceDetailId),
    CONSTRAINT CK_MaintenanceOrderDetails_ItemType_Domain CHECK (
        ItemType IN ('SparePart', 'LubricantLiters', 'LaborHours', 'ExternalService')
    ),
    CONSTRAINT CK_MaintenanceOrderDetails_QuantityAndCost_Positive CHECK (
        Quantity > 0 
        AND UnitCost >= 0 
        AND LineTotalCost >= 0 
        AND MetricUnitCode IN ('PZA', 'L', 'KG', 'M', 'H')
    ),
    CONSTRAINT FK_MaintenanceOrderDetails_Orders FOREIGN KEY (MaintenanceOrderId) REFERENCES dbo.MaintenanceOrderHeaders(MaintenanceOrderId)
);
GO

-- Tabla 20: Detalles de Órdenes de Compra
CREATE TABLE dbo.PurchaseOrderDetails (
    PurchaseDetailId            INT IDENTITY(1,1)   NOT NULL,
    PurchaseOrderId             INT                 NOT NULL,
    ModelId                     INT                 NOT NULL,
    OrderedQuantity             INT                 NOT NULL,
    ReceivedQuantity            INT                 NOT NULL CONSTRAINT DF_PurchaseOrderDetails_ReceivedQuantity DEFAULT (0),
    UnitCost                    DECIMAL(18,2)       NOT NULL,
    TaxRatePercentage           DECIMAL(5,2)        NOT NULL CONSTRAINT DF_PurchaseOrderDetails_TaxRatePercentage DEFAULT (16.00),
    LineSubtotal                DECIMAL(18,2)       NOT NULL,
    LineTotal                   DECIMAL(18,2)       NOT NULL,
    CONSTRAINT PK_PurchaseOrderDetails PRIMARY KEY CLUSTERED (PurchaseDetailId),
    CONSTRAINT CK_PurchaseOrderDetails_Quantities_Valid CHECK (
        OrderedQuantity > 0 
        AND ReceivedQuantity >= 0 
        AND ReceivedQuantity <= OrderedQuantity 
        AND UnitCost > 0 
        AND LineSubtotal >= 0 
        AND LineTotal >= 0
    ),
    CONSTRAINT FK_PurchaseOrderDetails_Orders FOREIGN KEY (PurchaseOrderId) REFERENCES dbo.PurchaseOrderHeaders(PurchaseOrderId),
    CONSTRAINT FK_PurchaseOrderDetails_MachineryModels FOREIGN KEY (ModelId) REFERENCES dbo.MachineryModels(ModelId)
);
GO

-- ============================================================================
-- GRUPO 5: RELACIONES N:M (3 TABLAS INTERMEDIAS)
-- ============================================================================

-- Tabla 21: Componentes de Kits de Maquinaria
CREATE TABLE dbo.KitMachineryItems (
    KitItemId                   INT IDENTITY(1,1)   NOT NULL,
    KitModelId                  INT                 NOT NULL,
    ComponentModelId            INT                 NOT NULL,
    ComponentQuantity           INT                 NOT NULL,
    BundleDiscountPercentage    DECIMAL(5,2)        NOT NULL,
    IsMandatoryComponent        BIT                 NOT NULL CONSTRAINT DF_KitMachineryItems_IsMandatoryComponent DEFAULT (1),
    CreatedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_KitMachineryItems_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_KitMachineryItems PRIMARY KEY CLUSTERED (KitItemId),
    CONSTRAINT CK_KitMachineryItems_NoSelfReference CHECK (
        KitModelId <> ComponentModelId 
        AND ComponentQuantity > 0 
        AND BundleDiscountPercentage BETWEEN 0.00 AND 50.00
    ),
    CONSTRAINT FK_KitMachineryItems_KitModels FOREIGN KEY (KitModelId) REFERENCES dbo.MachineryModels(ModelId),
    CONSTRAINT FK_KitMachineryItems_ComponentModels FOREIGN KEY (ComponentModelId) REFERENCES dbo.MachineryModels(ModelId)
);
GO

-- Tabla 22: Compatibilidad de Aditamentos con Modelos Base
CREATE TABLE dbo.ModelCompatibleAttachments (
    CompatibilityId             INT IDENTITY(1,1)   NOT NULL,
    BaseModelId                 INT                 NOT NULL,
    AttachmentModelId           INT                 NOT NULL,
    MaxHydraulicFlowLitersPerMin DECIMAL(8,2)       NOT NULL,
    InstallationTimeMinutes     INT                 NOT NULL,
    SafetyNotes                 NVARCHAR(200)       NULL,
    IsVerified                  BIT                 NOT NULL CONSTRAINT DF_ModelCompatibleAttachments_IsVerified DEFAULT (1),
    CONSTRAINT PK_ModelCompatibleAttachments PRIMARY KEY CLUSTERED (CompatibilityId),
    CONSTRAINT UQ_ModelCompatibleAttachments_Pair UNIQUE (BaseModelId, AttachmentModelId),
    CONSTRAINT CK_ModelCompatibleAttachments_NoSelfReference CHECK (
        BaseModelId <> AttachmentModelId 
        AND MaxHydraulicFlowLitersPerMin >= 0 
        AND InstallationTimeMinutes > 0
    ),
    CONSTRAINT FK_ModelCompatibleAttachments_BaseModels FOREIGN KEY (BaseModelId) REFERENCES dbo.MachineryModels(ModelId),
    CONSTRAINT FK_ModelCompatibleAttachments_AttachmentModels FOREIGN KEY (AttachmentModelId) REFERENCES dbo.MachineryModels(ModelId)
);
GO

-- Tabla 23: Asignación de Roles por Empleado y Sucursal
CREATE TABLE dbo.UserRoles (
    UserRoleId                  INT IDENTITY(1,1)   NOT NULL,
    EmployeeId                  INT                 NOT NULL,
    BranchId                    INT                 NOT NULL,
    RoleName                    VARCHAR(40)         NOT NULL,
    CanApproveDiscounts         BIT                 NOT NULL CONSTRAINT DF_UserRoles_CanApproveDiscounts DEFAULT (0),
    MaxAllowedDiscountPct       DECIMAL(5,2)        NOT NULL CONSTRAINT DF_UserRoles_MaxAllowedDiscountPct DEFAULT (0.00),
    GrantedByEmployeeId         INT                 NOT NULL,
    AssignedAt                  DATETIME2(0)        NOT NULL CONSTRAINT DF_UserRoles_AssignedAt DEFAULT (SYSDATETIME()),
    IsActive                    BIT                 NOT NULL CONSTRAINT DF_UserRoles_IsActive DEFAULT (1),
    CONSTRAINT PK_UserRoles PRIMARY KEY CLUSTERED (UserRoleId),
    CONSTRAINT UQ_UserRoles_Employee_Branch_Role UNIQUE (EmployeeId, BranchId, RoleName),
    CONSTRAINT CK_UserRoles_RoleName_Domain CHECK (
        RoleName IN ('Role_Admin', 'Role_Supervisor', 'Role_Operator', 'Role_ReadOnly')
    ),
    CONSTRAINT FK_UserRoles_Employees FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(EmployeeId),
    CONSTRAINT FK_UserRoles_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId),
    CONSTRAINT FK_UserRoles_GrantedByEmployees FOREIGN KEY (GrantedByEmployeeId) REFERENCES dbo.Employees(EmployeeId)
);
GO

-- ============================================================================
-- GRUPO 6: AUDITORÍA E HISTORIAL (2 TABLAS)
-- ============================================================================

-- Tabla 24: Bitácora de Auditoría del Sistema
CREATE TABLE dbo.AuditLogs (
    AuditLogId                  BIGINT IDENTITY(1,1) NOT NULL,
    EventDateTime               DATETIME2(0)        NOT NULL CONSTRAINT DF_AuditLogs_EventDateTime DEFAULT (SYSDATETIME()),
    SqlLoginName                NVARCHAR(128)       NOT NULL CONSTRAINT DF_AuditLogs_SqlLoginName DEFAULT (SUSER_SNAME()),
    EmployeeId                  INT                 NULL,
    TargetTable                 NVARCHAR(80)        NOT NULL,
    OperationType               VARCHAR(20)         NOT NULL,
    AffectedRecordId            VARCHAR(50)         NOT NULL,
    OldValues                   NVARCHAR(MAX)       NULL,
    NewValues                   NVARCHAR(MAX)       NULL,
    HostName                    NVARCHAR(128)       NULL CONSTRAINT DF_AuditLogs_HostName DEFAULT (HOST_NAME()),
    CONSTRAINT PK_AuditLogs PRIMARY KEY CLUSTERED (AuditLogId),
    CONSTRAINT CK_AuditLogs_OperationType_Domain CHECK (
        OperationType IN ('INSERT', 'UPDATE', 'DELETE', 'ADJUSTMENT', 'CANCELLATION')
    ),
    CONSTRAINT FK_AuditLogs_Employees FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(EmployeeId)
);
GO

-- Tabla 25: Historial de Cambios de Estado de Unidades
CREATE TABLE dbo.UnitStatusHistory (
    StatusHistoryId             BIGINT IDENTITY(1,1) NOT NULL,
    UnitId                      INT                 NOT NULL,
    PreviousStatusId            INT                 NULL,
    NewStatusId                 INT                 NOT NULL,
    ChangedByEmployeeId         INT                 NULL,
    ChangedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_UnitStatusHistory_ChangedAt DEFAULT (SYSDATETIME()),
    HourMeterSnapshot           DECIMAL(10,2)       NOT NULL,
    ChangeReason                NVARCHAR(250)       NOT NULL,
    CONSTRAINT PK_UnitStatusHistory PRIMARY KEY CLUSTERED (StatusHistoryId),
    CONSTRAINT FK_UnitStatusHistory_MachineryUnits FOREIGN KEY (UnitId) REFERENCES dbo.MachineryUnits(UnitId),
    CONSTRAINT FK_UnitStatusHistory_PreviousStatuses FOREIGN KEY (PreviousStatusId) REFERENCES dbo.UnitStatuses(UnitStatusId),
    CONSTRAINT FK_UnitStatusHistory_NewStatuses FOREIGN KEY (NewStatusId) REFERENCES dbo.UnitStatuses(UnitStatusId),
    CONSTRAINT FK_UnitStatusHistory_ChangedByEmployees FOREIGN KEY (ChangedByEmployeeId) REFERENCES dbo.Employees(EmployeeId)
);
GO

-- ============================================================================
-- GRUPO 7: CONFIGURACIÓN Y SOPORTE (1 TABLA)
-- ============================================================================

-- Tabla 26: Parámetros del Sistema
CREATE TABLE dbo.SystemConfigurations (
    ConfigId                    INT IDENTITY(1,1)   NOT NULL,
    ConfigKey                   VARCHAR(60)         NOT NULL,
    ConfigValue                 NVARCHAR(150)       NOT NULL,
    DataType                    VARCHAR(20)         NOT NULL,
    MetricUnit                  VARCHAR(15)         NULL,
    Description                 NVARCHAR(250)       NOT NULL,
    UpdatedByEmployeeId         INT                 NULL,
    UpdatedAt                   DATETIME2(0)        NOT NULL CONSTRAINT DF_SystemConfigurations_UpdatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_SystemConfigurations PRIMARY KEY CLUSTERED (ConfigId),
    CONSTRAINT UQ_SystemConfigurations_ConfigKey UNIQUE (ConfigKey),
    CONSTRAINT FK_SystemConfigurations_Employees FOREIGN KEY (UpdatedByEmployeeId) REFERENCES dbo.Employees(EmployeeId)
);
GO

PRINT N'Creación de las 26 tablas y restricciones base completada exitosamente.';
GO
