# CATÁLOGO Y BATERÍA DE CASOS DE PRUEBA AUTOMATIZADOS (QA & TESTING)
## Sistema de Gestión y Renta de Maquinaria Pesada y Ligera (`MachineryRentalDB`)

---

### Control de Versiones del Documento
- **Proyecto**: Sistema de Renta de Maquinaria Pesada y Ligera
- **Base de Datos**: `MachineryRentalDB` (Microsoft SQL Server 2022)
- **Documento**: Catálogo Integral de 24 Casos de Prueba, Matriz de Trazabilidad con Reglas de Negocio y Evidencias de Ejecución
- **Ruta de Archivo**: `01_Documentacion/CasosPrueba.md`
- **Script SQL Vinculado**: `02_SQL/12_Pruebas.sql`
- **Fecha de Emisión**: Octubre 2026
- **Responsables Académicos**: Subagente 1A (DBA & Schema Architect) — Integrante 1 / Integrante 3 (Transactional SQL & QA Lead)

---

## 1. INTRODUCCIÓN Y ESTRATEGIA DE ASEGURAMIENTO DE CALIDAD (QA)

El presente documento detalla la especificación formal, el diseño de casos de prueba y los resultados de la ejecución automatizada de la suite de pruebas del sistema `MachineryRentalDB`, contenida en el script `02_SQL/12_Pruebas.sql`.

La suite de validación fue construida bajo un enfoque riguroso de pruebas unitarias, de integración, de dominio relacional, de atomicidad transaccional (ACID), de ciberseguridad granular y de comportamiento basado en conjuntos (*Set-Based Operations*) para triggers multi-fila.

### 1.1 Objetivos de la Suite de Pruebas
1. **Verificación de Reglas de Negocio**: Validar el 100% de cumplimiento de las 18 reglas de negocio cardinales (`RN-01` a `RN-18`) estipuladas en la Sección 4.3 del Plan Maestro del Proyecto.
2. **Validación de Métricas Industriales**: Asegurar que toda magnitud física de la maquinaria opere estrictamente en el Sistema Métrico Decimal (`kg`, `m`, `L`, `km`, `h`), bloqueando valores anómalos o negativos.
3. **Comprobación de Integridad Transaccional**: Demostrar que ante fallos de validación o violaciones de crédito, el motor ejecuta un `ROLLBACK` total sin generar registros fantasma en tablas maestras o de procesos.
4. **Validación de Segregación de Privilegios**: Comprobar que las políticas RBAC y la inmutabilidad de la bitácora operen sin fisuras mediante suplantación controlada de contexto (`EXECUTE AS USER` / `REVERT`).
5. **Garantía Multi-Fila en Disparadores**: Demostrar que los disparadores `AFTER UPDATE` y `AFTER INSERT` procesan lotes masivos de registros procesados en una sola sentencia SQL, evitando la vulnerabilidad típica de asumir una sola fila en las tablas pseudo-temporales `inserted` y `deleted`.

### 1.2 Aislamiento y No Interferencia (*Test Isolation & Teardown*)
La ejecución del script `02_SQL/12_Pruebas.sql` es completamente idempotente y no contamina la base de datos de demostración (`04_DatosDemo.sql`):
- Los resultados de cada caso se acumulan en la tabla temporal `#TestResults`.
- Se realiza una limpieza preventiva al inicio y al final de la corrida para eliminar folios temporales de prueba (`CTR-CP%`, `INS-CP%`, etc.).
- Las unidades físicas involucradas en contratos de prueba (unidades 11, 12, 13 y 14) son restauradas a su estado base operativo (`UnitStatusId = 1` — `AVAILABLE`) y activas (`IsActive = 1`).
- Los ajustes masivos temporales de tarifas se revierten automáticamente mediante sentencias de restauración inversa dentro del mismo bloque.

---

## 2. MATRIZ DE TRAZABILIDAD: REGLAS DE NEGOCIO (`RN-01` A `RN-18`) VS CASOS DE PRUEBA (`CP-01` A `CP-24`)

A continuación se presenta el mapeo bidireccional entre las 18 reglas de negocio corporativas y la batería de pruebas:

