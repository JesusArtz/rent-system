# MANUAL DE USUARIO Y GUÍA DE OPERACIÓN DEL SISTEMA
## Sistema Integral de Gestión para Renta de Maquinaria Ligera y Pesada (`MachineryRentalSystem`)

---

### Control del Documento
- **Sistema**: `MachineryRentalSystem` (C# .NET 10 Windows Forms)
- **Base de Datos**: `MachineryRentalDB` (Microsoft SQL Server)
- **Documento**: Manual Oficial de Operación de Usuario, Guía de Navegación por Módulos y Resolución de Incidencias
- **Ruta de Archivo**: `01_Documentacion/ManualUsuario.md`
- **Fecha de Emisión**: Octubre 2026
- **Audiencia**: Operadores de Mostrador, Supervisores de Sucursal, Mecánicos de Patio, Auditores y Administradores

---

## 1. REQUISITOS DEL SISTEMA Y CONECTIVIDAD

### 1.1 Requisitos Mínimos de Hardware y Software
- **Sistema Operativo**: Microsoft Windows 10 (versión 21H2 o superior), Windows 11 o Windows Server 2019/2022 (64-bit).
- **Entorno de Ejecución**: .NET 10.0 Runtime (Windows Desktop Runtime).
- **Servidor de Base de Datos**: Microsoft SQL Server 2019, 2022 o 2025 (Developer, Standard o Enterprise Edition).
- **Memoria RAM**: 4 GB mínimo (8 GB recomendado).
- **Resolución de Pantalla**: $1366 \times 768$ píxeles mínimo ($1920 \times 1080$ Full HD recomendada para vistas de reportes y tableros).
- **Espacio en Disco**: 500 MB libres para la aplicación cliente e historial local.

### 1.2 Configuración de Conectividad con la Base de Datos
La cadena de conexión con el motor SQL Server se encuentra centralizada en el archivo de configuración `App.config`:

```xml
<?xml version="1.0" encoding="utf-8" ?>
<configuration>
  <connectionStrings>
    <add name="MachineryRentalDB" 
         connectionString="Server=localhost;Database=MachineryRentalDB;Integrated Security=True;TrustServerCertificate=True;Application Name=MachineryRentalSystem;" 
         providerName="Microsoft.Data.SqlClient" />
  </connectionStrings>
</configuration>
```

> [!NOTE]
> Si el servidor SQL Server se encuentra alojado en una máquina remota o en una instancia con nombre (ej. `SERVIDOR\SQLEXPRESS`), modifique el valor del parámetro `Server=` en dicho archivo antes de inicializar la aplicación.

---

## 2. INICIO DE SESIÓN Y GESTIÓN DE ACCESOS (`FrmLogin`)

Al iniciar la aplicación, se despliega la ventana de autenticación **Inicio de Sesión — Sistema de Renta de Maquinaria** (`FrmLogin`).

```text
+--------------------------------------------------------------------------+
|  Inicio de Sesión — Sistema de Renta de Maquinaria                       |
+--------------------------------------------------------------------------+
|                                                                          |
|   Sucursal de Trabajo:  [ 01 - Sucursal Matriz Vallejo (CDMX)        v] |
|                                                                          |
|   Nombre de Usuario:    [ admin.general                                ] |
|   Contraseña:           [ ••••••••••••                                 ] |
|                                                                          |
|                           [ Iniciar Sesión ]                             |
|                                                                          |
|   ----------------- Acceso Rápido Demo por Rol -----------------         |
|   [ 1. Admin General ]     [ 2. Supervisor ]                             |
|   [ 3. Operador Mostrador ] [ 4. Auditor / Sólo Lectura ]                |
|                                                                          |
+--------------------------------------------------------------------------+
```

### 2.1 Pasos para Iniciar Sesión de Forma Convencional
1. Seleccione en la lista desplegable la **Sucursal de Trabajo** en la que operará durante la sesión (ej. *Sucursal Matriz Vallejo*, *Sucursal Monterrey Apodaca*, *Sucursal Guadalajara El Salto*, *Sucursal Querétaro El Marqués*, *Sucursal Veracruz Puerto*).
2. Introduzca su **Nombre de Usuario** asignado en `dbo.Employees` (`admin_roberto`, `sup_patricia`, `op_hector`, `aud_ernesto`) o su alias institucional (`admin.general`, `sup.queretaro`, `oper.mostrador1`, `auditor.interno`).
3. Introduzca su **Contraseña** de acceso (`Admin2026*`, `Super2026*`, `Opera2026*`, `Audit2026*`).
4. Haga clic en el botón **'Iniciar Sesión'**. El sistema validará sus credenciales contra la tabla `dbo.Employees`, inicializará el contexto de seguridad en `SessionContext` y abrirá el Panel Principal adaptando las opciones disponibles según su perfil.

### 2.2 Botones de Acceso Rápido para Demostración y Evaluación
Para facilitar la evaluación de roles y permisos durante auditorías o defensas académicas, la pantalla incorpora 4 botones de acceso directo:
- **`Demo Admin (Role_Admin)`**: Autentica como `admin_roberto` (`admin.general`) con el rol `Role_Admin`. Acceso absoluto a catálogos, parámetros, reportes, auditoría y ajustes tarifarios.
- **`Demo Supervisor (Role_Supervisor)`**: Autentica como `sup_patricia` (`sup.queretaro`) con el rol `Role_Supervisor`. Acceso a contratos, recepción con averías, órdenes de taller, autorizaciones y reportes gerenciales.
- **`Demo Operador (Role_Operator)`**: Autentica como `op_hector` (`oper.mostrador1`) con el rol `Role_Operator`. Acceso a cotización y apertura de contratos, registro de clientes e inspección de devoluciones en patio. Opciones de configuración, auditoría y ajustes administrativos restringidas.
- **`Demo Auditor (Role_ReadOnly)`**: Autentica como `aud_ernesto` (`auditor.interno`) con el rol `Role_ReadOnly`. Modalidad de estricta consulta sobre vistas analíticas y reportes. Restricción a nivel de columna sobre sueldos de personal.

---

## 3. PANEL DE CONTROL PRINCIPAL Y ALERTAS DE HORÓMETRO (`FrmMainDashboard`)

Una vez autenticado, el usuario accede a la ventana principal **Panel de Control Principal — MachineryRentalDB** (`FrmMainDashboard`).

### 3.1 Anatomía de la Interfaz
1. **Barra de Menús Superior (`MenuStrip`)**: Organiza las opciones del sistema en 6 menús jerárquicos:
   - **Catálogos**: Categorías, Marcas, Tipos de Mantenimiento y Severidades de Daño.
   - **Entidades Maestras**: Clientes, Proveedores, Empleados, Modelos de Maquinaria e Inventario de Unidades.
   - **Operaciones**: Nuevo Contrato de Renta, Inspección de Devolución, Órdenes de Mantenimiento, Órdenes de Compra, Cancelaciones y Ajustes.
   - **Consultas y Reportes**: Búsqueda Histórica Multicriterio y Centro de Reportes Ejecutivos.
   - **Administración**: Visor de Bitácora de Auditoría y Parámetros del Sistema.
   - **Sesión**: Bloquear Terminal, Cambiar de Sucursal y Cerrar Sesión.
2. **Tarjetas de Indicadores Clave (KPIs)**:
   - *Unidades Disponibles en Patio*: Conteo en tiempo real de máquinas listas para arrendar.
   - *Contratos Activos en Faena*: Total de contratos actualmente vigentes.
   - *Máquinas en Mantenimiento*: Unidades internadas en taller preventivo o correctivo.
   - *Alertas de Horómetro Vencidas*: Activos que han sobrepasado su ciclo de servicio preventivo.
3. **Semáforo de Mantenimiento Preventivo (`DataGridView`)**:
   - Muestra las unidades de la flota que se encuentran al $\ge 80\%$ de su intervalo de horas de servicio (alimentado por `dbo.vw_UnitsPendingPreventiveMaintenance`).
   - Las filas con servicio vencido se resaltan automáticamente en color ámbar/rojo indicando las horas de exceso.
4. **Barra de Estado Inferior (`StatusStrip`)**:
   - Refleja permanentemente el usuario activo, sucursal conectada, rol de seguridad vigente y fecha/hora del sistema.

---

## 4. MÓDULOS DE CATÁLOGOS BASE

### 4.1 Categorías de Maquinaria (`FrmMachineryCategories`)
- **Propósito**: Administrar la clasificación de la flota (Excavación y Movimiento de Tierra, Elevación y Trabajo en Altura, Compactación, Generación Eléctrica, etc.).
- **Operación**:
  1. Para crear una categoría, complete los campos `Código de Categoría` (ej. `CAT-DEMOLICION`), `Nombre de Categoría` y marque la casilla `Requiere Operador Certificado` si la máquina no puede ser operada por personal lego.
  2. Presione **'Guardar Categoría'**.
  3. Para editar, seleccione el registro en la grilla, modifique los datos y presione **'Actualizar'**.
  4. La eliminación física está reservada exclusivamente a `Role_Admin`.

### 4.2 Marcas y Fabricantes (`FrmBrands`)
- **Propósito**: Registrar los fabricantes industriales homologados (Caterpillar, Komatsu, Volvo Construction, Bobcat, Genie, etc.).
- **Operación**:
  1. Capture el nombre de la marca, país de origen (ej. *Estados Unidos*, *Japón*, *Suecia*) y portal web de soporte técnico para manuales.
  2. Presione **'Guardar Marca'**.

### 4.3 Tipos de Mantenimiento y Severidades de Daño (`FrmMaintenanceTypesAndSeverities`)
- **Propósito**: Configurar los protocolos de servicio técnico y las reglas de penalización por daños en devolución.
- **Pestaña 1 (Tipos de Mantenimiento)**:
  - Intervalos estándar de horómetro (`StandardIntervalHours`, ej. $250.00\text{ h}$ para servicio de motor, $500.00\text{ h}$ para sistema hidráulico).
  - Duración estimada en horas y costo base de mano de obra en pesos mexicanos.
- **Pestaña 2 (Severidades de Daño)**:
  - Definición de penalizaciones: `SurchargePercentage` ($0\%$ a $100\%$) y `FixedPenaltyFee`.
  - Flags operativas: `Requiere Mantenimiento Inmediato` y `Bloquea Disponibilidad de la Unidad`.

---

## 5. MÓDULOS DE ENTIDADES MAESTRAS Y RELACIONES N:M

### 5.1 Gestión de Clientes y Líneas de Crédito (`FrmCustomers`)
- **Propósito**: Administrar la cartera de clientes individuales y corporativos.
- **Operación**:
  1. En el panel izquierdo, ingrese el RFC (`TaxId`, obligatorio y único de 12 o 13 caracteres), Razón Social, Nombre de Contacto, Teléfono, Correo Electrónico y Dirección de Entrega.
  2. Establezca el **Límite de Crédito** (hasta $\$5,000,000.00\text{ MXN}$) y el **Porcentaje de Descuento Comercial** (máximo $30.00\%$, conforme a `RN-12`).
  3. Si el cliente cuenta con póliza de seguro de maquinaria en obra vigente, marque la casilla **'Póliza de Seguro Verificada'**.
  4. Presione **'Guardar Cliente'**.
  5. En el panel inferior derecho, seleccione un cliente de la lista para visualizar en tiempo real su **Crédito Disponible**, su **Saldo Comprometido en Contratos Activos** y su **Clasificación Comercial** calculada por la función `ufn_GetCustomerTierClassification`.

### 5.2 Gestión de Proveedores y Talleres Externos (`FrmSuppliers`)
- **Propósito**: Registrar talleres mecánicos externos de rectificación, tornería o pintura y distribuidores de repuestos.
- **Campos Relevantes**: Calificación técnica de servicio en escala de $1.00$ a $5.00$ (`RatingScore`), días promedio de entrega y plazo de crédito otorgado.

### 5.3 Gestión de Personal y Roles (`FrmEmployees`)
- **Propósito**: Administrar colaboradores, supervisores, inspectores de patio y mecánicos.
- **Restricción de Seguridad**: Las columnas de remuneración mensual (`MonthlySalary`) y huella criptográfica de contraseña (`PasswordHash`) se encuentran ocultas y protegidas; ningún operador o auditor externo puede acceder a ellas.

### 5.4 Modelos de Maquinaria, Métricas y Kits (`FrmMachineryModels`)
- **Propósito**: Catálogo técnico de modelos industriales con especificaciones físicas en unidades del Sistema Internacional (SI).
- **Pestaña 1 (Especificaciones Técnicas y Métricas)**:
  - **Peso Operativo**: En kilogramos (`kg`, ej. $22,500.00\text{ kg}$).
  - **Dimensiones Espaciales**: Largo, Ancho, Alto y Profundidad Máxima de Excavación en metros (`m`, ej. $9.50\text{ m} \times 3.10\text{ m} \times 3.15\text{ m}$, Excavación $6.70\text{ m}$).
  - **Capacidad de Tanque de Diésel**: En litros (`L`, ej. $400.00\text{ L}$).
  - **Tarifas Comerciales**: Tarifa Diaria (`$ MXN`), Tarifa por Hora y Depósito en Garantía exigido.
- **Pestaña 2 (Paquetes de Obra / Kits)**:
  - Permite agrupar modelos para alquiler conjunto (ej. *Kit de Excavación y Desmonte* = Excavadora + Minicargador + Camión de Volteo). El sistema prohíbe mediante restricción `CK` que un modelo sea componente de sí mismo.
- **Pestaña 3 (Aditamentos Compatibles)**:
  - Modela accesorios hidráulicos compatibles (martillos hidráulicos, brazos zanjadores, barrenadoras) indicando flujo hidráulico requerido en litros por minuto (`L/min`).

### 5.5 Inventario Físico de Unidades y Horómetros (`FrmMachineryUnits`)
- **Propósito**: Control individual por número de serie física de motor/chasis de cada activo de la empresa.
- **Campos Principales**:
  - `Número Económico / Código Interno` (ej. `EXC-CAT-001`).
  - `Número de Serie` (Grabado en chasis, único en el sistema).
  - `Horómetro Actual` (Horas acumuladas de motor, ej. $1,450.50\text{ h}$).
  - `Odómetro Actual` (Kilómetros de transporte, para camiones o plataformas).
  - `Estado Operativo Actual` (`AVAILABLE`, `RENTED`, `MAINT_PREV`, `MAINT_CORR`, `DECOMMISSIONED`).

---

## 6. MÓDULOS OPERATIVOS TRANSACCIONALES (MAESTRO-DETALLE)

### 6.1 Apertura de Contratos de Renta (`FrmRentalContractProcess`)
Este módulo ejecuta el **Proceso Transaccional 1** mediante el Stored Procedure `dbo.usp_RentalContractCreate`.

```text
Flujo Operativo de Apertura de Contrato:
  1. Seleccionar Cliente y validar Límite de Crédito Disponible.
  2. Establecer Periodo: Fecha Inicio y Fecha Fin (>= Inicio).
  3. Indicar Destino de Obra y Distancia de Traslado en km (Cálculo de flete).
  4. Consultar y seleccionar Unidades Disponibles en Patio (ufn_GetAvailableMachineryByDateRange).
  5. Asignar Depósito en Garantía y Verificar Póliza de Seguro.
  6. Presionar 'Confirmar y Emitir Contrato' (Transacción ACID).
```

#### Paso a Paso:
1. Abra **Operaciones $\rightarrow$ Nuevo Contrato de Renta**.
2. Seleccione el **Cliente** en el combo. El sistema proyectará de inmediato su crédito disponible. Si el cliente tiene contratos vencidos o crédito insuficiente, el sistema alertará y bloqueará la emisión.
3. Defina la **Fecha de Inicio** y la **Fecha de Término**. Por regla `RN-06`, la fecha de término debe ser igual o posterior a la de inicio.
4. Capture la **Dirección de Entrega en Obra** y la **Distancia en Kilómetros (`km`)**. El sistema multiplicará los kilómetros por la tarifa base de flete ($\$45.00/\text{km}$, leída de `SystemConfigurations`) para calcular el costo de transporte en cama baja.
5. En la sección de flota, el sistema consultará las máquinas libres mediante la función `ufn_GetAvailableMachineryByDateRange`. Seleccione la unidad deseada y presione **'Agregar Unidad al Contrato'**.
6. Revise el desglose financiero en pantalla:
   - *Subtotal de Renta*: Días $\times$ Tarifa Diaria.
   - *Costo de Flete de Transporte*: $\text{km} \times \text{Tarifa/km}$.
   - *Impuesto al Valor Agregado (IVA)*: $16.00\%$.
   - *Depósito en Garantía Requerido*: En custodia hasta la devolución.
   - *Importe Total del Contrato*.
7. Presione **'Confirmar y Emitir Contrato'**. El motor ejecutará la transacción atómica: registrará el encabezado, los renglones de detalle, pasará el estado de las unidades a `RENTED` y asentará la trazabilidad en `UnitStatusHistory`.

---

### 6.2 Inspección de Retorno y Liquidación de Recargos (`FrmReturnInspectionProcess`)
Este módulo ejecuta el **Proceso Transaccional 2** mediante `dbo.usp_ReturnInspectionProcess`.

#### Paso a Paso:
1. Abra **Operaciones $\rightarrow$ Inspección de Devolución**.
2. Seleccione el **Folio de Contrato** de la lista de contratos activos o vencidos. La grilla inferior mostrará las máquinas que aún están en poder del cliente (`IsReturned = 0`).
3. Seleccione la máquina física que ingresa al patio.
4. Capture los datos métricos de retorno:
   - **Horómetro de Retorno (`h`)**: Debe ser obligatoriamente igual o superior al horómetro de salida registrado en el contrato (`RN-07`). Si el uso supera las 8 horas diarias incluidas, el sistema calculará el cargo por horas excedentes.
   - **Combustible Devuelto en Tanque (`L`)**: Ingrese los litros verificados con la varilla de medición. Si el tanque no regresa lleno, el sistema calculará el déficit en litros y aplicará el precio unitario oficial de reposición ($\$26.50/\text{L}$, leída de `SystemConfigurations`).
   - **Odómetro de Retorno (`km`)**: Kilómetros recorridos por la unidad.
5. Realice el peritaje visual de averías y seleccione el **Nivel de Severidad**:
   - `Severidad 1 - Sin Daño`: La máquina regresa limpia y en perfecto estado funcional. No hay cargos adicionales por desperfectos.
   - `Severidad 2 - Daño Menor`: Rayaduras de carrocería, mangueras rozadas o espejos rotos. Aplica penalización estándar.
   - `Severidad 3 - Daño Mayor` / `Severidad 4 - Daño Crítico`: Fuga en pistones hidráulicos, fisuras en pluma, sobrecalentamiento de motor o rotura de orugas.
6. Si seleccionó un daño mayor o marca la casilla **'Enviar a Mantenimiento Inmediato'**, el sistema forzará la canalización a taller.
7. Presione **'Procesar Inspección y Liberar Unidad'**.
   - Si la máquina no tuvo daños graves, regresa a estatus `AVAILABLE` lista para una nueva renta.
   - Si tuvo daños severos, pasa automáticamente a `MAINT_CORR` y el sistema crea en el mismo acto una orden de trabajo en `dbo.MaintenanceOrderHeaders`.
   - Si todas las máquinas del contrato fueron devueltas, el contrato se marca formalmente como `Completed`.

---

### 6.3 Órdenes de Mantenimiento Preventivo y Correctivo (`FrmMaintenanceOrders`)
- **Propósito**: Gestionar las intervenciones técnicas en el taller mecánico interno o talleres externos.
- **Operación**:
  1. Seleccione la unidad física y el tipo de mantenimiento (ej. *Servicio Preventivo 250 Horas*, *Reparación de Bomba Hidráulica*).
  2. Asigne al técnico mecánico responsable.
  3. En la grilla de partidas, registre los insumos utilizados:
     - Tipo de ítem (`Refacción`, `Lubricante en Litros`, `Horas de Mano de Obra`, `Servicio Externo`).
     - Cantidad métrica y unidad de medida (`PZA`, `L`, `KG`, `M`, `H`).
     - Costo unitario.
  4. Al concluir la reparación, ingrese el diagnóstico técnico final y presione **'Completar Orden de Mantenimiento'**. La máquina será restaurada a estatus `AVAILABLE` y se actualizará su campo `LastMaintenanceHourMeter`.

---

### 6.4 Órdenes de Compra a Proveedores (`FrmPurchaseOrders`)
- **Propósito**: Adquirir maquinaria nueva o reponer lotes de filtros, lubricantes y orugas.
- **Operación**:
  1. Seleccione el proveedor homologado y la sucursal de recepción.
  2. Agregue los modelos o refacciones solicitadas indicando cantidades y costos unitarios acordados.
  3. Al recibir el embarque físico, capture la fecha de recepción real y presione **'Registrar Entrada a Patio'**.

---

### 6.5 Cancelación de Contratos y Ajustes de Tarifa (`FrmContractCancellationAndAdjustments`)
Este módulo ejecuta los **Procesos Transaccionales 3 y 4** (`usp_RentalContractCancel` y `usp_MachineryRateOrDecommissionAdjust`), protegidos por `PermissionGuardService`.

#### Pestaña 1: Cancelación Formal de Contratos
1. Seleccione un contrato en estado `Draft` o `Active`.
2. Ingrese obligatoriamente la **Justificación Técnica / Comercial de la Cancelación** (ej. *Suspensión definitiva de obra civil por orden judicial*).
3. Presione **'Ejecutar Cancelación'**.
4. El sistema validará que el contrato no tenga ninguna máquina ya recibida (`RN-10`), cambiará su estado a `Cancelled`, liberará todas las máquinas asignadas a patio (`AVAILABLE`) y registrará la traza inmutable en `AuditLogs`.

#### Pestaña 2: Ajuste Tarifario y Bajas Definitivas de Activos
1. **Ajuste de Tarifa**:
   - Seleccione el modelo de maquinaria.
   - Ingrese la nueva tarifa diaria propuesta.
   - El sistema validará que la modificación no exceda el límite permitido de $\pm 25.00\%$ (`RN-12`).
   - Ingrese la justificación y guarde el cambio. El disparador `trg_MachineryModels_AuditRateChanges` auditará el evento.
2. **Baja Técnica Definitiva (`DECOMMISSION`)**:
   - Seleccione la unidad física que llegó al final de su vida útil por siniestro total o dictamen estructural.
   - El sistema comprobará que la máquina no se encuentre actualmente arrendada en faena (`StatusCode <> 'RENTED'`).
   - Al confirmar, la máquina pasará a estatus `DECOMMISSIONED` y su bandera `IsActive` pasará a `0`, quedando excluida de cotizaciones futuras.

---

## 7. CONSULTAS HISTÓRICAS, REPORTES EJECUTIVOS Y AUDITORÍA

### 7.1 Búsqueda Histórica Multicriterio (`FrmOperationalHistorySearch`)
- **Propósito**: Auditoría y rastreo de contratos y devoluciones en cualquier intervalo temporal.
- **Filtros Disponibles**: Rango de fechas (Desde / Hasta), Sucursal, Estado de Contrato (`Active`, `Completed`, `Cancelled`, `Overdue`) y caja de búsqueda por cliente o folio.
- **Funcionalidad Especial**: Botón **'Exportar Resultados a CSV'**, que genera un archivo delimitado por comas compatible con Microsoft Excel.

### 7.2 Centro de Reportes Ejecutivos (`FrmReportsCenter`)
Incorpora 5 pestañas de inteligencia de negocios con gráficos y tablas alimentadas por vistas y stored procedures:
1. **Reporte 1 — Facturación por Sucursal**: Ingresos de renta, flete e IVA desglosados con filtros de fecha.
2. **Reporte 2 — Top Modelos Más Rentables**: Muestra el margen real restando gastos de taller a la facturación de renta.
3. **Reporte 3 — Desempeño Operativo de Personal**: Productividad de asesores comerciales, peritos e inspectores.
4. **Reporte 4 — Alertas de Mantenimiento**: Monitoreo de activos próximos a servicio y órdenes abiertas.
5. **Reporte 5 — Utilización Mensual de Flota**: Porcentaje de ocupación de patios y segmentación de clientes corporativos.

### 7.3 Visor de Bitácora de Auditoría Inmutable (`FrmAuditLogViewer`)
- **Propósito**: Inspección forense de todas las inserciones y modificaciones realizadas en el sistema.
- **Filtros**: Por tabla intervenida (`MachineryModels`, `Customers`, `RentalContractHeaders`, etc.), por tipo de operación (`INSERT`, `UPDATE`, `DELETE`, `CANCELLATION`, `RATE_CHANGE`) y por rango de fechas.
- **Garantía Legal**: La grilla es de estricta lectura; no existe ningún botón de eliminación ni modificación, reflejando el permiso `DENY UPDATE, DELETE` del motor de base de datos.

### 7.4 Configuración del Sistema y Parámetros Métricos (`FrmSecurityAndSystemConfig`)
- **Propósito**: Modificación controlada de valores maestros del negocio en `dbo.SystemConfigurations` (Tasa de IVA, Costo de Flete por km, Precio por Litro de Diésel, Horas Incluidas por Día). Exclusivo para `Role_Admin`.

---

## 8. GUÍA DE RESOLUCIÓN DE ERRORES Y MENSAJES DE REGLAS DE NEGOCIO

Cuando el usuario realiza una operación no permitida, el sistema captura las excepciones `THROW` originadas en SQL Server y presenta un mensaje explicativo claro en pantalla:

| Código de Error SQL | Mensaje Mostrado al Usuario en Ventana Emergente | Causa Raíz de la Excepción | Solución Sugerida para el Operador |
| :---: | :--- | :--- | :--- |
| **`50001`** | *Las dimensiones y peso del modelo deben ser estrictamente positivos.* | Se ingresó un peso $\le 0$ o medidas negativas en el modelo. | Verifique la ficha técnica del fabricante e ingrese valores métricos mayores a cero en `kg` y `m`. |
| **`50002`** | *El código de modelo de maquinaria ya se encuentra registrado.* | Intento de registrar un `ModelCode` duplicado. | Asigne una clave única al nuevo modelo industrial. |
| **`50003`** | *El RFC (TaxId) o correo del cliente ya existe en el sistema.* | Violación de unicidad en cartera de clientes. | Busque el cliente en el catálogo para verificar si ya fue dado de alta con anterioridad. |
| **`50004`** | *El porcentaje de descuento comercial no puede exceder el 30.00%.* | Intento de asignar descuento abusivo (`> 30%`). | Ajuste el descuento al tabulador autorizado (máximo $30.00\%$). |
| **`50011`** | *La fecha final programada no puede ser menor a la fecha inicial.* | Fecha de término anterior a la de inicio en el contrato. | Corrija el calendario; la fecha de fin debe ser posterior o igual a la fecha de despacho. |
| **`50012`** | *La maquinaria seleccionada no está disponible o se encuentra en taller.* | La máquina física tiene una orden abierta o está rentada. | Seleccione otra unidad disponible en patio del catálogo filtrado por fecha. |
| **`50013`** | *El importe del contrato excede el límite de crédito disponible del cliente.* | Saldo vencido o crédito insuficiente para cubrir la renta. | Solicite liquidación de contratos previos o autorización de ampliación de línea de crédito a Gerencia. |
| **`50021`** | *El horómetro de retorno no puede ser menor al horómetro de despacho.* | La lectura devuelta es menor al horómetro de salida. | Verifique físicamente el reloj del horómetro del motor en la máquina e ingrese la cifra correcta. |
| **`50030` / `50031`** | *No se puede cancelar un contrato completado o con devoluciones previas.* | Intento de cancelar un contrato que ya devolvió activos. | Los contratos con recepciones no se cancelan; liquide las unidades restantes mediante inspección. |
| **`50041`** | *Operación no autorizada: requiere rol de Supervisor o Administrador.* | Un operador intentó ajustar tarifas o dar bajas técnicas. | Solicite la intervención y credenciales de su supervisor de sucursal. |
| **`50042`** | *El ajuste de tarifa diaria no puede superar el límite del 25.00%.* | Incremento o descuento tarifario superior a $\pm 25\%$. | Si requiere un ajuste mayor, solicite autorización a la Dirección General. |
| **`50043`** | *No se puede dar de baja una maquinaria que se encuentra en renta activa.* | Intento de desincorporar una máquina que está en faena. | Espere a la devolución física e inspección de la máquina antes de tramitar su baja definitiva. |
| **`50090`** | *Operación bloqueada por trigger: unidad no elegible o con horómetro menor.* | Disparo del trigger de seguridad en partidas de contrato. | Verifique que la máquina esté activa y que su horómetro coincida con el inventario de patio. |
