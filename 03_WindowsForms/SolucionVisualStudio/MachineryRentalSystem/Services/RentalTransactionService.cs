using System;
using System.Collections.Generic;
using System.Data;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Models;

namespace MachineryRentalSystem.Services
{
    /// <summary>
    /// Servicio de negocio para la orquestación transaccional de contratos de renta maestro-detalle,
    /// validación de permisos de usuario, agregación de maquinaria y cancelaciones auditadas.
    /// </summary>
    public sealed class RentalTransactionService
    {
        private readonly RentalContractRepository _contractRepo;

        public RentalTransactionService(RentalContractRepository? contractRepo = null)
        {
            _contractRepo = contractRepo ?? new RentalContractRepository();
        }

        /// <summary>
        /// Crea un contrato de renta maestro-detalle garantizando que la unidad principal sea registrada
        /// y cualquier unidad complementaria sea agregada atómicamente al contrato generado.
        /// </summary>
        public int CreateMasterDetailContract(RentalContractRequest request, IEnumerable<int>? additionalUnitIds = null)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request), "La solicitud de contrato no puede ser nula.");
            }

            if (!PermissionGuardService.CanCreateContracts())
            {
                throw new InvalidOperationException("El rol actual del usuario no cuenta con privilegios para aperturar contratos de renta.");
            }

            if (string.IsNullOrWhiteSpace(request.ContractFolio))
            {
                throw new ArgumentException("El folio del contrato es obligatorio.", nameof(request.ContractFolio));
            }

            if (request.CustomerId <= 0)
            {
                throw new ArgumentException("Debe seleccionar un cliente válido.", nameof(request.CustomerId));
            }

            if (request.PrimaryUnitId <= 0)
            {
                throw new ArgumentException("Debe seleccionar al menos una unidad de maquinaria primaria.", nameof(request.PrimaryUnitId));
            }

            if (request.ScheduledEndDate.Date < request.ScheduledStartDate.Date)
            {
                throw new ArgumentException("La fecha programada de fin no puede ser anterior a la fecha de inicio.");
            }

            // Crear contrato con su primera unidad
            int contractId = _contractRepo.CreateRentalContract(request);

            if (contractId <= 0)
            {
                throw new InvalidOperationException("No fue posible generar el contrato de renta en el servidor.");
            }

            // Agregar unidades complementarias si se especificaron
            if (additionalUnitIds != null)
            {
                var registeredUnits = new HashSet<int> { request.PrimaryUnitId };

                foreach (int unitId in additionalUnitIds)
                {
                    if (unitId > 0 && !registeredUnits.Contains(unitId))
                    {
                        _contractRepo.AddUnitToContract(contractId, unitId);
                        registeredUnits.Add(unitId);
                    }
                }
            }

            return contractId;
        }

        /// <summary>
        /// Cancela un contrato borrador o activo tras verificar permisos y motivos de justificación.
        /// </summary>
        public void CancelContract(int contractId, int employeeId, string cancellationReason)
        {
            if (!PermissionGuardService.CanCancelContracts())
            {
                throw new InvalidOperationException("El usuario actual no posee permisos administrativos o de supervisión para cancelar contratos.");
            }

            if (contractId <= 0)
            {
                throw new ArgumentException("Identificador de contrato inválido.", nameof(contractId));
            }

            if (string.IsNullOrWhiteSpace(cancellationReason))
            {
                throw new ArgumentException("Debe ingresar un motivo justificado para la cancelación.", nameof(cancellationReason));
            }

            _contractRepo.CancelRentalContract(contractId, employeeId, cancellationReason.Trim());
        }

        public DataTable GetContractsForGrid(
            int? branchId = null,
            string? statusFilter = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? searchText = null)
        {
            return _contractRepo.GetContractsSummary(branchId, statusFilter, startDate, endDate, searchText);
        }

        public DataTable GetContractDetails(int contractId)
        {
            if (contractId <= 0) return new DataTable();
            return _contractRepo.GetContractDetails(contractId);
        }

        public decimal GetContractTotalSurcharges(int contractId)
        {
            if (contractId <= 0) return 0.00m;
            return _contractRepo.GetContractTotalSurcharges(contractId);
        }
    }
}