| Regla de Negocio | Descripción Sintética de la Regla de Negocio | Casos de Prueba que la Verifican | Mecanismo de Control en SQL Server |
| :---: | :--- | :---: | :--- |
| **`RN-01`** | Especificaciones métricas (`kg`, `m`, `L`) y tarifas estrictamente positivas. | `CP-01`, `CP-11` | `CK_MachineryModels_MetricSpecs_Positive`, `CK_MachineryModels_Rates_Positive`, `usp_MachineryModelUpsert` |
| **`RN-02`** | Prohibido rentar unidades no disponibles, con traslape de fechas o en mantenimiento. | `CP-03`, `CP-07`, `CP-16` | `ufn_GetAvailableMachineryByDateRange`, `usp_RentalContractCreate`, `trg_RentalContractDetails_ValidateUnitEligibility` |
| **`RN-03`** | Unicidad estricta de RFC (`TaxId`), email, número de serie, códigos y folios. | `CP-02`, `CP-10` | Restricciones `UQ_*` (`UQ_Customers_TaxId`, `UQ_Customers_CustomerCode`), `usp_CustomerUpsert` |
| **`RN-04`** | Prohibición de eliminación física (`DELETE`) sobre bitácoras y movimientos históricos. | `CP-20`, `CP-22` | Restricciones `FK_` con `ON DELETE NO ACTION`, permisos `DENY DELETE` en `07_Seguridad.sql` |
| **`RN-05`** | Transiciones válidas de estado de unidad y registro cronológico en `UnitStatusHistory`. | `CP-03`, `CP-05`, `CP-06`, `CP-24` | `trg_MachineryUnits_RecordStatusHistory`, `usp_RentalContractCreate`, `usp_ReturnInspectionProcess` |
| **`RN-06`** | Coherencia lógica de fechas (`ScheduledEndDate >= ScheduledStartDate`). | `CP-03`, `CP-12` | Restricción `CK_RentalContractHeaders_Dates_Logical`, validación `THROW 50011` en `usp_RentalContractCreate` |
| **`RN-07`** | Progresión monotónica no retrógrada de horómetro (`h`) y odómetro (`km`). | `CP-05`, `CP-06`, `CP-15` | Restricción `CK_RentalContractDetails_DaysAndRates_Positive`, validación `THROW 50021` en `usp_ReturnInspectionProcess` |
| **`RN-08`** | Validación obligatoria de crédito disponible antes de autorizar apertura de contrato. | `CP-03`, `CP-17` | Función escalar `ufn_CalculateCustomerAvailableCredit`, validación `THROW 50013` en `usp_RentalContractCreate` |
| **`RN-09`** | Restricción de ajustes tarifarios y bajas técnicas a roles de supervisión y dirección. | `CP-19`, `CP-20` | Procedimiento `usp_MachineryRateOrDecommissionAdjust`, permisos `GRANT`/`DENY EXECUTE` |
| **`RN-10`** | Bloqueo estricto de cancelación sobre contratos en estado `Completed` o con inspección. | `CP-09`, `CP-18` | Procedimiento `usp_RentalContractCancel` (`THROW 50030`, `THROW 50031`) |
| **`RN-11`** | Auditoría automática basada en conjuntos para cambios de tarifas y límites de crédito. | `CP-23` | Disparadores `trg_MachineryModels_AuditRateChanges`, `trg_Customers_AuditCreditAndStatusChanges` |
| **`RN-12`** | Tope máximo de $\pm 25\%$ en ajuste tarifario y máximo $30\%$ en descuento comercial. | `CP-14` | Restricción `CK_Customers_CreditAndDiscount_Range`, `usp_MachineryRateOrDecommissionAdjust` |
| **`RN-13`** | Bloqueo de operaciones sobre entidades o unidades inactivas (`IsActive = 0`). | `CP-07`, `CP-16` | Validaciones condicionales `WHERE IsActive = 1` en SPs y disparadores |
| **`RN-14`** | Cálculo estandarizado de IVA ($16\%$), horas base ($8\text{ h/día}$) y recargos de diésel. | `CP-03`, `CP-06`, `CP-08` | Tabla `SystemConfigurations`, funciones escalares de recargo y procedimientos de facturación |
| **`RN-15`** | Atomicidad transaccional estricta en procesos maestro-detalle (`TRY/CATCH`, `COMMIT`, `ROLLBACK`). | `CP-03`, `CP-04`, `CP-06`, `CP-16`, `CP-17` | Bloques `BEGIN TRANSACTION` con `XACT_ABORT ON` y captura de excepciones en procedimientos |
| **`RN-16`** | Canalización automática a taller correctivo (`MAINT_CORR`) al detectar daños mayores en devolución. | `CP-06` | Procedimiento `usp_ReturnInspectionProcess` generando registro en `MaintenanceOrderHeaders` |
| **`RN-17`** | Prohibición de auto-referencia en paquetes de maquinaria (`Kits`) y aditamentos. | `CP-13` | Restricciones `CK_KitMachineryItems_NoSelfReference`, `CK_ModelCompatibleAttachments_NoSelfReference` |
| **`RN-18`** | Segregación de funciones en motor SQL (`GRANT`/`DENY`) e interfaz (`PermissionGuardService`). | `CP-20`, `CP-21`, `CP-22` | Arquitectura RBAC en `07_Seguridad.sql` y servicio de autorización en cliente C# WinForms |

---

## 3. TABLA RESUMEN EJECUTIVA DE LOS 24 CASOS DE PRUEBA

