-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/04_DatosDemo.sql
-- DESCRIPCIÓN: Carga de datos semilla deterministas (Seed Data) en las 26 tablas
--              del sistema en estricto orden topológico, respetando integridad
--              referencial, restricciones de dominio (CK_), unicidad (UQ_) y
--              unidades métricas decimales (kg, m, L, km, h).
-- AUTOR: Subagente 1B (SQL Seed Data Engineer) - Integrantes 2 y 3
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

PRINT N'============================================================================';
PRINT N'Iniciando carga de datos demo deterministas en MachineryRentalDB...';
PRINT N'============================================================================';
GO

-- ============================================================================
-- GRUPO 1: CATÁLOGOS (6 TABLAS, 10 REGISTROS CADA UNA = 60 FILAS)
-- ============================================================================

-- Tabla 1: MachineryCategories (10 filas)
PRINT N'Cargando dbo.MachineryCategories (10 registros)...';
SET IDENTITY_INSERT dbo.MachineryCategories ON;

INSERT INTO dbo.MachineryCategories (
    CategoryId, CategoryCode, CategoryName, Description, RequiresCertifiedOperator, IsActive, CreatedAt
)
VALUES
    (1, 'CAT-EXCAV', N'Excavación y Movimiento de Tierras', N'Maquinaria pesada para excavación profunda, zanjado y desmonte de terreno', 1, 1, '2026-01-01 08:00:00'),
    (2, 'CAT-COMPACT', N'Compactación y Pavimentación', N'Rodillos compactadores lisos, pata de cabra y bailarinas para terracerías', 0, 1, '2026-01-01 08:00:00'),
    (3, 'CAT-ELEVAC', N'Elevación y Plataformas de Trabajo', N'Plataformas de tijera, brazos articulados y manipuladores telescópicos', 1, 1, '2026-01-01 08:00:00'),
    (4, 'CAT-CONCRETO', N'Concreto y Bombeo', N'Revolvedoras, vibradores de concreto, bombas de pluma y allanadoras', 0, 1, '2026-01-01 08:00:00'),
    (5, 'CAT-ENERGIA', N'Generación de Energía e Iluminación', N'Plantas de luz a diésel, torres de iluminación y tableros de transferencia', 0, 1, '2026-01-01 08:00:00'),
    (6, 'CAT-DEMOLIC', N'Demolición y Martillos Hidráulicos', N'Martillos demoledores neumáticos, cizallas y quebradores hidráulicos', 1, 1, '2026-01-01 08:00:00'),
    (7, 'CAT-BOMBEO', N'Bombeo de Agua y Drenaje', N'Motobombas autocebantes, bombas sumergibles para lodos e inundaciones', 0, 1, '2026-01-01 08:00:00'),
    (8, 'CAT-COMPRES', N'Compresores de Aire y Neumática', N'Compresores de tornillo portátiles para herramientas y samblasteo', 0, 1, '2026-01-01 08:00:00'),
    (9, 'CAT-CARGA', N'Carga y Manipulación de Materiales', N'Minicargadores sobre orugas y ruedas, montacargas todo terreno', 1, 1, '2026-01-01 08:00:00'),
    (10, 'CAT-ADITAM', N'Aditamentos y Herramientas Especiales', N'Cucharones especiales, barrenadoras hidráulicas, barredoras y kits de obra', 0, 1, '2026-01-01 08:00:00');

SET IDENTITY_INSERT dbo.MachineryCategories OFF;
GO

-- Tabla 2: Brands (10 filas)
PRINT N'Cargando dbo.Brands (10 registros)...';
SET IDENTITY_INSERT dbo.Brands ON;

INSERT INTO dbo.Brands (
    BrandId, BrandName, CountryOfOrigin, SupportWebsite, IsActive, CreatedAt
)
VALUES
    (1, N'Caterpillar', N'Estados Unidos', 'https://www.cat.com/es_MX.html', 1, '2026-01-01 08:00:00'),
    (2, N'Komatsu', N'Japón', 'https://www.komatsu.lat/es/', 1, '2026-01-01 08:00:00'),
    (3, N'Bobcat', N'Estados Unidos', 'https://www.bobcat.com', 1, '2026-01-01 08:00:00'),
    (4, N'JCB', N'Reino Unido', 'https://www.jcb.com', 1, '2026-01-01 08:00:00'),
    (5, N'John Deere', N'Estados Unidos', 'https://www.deere.com.mx', 1, '2026-01-01 08:00:00'),
    (6, N'Wacker Neuson', N'Alemania', 'https://www.wackerneuson.mx', 1, '2026-01-01 08:00:00'),
    (7, N'Genie', N'Estados Unidos', 'https://www.genielift.com/es', 1, '2026-01-01 08:00:00'),
    (8, N'Atlas Copco', N'Suecia', 'https://www.atlascopco.com/es-mx', 1, '2026-01-01 08:00:00'),
    (9, N'Hilti', N'Liechtenstein', 'https://www.hilti.com.mx', 1, '2026-01-01 08:00:00'),
    (10, N'Sany', N'China', 'https://www.sanyglobal.com', 1, '2026-01-01 08:00:00');

SET IDENTITY_INSERT dbo.Brands OFF;
GO

-- Tabla 3: UnitStatuses (10 filas - Mapeo idéntico a Sección 3.4A)
PRINT N'Cargando dbo.UnitStatuses (10 registros según Sección 3.4A)...';
SET IDENTITY_INSERT dbo.UnitStatuses ON;

INSERT INTO dbo.UnitStatuses (
    UnitStatusId, StatusCode, StatusName, IsRentable, RequiresMaintenanceOrder, DisplayColorHex, IsActive
)
VALUES
    (1, 'AVAILABLE', N'Disponible en Patio', 1, 0, '#28A745', 1),
    (2, 'RESERVED', N'Reservada en Borrador', 0, 0, '#17A2B8', 1),
    (3, 'RENTED', N'En Renta Activa', 0, 0, '#007BFF', 1),
    (4, 'IN_INSPECTION', N'En Inspección de Retorno', 0, 0, '#FFC107', 1),
    (5, 'MAINT_PREV', N'En Mantenimiento Preventivo', 0, 1, '#FD7E14', 1),
    (6, 'MAINT_CORR', N'En Mantenimiento Correctivo', 0, 1, '#DC3545', 1),
    (7, 'CLEANING', N'En Lavado y Descontaminación', 0, 0, '#20C997', 1),
    (8, 'IN_TRANSIT', N'En Traslado entre Sucursales', 0, 0, '#6F42C1', 1),
    (9, 'QUARANTINE', N'Retenida por Peritaje de Daños', 0, 1, '#E83E8C', 1),
    (10, 'DECOMMISSIONED', N'Baja Técnica Definitiva', 0, 0, '#6C757D', 1);

SET IDENTITY_INSERT dbo.UnitStatuses OFF;
GO

-- Tabla 4: PaymentMethods (10 filas)
PRINT N'Cargando dbo.PaymentMethods (10 registros)...';
SET IDENTITY_INSERT dbo.PaymentMethods ON;

INSERT INTO dbo.PaymentMethods (
    PaymentMethodId, MethodCode, MethodName, RequiresBankReference, AllowsCreditTerm, MaxCreditDays, IsActive
)
VALUES
    (1, 'TRANSF_SPEI', N'Transferencia Electrónica SPEI', 1, 0, 0, 1),
    (2, 'CREDIT_30D', N'Crédito Comercial a 30 Días', 1, 1, 30, 1),
    (3, 'CREDIT_15D', N'Crédito Comercial a 15 Días', 1, 1, 15, 1),
    (4, 'CREDIT_60D', N'Crédito Corporativo a 60 Días', 1, 1, 60, 1),
    (5, 'CARD_DEBIT', N'Tarjeta de Débito Bancaria', 1, 0, 0, 1),
    (6, 'CARD_CREDIT', N'Tarjeta de Crédito Corporativa', 1, 0, 0, 1),
    (7, 'CASH_MXN', N'Efectivo en Ventanilla (Sucursal)', 0, 0, 0, 1),
    (8, 'CHECK_CERT', N'Cheque Certificado / Caja', 1, 0, 0, 1),
    (9, 'LETTER_CREDIT', N'Carta de Crédito Irrevocable', 1, 1, 90, 1),
    (10, 'DEPOSIT_ESCROW', N'Depósito en Garantía en Custodia', 1, 0, 0, 1);

SET IDENTITY_INSERT dbo.PaymentMethods OFF;
GO

-- Tabla 5: MaintenanceTypes (10 filas: 1..5 preventivos con 250h, 6..10 correctivos con NULL)
PRINT N'Cargando dbo.MaintenanceTypes (10 registros)...';
SET IDENTITY_INSERT dbo.MaintenanceTypes ON;

INSERT INTO dbo.MaintenanceTypes (
    MaintenanceTypeId, TypeCode, TypeName, IsPreventive, StandardIntervalHours, EstimatedDurationHours, BaseLaborCost, IsActive
)
VALUES
    (1, 'PREV_250H', N'Servicio Preventivo Básico 250 Horas (Aceite y Filtros)', 1, 250.00, 4.00, 2200.00, 1),
    (2, 'PREV_500H', N'Servicio Preventivo Intermedio 500 Horas (Fluidos y Correas)', 1, 250.00, 8.00, 4500.00, 1),
    (3, 'PREV_1000H', N'Servicio Preventivo Mayor 1000 Horas (Hidráulico y Calibración)', 1, 250.00, 16.00, 9200.00, 1),
    (4, 'PREV_INSP', N'Inspección Preventiva de Seguridad y Certificación Estructural', 1, 250.00, 5.00, 2800.00, 1),
    (5, 'PREV_LUBR', N'Engrase General, Filtro de Aire y Reajuste de Orugas', 1, 250.00, 3.00, 1500.00, 1),
    (6, 'CORR_HYD', N'Reparación de Fuga en Sistema Hidráulico y Mangueras', 0, NULL, 6.00, 3600.00, 1),
    (7, 'CORR_ENG', N'Reparación de Inyectores y Bomba Diésel de Motor', 0, NULL, 12.00, 8400.00, 1),
    (8, 'CORR_ELEC', N'Reparación del Sistema Eléctrico y Marcha/Alternador', 0, NULL, 5.00, 3000.00, 1),
    (9, 'CORR_STRUCT', N'Soldadura Estructural y Reparación de Fisura en Pluma/Brazo', 0, NULL, 10.00, 7500.00, 1),
    (10, 'CORR_TRACK', N'Sustitución de Eslabones, Rodillos y Tensión de Oruga', 0, NULL, 8.00, 5200.00, 1);

SET IDENTITY_INSERT dbo.MaintenanceTypes OFF;
GO

-- Tabla 6: DamageSeverityLevels (10 filas)
PRINT N'Cargando dbo.DamageSeverityLevels (10 registros)...';
SET IDENTITY_INSERT dbo.DamageSeverityLevels ON;

INSERT INTO dbo.DamageSeverityLevels (
    SeverityLevelId, SeverityCode, SeverityName, SurchargePercentage, FixedPenaltyFee, RequiresImmediateMaintenance, BlocksUnitAvailability, IsActive
)
VALUES
    (1, 'NONE', N'Sin Daños (Retorno Impecable)', 0.00, 0.00, 0, 0, 1),
    (2, 'COSMETIC_LIGHT', N'Rayón Superficial o Desgaste Estético Leve', 5.00, 1200.00, 0, 0, 1),
    (3, 'DIRT_EXTREME', N'Suciedad Extrema / Incrustación de Concreto', 8.00, 2500.00, 0, 0, 1),
    (4, 'LIGHT_DENT', N'Abolladura Leve en Carrocería o Cubierta', 10.00, 3800.00, 0, 0, 1),
    (5, 'HOSE_BURST', N'Rotura de Manguera Hidráulica con Fuga de Aceite', 15.00, 6500.00, 1, 1, 1),
    (6, 'CYLINDER_SCORED', N'Vástago de Cilindro Hidráulico Rayado o Doblado', 25.00, 14000.00, 1, 1, 1),
    (7, 'GLASS_BROKEN', N'Rotura de Cristales de Cabina Climatizada', 20.00, 9500.00, 1, 1, 1),
    (8, 'TRACK_DAMAGED', N'Oruga Rota o Descarrilamiento con Daño en Guía', 30.00, 22000.00, 1, 1, 1),
    (9, 'STRUCT_CRACK', N'Fisura Estructural en Brazo, Pluma o Bastidor', 40.00, 35000.00, 1, 1, 1),
    (10, 'ENGINE_SEIZED', N'Daño Crítico de Motor por Falta de Aceite o Sobrecalentamiento', 50.00, 60000.00, 1, 1, 1);

SET IDENTITY_INSERT dbo.DamageSeverityLevels OFF;
GO

-- ============================================================================
-- GRUPO 2: ENTIDADES MAESTRAS (6 TABLAS)
-- ============================================================================

-- Tabla 7: Branches (5 filas - Sucursales en México)
PRINT N'Cargando dbo.Branches (5 registros)...';
SET IDENTITY_INSERT dbo.Branches ON;

INSERT INTO dbo.Branches (
    BranchId, BranchCode, BranchName, City, StateName, AddressLine, Phone, YardAreaSquareMeters, MaxUnitCapacity, IsActive, CreatedAt
)
VALUES
    (1, 'BR-CDMX', N'Sucursal Matriz Vallejo', N'Ciudad de México', N'Ciudad de México', N'Calz. Vallejo 1240, Industrial Vallejo, Azcapotzalco', '5553689001', 8500.00, 120, 1, '2026-01-01 08:00:00'),
    (2, 'BR-MTY', N'Sucursal Monterrey Apodaca', N'Apodaca', N'Nuevo León', N'Av. Parque Industrial Monterrey 402, Regio Parque Industrial', '8183294002', 12000.00, 180, 1, '2026-01-01 08:00:00'),
    (3, 'BR-GDL', N'Sucursal Guadalajara El Salto', N'El Salto', N'Jalisco', N'Carretera a Chapala Km 18, Parque Industrial El Salto', '3336881003', 9500.00, 140, 1, '2026-01-01 08:00:00'),
    (4, 'BR-QRO', N'Sucursal Querétaro El Marqués', N'El Marqués', N'Querétaro', N'Autopista México-Querétaro Km 201, Parque Bernardo Quintana', '4422967004', 7800.00, 110, 1, '2026-01-01 08:00:00'),
    (5, 'BR-VER', N'Sucursal Veracruz Puerto', N'Veracruz', N'Veracruz', N'Av. Framboyanes Lote 14 Manzana 3, Ciudad Industrial Bruno Pagliai', '2299893005', 6500.00, 90, 1, '2026-01-01 08:00:00');