| Caso ID | Categoría | Descripción Sintética de la Prueba | Regla | Resultado Esperado | Resultado Obtenido en BD | Estatus |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: |
| **`CP-01`** | Operación Correcta | Alta de modelo métrico con peso, dimensiones y tanque en unidades SI (`kg`, `m`, `L`). | RN-01 | Creación con ID generado positivo. | Modelo creado exitosamente con ID asignado. | **`PASSED`** |
| **`CP-02`** | Operación Correcta | Registro de nuevo cliente corporativo con límite de crédito y seguro verificado. | RN-03 | Inserción exitosa y generación de `CustomerId`. | Cliente creado exitosamente con ID asignado. | **`PASSED`** |
| **`CP-03`** | Operación Correcta | Apertura transaccional de contrato maestro-detalle y transición de máquina a `RENTED`. | RN-02, RN-05, RN-15 | Contrato creado y unidad 14 bloqueada en `RENTED`. | Contrato `CTR-CP-0003` creado y unidad en `RENTED`. | **`PASSED`** |
| **`CP-04`** | Operación Correcta | Adición de segunda máquina al contrato activo y recálculo de importes. | RN-15 | Detalle insertado, totales actualizados y unidad 13 en `RENTED`. | 2 unidades vinculadas al contrato y unidad 13 en `RENTED`. | **`PASSED`** |
| **`CP-05`** | Operación Correcta | Devolución en buen estado (Severidad 1 - Sin Daño) y liberación de unidad a patio (`AVAILABLE`). | RN-05, RN-07 | Inspección creada y unidad 13 liberada a `AVAILABLE`. | Inspección creada y unidad 13 restaurada a `AVAILABLE`. | **`PASSED`** |
| **`CP-06`** | Operación Correcta | Devolución con daño grave, apertura automática de orden de taller y cierre de contrato. | RN-05, RN-16 | Unidad en `MAINT_CORR`, orden de taller creada y contrato `Completed`. | Unidad en `MAINT_CORR`, orden abierta y contrato cerrado. | **`PASSED`** |
| **`CP-07`** | Operación Correcta | Consulta de disponibilidad por rango de fechas mediante Inline TVF sin traslape. | RN-02, RN-13 | Retorno de catálogo de unidades disponibles $> 0$. | Retornó unidades activas y disponibles sin colisiones. | **`PASSED`** |
| **`CP-08`** | Operación Correcta | Ejecución de reportes ejecutivos de facturación y alertas de horómetro de taller. | RN-14 | Retorno de conjuntos de datos con código de salida 0. | Ambos procedimientos ejecutaron con 0 errores y datos limpios. | **`PASSED`** |
| **`CP-09`** | Operación Correcta | Cancelación autorizada de contrato activo sin devoluciones y liberación de maquinaria. | RN-10 | Contrato en `Cancelled` y unidad 12 liberada a `AVAILABLE`. | Contrato `Cancelled` y unidad 12 liberada a `AVAILABLE`. | **`PASSED`** |
| **`CP-10`** | Dominio y Unicidad | Intento de inserción de cliente con RFC (`TaxId`) duplicado. | RN-03 | Captura de error de unicidad o excepción `50003`. | Excepción capturada con éxito; inserción rechazada. | **`PASSED`** |
| **`CP-11`** | Dominio y Unicidad | Intento de alta de modelo con especificación métrica de peso negativo (`OperatingWeightKg < 0`). | RN-01 | Rechazo por restricción `CK` o error `50001`. | Excepción capturada con éxito; valor negativo bloqueado. | **`PASSED`** |
| **`CP-12`** | Dominio y Unicidad | Intento de apertura de contrato con `ScheduledEndDate < ScheduledStartDate`. | RN-06 | Rechazo por `CK_Dates_Logical` o error `50011`. | Excepción capturada con éxito; fechas anómalas rechazadas. | **`PASSED`** |
| **`CP-13`** | Dominio y Unicidad | Intento de inserción de aditamento auto-compatible (`BaseModelId = AttachmentModelId`). | RN-17 | Rechazo por restricción `CK_NoSelfReference`. | Restricción `CK` capturada; auto-referencia rechazada. | **`PASSED`** |
| **`CP-14`** | Dominio y Unicidad | Intento de asignación de descuento comercial superior al 30.00% (`DiscountPercentage = 45.00`). | RN-12 | Rechazo por `CK_Customers_CreditAndDiscount_Range`. | Excepción capturada con éxito; descuento abusivo bloqueado. | **`PASSED`** |
| **`CP-15`** | Dominio y Unicidad | Intento de inspección de retorno con horómetro menor al despachado (`ReturnedHourMeter < StartHourMeter`). | RN-07 | Rechazo por validación lógica `THROW 50021`. | Excepción `50021` capturada; horómetro retrógrado bloqueado. | **`PASSED`** |
| **`CP-16`** | Transacción Fallida | Intento de renta sobre unidad actualmente internada en taller preventivo (`MAINT_PREV`). | RN-02, RN-15 | Bloqueo por `50012` y reversión transaccional con `ROLLBACK`. | Error `50012` capturado y `ROLLBACK` verificado (0 huérfanos). | **`PASSED`** |
| **`CP-17`** | Transacción Fallida | Intento de contrato excediendo el límite de crédito disponible del cliente. | RN-08, RN-15 | Bloqueo por `50013` y reversión transaccional con `ROLLBACK`. | Error `50013` capturado y `ROLLBACK` verificado en cabecera. | **`PASSED`** |
| **`CP-18`** | Transacción Fallida | Intento de cancelación improcedente sobre un contrato con estatus `Completed`. | RN-10, RN-15 | Bloqueo por `50030`/`50031` y estado preservado en `Completed`. | Error `50030` capturado; contrato permanece en `Completed`. | **`PASSED`** |
| **`CP-19`** | Transacción Fallida | Intento de baja técnica (`DECOMMISSION`) sobre unidad actualmente en renta (`RENTED`). | RN-09, RN-15 | Bloqueo por `50043` y estado preservado en `RENTED`. | Error `50043` capturado; unidad 19 preservada en `RENTED`. | **`PASSED`** |
| **`CP-20`** | Seguridad (`EXECUTE AS`) | Intento de `DELETE` en catálogo de maquinaria ejecutado por `Role_Operator`. | RN-04, RN-18 | Error de permisos `229` / `DENY` y reversión con `REVERT`. | Permiso denegado verificado con éxito para `usr_operator_desk`. | **`PASSED`** |
| **`CP-21`** | Seguridad (`EXECUTE AS`) | Intento de `INSERT` en clientes ejecutado por auditor externo (`Role_ReadOnly`). | RN-18 | Error de permisos `229` / `DENY` y reversión con `REVERT`. | Permiso denegado verificado con éxito para `usr_auditor_readonly`. | **`PASSED`** |
| **`CP-22`** | Seguridad (`EXECUTE AS`) | Intento de eliminación (`DELETE`) sobre `dbo.AuditLogs` ejecutado por `Role_Admin`. | RN-04, RN-18 | `DENY DELETE` prevalece sobre Admin garantizando bitácora inmutable. | `DENY DELETE` prevaleció exitosamente sobre el Administrador. | **`PASSED`** |
| **`CP-23`** | Triggers Multi-Fila | Actualización masiva de tarifas en 3 modelos en una sola sentencia SQL basada en conjuntos. | RN-11 | Disparo multi-fila generando exactamente 3 registros en `AuditLogs`. | Generación comprobada de exactamente 3 filas de bitácora ($\Delta = 3$). | **`PASSED`** |
| **`CP-24`** | Triggers Multi-Fila | Cambio simultáneo de estatus en 4 unidades en una sola sentencia SQL basada en conjuntos. | RN-05 | Disparo multi-fila generando exactamente 4 registros en `UnitStatusHistory`. | Generación comprobada de exactamente 4 filas de historial ($\Delta = 4$). | **`PASSED`** |

---

## 4. ESPECIFICACIÓN DETALLADA POR CASO DE PRUEBA

---

### BLOQUE 1: OPERACIONES CORRECTAS (CP-01 A CP-09)

#### CASO DE PRUEBA: CP-01
- **Nombre**: Alta exitosa de modelo de maquinaria con especificaciones métricas en unidades SI (`kg`, `m`, `L`).
- **Categoría**: Operación Correcta / Catálogo Maestro.
- **Regla de Negocio**: `RN-01`.
- **Objetos SQL**: `dbo.usp_MachineryModelUpsert`, `dbo.MachineryModels`, `CK_MachineryModels_MetricSpecs_Positive`.
- **Datos de Entrada Métricos**:
  - `ModelCode`: `'MOD-CP01-EXC'`
  - `ModelName`: `'Excavadora Oruga Hidráulica Test CP01'`
  - `OperatingWeightKg`: `22500.00 kg` (22.5 toneladas métricas)
  - `LengthMeters`: `9.50 m`, `WidthMeters`: `3.10 m`, `HeightMeters`: `3.15 m`
  - `FuelTankCapacityLiters`: `400.00 L`
  - `MaxLoadCapacityKg`: `12000.00 kg`, `MaxDiggingDepthMeters`: `6.70 m`
  - `DailyRentalRate`: `$6,800.00 MXN`, `HourlyRentalRate`: `$850.00 MXN`, `SecurityDepositAmount`: `$45,000.00 MXN`
- **Resultado Esperado**: Creación del registro en `MachineryModels` con clave primaria positiva autogenerada.
- **Resultado Obtenido**: Modelo creado exitosamente con ID asignado; validaciones métricas superadas.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-02
- **Nombre**: Registro exitoso de nuevo cliente corporativo con límite de crédito y póliza verificada.
- **Categoría**: Operación Correcta / Entidad Maestra.
- **Regla de Negocio**: `RN-03`.
- **Objetos SQL**: `dbo.usp_CustomerUpsert`, `dbo.Customers`, `UQ_Customers_TaxId`.
- **Datos de Entrada**:
  - `CustomerCode`: `'CLI-CP02-TEST'`
  - `CustomerType`: `'Company'`
  - `LegalName`: `'Constructora y Pavimentos Diamante S.A. de C.V.'`
  - `TaxId`: `'CPD260101AA9'`
  - `CreditLimit`: `$180,000.00 MXN`
  - `DiscountPercentage`: `12.50%`
  - `HasInsurancePolicyVerified`: `1` (Verificada)
- **Resultado Esperado**: Inserción limpia en `dbo.Customers` y asignación de identificador único.
- **Resultado Obtenido**: Cliente creado exitosamente sin colisiones de RFC ni datos obligatorios.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-03
- **Nombre**: Apertura transaccional de contrato de renta maestro-detalle y reserva física de unidad.
- **Categoría**: Operación Correcta / Proceso Transaccional.
- **Reglas de Negocio**: `RN-02`, `RN-05`, `RN-15`.
- **Objetos SQL**: `dbo.usp_RentalContractCreate`, `dbo.RentalContractHeaders`, `dbo.RentalContractDetails`, `dbo.MachineryUnits`, `dbo.UnitStatuses`.
- **Datos de Entrada**:
  - `ContractFolio`: `'CTR-CP-0003'`
  - `CustomerId`: `1`, `BranchId`: `1`, `EmployeeId`: `5`, `PaymentMethodId`: `2`
  - `ScheduledStartDate`: `'2026-11-01'`, `ScheduledEndDate`: `'2026-11-10'` (10 días naturales)
  - `DeliveryDistanceKm`: `15.00 km`
  - `UnitId`: `14` (Previamente en estatus 1 — `AVAILABLE`)
- **Resultado Esperado**: Creación atómica de encabezado y primer detalle, cálculo de importes con IVA ($16\%$) y actualización del estatus de la unidad a 3 (`RENTED`).
- **Resultado Obtenido**: Contrato ID generado, primer renglón asociado y unidad 14 bloqueada en `RENTED`.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-04
- **Nombre**: Incorporación de segunda máquina suplementaria a contrato activo existente.
- **Categoría**: Operación Correcta / Detalle de Proceso Transaccional.
- **Regla de Negocio**: `RN-15`.
- **Objetos SQL**: `dbo.usp_RentalContractAddUnitDetail`, `dbo.RentalContractDetails`, `dbo.RentalContractHeaders`.
- **Datos de Entrada**:
  - `ContractId`: Identificador del contrato `'CTR-CP-0003'`
  - `UnitId`: `13` (Previamente en estatus 1 — `AVAILABLE`)
- **Resultado Esperado**: Inserción de segundo renglón en `RentalContractDetails`, incremento de los acumuladores en cabecera y transición de la unidad 13 a `RENTED`.
- **Resultado Obtenido**: 2 máquinas asociadas al contrato y unidad 13 transitada exitosamente a `RENTED`.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-05
- **Nombre**: Inspección de devolución limpia sin daños y retorno inmediato a disponibilidad de patio.
- **Categoría**: Operación Correcta / Proceso Transaccional.
- **Reglas de Negocio**: `RN-05`, `RN-07`.
- **Objetos SQL**: `dbo.usp_ReturnInspectionProcess`, `dbo.ReturnInspectionHeaders`, `dbo.ReturnInspectionDetails`, `dbo.MachineryUnits`.
- **Datos de Entrada**:
  - `InspectionFolio`: `'INS-CP-0005'`
  - `ContractId`: Contrato `'CTR-CP-0003'`
  - `UnitId`: `13`
  - `SeverityLevelId`: `1` (Sin Daño)
  - `ReturnedHourMeter`: `145.00 h` (Horómetro de salida: `120.00 h`)
  - `ReturnedFuelLiters`: `75.00 L` (Tanque lleno, 0 déficit)
  - `SendToMaintenance`: `0`