SET IDENTITY_INSERT dbo.Branches OFF;
GO

-- Tabla 8: Employees (12 filas - Estructura jerárquica de roles)
PRINT N'Cargando dbo.Employees (12 registros)...';
SET IDENTITY_INSERT dbo.Employees ON;

INSERT INTO dbo.Employees (
    EmployeeId, EmployeeNumber, FirstName, LastName, Email, Phone, JobTitle,
    BranchId, SupervisorId, HireDate, MonthlySalary, LoginUsername, PasswordHash, SqlRoleName, IsActive, CreatedAt
)
VALUES
    (1, 'EMP-001', N'Roberto', N'Mendoza Morales', 'roberto.mendoza@machineryrental.com.mx', '5551010001', N'Director General de Operaciones', 1, NULL, '2020-01-15', 75000.00, 'admin_roberto', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Admin', 1, '2026-01-01 08:00:00'),
    (2, 'EMP-002', N'Patricia', N'Garza Salinas', 'patricia.garza@machineryrental.com.mx', '8182020002', N'Gerente de Sucursal Monterrey', 2, 1, '2021-03-01', 48000.00, 'sup_patricia', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Supervisor', 1, '2026-01-01 08:00:00'),
    (3, 'EMP-003', N'Fernando', N'Alba Castillo', 'fernando.alba@machineryrental.com.mx', '3333030003', N'Gerente de Sucursal Guadalajara', 3, 1, '2021-06-15', 46000.00, 'sup_fernando', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Supervisor', 1, '2026-01-01 08:00:00'),
    (4, 'EMP-004', N'Claudia', N'Herrera Rivas', 'claudia.herrera@machineryrental.com.mx', '4424040004', N'Supervisora de Operaciones Vallejo', 1, 1, '2022-01-10', 42000.00, 'sup_claudia', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Supervisor', 1, '2026-01-01 08:00:00'),
    (5, 'EMP-005', N'Héctor', N'Gómez Torres', 'hector.gomez@machineryrental.com.mx', '5555050005', N'Ejecutivo de Mostrador y Contratos', 1, 4, '2022-05-15', 22000.00, 'op_hector', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Operator', 1, '2026-01-01 08:00:00'),
    (6, 'EMP-006', N'Diana', N'Soto Villanueva', 'diana.soto@machineryrental.com.mx', '8186060006', N'Ejecutiva de Mostrador Monterrey', 2, 2, '2022-08-01', 22000.00, 'op_diana', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Operator', 1, '2026-01-01 08:00:00'),
    (7, 'EMP-007', N'Jorge', N'Morales Cruz', 'jorge.morales@machineryrental.com.mx', '5557070007', N'Inspector de Patio y Devoluciones', 1, 4, '2023-02-15', 24000.00, 'op_jorge', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Operator', 1, '2026-01-01 08:00:00'),
    (8, 'EMP-008', N'Raúl', N'Navarro Peña', 'raul.navarro@machineryrental.com.mx', '8188080008', N'Inspector Técnico Monterrey', 2, 2, '2023-04-10', 24000.00, 'op_raul', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Operator', 1, '2026-01-01 08:00:00'),
    (9, 'EMP-009', N'Manuel', N'Vargas Reyes', 'manuel.vargas@machineryrental.com.mx', '5559090009', N'Técnico Mecánico Especialista A', 1, 4, '2022-11-01', 26000.00, 'op_manuel', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Operator', 1, '2026-01-01 08:00:00'),
    (10, 'EMP-010', N'Sergio', N'Pérez Aguilar', 'sergio.perez@machineryrental.com.mx', '3330100010', N'Técnico Mecánico Especialista B', 3, 3, '2023-06-01', 25000.00, 'op_sergio', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Operator', 1, '2026-01-01 08:00:00'),
    (11, 'EMP-011', N'Adriana', N'Paz Beltrán', 'adriana.paz@machineryrental.com.mx', '5551110011', N'Supervisora de Compras y Suministros', 1, 1, '2021-09-01', 38000.00, 'sup_adriana', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_Supervisor', 1, '2026-01-01 08:00:00'),
    (12, 'EMP-012', N'Ernesto', N'Cárdenas Luna', 'ernesto.cardenas@machineryrental.com.mx', '5551210012', N'Auditor Interno de Control y Riesgos', 1, 1, '2022-03-15', 35000.00, 'aud_ernesto', 'A665A45920422F9D417E4867EFDC4FB8A04A1F3FFF1FA07E998E86F7F7A27AE3', 'Role_ReadOnly', 1, '2026-01-01 08:00:00');

SET IDENTITY_INSERT dbo.Employees OFF;
GO

-- Tabla 9: Customers (25 filas - Incluye HasInsurancePolicyVerified)
PRINT N'Cargando dbo.Customers (25 registros)...';
SET IDENTITY_INSERT dbo.Customers ON;

INSERT INTO dbo.Customers (
    CustomerId, CustomerCode, CustomerType, LegalName, TaxId, ContactName, Email, Phone, AddressLine,
    CreditLimit, DiscountPercentage, PreferredPaymentMethodId, RegisteredBranchId, IsActive, CreatedAt, HasInsurancePolicyVerified
)
VALUES
    (1, 'CTE-001', 'Company', N'ICA Constructora S.A. de C.V.', 'ICA790101AA1', N'Ing. Carlos Slim Helú', 'contacto@ica.com.mx', '5552729901', N'Blvd. Manuel Ávila Camacho 36, Lomas de Chapultepec, CDMX', 800000.00, 15.00, 2, 1, 1, '2026-01-05 09:00:00', 1),
    (2, 'CTE-002', 'Company', N'Carso Infraestructura y Construcción S.A. de C.V.', 'CIC950820BB2', N'Lic. Marco Antonio Slim', 'licitaciones@carsoinfra.com.mx', '5553258802', N'Lago Zurich 245, Ampliación Granada, Miguel Hidalgo, CDMX', 750000.00, 12.00, 2, 1, 1, '2026-01-07 10:00:00', 1),
    (3, 'CTE-003', 'Company', N'Prodemex Proyectos y Desarrollos de Infraestructura S.A.P.I.', 'PDI040315CC3', N'Ing. Antonio Gómez Daza', 'obras@prodemex.com', '5552807703', N'Insurgentes Sur 1602 Piso 8, Crédito Constructor, Benito Juárez, CDMX', 500000.00, 10.00, 2, 1, 1, '2026-01-10 11:30:00', 1),
    (4, 'CTE-004', 'Company', N'Grupo Coconal S.A.P.I. de C.V.', 'GCO881112DD4', N'Ing. Héctor Ovalle Favela', 'maquinaria@coconal.com', '5555406604', N'Montes Urales 415, Lomas de Chapultepec, CDMX', 450000.00, 10.00, 3, 1, 1, '2026-01-12 14:00:00', 1),
    (5, 'CTE-005', 'Company', N'Edificadora Garza Ponce S.A. de C.V.', 'EGP760425EE5', N'Ing. José María Garza Treviño', 'rentas@gpconstruccion.com.mx', '8181525505', N'Av. Gómez Morín 922, San Pedro Garza García, NL', 650000.00, 12.00, 2, 2, 1, '2026-01-15 08:30:00', 1),
    (6, 'CTE-006', 'Company', N'Constructora Maiz Mier S.A. de C.V.', 'CMM610918FF6', N'Arq. Ricardo Maiz García', 'contacto@maizmier.com.mx', '8183454406', N'Av. Gonzalitos 400 Sur, Mitras Centro, Monterrey, NL', 400000.00, 8.00, 3, 2, 1, '2026-01-18 10:15:00', 1),
    (7, 'CTE-007', 'Company', N'Grupo Constructor Marhnos S.A. de C.V.', 'GCM640203GG7', N'Ing. Iñigo Mariscal Servitje', 'compras@marhnos.com.mx', '5552623307', N'Lafayette 40, Anzures, Miguel Hidalgo, CDMX', 380000.00, 7.50, 2, 1, 1, '2026-01-20 12:00:00', 1),
    (8, 'CTE-008', 'Company', N'Constructora y Pavimentadora Vise S.A. de C.V.', 'CPV820630HH8', N'Ing. Santiago Villanueva Gómez', 'renta.equipo@vise.com.mx', '4777102208', N'Blvd. Aeropuerto 802, Fracc. Fratta, León, GTO', 520000.00, 10.00, 2, 4, 1, '2026-01-22 15:45:00', 1),
    (9, 'CTE-009', 'Company', N'Tierra y Asfalto de Jalisco S.A. de C.V.', 'TAJ990514II9', N'Ing. Gabriel Casillas Barba', 'operaciones@tierrayasfalto.com', '3336481109', N'Av. Mariano Otero 3400, Rinconada del Bosque, Guadalajara, JAL', 320000.00, 5.00, 1, 3, 1, '2026-01-25 09:20:00', 1),
    (10, 'CTE-010', 'Company', N'Urbanizaciones y Drenajes Peninsulares S.A. de C.V.', 'UDP081010JJ0', N'Ing. Mauricio Farah Tello', 'maquinaria@udppeninsulares.mx', '2299320010', N'Carretera Federal Veracruz-Xalapa Km 12.5, Cd. Industrial, Veracruz, VER', 280000.00, 5.00, 1, 5, 1, '2026-01-28 11:00:00', 1),
    (11, 'CTE-011', 'Individual', N'Juan Manuel Delgado Cárdenas', 'DECJ750312KL1', N'Juan Manuel Delgado Cárdenas', 'jmdelgado.obras@gmail.com', '5556789111', N'Av. Coyoacán 1450 Depto 402, Del Valle, Benito Juárez, CDMX', 120000.00, 0.00, 1, 1, 1, '2026-02-01 10:00:00', 1),
    (12, 'CTE-012', 'Individual', N'Guillermo Ramos Montemayor', 'RAMG820719MN2', N'Guillermo Ramos Montemayor', 'guillermo.ramos@montemayor.mx', '8182345112', N'Calle Calzada del Valle 310, Del Valle, San Pedro Garza García, NL', 95000.00, 0.00, 1, 2, 1, '2026-02-05 13:30:00', 1),
    (13, 'CTE-013', 'Company', N'Desarrollos Residenciales del Bajío S.A. de C.V.', 'DRB110928OP3', N'Arq. Pamela Zepeda Vega', 'p.zepeda@residencialesbajio.com', '4423456113', N'Blvd. Bernardo Quintana 500, Alamos 2da Secc, Querétaro, QRO', 350000.00, 6.00, 3, 4, 1, '2026-02-10 16:00:00', 1),
    (14, 'CTE-014', 'Company', N'Pavimentos y Urbanizaciones del Golfo S.A. de C.V.', 'PUG140417QR4', N'Ing. Rodolfo Rivas Orozco', 'rrivas@pavimentosgolfo.com', '2299876114', N'Calle 16 de Septiembre 450, Centro, Veracruz, VER', 250000.00, 5.00, 1, 5, 1, '2026-02-15 09:45:00', 1),
    (15, 'CTE-015', 'Individual', N'Arturo Lomelí Beltrán', 'LOBA841103ST5', N'Arturo Lomelí Beltrán', 'arturo.lomeli@lomeliconstructora.com', '5557890115', N'Calle Hidalgo 88, Tlalpan Centro, Tlalpan, CDMX', 15000.00, 0.00, 7, 1, 1, '2026-02-20 11:15:00', 0),
    (16, 'CTE-016', 'Company', N'Grupo Indi Infraestructura S.A. de C.V.', 'GIN770314UV6', N'Ing. Manuel Muñozcano Castro', 'maquinaria@grupoindi.com', '5556298116', N'Periférico Sur 4299, Jardines en la Montaña, Tlalpan, CDMX', 600000.00, 15.00, 2, 1, 1, '2026-02-25 14:00:00', 1),
    (17, 'CTE-017', 'Company', N'Constructora San José México S.A. de C.V.', 'CSJ060822WX7', N'Ing. Javier Sánchez Alcocer', 'administracion@sanjosemexico.com', '8184567117', N'Av. Lázaro Cárdenas 2400, Valle Oriente, San Pedro Garza García, NL', 600000.00, 12.00, 2, 2, 1, '2026-03-01 10:30:00', 1),
    (18, 'CTE-018', 'Company', N'Omega Construcciones Industriales S.A. de C.V.', 'OCI910530YZ8', N'Ing. Javier Romero Larios', 'rentas@omegaconstrucciones.com', '3335678118', N'Av. Américas 1536, Country Club, Guadalajara, JAL', 600000.00, 10.00, 2, 3, 1, '2026-03-05 12:00:00', 1),
    (19, 'CTE-019', 'Company', N'Infraestructura Marina y Terrestre S.A. de C.V.', 'IMT150911AB9', N'Ing. Víctor Hugo Fuentes Díaz', 'vfuentes@imtsa.mx', '2299654119', N'Av. Independencia 1205, Centro Histórico, Veracruz, VER', 200000.00, 4.00, 1, 5, 1, '2026-03-10 15:20:00', 1),
    (20, 'CTE-020', 'Individual', N'Beatriz Eugenia Solís Paredes', 'SOPB800624CD0', N'Beatriz Eugenia Solís Paredes', 'beatriz.solis@obrasydiseño.mx', '4425678120', N'Av. Universidad 280, Centro Universitario, Querétaro, QRO', 80000.00, 0.00, 5, 4, 1, '2026-03-15 09:00:00', 0),
    (21, 'CTE-021', 'Company', N'Triturados y Pavimentos de Occidente S.A. de C.V.', 'TPO021204EF1', N'Ing. Samuel Orozco Madrigal', 'sorozco@trituradosoccidente.com', '3337890121', N'Calz. Lázaro Cárdenas 3820, Jardines del Bosque, Guadalajara, JAL', 300000.00, 5.00, 1, 3, 1, '2026-03-20 11:30:00', 1),
    (22, 'CTE-022', 'Individual', N'Felipe de Jesús Cantú Villarreal', 'CAVF710118GH2', N'Felipe de Jesús Cantú Villarreal', 'felipe.cantu@villarrealconstructores.com', '8185678122', N'Av. Revolución 1820, Rincón de la Primavera, Monterrey, NL', 50000.00, 0.00, 1, 2, 1, '2026-03-25 14:45:00', 0),
    (23, 'CTE-023', 'Company', N'Edificaciones y Asfaltos Quebrados S.A. de C.V.', 'EAQ980715IJ3', N'Lic. Mario Bros Hernández', 'contacto@asfaltosquebrados.mx', '5559876123', N'Calle Ferrocarril Central 89, Industrial Vallejo, CDMX', 0.00, 0.00, 1, 1, 0, '2026-01-02 08:00:00', 0),
    (24, 'CTE-024', 'Company', N'Obras Inactivas del Noreste S.A. de C.V.', 'OIN050302KL4', N'Ing. Ramiro Garza Gómez', 'bajas@obrasinactivasnoreste.com', '8187654124', N'Av. Cuauhtémoc 540, Centro, Monterrey, NL', 0.00, 0.00, 1, 2, 0, '2026-01-02 08:00:00', 0),
    (25, 'CTE-025', 'Individual', N'Clara Eugenia Bustamante Ortiz', 'BUOC690905MN5', N'Clara Eugenia Bustamante Ortiz', 'clara.bustamante@cancelada.mx', '4429876125', N'Av. Zaragoza 120, Centro, Querétaro, QRO', 0.00, 0.00, 1, 4, 0, '2026-01-02 08:00:00', 0);

SET IDENTITY_INSERT dbo.Customers OFF;
GO

-- Tabla 10: Suppliers (12 filas - RatingScore entre 1.00 y 5.00)
PRINT N'Cargando dbo.Suppliers (12 registros)...';
SET IDENTITY_INSERT dbo.Suppliers ON;

INSERT INTO dbo.Suppliers (
    SupplierId, SupplierCode, CompanyName, TaxId, ContactName, Email, Phone, AddressLine,
    PaymentMethodId, LeadTimeDays, RatingScore, IsActive, CreatedAt
)
VALUES
    (1, 'PRV-001', N'MADISA Maquinaria Diésel S.A. de C.V.', 'MMD820120AB1', N'Ing. Javier Treviño Cantú', 'refacciones@madisa.com', '8183696001', N'Carretera a Laredo Km 14, Apodaca, NL', 2, 3, 4.90, 1, '2026-01-02 08:00:00'),
    (2, 'PRV-002', N'Tracsa S.A.P.I. de C.V.', 'TRA740315BC2', N'Lic. Bernardo Álvarez Del Castillo', 'servicio.cat@tracsa.com.mx', '3336688002', N'Periférico Sur 7800, Tlaquepaque, JAL', 2, 4, 4.85, 1, '2026-01-02 08:00:00'),
    (3, 'PRV-003', N'Komatsu Maquinarias México S.A. de C.V.', 'KMM990810CD3', N'Ing. Kenji Takahashi Morales', 'ventas@komatsumex.com', '5558992003', N'Av. Industria Textil 20, Naucalpan, MEX', 2, 5, 4.80, 1, '2026-01-02 08:00:00'),
    (4, 'PRV-004', N'Equipos y Tractores del Bajío S.A. de C.V.', 'ETB851125DE4', N'Ing. Mauricio Morales Vega', 'contacto@equiposbajio.mx', '4422271004', N'Carretera Federal 57 Km 215, Querétaro, QRO', 3, 2, 4.70, 1, '2026-01-02 08:00:00'),
    (5, 'PRV-005', N'Lubricantes y Filtros Especializados de México S.A.', 'LFE010418EF5', N'Lic. Claudia Montes Silva', 'pedidos@lubrifiltros.com.mx', '5553184005', N'Av. Cuitláhuac 2540, Azcapotzalco, CDMX', 1, 1, 4.60, 1, '2026-01-02 08:00:00'),
    (6, 'PRV-006', N'Sistemas Hidráulicos del Norte S.A. de C.V.', 'SHN960630FG6', N'Ing. Rolando Cantú Peña', 'soporte@hidraulicosnorte.mx', '8183547006', N'Av. Félix U. Gómez 3200 Nte, Monterrey, NL', 3, 2, 4.50, 1, '2026-01-02 08:00:00'),
    (7, 'PRV-007', N'Orugas y Rodajes de Toluca S.A. de C.V.', 'ORT050912GH7', N'Ing. Fernando Estrada Garduño', 'ventas@orugastoluca.com', '7222149007', N'Av. Tollocan 800, San Mateo Atenco, MEX', 2, 7, 4.40, 1, '2026-01-02 08:00:00'),
    (8, 'PRV-008', N'Mangueras y Conexiones Rápidas del Centro S.A.', 'MCR100220HI8', N'Lic. Sofía Galindo Ortiz', 'urgencias@manguerascentro.mx', '5557623008', N'Av. Río San Joaquín 45, Miguel Hidalgo, CDMX', 1, 1, 4.75, 1, '2026-01-02 08:00:00'),
    (9, 'PRV-009', N'Baterías y Marchas Industriales de Occidente S.A.', 'BMI121005IJ9', N'Ing. Pedro Alatorre Franco', 'servicio@bateriasoccidente.com', '3336195009', N'Calz. Independencia Sur 1050, Guadalajara, JAL', 1, 2, 4.30, 1, '2026-01-02 08:00:00'),
    (10, 'PRV-010', N'Torno y Soldadura Estructural de Veracruz S.A.', 'TSE160308JK0', N'Mtro. Gonzalo Pineda Cruz', 'taller@tornoveracruz.mx', '2299214010', N'Av. Allende 320, Fracc. Faros, Veracruz, VER', 1, 3, 4.20, 1, '2026-01-02 08:00:00'),
    (11, 'PRV-011', N'Herramientas y Aditamentos de Precisión S.A.', 'HAP180722KL1', N'Ing. Lorena Benítez Salas', 'ventas@herramientasprecision.mx', '4422158011', N'Av. 5 de Febrero 1020, Querétaro, QRO', 3, 4, 4.10, 1, '2026-01-02 08:00:00'),
    (12, 'PRV-012', N'Servicios y Verificaciones Ambientales de Motores S.A.', 'SVA200115LM2', N'Ing. Raúl Domínguez Garza', 'certificaciones@ambientalveracruz.com', '2299841012', N'Av. Díaz Mirón 890, Veracruz, VER', 1, 2, 3.80, 1, '2026-01-02 08:00:00');

SET IDENTITY_INSERT dbo.Suppliers OFF;
GO

-- Tabla 11: MachineryModels (20 filas - Incluye MaxDiggingDepthMeters)
PRINT N'Cargando dbo.MachineryModels (20 registros)...';
SET IDENTITY_INSERT dbo.MachineryModels ON;

INSERT INTO dbo.MachineryModels (
    ModelId, ModelCode, ModelName, CategoryId, BrandId, PowerSource,
    OperatingWeightKg, LengthMeters, WidthMeters, HeightMeters,
    FuelTankCapacityLiters, MaxLoadCapacityKg, DailyRentalRate, HourlyRentalRate, SecurityDepositAmount,
    MaintenanceIntervalHours, IsAttachmentOrKit, IsActive, CreatedAt, MaxDiggingDepthMeters
)
VALUES
    -- Modelos Base de Maquinaria (IDs 1..14, IsAttachmentOrKit = 0)
    (1, 'CAT-320D3', N'Excavadora Hidráulica de Orugas CAT 320D3', 1, 1, 'Diesel', 22500.00, 9.53, 2.98, 3.12, 400.00, 6500.00, 7800.00, 975.00, 50000.00, 250.00, 0, 1, '2026-01-01 08:00:00', 6.72),
    (2, 'KOM-PC200', N'Excavadora Hidráulica Komatsu PC200-8M0', 1, 2, 'Diesel', 20500.00, 9.48, 2.80, 3.04, 380.00, 6000.00, 7400.00, 925.00, 48000.00, 250.00, 0, 1, '2026-01-01 08:00:00', 6.62),
    (3, 'CAT-416F2', N'Retroexcavadora de Llantas CAT 416F2 4x4', 1, 1, 'Diesel', 7200.00, 7.15, 2.35, 3.58, 160.00, 3200.00, 3600.00, 450.00, 25000.00, 250.00, 0, 1, '2026-01-01 08:00:00', 4.36),
    (4, 'JCB-3CX', N'Retroexcavadora JCB 3CX Eco', 1, 4, 'Diesel', 8135.00, 5.62, 2.24, 3.61, 143.00, 3400.00, 3500.00, 437.50, 24000.00, 250.00, 0, 1, '2026-01-01 08:00:00', 4.24),
    (5, 'BOB-S650', N'Minicargador de Ruedas Bobcat S650', 9, 3, 'Diesel', 3777.00, 3.47, 1.83, 2.06, 90.50, 1220.00, 2200.00, 275.00, 15000.00, 250.00, 0, 1, '2026-01-01 08:00:00', NULL),
    (6, 'CAT-246D3', N'Minicargador de Ruedas CAT 246D3', 9, 1, 'Diesel', 3388.00, 3.71, 1.68, 2.11, 94.00, 1090.00, 2300.00, 287.50, 16000.00, 250.00, 0, 1, '2026-01-01 08:00:00', NULL),
    (7, 'CAT-CS54B', N'Compactador de Suelos Vibratorio CAT CS54B', 2, 1, 'Diesel', 10555.00, 5.85, 2.30, 3.11, 242.00, 5800.00, 4200.00, 525.00, 30000.00, 250.00, 0, 1, '2026-01-01 08:00:00', NULL),
    (8, 'WAC-RD12A', N'Rodillo Compactador Tándem Wacker Neuson RD12A', 2, 6, 'Gasoline', 1220.00, 1.88, 1.00, 2.30, 23.00, 1100.00, 1400.00, 175.00, 10000.00, 250.00, 0, 1, '2026-01-01 08:00:00', NULL),
    (9, 'GEN-Z45-25', N'Plataforma Articulada Diésel Genie Z-45/25J', 3, 7, 'Diesel', 7400.00, 6.83, 2.29, 2.13, 64.00, 227.00, 2800.00, 350.00, 20000.00, 250.00, 0, 1, '2026-01-01 08:00:00', NULL),
    (10, 'GEN-GS1930', N'Plataforma Eléctrica de Tijera Genie GS-1930', 3, 7, 'Electric', 1498.00, 1.83, 0.76, 2.11, 0.00, 227.00, 950.00, 118.75, 8000.00, 250.00, 0, 1, '2026-01-01 08:00:00', NULL),
    (11, 'ATL-QAS100', N'Generador Diésel Insonorizado Atlas Copco QAS 100', 5, 8, 'Diesel', 2150.00, 2.90, 1.15, 1.71, 313.00, 0.00, 2100.00, 262.50, 15000.00, 250.00, 0, 1, '2026-01-01 08:00:00', NULL),
    (12, 'WAC-LTN6L', N'Torre de Iluminación Diésel Wacker Neuson LTN6L', 5, 6, 'Diesel', 885.00, 4.40, 1.25, 1.80, 114.00, 0.00, 850.00, 106.25, 7000.00, 250.00, 0, 1, '2026-01-01 08:00:00', NULL),
    (13, 'ATL-XAS185', N'Compresor de Aire Diésel Atlas Copco XAS 185', 8, 8, 'Diesel', 980.00, 3.12, 1.34, 1.40, 87.00, 0.00, 1300.00, 162.50, 10000.00, 250.00, 0, 1, '2026-01-01 08:00:00', NULL),
    (14, 'SAN-SY215C', N'Excavadora Hidráulica Sany SY215C', 1, 10, 'Diesel', 21900.00, 9.68, 2.98, 3.07, 340.00, 6200.00, 7100.00, 887.50, 45000.00, 250.00, 0, 1, '2026-01-01 08:00:00', 6.63),
    -- Kits de Maquinaria (IDs 15..17, IsAttachmentOrKit = 1)
    (15, 'KIT-EXCAV-PRO', N'Paquete Integral de Excavación y Zanjeo Pesado (Kit)', 10, 1, 'Diesel', 23500.00, 9.60, 3.00, 3.20, 400.00, 6500.00, 9500.00, 1187.50, 65000.00, 250.00, 1, 1, '2026-01-01 08:00:00', 6.72),
    (16, 'KIT-PAVIM-URB', N'Paquete de Pavimentación y Bacheo Urbano (Kit)', 10, 6, 'Diesel', 5000.00, 4.00, 2.00, 2.40, 115.00, 2300.00, 3300.00, 412.50, 22000.00, 250.00, 1, 1, '2026-01-01 08:00:00', NULL),
    (17, 'KIT-OBRA-NOCT', N'Paquete de Generación y Trabajo Nocturno Continuo (Kit)', 10, 8, 'Diesel', 3100.00, 4.50, 1.40, 1.90, 427.00, 0.00, 2600.00, 325.00, 18000.00, 250.00, 1, 1, '2026-01-01 08:00:00', NULL),
    -- Aditamentos Especiales (IDs 18..20, IsAttachmentOrKit = 1)
    (18, 'ADT-MART-CAT-B20', N'Martillo Hidráulico Rompedor CAT B20 para Excavadora', 10, 1, 'Manual/Hydraulic', 1700.00, 2.20, 0.65, 0.70, 0.00, 0.00, 1800.00, 225.00, 15000.00, 250.00, 1, 1, '2026-01-01 08:00:00', NULL),
    (19, 'ADT-BARREN-BOB', N'Barrenadora Hidráulica Bobcat 30C con Broca 12 Pulgadas', 10, 3, 'Manual/Hydraulic', 260.00, 1.10, 0.50, 0.50, 0.00, 0.00, 650.00, 81.25, 5000.00, 250.00, 1, 1, '2026-01-01 08:00:00', NULL),
    (20, 'ADT-FRESAD-CAT', N'Fresadora de Asfalto en Frío CAT PC205B para Minicargador', 10, 1, 'Manual/Hydraulic', 850.00, 1.25, 1.65, 0.95, 0.00, 0.00, 1200.00, 150.00, 10000.00, 250.00, 1, 1, '2026-01-01 08:00:00', NULL);

SET IDENTITY_INSERT dbo.MachineryModels OFF;
GO

-- Tabla 12: MachineryUnits (35 filas - Métricas de horómetro y odómetro)
PRINT N'Cargando dbo.MachineryUnits (35 registros)...';
SET IDENTITY_INSERT dbo.MachineryUnits ON;

INSERT INTO dbo.MachineryUnits (
    UnitId, UnitInternalCode, SerialNumber, ModelId, UnitStatusId, CurrentBranchId,
    ManufactureYear, AcquisitionDate, AcquisitionCost, CurrentHourMeter, LastMaintenanceHourMeter,
    CurrentOdometerKm, CurrentFuelLevelLiters, GpsTrackerId, IsActive, CreatedAt
)
VALUES
    -- Unidades 1..14: Status 1 (AVAILABLE), diferencia horómetro <= 100h (listas para rentar)
    (1, 'UNI-VAL-001', 'CAT320D3-MX-2022-001', 1, 1, 1, 2022, '2022-03-10', 3200000.00, 340.00, 300.00, 0.00, 350.00, 'GPS-VAL-001', 1, '2022-03-10 09:00:00'),
    (2, 'UNI-MTY-002', 'KOMPC200-MX-2022-002', 2, 1, 2, 2022, '2022-04-15', 3100000.00, 420.00, 380.00, 0.00, 320.00, 'GPS-MTY-002', 1, '2022-04-15 10:00:00'),
    (3, 'UNI-VAL-003', 'CAT416F2-MX-2023-003', 3, 1, 1, 2023, '2023-01-20', 1800000.00, 210.00, 180.00, 3200.00, 140.00, 'GPS-VAL-003', 1, '2023-01-20 08:30:00'),
    (4, 'UNI-GDL-004', 'JCB3CX-MX-2023-004', 4, 1, 3, 2023, '2023-02-14', 1750000.00, 280.00, 250.00, 4100.00, 130.00, 'GPS-GDL-004', 1, '2023-02-14 09:15:00'),
    (5, 'UNI-VAL-005', 'BOBS650-MX-2023-005', 5, 1, 1, 2023, '2023-05-10', 950000.00, 150.00, 100.00, 1200.00, 80.00, 'GPS-VAL-005', 1, '2023-05-10 11:00:00'),
    (6, 'UNI-MTY-006', 'CAT246D3-MX-2023-006', 6, 1, 2, 2023, '2023-06-20', 980000.00, 160.00, 120.00, 1500.00, 85.00, 'GPS-MTY-006', 1, '2023-06-20 14:00:00'),
    (7, 'UNI-VAL-007', 'CATCS54B-MX-2022-007', 7, 1, 1, 2022, '2022-08-15', 2200000.00, 310.00, 250.00, 0.00, 200.00, 'GPS-VAL-007', 1, '2022-08-15 10:30:00'),
    (8, 'UNI-QRO-008', 'WACRD12A-MX-2023-008', 8, 1, 4, 2023, '2023-07-05', 420000.00, 95.00, 50.00, 0.00, 20.00, 'GPS-QRO-008', 1, '2023-07-05 12:00:00'),
    (9, 'UNI-VAL-009', 'GENZ4525-MX-2022-009', 9, 1, 1, 2022, '2022-09-12', 1350000.00, 290.00, 250.00, 0.00, 55.00, 'GPS-VAL-009', 1, '2022-09-12 15:00:00'),
    (10, 'UNI-MTY-010', 'GENGS1930-MX-2023-010', 10, 1, 2, 2023, '2023-03-18', 320000.00, 110.00, 80.00, 0.00, 0.00, 'GPS-MTY-010', 1, '2023-03-18 09:45:00'),
    (11, 'UNI-GDL-011', 'ATLQAS100-MX-2022-011', 11, 1, 3, 2022, '2022-10-01', 880000.00, 450.00, 400.00, 0.00, 280.00, 'GPS-GDL-011', 1, '2022-10-01 10:00:00'),
    (12, 'UNI-VER-012', 'WACLTN6L-MX-2023-012', 12, 1, 5, 2023, '2023-04-22', 290000.00, 180.00, 150.00, 0.00, 100.00, 'GPS-VER-012', 1, '2023-04-22 11:30:00'),
    (13, 'UNI-QRO-013', 'ATLXAS185-MX-2023-013', 13, 1, 4, 2023, '2023-08-30', 460000.00, 130.00, 100.00, 0.00, 75.00, 'GPS-QRO-013', 1, '2023-08-30 16:00:00'),
    (14, 'UNI-VAL-014', 'SANSY215C-MX-2022-014', 14, 1, 1, 2022, '2022-11-15', 2800000.00, 330.00, 280.00, 0.00, 300.00, 'GPS-VAL-014', 1, '2022-11-15 08:30:00'),
    -- Unidades 15..18: Status 1 (AVAILABLE), diferencia horómetro >= 210h (alertas preventivas en vw_UnitsPendingPreventiveMaintenance)
    (15, 'UNI-VAL-015', 'CAT320D3-MX-2021-015', 1, 1, 1, 2021, '2021-06-10', 3100000.00, 470.00, 250.00, 0.00, 340.00, 'GPS-VAL-015', 1, '2021-06-10 10:00:00'),
    (16, 'UNI-MTY-016', 'CAT416F2-MX-2021-016', 3, 1, 2, 2021, '2021-07-15', 1750000.00, 725.00, 500.00, 6200.00, 135.00, 'GPS-MTY-016', 1, '2021-07-15 11:00:00'),
    (17, 'UNI-GDL-017', 'BOBS650-MX-2022-017', 5, 1, 3, 2022, '2022-02-20', 940000.00, 980.00, 750.00, 3500.00, 70.00, 'GPS-GDL-017', 1, '2022-02-20 12:30:00'),
    (18, 'UNI-QRO-018', 'CATCS54B-MX-2021-018', 7, 1, 4, 2021, '2021-09-18', 2150000.00, 1240.00, 1000.00, 0.00, 180.00, 'GPS-QRO-018', 1, '2021-09-18 14:15:00'),
    -- Unidades 19..28: Status 3 (RENTED), actualmente en obra
    (19, 'UNI-VAL-019', 'CAT320D3-MX-2022-019', 1, 3, 1, 2022, '2022-01-10', 3250000.00, 850.00, 750.00, 0.00, 380.00, 'GPS-VAL-019', 1, '2022-01-10 09:00:00'),
    (20, 'UNI-MTY-020', 'KOMPC200-MX-2022-020', 2, 3, 2, 2022, '2022-02-15', 3150000.00, 920.00, 750.00, 0.00, 360.00, 'GPS-MTY-020', 1, '2022-02-15 10:30:00'),
    (21, 'UNI-VAL-021', 'CAT416F2-MX-2023-021', 3, 3, 1, 2023, '2023-01-10', 1820000.00, 510.00, 500.00, 4500.00, 150.00, 'GPS-VAL-021', 1, '2023-01-10 11:00:00'),
    (22, 'UNI-GDL-022', 'JCB3CX-MX-2022-022', 4, 3, 3, 2022, '2022-05-15', 1780000.00, 680.00, 500.00, 5200.00, 140.00, 'GPS-GDL-022', 1, '2022-05-15 13:00:00'),
    (23, 'UNI-VAL-023', 'BOBS650-MX-2023-023', 5, 3, 1, 2023, '2023-03-01', 960000.00, 420.00, 250.00, 2100.00, 85.00, 'GPS-VAL-023', 1, '2023-03-01 14:30:00'),
    (24, 'UNI-MTY-024', 'CATCS54B-MX-2022-024', 7, 3, 2, 2022, '2022-07-20', 2220000.00, 590.00, 500.00, 0.00, 220.00, 'GPS-MTY-024', 1, '2022-07-20 15:00:00'),
    (25, 'UNI-VAL-025', 'GENZ4525-MX-2023-025', 9, 3, 1, 2023, '2023-04-10', 1380000.00, 380.00, 250.00, 0.00, 60.00, 'GPS-VAL-025', 1, '2023-04-10 16:00:00'),
    (26, 'UNI-QRO-026', 'ATLQAS100-MX-2022-026', 11, 3, 4, 2022, '2022-09-05', 890000.00, 740.00, 500.00, 0.00, 290.00, 'GPS-QRO-026', 1, '2022-09-05 09:30:00'),
    (27, 'UNI-VER-027', 'CAT320D3-MX-2021-027', 1, 3, 5, 2021, '2021-11-20', 3100000.00, 1150.00, 1000.00, 0.00, 350.00, 'GPS-VER-027', 1, '2021-11-20 11:00:00'),
    (28, 'UNI-VAL-028', 'CAT416F2-MX-2022-028', 3, 3, 1, 2022, '2022-04-05', 1760000.00, 890.00, 750.00, 7800.00, 130.00, 'GPS-VAL-028', 1, '2022-04-05 12:00:00'),
    -- Unidades 29..32: Status 5 o 6 (Mantenimiento en Taller)
    (29, 'UNI-VAL-029', 'CAT320D3-MX-2021-029', 1, 5, 1, 2021, '2021-05-15', 3150000.00, 1010.00, 750.00, 0.00, 310.00, 'GPS-VAL-029', 1, '2021-05-15 13:00:00'),
    (30, 'UNI-MTY-030', 'BOBS650-MX-2022-030', 5, 5, 2, 2022, '2022-06-12', 950000.00, 765.00, 500.00, 3800.00, 75.00, 'GPS-MTY-030', 1, '2022-06-12 14:00:00'),
    (31, 'UNI-VAL-031', 'CAT416F2-MX-2021-031', 3, 6, 1, 2021, '2021-08-25', 1780000.00, 820.00, 750.00, 6900.00, 110.00, 'GPS-VAL-031', 1, '2021-08-25 15:30:00'),
    (32, 'UNI-GDL-032', 'CATCS54B-MX-2022-032', 7, 6, 3, 2022, '2022-03-10', 2180000.00, 610.00, 500.00, 0.00, 190.00, 'GPS-GDL-032', 1, '2022-03-10 16:30:00'),
    -- Unidades 33..34: Status 2 (RESERVED) o Status 7 (CLEANING)
    (33, 'UNI-VAL-033', 'CAT246D3-MX-2023-033', 6, 2, 1, 2023, '2023-05-15', 990000.00, 140.00, 100.00, 1100.00, 90.00, 'GPS-VAL-033', 1, '2023-05-15 10:00:00'),
    (34, 'UNI-MTY-034', 'JCB3CX-MX-2022-034', 4, 7, 2, 2022, '2022-10-15', 1770000.00, 540.00, 500.00, 4900.00, 120.00, 'GPS-MTY-034', 1, '2022-10-15 11:30:00'),
    -- Unidad 35: Status 10 (DECOMMISSIONED, IsActive = 0)
    (35, 'UNI-VAL-035', 'CAT320D3-MX-2010-035', 1, 10, 1, 2010, '2010-02-15', 1800000.00, 14500.00, 14250.00, 0.00, 10.00, NULL, 0, '2010-02-15 08:00:00');

SET IDENTITY_INSERT dbo.MachineryUnits OFF;
GO

-- ============================================================================
-- GRUPO 5: RELACIONES N:M Y SOPORTE (3 TABLAS INTERMEDIAS + CONFIGURACIÓN)
-- ============================================================================

-- Tabla 21: KitMachineryItems (10 filas)
PRINT N'Cargando dbo.KitMachineryItems (10 registros)...';
SET IDENTITY_INSERT dbo.KitMachineryItems ON;

INSERT INTO dbo.KitMachineryItems (
    KitItemId, KitModelId, ComponentModelId, ComponentQuantity, BundleDiscountPercentage, IsMandatoryComponent, CreatedAt
)
VALUES
    (1, 15, 1, 1, 15.00, 1, '2026-01-01 08:00:00'),
    (2, 15, 7, 1, 12.00, 1, '2026-01-01 08:00:00'),
    (3, 15, 11, 1, 10.00, 0, '2026-01-01 08:00:00'),
    (4, 15, 12, 2, 10.00, 0, '2026-01-01 08:00:00'),
    (5, 16, 5, 1, 15.00, 1, '2026-01-01 08:00:00'),
    (6, 16, 8, 1, 15.00, 1, '2026-01-01 08:00:00'),
    (7, 16, 13, 1, 10.00, 0, '2026-01-01 08:00:00'),
    (8, 17, 11, 1, 20.00, 1, '2026-01-01 08:00:00'),
    (9, 17, 12, 3, 20.00, 1, '2026-01-01 08:00:00'),
    (10, 17, 13, 1, 15.00, 0, '2026-01-01 08:00:00');

SET IDENTITY_INSERT dbo.KitMachineryItems OFF;
GO

-- Tabla 22: ModelCompatibleAttachments (15 filas)
PRINT N'Cargando dbo.ModelCompatibleAttachments (15 registros)...';
SET IDENTITY_INSERT dbo.ModelCompatibleAttachments ON;

INSERT INTO dbo.ModelCompatibleAttachments (
    CompatibilityId, BaseModelId, AttachmentModelId, MaxHydraulicFlowLitersPerMin, InstallationTimeMinutes, SafetyNotes, IsVerified
)
VALUES
    (1, 1, 18, 160.00, 45, N'Requiere línea hidráulica auxiliar de alta presión y válvula calibrada a 210 bar', 1),
    (2, 2, 18, 155.00, 50, N'Requiere acople rápido compatible y ajuste de flujo en bomba secundaria', 1),
    (3, 14, 18, 150.00, 45, N'Verificar presión de retorno a tanque antes de operar martillo continuo', 1),
    (4, 3, 18, 120.00, 60, N'Uso exclusivo en brazo extensible con estabilizadores totalmente desplegados', 1),
    (5, 4, 18, 115.00, 60, N'Verificar contraflujo y presión en circuito auxiliar de retro', 1),
    (6, 5, 19, 85.00, 20, N'Conectar acoples rápidos Bob-Tach y asegurar seguro mecánico de giro', 1),
    (7, 6, 19, 86.00, 25, N'Usar adaptador universal de minicargador y verificar mangueras de drenaje', 1),
    (8, 3, 19, 90.00, 35, N'Montaje en brazo frontal mediante soporte de pluma auxiliar', 1),
    (9, 4, 19, 88.00, 35, N'Montaje en cargador frontal con bloqueo de oscilación hidráulica', 1),
    (10, 5, 20, 115.00, 40, N'Requiere circuito hidráulico de alto flujo (High-Flow) activo', 1),
    (11, 6, 20, 120.00, 35, N'Compatible directo con sistema High-Flow XPS de Caterpillar', 1),
    (12, 1, 20, 130.00, 55, N'Uso con soporte de brazo para perfilado de taludes y muros de contención', 1),
    (13, 2, 20, 125.00, 55, N'Verificar caudal constante para evitar cavitación en cabezal fresador', 1),
    (14, 3, 20, 105.00, 45, N'Solo para bacheo superficial de asfalto menor a 5 cm de profundidad', 1),
    (15, 4, 20, 100.00, 45, N'Operar en velocidad de avance ultralenta (creeper gear) para corte homogéneo', 1);

SET IDENTITY_INSERT dbo.ModelCompatibleAttachments OFF;
GO

-- Tabla 23: UserRoles (12 filas - Permisos y roles por empleado)
PRINT N'Cargando dbo.UserRoles (12 registros)...';
SET IDENTITY_INSERT dbo.UserRoles ON;

INSERT INTO dbo.UserRoles (
    UserRoleId, EmployeeId, BranchId, RoleName, CanApproveDiscounts, MaxAllowedDiscountPct, GrantedByEmployeeId, AssignedAt, IsActive
)
VALUES
    (1, 1, 1, 'Role_Admin', 1, 30.00, 1, '2026-01-01 08:00:00', 1),
    (2, 2, 2, 'Role_Supervisor', 1, 20.00, 1, '2026-01-01 08:00:00', 1),
    (3, 3, 3, 'Role_Supervisor', 1, 20.00, 1, '2026-01-01 08:00:00', 1),
    (4, 4, 1, 'Role_Supervisor', 1, 15.00, 1, '2026-01-01 08:00:00', 1),
    (5, 5, 1, 'Role_Operator', 0, 0.00, 1, '2026-01-01 08:00:00', 1),
    (6, 6, 2, 'Role_Operator', 0, 0.00, 1, '2026-01-01 08:00:00', 1),
    (7, 7, 1, 'Role_Operator', 0, 0.00, 1, '2026-01-01 08:00:00', 1),
    (8, 8, 2, 'Role_Operator', 0, 0.00, 1, '2026-01-01 08:00:00', 1),
    (9, 9, 1, 'Role_Operator', 0, 0.00, 1, '2026-01-01 08:00:00', 1),
    (10, 10, 3, 'Role_Operator', 0, 0.00, 1, '2026-01-01 08:00:00', 1),
    (11, 11, 1, 'Role_Supervisor', 1, 10.00, 1, '2026-01-01 08:00:00', 1),
    (12, 12, 1, 'Role_ReadOnly', 0, 0.00, 1, '2026-01-01 08:00:00', 1);

SET IDENTITY_INSERT dbo.UserRoles OFF;
GO

-- Tabla 26: SystemConfigurations (10 filas - Mapeo idéntico a Sección 3.4B)
PRINT N'Cargando dbo.SystemConfigurations (10 registros según Sección 3.4B)...';
SET IDENTITY_INSERT dbo.SystemConfigurations ON;

INSERT INTO dbo.SystemConfigurations (
    ConfigId, ConfigKey, ConfigValue, DataType, MetricUnit, Description, UpdatedByEmployeeId, UpdatedAt
)
VALUES
    (1, 'TAX_RATE_PCT', '16.00', 'DECIMAL', '%', N'Tasa vigente de IVA aplicable a contratos y compras', 1, '2026-01-01 08:00:00'),
    (2, 'DEFAULT_INCLUDED_HOURS_PER_DAY', '8.00', 'DECIMAL', 'h', N'Horas de horómetro incluidas por cada día de renta', 1, '2026-01-01 08:00:00'),
    (3, 'DIESEL_REFILL_PRICE_PER_LITER', '26.50', 'DECIMAL', 'MXN/L', N'Cargo por litro de diésel faltante al devolver maquinaria', 1, '2026-01-01 08:00:00'),
    (4, 'LATE_RETURN_DAILY_SURCHARGE_PCT', '15.00', 'DECIMAL', '%', N'Porcentaje de recargo adicional sobre tarifa diaria por día de atraso', 1, '2026-01-01 08:00:00'),
    (5, 'MAX_RATE_ADJUSTMENT_PCT', '25.00', 'DECIMAL', '%', N'Porcentaje máximo permitido en ajuste manual de tarifa diaria', 1, '2026-01-01 08:00:00'),
    (6, 'PREVENTIVE_MAINT_WARNING_PCT', '80.00', 'DECIMAL', '%', N'Porcentaje del intervalo de horómetro para disparar alerta preventiva', 1, '2026-01-01 08:00:00'),
    (7, 'TRANSPORT_COST_PER_KM', '45.00', 'DECIMAL', 'MXN/km', N'Tarifa base de flete con cama baja por kilómetro de distancia', 1, '2026-01-01 08:00:00'),
    (8, 'MAX_CUSTOMER_DISCOUNT_PCT', '30.00', 'DECIMAL', '%', N'Tope máximo de descuento comercial asignable a un cliente', 1, '2026-01-01 08:00:00'),
    (9, 'DEFAULT_CREDIT_LIMIT', '50000.00', 'DECIMAL', 'MXN', N'Límite de crédito inicial por defecto para clientes nuevos', 1, '2026-01-01 08:00:00'),
    (10, 'COMPANY_LEGAL_NAME', 'Maquinaria Pesada y Ligera del Centro S.A. de C.V.', 'STRING', NULL, N'Razón social impresa en contratos y reportes ejecutivos', 1, '2026-01-01 08:00:00');

SET IDENTITY_INSERT dbo.SystemConfigurations OFF;
GO

-- ============================================================================
-- GRUPO 3 Y 4: PROCESOS TRANSACCIONALES (ENCABEZADOS Y DETALLES)
-- ============================================================================

-- Tabla 13: RentalContractHeaders (20 filas - Incluye ApprovedBySupervisorId)
PRINT N'Cargando dbo.RentalContractHeaders (20 registros)...';
SET IDENTITY_INSERT dbo.RentalContractHeaders ON;

INSERT INTO dbo.RentalContractHeaders (
    ContractId, ContractFolio, CustomerId, BranchId, EmployeeId, PaymentMethodId,
    ContractDate, ScheduledStartDate, ScheduledEndDate, ActualClosedDate,
    DeliveryAddress, DeliveryDistanceKm, TransportFee, DepositAmount,
    SubtotalAmount, DiscountAmount, TaxAmount, AdditionalChargesAmount, TotalAmount,
    ContractStatus, CancellationReason, Notes, ApprovedBySupervisorId
)
VALUES
    -- Contratos 1..8: 'Completed' con fecha de cierre y retorno de maquinaria
    (1, 'CTR-2026-0001', 1, 1, 5, 2, '2026-01-15 09:00:00', '2026-01-16', '2026-01-26', '2026-01-26 17:00:00', N'Autopista Urbana Sur Tramo 3, Tlalpan, CDMX', 35.00, 1575.00, 95000.00, 141000.00, 21150.00, 19428.00, 0.00, 140853.00, 'Completed', NULL, N'Contrato completado en tiempo y forma.', 4),
    (2, 'CTR-2026-0002', 2, 1, 5, 2, '2026-02-01 10:00:00', '2026-02-02', '2026-02-17', '2026-02-17 16:30:00', N'Desarrollo Plaza Carso Etapa II, Miguel Hidalgo, CDMX', 25.00, 1125.00, 70000.00, 156750.00, 18810.00, 22250.40, 0.00, 161315.40, 'Completed', NULL, N'Retorno exitoso con daño menor reportado.', 4),
    (3, 'CTR-2026-0003', 5, 2, 6, 2, '2026-02-15 08:30:00', '2026-02-16', '2026-02-28', '2026-02-28 15:00:00', N'Parque Industrial Nexxus ADN, Ciénega de Flores, NL', 45.00, 2025.00, 51000.00, 87600.00, 10512.00, 12658.08, 0.00, 91771.08, 'Completed', NULL, N'Operación concluida en Monterrey.', 2),
    (4, 'CTR-2026-0004', 3, 1, 5, 2, '2026-03-01 09:00:00', '2026-03-02', '2026-03-12', '2026-03-12 18:00:00', N'Tren Interurbano Tramo Observatorio, CDMX', 20.00, 900.00, 54000.00, 76000.00, 7600.00, 11088.00, 0.00, 80388.00, 'Completed', NULL, N'Compactación concluida.', 4),
    (5, 'CTR-2026-0005', 9, 3, 5, 1, '2026-03-15 11:00:00', '2026-03-16', '2026-03-26', '2026-03-26 16:00:00', N'Periférico Poniente Km 12, Zapopan, JAL', 30.00, 1350.00, 68000.00, 101500.00, 5075.00, 15644.00, 0.00, 113419.00, 'Completed', NULL, N'Devolución con daño en manguera.', 3),
    (6, 'CTR-2026-0006', 8, 4, 5, 2, '2026-04-05 10:00:00', '2026-04-06', '2026-04-20', '2026-04-20 17:30:00', N'Distribuidor Vial Silao, Guanajuato', 50.00, 2250.00, 95000.00, 198800.00, 19880.00, 29019.20, 0.00, 210189.20, 'Completed', NULL, N'Servicio concluido en tiempo.', 4),
    (7, 'CTR-2026-0007', 4, 1, 5, 3, '2026-05-02 08:30:00', '2026-05-03', '2026-05-18', '2026-05-18 16:00:00', N'Circuito Exterior Mexiquense Caseta Tultepec, MEX', 40.00, 1800.00, 93000.00, 207000.00, 20700.00, 29936.00, 0.00, 218036.00, 'Completed', NULL, N'Devolución con reporte de mantenimiento.', 4),
    (8, 'CTR-2026-0008', 6, 2, 6, 3, '2026-06-01 09:30:00', '2026-06-02', '2026-06-16', '2026-06-16 15:45:00', N'Av. Morones Prieto Obra Puente Miravalle, Monterrey, NL', 15.00, 675.00, 79000.00, 166600.00, 13328.00, 24631.52, 0.00, 178578.52, 'Completed', NULL, N'Devolución con faltante de combustible.', 2),
    -- Contratos 9..16: 'Active' con maquinaria en obra (ActualClosedDate IS NULL)
    (9, 'CTR-2026-0009', 1, 1, 5, 2, '2026-09-01 08:00:00', '2026-09-02', '2026-10-31', NULL, N'Viaducto Elevado Bicentenario Tramo Lomas Verdes, MEX', 30.00, 1350.00, 50000.00, 468000.00, 70200.00, 63864.00, 0.00, 463014.00, 'Active', NULL, N'Obra mayor en ejecución activa.', 4),
    (10, 'CTR-2026-0010', 5, 2, 6, 2, '2026-09-05 09:00:00', '2026-09-06', '2026-10-25', NULL, N'Parque Industrial Hofusan, Salinas Victoria, NL', 60.00, 2700.00, 48000.00, 362600.00, 43512.00, 51486.08, 0.00, 373274.08, 'Active', NULL, N'Excavadora en renta continua.', 2),
    (11, 'CTR-2026-0011', 2, 1, 5, 2, '2026-09-10 10:00:00', '2026-09-11', '2026-10-20', NULL, N'Periférico Oriente Distribuidor Zaragoza, Iztapalapa, CDMX', 25.00, 1125.00, 25000.00, 140400.00, 16848.00, 19948.32, 0.00, 144625.32, 'Active', NULL, N'Retroexcavadora en zanjeo.', 4),
    (12, 'CTR-2026-0012', 9, 3, 5, 1, '2026-09-15 11:30:00', '2026-09-16', '2026-10-30', NULL, N'Carretera a Colima Entronque Acatlán, JAL', 40.00, 1800.00, 24000.00, 154000.00, 7700.00, 23696.00, 0.00, 171796.00, 'Active', NULL, N'Renta mensual con prórroga.', 3),
    (13, 'CTR-2026-0013', 7, 1, 5, 2, '2026-09-20 08:30:00', '2026-09-21', '2026-10-28', NULL, N'Complejo Hospitalario Sur, Tlalpan, CDMX', 18.00, 810.00, 15000.00, 81400.00, 6105.00, 12176.80, 0.00, 88281.80, 'Active', NULL, N'Minicargador en patios interiores.', 4),
    (14, 'CTR-2026-0014', 6, 2, 6, 3, '2026-09-22 09:15:00', '2026-09-23', '2026-10-23', NULL, N'Centro de Distribución Santa Catarina, NL', 28.00, 1260.00, 30000.00, 126000.00, 10080.00, 18748.80, 0.00, 135928.80, 'Active', NULL, N'Compactador de suelos en terracerías.', 2),
    (15, 'CTR-2026-0015', 11, 1, 5, 1, '2026-09-25 10:00:00', '2026-09-26', '2026-10-26', NULL, N'Nave Industrial Vallejo Calle Hierro 45, CDMX', 10.00, 450.00, 20000.00, 84000.00, 0.00, 13512.00, 0.00, 97962.00, 'Active', NULL, N'Contrato listo para prueba de devolución con recargo.', 4),
    (16, 'CTR-2026-0016', 13, 4, 5, 3, '2026-09-28 11:00:00', '2026-09-29', '2026-10-29', NULL, N'Fraccionamiento Residencial El Campanario, Querétaro, QRO', 15.00, 675.00, 15000.00, 63000.00, 3780.00, 9583.20, 0.00, 69478.20, 'Active', NULL, N'Contrato listo para prueba transaccional de cancelación.', 4),
    -- Contratos 17..18: 'Overdue' (Vencidos antes del 2026-10-01 sin devolución)
    (17, 'CTR-2026-0017', 14, 5, 5, 1, '2026-08-10 09:00:00', '2026-08-11', '2026-09-25', NULL, N'Ampliación Puerto de Veracruz Muelle Norte, VER', 20.00, 900.00, 50000.00, 351000.00, 17550.00, 53496.00, 0.00, 387846.00, 'Overdue', NULL, N'Contrato vencido pendiente de retorno y regularización.', 4),
    (18, 'CTR-2026-0018', 15, 1, 5, 7, '2026-09-01 10:00:00', '2026-09-02', '2026-09-20', NULL, N'Obra Privada San Jerónimo Lídice, Magdalena Contreras, CDMX', 12.00, 540.00, 15000.00, 64800.00, 0.00, 10454.40, 0.00, 75794.40, 'Overdue', NULL, N'Cliente con límite bajo y contrato vencido sin entrega.', 4),
    -- Contrato 19: 'Draft' (Borrador con unidad reservada)
    (19, 'CTR-2026-0019', 4, 1, 5, 2, '2026-10-15 14:00:00', '2026-10-20', '2026-11-05', NULL, N'Autopista Toluca-Naucalpan Km 8, MEX', 35.00, 1575.00, 16000.00, 36800.00, 3680.00, 5551.20, 0.00, 40246.20, 'Draft', NULL, N'Borrador en preparación para firma.', NULL),
    -- Contrato 20: 'Cancelled' (Cancelado con motivo)
    (20, 'CTR-2026-0020', 12, 2, 6, 1, '2026-10-01 11:00:00', '2026-10-05', '2026-10-15', NULL, N'Colonia Valle Oriente Lote 12, San Pedro Garza García, NL', 15.00, 675.00, 15000.00, 22000.00, 0.00, 3628.00, 0.00, 26303.00, 'Cancelled', N'Cancelación por suspensión temporal de la obra civil del cliente.', N'Cancelado antes de entrega de la maquinaria.', 2);

SET IDENTITY_INSERT dbo.RentalContractHeaders OFF;
GO

-- Tabla 17: RentalContractDetails (35 filas)
PRINT N'Cargando dbo.RentalContractDetails (35 registros)...';
SET IDENTITY_INSERT dbo.RentalContractDetails ON;

INSERT INTO dbo.RentalContractDetails (
    ContractDetailId, ContractId, UnitId, RentalDays, AppliedDailyRate, IncludedHoursPerDay,
    StartHourMeter, EndHourMeter, DispatchedFuelLiters, LineDepositAmount, LineSubtotal, IsReturned
)
VALUES
    -- Contrato 1 (3 unidades, completado)
    (1, 1, 1, 10, 7800.00, 8.00, 100.00, 180.00, 350.00, 50000.00, 78000.00, 1),
    (2, 1, 7, 10, 4200.00, 8.00, 100.00, 180.00, 200.00, 30000.00, 42000.00, 1),
    (3, 1, 11, 10, 2100.00, 8.00, 150.00, 230.00, 280.00, 15000.00, 21000.00, 1),
    -- Contrato 2 (3 unidades, completado)
    (4, 2, 2, 15, 7400.00, 8.00, 120.00, 240.00, 320.00, 48000.00, 111000.00, 1),
    (5, 2, 5, 15, 2200.00, 8.00, 20.00, 140.00, 80.00, 15000.00, 33000.00, 1),
    (6, 2, 12, 15, 850.00, 8.00, 30.00, 150.00, 100.00, 7000.00, 12750.00, 1),
    -- Contrato 3 (3 unidades, completado)
    (7, 3, 3, 12, 3600.00, 8.00, 50.00, 146.00, 140.00, 25000.00, 43200.00, 1),
    (8, 3, 6, 12, 2300.00, 8.00, 40.00, 136.00, 85.00, 16000.00, 27600.00, 1),
    (9, 3, 8, 12, 1400.00, 8.00, 0.00, 95.00, 20.00, 10000.00, 16800.00, 1),
    -- Contrato 4 (3 unidades, completado)
    (10, 4, 4, 10, 3500.00, 8.00, 100.00, 180.00, 130.00, 24000.00, 35000.00, 1),
    (11, 4, 9, 10, 2800.00, 8.00, 110.00, 190.00, 55.00, 20000.00, 28000.00, 1),
    (12, 4, 13, 10, 1300.00, 8.00, 0.00, 80.00, 75.00, 10000.00, 13000.00, 1),
    -- Contrato 5 (3 unidades, completado)
    (13, 5, 14, 10, 7100.00, 8.00, 150.00, 230.00, 300.00, 45000.00, 71000.00, 1),
    (14, 5, 10, 10, 950.00, 8.00, 0.00, 80.00, 0.00, 8000.00, 9500.00, 1),
    (15, 5, 11, 10, 2100.00, 8.00, 230.00, 310.00, 280.00, 15000.00, 21000.00, 1),
    -- Contrato 6 (3 unidades, completado)
    (16, 6, 1, 14, 7800.00, 8.00, 180.00, 292.00, 350.00, 50000.00, 109200.00, 1),
    (17, 6, 7, 14, 4200.00, 8.00, 180.00, 292.00, 200.00, 30000.00, 58800.00, 1),
    (18, 6, 5, 14, 2200.00, 8.00, 140.00, 150.00, 80.00, 15000.00, 30800.00, 1),
    -- Contrato 7 (3 unidades, completado)
    (19, 7, 2, 15, 7400.00, 8.00, 240.00, 360.00, 320.00, 48000.00, 111000.00, 1),
    (20, 7, 3, 15, 3600.00, 8.00, 146.00, 210.00, 140.00, 25000.00, 54000.00, 1),
    (21, 7, 9, 15, 2800.00, 8.00, 190.00, 290.00, 55.00, 20000.00, 42000.00, 1),
    -- Contrato 8 (3 unidades, completado)
    (22, 8, 4, 14, 3500.00, 8.00, 180.00, 280.00, 130.00, 24000.00, 49000.00, 1),
    (23, 8, 14, 14, 7100.00, 8.00, 230.00, 330.00, 300.00, 45000.00, 99400.00, 1),
    (24, 8, 13, 14, 1300.00, 8.00, 80.00, 130.00, 75.00, 10000.00, 18200.00, 1),
    -- Contratos Activos 9..16 (IsReturned = 0, EndHourMeter = NULL)
    (25, 9, 19, 60, 7800.00, 8.00, 780.00, NULL, 380.00, 50000.00, 468000.00, 0),
    (26, 10, 20, 49, 7400.00, 8.00, 850.00, NULL, 360.00, 48000.00, 362600.00, 0),
    (27, 11, 21, 39, 3600.00, 8.00, 460.00, NULL, 150.00, 25000.00, 140400.00, 0),
    (28, 12, 22, 44, 3500.00, 8.00, 610.00, NULL, 140.00, 24000.00, 154000.00, 0),
    (29, 13, 23, 37, 2200.00, 8.00, 370.00, NULL, 85.00, 15000.00, 81400.00, 0),
    (30, 14, 24, 30, 4200.00, 8.00, 540.00, NULL, 220.00, 30000.00, 126000.00, 0),
    (31, 15, 25, 30, 2800.00, 8.00, 340.00, NULL, 60.00, 20000.00, 84000.00, 0),
    (32, 16, 26, 30, 2100.00, 8.00, 700.00, NULL, 290.00, 15000.00, 63000.00, 0),
    -- Contratos Vencidos 17..18 (Overdue)
    (33, 17, 27, 45, 7800.00, 8.00, 950.00, NULL, 350.00, 50000.00, 351000.00, 0),
    (34, 18, 28, 18, 3600.00, 8.00, 780.00, NULL, 130.00, 15000.00, 64800.00, 0),
    -- Contrato Borrador 19 (Draft)
    (35, 19, 33, 16, 2300.00, 8.00, 140.00, NULL, 90.00, 16000.00, 36800.00, 0);

SET IDENTITY_INSERT dbo.RentalContractDetails OFF;
GO

-- Tabla 14: ReturnInspectionHeaders (8 filas para Contratos 1..8)
PRINT N'Cargando dbo.ReturnInspectionHeaders (8 registros)...';
SET IDENTITY_INSERT dbo.ReturnInspectionHeaders ON;

INSERT INTO dbo.ReturnInspectionHeaders (
    InspectionId, InspectionFolio, ContractId, BranchId, InspectorEmployeeId, InspectionDate,
    LateReturnDays, LateReturnPenaltyAmount, TotalFuelDeficitLiters, FuelRefillChargeAmount,
    TotalDamageChargeAmount, TotalExtraChargeAmount, DepositRefundedAmount, InspectionResultStatus, InspectorComments
)
VALUES
    (1, 'INS-2026-0001', 1, 1, 7, '2026-01-26 16:30:00', 0, 0.00, 0.00, 0.00, 0.00, 0.00, 95000.00, 'ApprovedClean', N'Unidades devueltas en óptimas condiciones, niveles completos y horómetros dentro de rango.'),
    (2, 'INS-2026-0002', 2, 1, 7, '2026-02-17 16:00:00', 0, 0.00, 30.00, 795.00, 1200.00, 1995.00, 68005.00, 'ApprovedWithCharges', N'Rayón superficial en pintura lateral de excavadora y faltante de diésel en minicargador.'),
    (3, 'INS-2026-0003', 3, 2, 8, '2026-02-28 14:30:00', 0, 0.00, 0.00, 0.00, 0.00, 0.00, 51000.00, 'ApprovedClean', N'Equipo verificado por técnico en patio Monterrey. Sin novedades ni cargos adicionales.'),
    (4, 'INS-2026-0004', 4, 1, 7, '2026-03-12 17:00:00', 0, 0.00, 20.00, 530.00, 2500.00, 3030.00, 50970.00, 'ApprovedWithCharges', N'Incrustaciones severas de concreto en chasis requirieron lavado químico descontaminante.'),
    (5, 'INS-2026-0005', 5, 3, 7, '2026-03-26 15:30:00', 0, 0.00, 45.00, 1192.50, 6500.00, 7692.50, 60307.50, 'RequiresMaintenance', N'Manguera hidráulica del circuito auxiliar reventada con derrame de fluido. Enviada a taller.'),
    (6, 'INS-2026-0006', 6, 1, 7, '2026-04-20 16:45:00', 0, 0.00, 0.00, 0.00, 0.00, 0.00, 95000.00, 'ApprovedClean', N'Plataformas devueltas con baterías cargadas y sin reporte de fallas mecánicas.'),
    (7, 'INS-2026-0007', 7, 1, 7, '2026-05-18 15:30:00', 1, 2070.00, 50.00, 1325.00, 14000.00, 17395.00, 75605.00, 'RequiresMaintenance', N'Un día de retraso. Cilindro hidráulico de elevación con rayón profundo que amerita rectificación.'),
    (8, 'INS-2026-0008', 8, 2, 8, '2026-06-16 15:00:00', 0, 0.00, 25.00, 662.50, 0.00, 662.50, 78337.50, 'ApprovedWithCharges', N'Devolución con tanque de combustible incompleto. Cargo descontado del depósito en garantía.');

SET IDENTITY_INSERT dbo.ReturnInspectionHeaders OFF;
GO

-- Tabla 18: ReturnInspectionDetails (15 filas vinculadas a Inspections 1..8)
PRINT N'Cargando dbo.ReturnInspectionDetails (15 registros)...';
SET IDENTITY_INSERT dbo.ReturnInspectionDetails ON;

INSERT INTO dbo.ReturnInspectionDetails (
    InspectionDetailId, InspectionId, UnitId, SeverityLevelId, ReturnedHourMeter, HoursUsed,
    ExcessHours, ExcessHoursCharge, ReturnedFuelLiters, FuelDeficitLiters, ReturnedOdometerKm,
    DamageDescription, EstimatedRepairCost, TotalLineExtraCharge, SendToMaintenance
)
VALUES
    -- Inspección 1 (Contrato 1)
    (1, 1, 1, 1, 180.00, 80.00, 0.00, 0.00, 350.00, 0.00, 0.00, NULL, 0.00, 0.00, 0),
    (2, 1, 7, 1, 180.00, 80.00, 0.00, 0.00, 200.00, 0.00, 0.00, NULL, 0.00, 0.00, 0),
    -- Inspección 2 (Contrato 2)
    (3, 2, 2, 2, 240.00, 120.00, 0.00, 0.00, 320.00, 0.00, 0.00, N'Rayón superficial en pintura del contrapeso trasero', 1200.00, 1200.00, 0),
    (4, 2, 5, 1, 140.00, 120.00, 0.00, 0.00, 50.00, 30.00, 1200.00, N'Faltante de 30L de diésel respecto a despacho', 0.00, 795.00, 0),
    -- Inspección 3 (Contrato 3)
    (5, 3, 3, 1, 146.00, 96.00, 0.00, 0.00, 140.00, 0.00, 3200.00, NULL, 0.00, 0.00, 0),
    (6, 3, 6, 1, 136.00, 96.00, 0.00, 0.00, 85.00, 0.00, 1500.00, NULL, 0.00, 0.00, 0),
    -- Inspección 4 (Contrato 4)
    (7, 4, 4, 3, 180.00, 80.00, 0.00, 0.00, 110.00, 20.00, 4100.00, N'Concreto endurecido en tolva y salpicaderas', 2500.00, 3030.00, 0),
    (8, 4, 9, 1, 190.00, 80.00, 0.00, 0.00, 55.00, 0.00, 0.00, NULL, 0.00, 0.00, 0),
    -- Inspección 5 (Contrato 5)
    (9, 5, 14, 5, 230.00, 80.00, 0.00, 0.00, 255.00, 45.00, 0.00, N'Manguera hidráulica reventada en pluma principal', 6500.00, 7692.50, 1),
    (10, 5, 10, 1, 80.00, 80.00, 0.00, 0.00, 0.00, 0.00, 0.00, NULL, 0.00, 0.00, 0),
    -- Inspección 6 (Contrato 6)
    (11, 6, 1, 1, 292.00, 112.00, 0.00, 0.00, 350.00, 0.00, 0.00, NULL, 0.00, 0.00, 0),
    (12, 6, 7, 1, 292.00, 112.00, 0.00, 0.00, 200.00, 0.00, 0.00, NULL, 0.00, 0.00, 0),
    -- Inspección 7 (Contrato 7)
    (13, 7, 2, 6, 360.00, 120.00, 0.00, 0.00, 270.00, 50.00, 0.00, N'Vástago del cilindro de levante con surco de 15 cm', 14000.00, 17395.00, 1),
    (14, 7, 3, 1, 210.00, 64.00, 0.00, 0.00, 140.00, 0.00, 3200.00, NULL, 0.00, 0.00, 0),
    -- Inspección 8 (Contrato 8)
    (15, 8, 4, 1, 280.00, 100.00, 0.00, 0.00, 105.00, 25.00, 4100.00, N'Tanque devuelto con 25 litros faltantes', 0.00, 662.50, 0);

SET IDENTITY_INSERT dbo.ReturnInspectionDetails OFF;
GO

-- Tabla 15: MaintenanceOrderHeaders (8 filas: 1..4 completadas, 5..8 abiertas/en proceso)
PRINT N'Cargando dbo.MaintenanceOrderHeaders (8 registros)...';
SET IDENTITY_INSERT dbo.MaintenanceOrderHeaders ON;

INSERT INTO dbo.MaintenanceOrderHeaders (
    MaintenanceOrderId, OrderFolio, UnitId, MaintenanceTypeId, TechnicianEmployeeId, SupplierId,
    OriginInspectionId, OpenedDate, ScheduledCompletionDate, ActualCompletionDate,
    HourMeterAtEntry, HourMeterAtExit, LaborCost, PartsCost, TotalMaintenanceCost, OrderStatus, TechnicalDiagnosis
)
VALUES
    -- Órdenes Completadas (1..4)
    (1, 'OM-2026-0001', 1, 1, 9, 1, NULL, '2026-03-01 08:00:00', '2026-03-03', '2026-03-02 16:00:00', 250.00, 250.00, 2200.00, 5400.00, 7600.00, 'Completed', N'Mantenimiento preventivo de 250 horas: cambio de aceite motor 15W40 y filtros primario/secundario.'),
    (2, 'OM-2026-0002', 2, 1, 10, 3, NULL, '2026-03-10 08:30:00', '2026-03-12', '2026-03-11 17:00:00', 250.00, 250.00, 2200.00, 4800.00, 7000.00, 'Completed', N'Servicio regular de 250 horas para excavadora Komatsu.'),
    (3, 'OM-2026-0003', 14, 6, 9, 8, 5, '2026-03-27 09:00:00', '2026-03-30', '2026-03-29 15:30:00', 230.00, 230.00, 3600.00, 4200.00, 7800.00, 'Completed', N'Origen Inspección 5: sustitución de tramo de manguera hidráulica de 4 espirales y purga de aire.'),
    (4, 'OM-2026-0004', 2, 9, 9, 10, 7, '2026-05-19 08:00:00', '2026-05-25', '2026-05-24 18:00:00', 360.00, 360.00, 7500.00, 9500.00, 17000.00, 'Completed', N'Origen Inspección 7: rectificación y cromado duro de vástago de cilindro hidráulico por taller externo.'),
    -- Órdenes Abiertas o En Proceso (5..8 sobre unidades 29..32)
    (5, 'OM-2026-0005', 29, 3, 9, 1, NULL, '2026-10-05 08:00:00', '2026-10-22', NULL, 1010.00, NULL, 9200.00, 18500.00, 27700.00, 'InProgress', N'Servicio preventivo mayor de 1000 horas: cambio total de aceite hidráulico ISO 46 y calibración de presiones.'),
    (6, 'OM-2026-0006', 30, 2, 10, 1, NULL, '2026-10-08 09:30:00', '2026-10-20', NULL, 765.00, NULL, 4500.00, 7200.00, 11700.00, 'InProgress', N'Mantenimiento preventivo de 500 horas: reemplazo de correas serpentinas y filtros de combustible.'),
    (7, 'OM-2026-0007', 31, 6, 9, 6, NULL, '2026-10-12 10:00:00', '2026-10-25', NULL, 820.00, NULL, 3600.00, 5800.00, 9400.00, 'Open', N'Mantenimiento correctivo en taller: fuga en retén de émbolo de giro de retroexcavadora.'),
    (8, 'OM-2026-0008', 32, 7, 10, 1, NULL, '2026-10-14 11:30:00', '2026-10-28', NULL, 610.00, NULL, 8400.00, 16400.00, 24800.00, 'Open', N'Falla en inyección diésel y pérdida de potencia en sistema de vibración excéntrica.');

SET IDENTITY_INSERT dbo.MaintenanceOrderHeaders OFF;
GO

-- Tabla 19: MaintenanceOrderDetails (35 filas)
PRINT N'Cargando dbo.MaintenanceOrderDetails (35 registros)...';
SET IDENTITY_INSERT dbo.MaintenanceOrderDetails ON;

INSERT INTO dbo.MaintenanceOrderDetails (
    MaintenanceDetailId, MaintenanceOrderId, TaskOrPartDescription, ItemType,
    Quantity, MetricUnitCode, UnitCost, LineTotalCost, IsCompleted
)
VALUES
    -- Orden 1 (Preventivo 250h - Unidad 1)
    (1, 1, N'Mano de obra técnico mecánico preventivo', 'LaborHours', 4.00, 'H', 550.00, 2200.00, 1),
    (2, 1, N'Aceite de motor Mobil Delvac 15W40', 'LubricantLiters', 28.00, 'L', 120.00, 3360.00, 1),
    (3, 1, N'Filtro de aceite de motor CAT 1R-1808', 'SparePart', 1.00, 'PZA', 850.00, 850.00, 1),
    (4, 1, N'Filtro primario de combustible con separador', 'SparePart', 1.00, 'PZA', 1190.00, 1190.00, 1),
    -- Orden 2 (Preventivo 250h - Unidad 2)
    (5, 2, N'Mano de obra técnico de servicio', 'LaborHours', 4.00, 'H', 550.00, 2200.00, 1),
    (6, 2, N'Aceite motor diésel Komatsu Genuine 15W40', 'LubricantLiters', 26.00, 'L', 115.00, 2990.00, 1),
    (7, 2, N'Filtro de aceite Komatsu 6736-51-5142', 'SparePart', 1.00, 'PZA', 920.00, 920.00, 1),
    (8, 2, N'Filtro de aire principal tipo cono', 'SparePart', 1.00, 'PZA', 890.00, 890.00, 1),
    -- Orden 3 (Correctivo Manguera - Unidad 14)
    (9, 3, N'Mano de obra desmontaje y purga hidráulica', 'LaborHours', 6.00, 'H', 600.00, 3600.00, 1),
    (10, 3, N'Manguera hidráulica 4 hilos espiral SAE 100R12', 'SparePart', 4.50, 'M', 480.00, 2160.00, 1),
    (11, 3, N'Conectores y codos hembra giratorios JIC', 'SparePart', 2.00, 'PZA', 420.00, 840.00, 1),
    (12, 3, N'Aceite hidráulico mineral ISO 46 relleno', 'LubricantLiters', 10.00, 'L', 120.00, 1200.00, 1),
    -- Orden 4 (Correctivo Cilindro - Unidad 2)
    (13, 4, N'Mano de obra desmontaje y montaje de cilindro', 'LaborHours', 10.00, 'H', 750.00, 7500.00, 1),
    (14, 4, N'Servicio de cromado duro y rectificado en torno', 'ExternalService', 1.00, 'PZA', 6500.00, 6500.00, 1),
    (15, 4, N'Kit de sellos y retenes para cilindro hidráulico', 'SparePart', 1.00, 'PZA', 3000.00, 3000.00, 1),
    -- Orden 5 (Preventivo Mayor 1000h - Unidad 29)
    (16, 5, N'Mano de obra servicio integral 1000 horas', 'LaborHours', 16.00, 'H', 575.00, 9200.00, 0),
    (17, 5, N'Aceite hidráulico Shell Tellus S2 V46 tambor', 'LubricantLiters', 120.00, 'L', 110.00, 13200.00, 1),
    (18, 5, N'Filtro de retorno hidráulico CAT', 'SparePart', 2.00, 'PZA', 1450.00, 2900.00, 1),
    (19, 5, N'Filtro respirador de tanque hidráulico', 'SparePart', 1.00, 'PZA', 900.00, 900.00, 1),
    (20, 5, N'Grasa de litio con disulfuro de molibdeno', 'SparePart', 15.00, 'KG', 100.00, 1500.00, 1),
    -- Orden 6 (Preventivo 500h - Unidad 30)
    (21, 6, N'Mano de obra preventiva especialista', 'LaborHours', 8.00, 'H', 562.50, 4500.00, 0),
    (22, 6, N'Aceite diésel sintético Bobcat 15W40', 'LubricantLiters', 14.00, 'L', 150.00, 2100.00, 1),
    (23, 6, N'Banda serpentina de ventilador y alternador', 'SparePart', 1.00, 'PZA', 1650.00, 1650.00, 1),
    (24, 6, N'Juego de filtros de aire exterior e interior', 'SparePart', 1.00, 'PZA', 2150.00, 2150.00, 1),
    (25, 6, N'Líquido refrigerante de larga vida al 50%', 'LubricantLiters', 10.00, 'L', 130.00, 1300.00, 1),
    -- Orden 7 (Correctivo Fuga Retén - Unidad 31)
    (26, 7, N'Mano de obra diagnóstico y desarme hidráulico', 'LaborHours', 6.00, 'H', 600.00, 3600.00, 0),
    (27, 7, N'Kit de empaques para corona y piñón de giro', 'SparePart', 1.00, 'PZA', 2800.00, 2800.00, 1),
    (28, 7, N'Válvula solenoide de alivio de presión', 'SparePart', 1.00, 'PZA', 2100.00, 2100.00, 1),
    (29, 7, N'Aceite de transmisión para mando final SAE 80W90', 'LubricantLiters', 6.00, 'L', 150.00, 900.00, 1),
    -- Orden 8 (Correctivo Inyección Diésel - Unidad 32)
    (30, 8, N'Mano de obra diagnóstico electrónico y calibración', 'LaborHours', 12.00, 'H', 700.00, 8400.00, 0),
    (31, 8, N'Tobera de inyección diésel Common Rail CAT', 'SparePart', 4.00, 'PZA', 2850.00, 11400.00, 1),
    (32, 8, N'Sensor de presión de riel diésel', 'SparePart', 1.00, 'PZA', 2600.00, 2600.00, 1),
    (33, 8, N'Filtro de combustible de alta eficiencia 2 micras', 'SparePart', 1.00, 'PZA', 1200.00, 1200.00, 1),
    (34, 8, N'Lavado por ultrasonido de inyectores', 'ExternalService', 1.00, 'PZA', 1200.00, 1200.00, 0),
    -- Detalle adicional Orden 1 (Consumibles de sellado)
    (35, 1, N'Arandela de cobre y sellos tóricos de drenado', 'SparePart', 2.00, 'PZA', 50.00, 100.00, 1);

SET IDENTITY_INSERT dbo.MaintenanceOrderDetails OFF;
GO

-- Tabla 16: PurchaseOrderHeaders (6 filas)
PRINT N'Cargando dbo.PurchaseOrderHeaders (6 registros)...';
SET IDENTITY_INSERT dbo.PurchaseOrderHeaders ON;

INSERT INTO dbo.PurchaseOrderHeaders (
    PurchaseOrderId, PurchaseFolio, SupplierId, BranchId, BuyerEmployeeId, PaymentMethodId,
    OrderDate, ExpectedDeliveryDate, ReceivedDate, SubtotalAmount, TaxAmount, TotalPurchaseAmount,
    OrderStatus, Notes
)
VALUES
    (1, 'OC-2026-0001', 1, 1, 11, 2, '2026-01-10 09:00:00', '2026-01-25', '2026-01-24', 6400000.00, 1024000.00, 7424000.00, 'Received', N'Adquisición de maquinaria nueva: 2 Excavadoras CAT 320D3 y aditamentos.'),
    (2, 'OC-2026-0002', 3, 2, 11, 2, '2026-02-15 10:00:00', '2026-03-05', '2026-03-04', 3150000.00, 504000.00, 3654000.00, 'Received', N'Adquisición de 1 Excavadora Komatsu PC200 y aditamentos.'),
    (3, 'OC-2026-0003', 1, 1, 11, 2, '2026-04-10 11:30:00', '2026-04-28', '2026-04-27', 3640000.00, 582400.00, 4222400.00, 'Received', N'Adquisición de 2 Retroexcavadoras CAT 416F2 y barrenadoras.'),
    (4, 'OC-2026-0004', 1, 1, 11, 2, '2026-08-20 09:00:00', '2026-09-15', '2026-09-14', 4440000.00, 710400.00, 5150400.00, 'Received', N'Adquisición de 2 Compactadores de Suelo CAT CS54B, rodillo tándem y torres.'),
    (5, 'OC-2026-0005', 2, 3, 11, 3, '2026-09-25 10:15:00', '2026-10-30', NULL, 1920000.00, 307200.00, 2227200.00, 'Approved', N'Orden aprobada en espera de arribo de 2 Minicargadores Bobcat S650.'),
    (6, 'OC-2026-0006', 4, 4, 11, 3, '2026-10-10 14:00:00', '2026-11-15', NULL, 1780000.00, 284800.00, 2064800.00, 'Pending', N'Orden de compra en trámite y cotización para torres de iluminación y generadores.');

SET IDENTITY_INSERT dbo.PurchaseOrderHeaders OFF;
GO

-- Tabla 20: PurchaseOrderDetails (30 filas vinculadas a PurchaseOrderHeaders 1..6)
PRINT N'Cargando dbo.PurchaseOrderDetails (30 registros)...';
SET IDENTITY_INSERT dbo.PurchaseOrderDetails ON;

INSERT INTO dbo.PurchaseOrderDetails (
    PurchaseDetailId, PurchaseOrderId, ModelId, OrderedQuantity, ReceivedQuantity,
    UnitCost, TaxRatePercentage, LineSubtotal, LineTotal
)
VALUES
    -- Orden de Compra 1 (Total Subtotal: 6,400,000.00, IVA 16%: 1,024,000.00, Total: 7,424,000.00)
    (1, 1, 1, 2, 2, 3100000.00, 16.00, 6200000.00, 7192000.00),
    (2, 1, 18, 1, 1, 80000.00, 16.00, 80000.00, 92800.00),
    (3, 1, 18, 1, 1, 80000.00, 16.00, 80000.00, 92800.00),
    (4, 1, 20, 1, 1, 20000.00, 16.00, 20000.00, 23200.00),
    (5, 1, 20, 1, 1, 20000.00, 16.00, 20000.00, 23200.00),
    -- Orden de Compra 2 (Total Subtotal: 3,150,000.00, IVA 16%: 504,000.00, Total: 3,654,000.00)
    (6, 2, 2, 1, 1, 3050000.00, 16.00, 3050000.00, 3538000.00),
    (7, 2, 18, 1, 1, 40000.00, 16.00, 40000.00, 46400.00),
    (8, 2, 19, 1, 1, 20000.00, 16.00, 20000.00, 23200.00),
    (9, 2, 19, 1, 1, 20000.00, 16.00, 20000.00, 23200.00),
    (10, 2, 20, 1, 1, 20000.00, 16.00, 20000.00, 23200.00),
    -- Orden de Compra 3 (Total Subtotal: 3,640,000.00, IVA 16%: 582,400.00, Total: 4,222,400.00)
    (11, 3, 3, 1, 1, 1750000.00, 16.00, 1750000.00, 2030000.00),
    (12, 3, 3, 1, 1, 1750000.00, 16.00, 1750000.00, 2030000.00),
    (13, 3, 19, 2, 2, 35000.00, 16.00, 70000.00, 81200.00),
    (14, 3, 20, 1, 1, 35000.00, 16.00, 35000.00, 40600.00),
    (15, 3, 20, 1, 1, 35000.00, 16.00, 35000.00, 40600.00),
    -- Orden de Compra 4 (Total Subtotal: 4,440,000.00, IVA 16%: 710,400.00, Total: 5,150,400.00)
    (16, 4, 7, 2, 2, 2100000.00, 16.00, 4200000.00, 4872000.00),
    (17, 4, 8, 1, 1, 100000.00, 16.00, 100000.00, 116000.00),
    (18, 4, 8, 1, 1, 100000.00, 16.00, 100000.00, 116000.00),
    (19, 4, 12, 1, 1, 20000.00, 16.00, 20000.00, 23200.00),
    (20, 4, 12, 1, 1, 20000.00, 16.00, 20000.00, 23200.00),
    -- Orden de Compra 5 (Total Subtotal: 1,920,000.00, IVA 16%: 307,200.00, Total: 2,227,200.00)
    (21, 5, 5, 2, 0, 900000.00, 16.00, 1800000.00, 2088000.00),
    (22, 5, 19, 1, 0, 30000.00, 16.00, 30000.00, 34800.00),
    (23, 5, 19, 1, 0, 30000.00, 16.00, 30000.00, 34800.00),
    (24, 5, 20, 1, 0, 30000.00, 16.00, 30000.00, 34800.00),
    (25, 5, 20, 1, 0, 30000.00, 16.00, 30000.00, 34800.00),
    -- Orden de Compra 6 (Total Subtotal: 1,780,000.00, IVA 16%: 284,800.00, Total: 2,064,800.00)
    (26, 6, 11, 2, 0, 800000.00, 16.00, 1600000.00, 1856000.00),
    (27, 6, 12, 2, 0, 70000.00, 16.00, 140000.00, 162400.00),
    (28, 6, 13, 1, 0, 20000.00, 16.00, 20000.00, 23200.00),
    (29, 6, 13, 1, 0, 10000.00, 16.00, 10000.00, 11600.00),
    (30, 6, 10, 1, 0, 10000.00, 16.00, 10000.00, 11600.00);

SET IDENTITY_INSERT dbo.PurchaseOrderDetails OFF;
GO

-- ============================================================================
-- GRUPO 6: AUDITORÍA E HISTORIAL (2 TABLAS)
-- ============================================================================

-- Tabla 25: UnitStatusHistory (20 filas)
PRINT N'Cargando dbo.UnitStatusHistory (20 registros)...';
SET IDENTITY_INSERT dbo.UnitStatusHistory ON;

INSERT INTO dbo.UnitStatusHistory (
    StatusHistoryId, UnitId, PreviousStatusId, NewStatusId, ChangedByEmployeeId, ChangedAt,
    HourMeterSnapshot, ChangeReason
)
VALUES
    (1, 1, NULL, 1, 1, '2022-03-10 09:00:00', 0.00, N'Alta de maquinaria nueva e ingreso a inventario de patio Vallejo.'),
    (2, 1, 1, 3, 5, '2026-01-16 08:30:00', 100.00, N'Salida a renta contrato CTR-2026-0001.'),
    (3, 1, 3, 1, 7, '2026-01-26 17:00:00', 180.00, N'Devolución inspeccionada conforme por INS-2026-0001.'),
    (4, 2, NULL, 1, 1, '2022-04-15 10:00:00', 0.00, N'Alta e ingreso a inventario sucursal Monterrey.'),
    (5, 2, 1, 3, 6, '2026-02-02 09:00:00', 120.00, N'Salida a renta contrato CTR-2026-0002.'),
    (6, 2, 3, 6, 7, '2026-02-17 17:00:00', 240.00, N'Envío a taller correctivo tras retorno con daño por INS-2026-0002.'),
    (7, 2, 6, 1, 9, '2026-02-25 18:00:00', 240.00, N'Reincorporación a patio tras completar orden de trabajo correctiva OM-2026-0002.'),
    (8, 3, NULL, 1, 1, '2023-01-20 08:30:00', 0.00, N'Alta en sistema de retroexcavadora nueva.'),
    (9, 3, 1, 3, 5, '2026-02-16 09:00:00', 50.00, N'Salida a renta contrato CTR-2026-0003.'),
    (10, 3, 3, 1, 8, '2026-02-28 15:00:00', 146.00, N'Retorno en óptimas condiciones por INS-2026-0003.'),
    (11, 19, 1, 3, 5, '2026-09-02 08:30:00', 780.00, N'Salida a renta activa contrato CTR-2026-0009.'),
    (12, 20, 1, 3, 6, '2026-09-06 09:00:00', 850.00, N'Salida a renta activa contrato CTR-2026-0010.'),
    (13, 21, 1, 3, 5, '2026-09-11 10:00:00', 460.00, N'Salida a renta activa contrato CTR-2026-0011.'),
    (14, 27, 3, 3, 5, '2026-09-26 00:00:00', 1150.00, N'Vencimiento de contrato CTR-2026-0017 (pasa a estatus vencido).'),
    (15, 28, 3, 3, 5, '2026-09-21 00:00:00', 890.00, N'Vencimiento de contrato CTR-2026-0018 (pasa a estatus vencido).'),
    (16, 29, 1, 5, 4, '2026-10-05 08:00:00', 1010.00, N'Ingreso a taller preventivo para servicio mayor de 1000 horas.'),
    (17, 30, 1, 5, 2, '2026-10-08 09:30:00', 765.00, N'Ingreso a mantenimiento preventivo programado de 500 horas.'),
    (18, 31, 1, 6, 4, '2026-10-12 10:00:00', 820.00, N'Ingreso a taller por fuga hidráulica en cilindro de giro.'),
    (19, 33, 1, 2, 5, '2026-10-15 14:00:00', 140.00, N'Reservada temporalmente para contrato borrador CTR-2026-0019.'),
    (20, 35, 1, 10, 1, '2026-01-02 10:00:00', 14500.00, N'Baja técnica definitiva por término de vida útil y costo excesivo de reparación.');

SET IDENTITY_INSERT dbo.UnitStatusHistory OFF;
GO

-- Tabla 24: AuditLogs (15 filas)
PRINT N'Cargando dbo.AuditLogs (15 registros)...';
SET IDENTITY_INSERT dbo.AuditLogs ON;

INSERT INTO dbo.AuditLogs (
    AuditLogId, EventDateTime, SqlLoginName, EmployeeId, TargetTable,
    OperationType, AffectedRecordId, OldValues, NewValues, HostName
)
VALUES
    (1, '2026-01-02 08:30:00', 'sa', 1, 'MachineryModels', 'INSERT', '1', NULL, '{"ModelCode":"CAT-320D3","DailyRate":7800.00}', 'SRV-DB-PROD'),
    (2, '2026-01-02 08:35:00', 'sa', 1, 'Customers', 'INSERT', '1', NULL, '{"CustomerCode":"CTE-001","CreditLimit":800000.00}', 'SRV-DB-PROD'),
    (3, '2026-01-15 09:00:00', 'usr_operator_desk', 5, 'RentalContractHeaders', 'INSERT', '1', NULL, '{"Folio":"CTR-2026-0001","Status":"Completed"}', 'WS-VALLEJO-01'),
    (4, '2026-01-26 17:00:00', 'usr_operator_desk', 7, 'ReturnInspectionHeaders', 'INSERT', '1', NULL, '{"InspectionFolio":"INS-2026-0001","Status":"ApprovedClean"}', 'WS-VALLEJO-03'),
    (5, '2026-02-01 10:00:00', 'usr_operator_desk', 5, 'RentalContractHeaders', 'INSERT', '2', NULL, '{"Folio":"CTR-2026-0002","Status":"Completed"}', 'WS-VALLEJO-01'),
    (6, '2026-02-17 16:30:00', 'usr_operator_desk', 7, 'ReturnInspectionHeaders', 'INSERT', '2', NULL, '{"InspectionFolio":"INS-2026-0002","Status":"ApprovedWithCharges"}', 'WS-VALLEJO-03'),
    (7, '2026-03-01 08:00:00', 'usr_operator_desk', 9, 'MaintenanceOrderHeaders', 'INSERT', '1', NULL, '{"OrderFolio":"OM-2026-0001","Status":"Completed"}', 'WS-TALLER-01'),
    (8, '2026-03-15 11:30:00', 'usr_supervisor_branch', 4, 'MachineryModels', 'ADJUSTMENT', '5', '{"DailyRentalRate":2000.00}', '{"DailyRentalRate":2200.00}', 'WS-VALLEJO-02'),
    (9, '2026-04-10 14:00:00', 'usr_admin_machinery', 1, 'Customers', 'UPDATE', '2', '{"CreditLimit":700000.00}', '{"CreditLimit":750000.00}', 'WS-DIR-01'),
    (10, '2026-05-18 16:00:00', 'usr_operator_desk', 7, 'ReturnInspectionHeaders', 'INSERT', '7', NULL, '{"InspectionFolio":"INS-2026-0007","Status":"RequiresMaintenance"}', 'WS-VALLEJO-03'),
    (11, '2026-06-01 09:30:00', 'usr_supervisor_branch', 2, 'MachineryUnits', 'ADJUSTMENT', '20', '{"CurrentBranchId":1}', '{"CurrentBranchId":2}', 'WS-MTY-01'),
    (12, '2026-07-15 10:15:00', 'usr_admin_machinery', 1, 'SystemConfigurations', 'UPDATE', '3', '{"ConfigValue":"24.80"}', '{"ConfigValue":"26.50"}', 'WS-DIR-01'),
    (13, '2026-08-20 09:00:00', 'usr_supervisor_branch', 11, 'PurchaseOrderHeaders', 'INSERT', '4', NULL, '{"PurchaseFolio":"OC-2026-0004","Status":"Received"}', 'WS-COMPRAS-01'),
    (14, '2026-10-01 11:30:00', 'usr_supervisor_branch', 2, 'RentalContractHeaders', 'CANCELLATION', '20', '{"Status":"Draft"}', '{"Status":"Cancelled","Reason":"Suspensión temporal"}', 'WS-MTY-01'),
    (15, '2026-10-15 16:00:00', 'usr_admin_machinery', 1, 'MachineryUnits', 'DELETE', '35', '{"IsActive":1}', '{"IsActive":0,"Status":"DECOMMISSIONED"}', 'WS-DIR-01');

SET IDENTITY_INSERT dbo.AuditLogs OFF;
GO

PRINT N'============================================================================';
PRINT N'Carga de datos completada exitosamente. Verificando conteo de filas...';
PRINT N'============================================================================';
GO

-- ============================================================================
-- VERIFICACIÓN RESUMEN DE CONTEO DE FILAS EN LAS 26 TABLAS
-- ============================================================================
SELECT 'dbo.MachineryCategories' AS TableName, COUNT(*) AS TotalRows, 10 AS ExpectedRows FROM dbo.MachineryCategories
UNION ALL SELECT 'dbo.Brands', COUNT(*), 10 FROM dbo.Brands
UNION ALL SELECT 'dbo.UnitStatuses', COUNT(*), 10 FROM dbo.UnitStatuses
UNION ALL SELECT 'dbo.PaymentMethods', COUNT(*), 10 FROM dbo.PaymentMethods
UNION ALL SELECT 'dbo.MaintenanceTypes', COUNT(*), 10 FROM dbo.MaintenanceTypes
UNION ALL SELECT 'dbo.DamageSeverityLevels', COUNT(*), 10 FROM dbo.DamageSeverityLevels
UNION ALL SELECT 'dbo.Branches', COUNT(*), 5 FROM dbo.Branches
UNION ALL SELECT 'dbo.Employees', COUNT(*), 12 FROM dbo.Employees
UNION ALL SELECT 'dbo.Customers', COUNT(*), 25 FROM dbo.Customers
UNION ALL SELECT 'dbo.Suppliers', COUNT(*), 12 FROM dbo.Suppliers
UNION ALL SELECT 'dbo.MachineryModels', COUNT(*), 20 FROM dbo.MachineryModels
UNION ALL SELECT 'dbo.MachineryUnits', COUNT(*), 35 FROM dbo.MachineryUnits
UNION ALL SELECT 'dbo.KitMachineryItems', COUNT(*), 10 FROM dbo.KitMachineryItems
UNION ALL SELECT 'dbo.ModelCompatibleAttachments', COUNT(*), 15 FROM dbo.ModelCompatibleAttachments
UNION ALL SELECT 'dbo.UserRoles', COUNT(*), 12 FROM dbo.UserRoles
UNION ALL SELECT 'dbo.SystemConfigurations', COUNT(*), 10 FROM dbo.SystemConfigurations
UNION ALL SELECT 'dbo.RentalContractHeaders', COUNT(*), 20 FROM dbo.RentalContractHeaders
UNION ALL SELECT 'dbo.RentalContractDetails', COUNT(*), 35 FROM dbo.RentalContractDetails
UNION ALL SELECT 'dbo.ReturnInspectionHeaders', COUNT(*), 8 FROM dbo.ReturnInspectionHeaders
UNION ALL SELECT 'dbo.ReturnInspectionDetails', COUNT(*), 15 FROM dbo.ReturnInspectionDetails
UNION ALL SELECT 'dbo.MaintenanceOrderHeaders', COUNT(*), 8 FROM dbo.MaintenanceOrderHeaders
UNION ALL SELECT 'dbo.MaintenanceOrderDetails', COUNT(*), 35 FROM dbo.MaintenanceOrderDetails
UNION ALL SELECT 'dbo.PurchaseOrderHeaders', COUNT(*), 6 FROM dbo.PurchaseOrderHeaders
UNION ALL SELECT 'dbo.PurchaseOrderDetails', COUNT(*), 30 FROM dbo.PurchaseOrderDetails
UNION ALL SELECT 'dbo.UnitStatusHistory', COUNT(*), 20 FROM dbo.UnitStatusHistory
UNION ALL SELECT 'dbo.AuditLogs', COUNT(*), 15 FROM dbo.AuditLogs;
GO