- **Resultado Esperado**: Registro de inspección, cierre de la partida en el contrato (`IsReturned = 1`) y liberación de la unidad a estatus 1 (`AVAILABLE`).
- **Resultado Obtenido**: Inspección completada y unidad 13 restaurada a estatus `AVAILABLE` en inventario físico.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-06
- **Nombre**: Inspección de retorno con avería mayor, generación automática de orden de taller y liquidación de contrato.
- **Categoría**: Operación Correcta / Proceso Transaccional.
- **Reglas de Negocio**: `RN-05`, `RN-16`.
- **Objetos SQL**: `dbo.usp_ReturnInspectionProcess`, `dbo.MaintenanceOrderHeaders`, `dbo.RentalContractHeaders`.
- **Datos de Entrada**:
  - `InspectionFolio`: `'INS-CP-0006'`
  - `ContractId`: Contrato `'CTR-CP-0003'`
  - `UnitId`: `14` (Última máquina pendiente de devolución)
  - `SeverityLevelId`: `3` (Daño Mayor)
  - `ReturnedHourMeter`: `350.00 h`
  - `EstimatedRepairCost`: `$15,000.00 MXN`
  - `SendToMaintenance`: `1`
- **Resultado Esperado**: Registro de inspección, canalización forzosa de la máquina a estatus 6 (`MAINT_CORR`), creación automática de orden en `MaintenanceOrderHeaders` y transición del contrato a `Completed`.
- **Resultado Obtenido**: Máquina 14 pasa a `MAINT_CORR`, orden correctiva vinculada creada y contrato cerrado como `Completed`.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-07
- **Nombre**: Consulta de disponibilidad de flota por rango temporal mediante Inline Table-Valued Function.
- **Categoría**: Operación Correcta / Función de Consulta.
- **Reglas de Negocio**: `RN-02`, `RN-13`.
- **Objetos SQL**: `dbo.ufn_GetAvailableMachineryByDateRange`, `dbo.RentalContractHeaders`, `dbo.MaintenanceOrderHeaders`.
- **Datos de Entrada**:
  - Rango de Fechas: `'2026-12-01'` a `'2026-12-15'`
  - Filtros: `BranchId = NULL`, `CategoryId = NULL` (Búsqueda global)
- **Resultado Esperado**: Retorno tabular de unidades activas sin solapamiento con contratos vigentes ni órdenes de taller abiertas.
- **Resultado Obtenido**: Conjunto de registros retornado con conteo superior a cero ($>0$) sin incidencias.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-08
- **Nombre**: Generación de reportes analíticos de facturación por sucursal y semáforo de mantenimiento.
- **Categoría**: Operación Correcta / Procedimientos de Reportes.
- **Regla de Negocio**: `RN-14`.
- **Objetos SQL**: `dbo.usp_ReportRevenueByPeriodAndBranch`, `dbo.usp_ReportMaintenanceAlertsAndBacklog`.
- **Datos de Entrada**:
  - Periodo Contable: `'2026-01-01'` al `'2026-12-31'`
- **Resultado Esperado**: Ejecución sin errores y entrega de conjuntos tabulares con ingresos desglosados y horómetros vencidos.
- **Resultado Obtenido**: Ambos procedimientos de reporte ejecutaron satisfactoriamente con 0 errores de sintaxis o agregación.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-09
- **Nombre**: Cancelación formal y autorizada de contrato activo sin despachos y liberación de activos.
- **Categoría**: Operación Correcta / Transacción Administrativa.
- **Regla de Negocio**: `RN-10`.
- **Objetos SQL**: `dbo.usp_RentalContractCancel`, `dbo.RentalContractHeaders`, `dbo.MachineryUnits`, `dbo.AuditLogs`.
- **Datos de Entrada**:
  - Folio de Contrato: `'CTR-CP-0009'` (Asociado a Unidad 12)
  - `EmployeeId`: `4` (Supervisor autorizado)
  - `CancellationReason`: `'Suspensión acordada de la obra por vicios ocultos en terreno'`
- **Resultado Esperado**: Estatus del contrato modificado a `'Cancelled'`, unidad 12 liberada a estatus 1 (`AVAILABLE`) y evento registrado en `dbo.AuditLogs`.
- **Resultado Obtenido**: Cancelación confirmada, registro de auditoría creado y unidad 12 liberada en patio.
- **Estatus**: **`PASSED`**.

---

### BLOQUE 2: VALIDACIONES DE DOMINIO Y UNICIDAD (CP-10 A CP-15)

#### CASO DE PRUEBA: CP-10
- **Nombre**: Bloqueo de alta de cliente con RFC (`TaxId`) duplicado.
- **Categoría**: Validación de Dominio y Unicidad.
- **Regla de Negocio**: `RN-03`.
- **Objetos SQL**: `dbo.usp_CustomerUpsert`, `UQ_Customers_TaxId`.
- **Datos de Entrada**:
  - `TaxId`: `'CIC210315AB1'` (RFC ya registrado para el Cliente 1).
- **Resultado Esperado**: Interrupción de la transacción por violación de unicidad o excepción controlada `50003`.
- **Resultado Obtenido**: Excepción capturada en bloque `TRY/CATCH`; no se permitió el registro duplicado.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-11
- **Nombre**: Bloqueo de modelo de maquinaria con especificación métrica de peso negativo en kilogramos.
- **Categoría**: Validación de Dominio y Unicidad.
- **Regla de Negocio**: `RN-01`.
- **Objetos SQL**: `dbo.usp_MachineryModelUpsert`, `CK_MachineryModels_MetricSpecs_Positive`.
- **Datos de Entrada**:
  - `OperatingWeightKg`: `-1500.00 kg` (Valor físicamente imposible).
- **Resultado Esperado**: Disparo de la excepción `50001` o aborto por restricción de verificación de tabla.
- **Resultado Obtenido**: Error capturado con éxito; el motor impidió la inserción de métricas inconsistentes.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-12
- **Nombre**: Bloqueo de contrato con fecha estimada de terminación anterior a la fecha de inicio.
- **Categoría**: Validación de Dominio y Unicidad.
- **Regla de Negocio**: `RN-06`.
- **Objetos SQL**: `dbo.usp_RentalContractCreate`, `CK_RentalContractHeaders_Dates_Logical`.
- **Datos de Entrada**:
  - `ScheduledStartDate`: `'2026-11-20'`
  - `ScheduledEndDate`: `'2026-11-10'` (Incoherencia temporal de -10 días).
- **Resultado Esperado**: Rechazo mediante excepción `50011` y reversión de la solicitud.
- **Resultado Obtenido**: Excepción `50011` capturada en bloque `TRY/CATCH`; contrato no creado.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-13
- **Nombre**: Bloqueo de auto-referencia en aditamentos compatibles (`BaseModelId = AttachmentModelId`).
- **Categoría**: Validación de Dominio y Unicidad.
- **Regla de Negocio**: `RN-17`.
- **Objetos SQL**: `dbo.ModelCompatibleAttachments`, `CK_ModelCompatibleAttachments_NoSelfReference`.
- **Datos de Entrada**:
  - `BaseModelId`: `1`, `AttachmentModelId`: `1`.
- **Resultado Esperado**: Violación de la restricción `CK_ModelCompatibleAttachments_NoSelfReference`.
- **Resultado Obtenido**: El motor abortó la sentencia `INSERT` con violación explícita del constraint `CK`.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-14
- **Nombre**: Bloqueo de asignación de descuento comercial fuera de rango permisible ($> 30.00\%$).
- **Categoría**: Validación de Dominio y Unicidad.
- **Regla de Negocio**: `RN-12`.
- **Objetos SQL**: `dbo.usp_CustomerUpsert`, `CK_Customers_CreditAndDiscount_Range`.
- **Datos de Entrada**:
  - `DiscountPercentage`: `45.00%` (Excede el límite corporativo del 30%).
- **Resultado Esperado**: Violación de restricción `CK_Customers_CreditAndDiscount_Range` o excepción `50003`.
- **Resultado Obtenido**: Excepción capturada exitosamente; descuento no asignado.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-15
- **Nombre**: Bloqueo de devolución con horómetro de retorno menor al horómetro inicial despachado.
- **Categoría**: Validación de Dominio y Unicidad.
- **Regla de Negocio**: `RN-07`.
- **Objetos SQL**: `dbo.usp_ReturnInspectionProcess`.
- **Datos de Entrada**:
  - `StartHourMeter`: `850.00 h`
  - `ReturnedHourMeter`: `200.00 h` (Lectura de horómetro retrógrada).
- **Resultado Esperado**: Disparo de la excepción `50021` en `usp_ReturnInspectionProcess`.
- **Resultado Obtenido**: Excepción `50021` capturada; inspección no autorizada.
- **Estatus**: **`PASSED`**.

---

### BLOQUE 3: TRANSACCIONES FALLIDAS CON ROLLBACK DEMOSTRADO (CP-16 A CP-19)

#### CASO DE PRUEBA: CP-16
- **Nombre**: Intento de apertura de contrato sobre máquina internada en mantenimiento de taller abierto.
- **Categoría**: Transacción Fallida con `ROLLBACK` Demostrado.
- **Reglas de Negocio**: `RN-02`, `RN-15`.
- **Objetos SQL**: `dbo.usp_RentalContractCreate`, `dbo.RentalContractHeaders`.
- **Datos de Entrada**:
  - `UnitId`: `29` (Unidad en estatus 5 — `MAINT_PREV` con orden de trabajo activa en taller).
- **Resultado Esperado**: Disparo de la excepción `50012`, ejecución forzosa de `ROLLBACK TRANSACTION` y ausencia total de registros huérfanos en `RentalContractHeaders`.
- **Resultado Obtenido**: Error `50012` capturado; se validó la ausencia del folio `CTR-CP16-FAIL` en la base de datos (`SELECT COUNT(*) = 0`).
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-17
- **Nombre**: Intento de contrato excediendo el límite de crédito disponible del cliente.
- **Categoría**: Transacción Fallida con `ROLLBACK` Demostrado.
- **Reglas de Negocio**: `RN-08`, `RN-15`.
- **Objetos SQL**: `dbo.usp_RentalContractCreate`, `dbo.ufn_CalculateCustomerAvailableCredit`.
- **Datos de Entrada**:
  - `CustomerId`: `15` (Cliente con saldo vencido de $\$75,794.40$ y límite de $\$50,000.00$; crédito disponible negativo).
- **Resultado Esperado**: Detección de sobregiro comercial, disparo de la excepción `50013` y ejecución de `ROLLBACK TRANSACTION`.
- **Resultado Obtenido**: Error `50013` capturado y reversión transaccional confirmada sin creación de encabezado ni reserva de unidad.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-18
- **Nombre**: Intento improcedente de cancelación sobre contrato ya liquidado y cerrado (`Completed`).
- **Categoría**: Transacción Fallida con `ROLLBACK` Demostrado.
- **Reglas de Negocio**: `RN-10`, `RN-15`.
- **Objetos SQL**: `dbo.usp_RentalContractCancel`, `dbo.RentalContractHeaders`.
- **Datos de Entrada**:
  - `ContractId`: `1` (Contrato histórico cerrado con estatus `Completed`).
- **Resultado Esperado**: Bloqueo de cancelación mediante excepción `50030`, aborto de la operación y conservación íntegra del estatus `Completed`.
- **Resultado Obtenido**: Excepción `50030` capturada; el contrato conservó su estatus original de forma inmutable.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-19
- **Nombre**: Intento de baja técnica definitiva (`DECOMMISSION`) sobre máquina actualmente arrendada (`RENTED`).
- **Categoría**: Transacción Fallida con `ROLLBACK` Demostrado.
- **Reglas de Negocio**: `RN-09`, `RN-15`.
- **Objetos SQL**: `dbo.usp_MachineryRateOrDecommissionAdjust`, `dbo.MachineryUnits`.
- **Datos de Entrada**:
  - `ActionType`: `'DECOMMISSION'`
  - `UnitId`: `19` (Actualmente en faena bajo contrato activo en estatus `RENTED`).
- **Resultado Esperado**: Disparo de la excepción `50043`, `ROLLBACK` de la transacción y preservación de la unidad en estatus `RENTED`.
- **Resultado Obtenido**: Error `50043` capturado y verificado; la máquina 19 se conservó en renta activa sin alteración de inventario.
- **Estatus**: **`PASSED`**.

---

### BLOQUE 4: PRUEBAS DE SEGURIDAD CON `EXECUTE AS USER` Y `REVERT` (CP-20 A CP-22)

#### CASO DE PRUEBA: CP-20
- **Nombre**: Intento de eliminación (`DELETE`) en catálogo de maquinaria ejecutado por `Role_Operator`.
- **Categoría**: Ciberseguridad / Suplantación RBAC.
- **Reglas de Negocio**: `RN-04`, `RN-18`.
- **Objetos SQL**: `dbo.MachineryCategories`, `07_Seguridad.sql`.
- **Contexto de Seguridad**: `EXECUTE AS USER = 'usr_operator_desk'`.
- **Instrucción Evaluada**: `DELETE FROM dbo.MachineryCategories WHERE CategoryId = 999;`
- **Resultado Esperado**: El motor bloquea la instrucción arrojando el error `229` (*DELETE permission denied*), seguido del restablecimiento de contexto mediante `REVERT`.
- **Resultado Obtenido**: Denegación de permisos capturada con éxito; el usuario operador no pudo alterar el catálogo.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-21
- **Nombre**: Intento de inserción de cliente ejecutado por auditor de sólo lectura (`Role_ReadOnly`).
- **Categoría**: Ciberseguridad / Suplantación RBAC.
- **Regla de Negocio**: `RN-18`.
- **Objetos SQL**: `dbo.Customers`, `07_Seguridad.sql`.
- **Contexto de Seguridad**: `EXECUTE AS USER = 'usr_auditor_readonly'`.
- **Instrucción Evaluada**: `INSERT INTO dbo.Customers (...) VALUES (...);`
- **Resultado Esperado**: El motor aborta la sentencia con el error de seguridad `229` (*INSERT permission denied*), seguido de `REVERT`.
- **Resultado Obtenido**: Inserción rechazada de forma inmediata por el motor de base de datos.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-22
- **Nombre**: Verificación de inmutabilidad de bitácora: intento de eliminación en `AuditLogs` por `Role_Admin`.
- **Categoría**: Ciberseguridad / Suplantación RBAC.
- **Reglas de Negocio**: `RN-04`, `RN-18`.
- **Objetos SQL**: `dbo.AuditLogs`, `07_Seguridad.sql`.
- **Contexto de Seguridad**: `EXECUTE AS USER = 'usr_admin_machinery'`.
- **Instrucción Evaluada**: `DELETE FROM dbo.AuditLogs WHERE AuditLogId = 999;`
- **Resultado Esperado**: El permiso explícito `DENY DELETE ON dbo.AuditLogs` prevalece sobre el administrador, bloqueando la eliminación con error `229`.
- **Resultado Obtenido**: Intento de borrado denegado al Administrador; bitácora probada 100% inmutable.
- **Estatus**: **`PASSED`**.

---

### BLOQUE 5: PRUEBAS MULTI-FILA DE DISPARADORES EN CONJUNTOS (CP-23 A CP-24)

#### CASO DE PRUEBA: CP-23
- **Nombre**: Disparo basado en conjuntos de `trg_MachineryModels_AuditRateChanges` ante actualización masiva.
- **Categoría**: Triggers Multi-Fila / Integridad de Auditoría.
- **Regla de Negocio**: `RN-11`.
- **Objetos SQL**: `dbo.trg_MachineryModels_AuditRateChanges`, `dbo.MachineryModels`, `dbo.AuditLogs`.
- **Instrucción Evaluada**:
  ```sql
  UPDATE dbo.MachineryModels
  SET DailyRentalRate = DailyRentalRate + 25.00
  WHERE ModelId IN (1, 2, 3);
  ```
- **Resultado Esperado**: Generación de exactamente 3 filas independientes en `dbo.AuditLogs` capturando el valor previo y nuevo en una sola transacción sin cursores ni bucles.
- **Resultado Obtenido**: Incremento exacto de 3 registros en la bitácora ($\Delta = 3$). Las tarifas base se restauraron al concluir la prueba.
- **Estatus**: **`PASSED`**.

---

#### CASO DE PRUEBA: CP-24
- **Nombre**: Disparo basado en conjuntos de `trg_MachineryUnits_RecordStatusHistory` ante cambio simultáneo de estados.
- **Categoría**: Triggers Multi-Fila / Historial de Estados.
- **Regla de Negocio**: `RN-05`.
- **Objetos SQL**: `dbo.trg_MachineryUnits_RecordStatusHistory`, `dbo.MachineryUnits`, `dbo.UnitStatusHistory`.
- **Instrucción Evaluada**:
  ```sql
  UPDATE dbo.MachineryUnits
  SET UnitStatusId = 7 -- CLEANING
  WHERE UnitId IN (5, 6, 7, 8);
  ```
- **Resultado Esperado**: Inserción de exactamente 4 registros cronológicos en `dbo.UnitStatusHistory` con sus respectivos horómetros de captura en una sola operación relacional.
- **Resultado Obtenido**: Incremento exacto de 4 filas de historial ($\Delta = 4$). Las unidades fueron restauradas a su estado base `AVAILABLE` (1).
- **Estatus**: **`PASSED`**.

---

## 5. GUÍA DE EJECUCIÓN Y CERTIFICACIÓN DEL SUITE DE PRUEBAS

Para reproducir y validar el 100% de los casos de prueba de forma automatizada e independiente, ejecute la siguiente instrucción desde la consola de comandos del sistema operativo utilizando la utilidad oficial de Microsoft `sqlcmd`:

```bash
sqlcmd -S localhost -d MachineryRentalDB -E -i 02_SQL/12_Pruebas.sql
```

### 5.1 Salida Estándar de la Ejecución Exitosa

Al concluir la corrida de los 24 casos, el script presenta el siguiente dictamen en la salida estándar de consola:

```text
============================================================================
INICIANDO SUITE AUTOMATIZADA DE LOS 24 CASOS DE PRUEBA (CP-01 A CP-24)
============================================================================
...
============================================================================
TABLA RESUMEN EJECUTIVA DE EVALUACIÓN DE CASOS DE PRUEBA (CP-01 A CP-24)
============================================================================
TestCaseId  Category                   Description                                                           TestStatus
----------  -------------------------  --------------------------------------------------------------------  ----------
CP-01       Operación Correcta         Alta de modelo de maquinaria con métricas en kg, m, L                 PASSED
CP-02       Operación Correcta         Alta de cliente empresarial con crédito y seguro verificado           PASSED
CP-03       Operación Correcta         Apertura transaccional de contrato y bloqueo de unidad a RENTED       PASSED
CP-04       Operación Correcta         Adición de máquina suplementaria a contrato existente                 PASSED
CP-05       Operación Correcta         Inspección de devolución limpia con liberación a patio                PASSED
CP-06       Operación Correcta         Devolución con daño severo, orden en taller y contrato completado     PASSED
CP-07       Operación Correcta         Consulta inline TVF de disponibilidad sin traslapes de fechas         PASSED
CP-08       Operación Correcta         Ejecución de SPs de reportes ejecutivos e indicadores de horómetro    PASSED
CP-09       Operación Correcta         Cancelación formal de contrato activo y liberación de unidades        PASSED
CP-10       Dominio y Unicidad         Bloqueo de alta de cliente con RFC (TaxId) duplicado                  PASSED
CP-11       Dominio y Unicidad         Bloqueo de modelo con especificación métrica de peso <= 0             PASSED
CP-12       Dominio y Unicidad         Bloqueo de contrato con fecha de término menor a la de inicio         PASSED
CP-13       Dominio y Unicidad         Bloqueo de auto-referencia en aditamentos compatibles                 PASSED
CP-14       Dominio y Unicidad         Bloqueo de descuento comercial superior al 30.00%                     PASSED
CP-15       Dominio y Unicidad         Bloqueo de devolución con horómetro menor al despachado               PASSED
CP-16       Transacción Fallida        Bloqueo de apertura de contrato con máquina en taller abierto         PASSED
CP-17       Transacción Fallida        Bloqueo de contrato por exceso de límite de crédito del cliente       PASSED
CP-18       Transacción Fallida        Bloqueo de cancelación sobre contrato ya completado y cerrado         PASSED
CP-19       Transacción Fallida        Bloqueo de baja técnica definitiva sobre máquina actualmente rentada  PASSED
CP-20       Seguridad (EXECUTE AS)     Bloqueo de DELETE en catálogo de maquinaria para Role_Operator        PASSED
CP-21       Seguridad (EXECUTE AS)     Bloqueo de INSERT en clientes para Role_ReadOnly (Auditor)            PASSED
CP-22       Seguridad (EXECUTE AS)     Bitácora inmutable: bloqueo de DELETE en AuditLogs incluso para Admin PASSED
CP-23       Triggers Multi-Fila        Disparo basado en conjuntos de trg_MachineryModels_AuditRateChanges   PASSED
CP-24       Triggers Multi-Fila        Disparo basado en conjuntos de trg_MachineryUnits_RecordStatusHistory PASSED
----------------------------------------------------------------------------
RESUMEN: Total de Pruebas: 24 | Aprobadas (PASSED): 24
ESTADO FINAL: ¡TODAS LAS 24 PRUEBAS HAN PASADO SATISFACTORIAMENTE (100% PASSED)!
----------------------------------------------------------------------------
```

---

## 6. CONCLUSIÓN Y DICTAMEN DE CALIDAD

La suite de pruebas automatizada certifica que el sistema relacional `MachineryRentalDB`:
1. Opera con total robustez y estabilidad transaccional bajo condiciones ordinarias y excepcionales.
2. Garantiza la integridad de los datos físicos e históricos mediante constraints de dominio, triggers y segregación de permisos RBAC.
3. Se encuentra 100% validado para su despliegue en producción y su conexión nativa con la aplicación cliente Windows Forms.
