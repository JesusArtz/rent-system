using System;
using System.Data;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Models;

namespace MachineryRentalSystem.Services
{
    /// <summary>
    /// Servicio de negocio para la orquestación del proceso técnico de devolución e inspección
    /// física de maquinaria en patio, cálculo de penalizaciones y control de acceso.
    /// </summary>
    public sealed class ReturnInspectionService
    {
        private readonly ReturnInspectionRepository _returnRepo;

        public ReturnInspectionService(ReturnInspectionRepository? returnRepo = null)
        {
            _returnRepo = returnRepo ?? new ReturnInspectionRepository();
        }

        /// <summary>
        /// Procesa la recepción e inspección técnica de una unidad con validación de reglas de negocio.
        /// </summary>
        public int ProcessReturn(ReturnInspectionRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request), "La solicitud de inspección no puede ser nula.");
            }

            if (!PermissionGuardService.CanProcessInspections())
            {
                throw new InvalidOperationException("El rol actual del usuario no cuenta con privilegios para procesar inspecciones de retorno.");
            }

            if (string.IsNullOrWhiteSpace(request.InspectionFolio))
            {
                throw new ArgumentException("El folio de inspección es obligatorio.", nameof(request.InspectionFolio));
            }

            if (request.ContractId <= 0)
            {
                throw new ArgumentException("Debe asociar un contrato de renta válido.", nameof(request.ContractId));
            }

            if (request.UnitId <= 0)
            {
                throw new ArgumentException("Debe seleccionar la unidad de maquinaria devuelta.", nameof(request.UnitId));
            }

            if (request.InspectorEmployeeId <= 0)
            {
                throw new ArgumentException("Debe especificar el empleado inspector responsable.", nameof(request.InspectorEmployeeId));
            }

            if (request.ReturnedHourMeter < 0m)
            {
                throw new ArgumentException("El horómetro de retorno no puede ser negativo.", nameof(request.ReturnedHourMeter));
            }

            if (request.ReturnedFuelLiters < 0m)
            {
                throw new ArgumentException("Los litros de combustible devuelto no pueden ser negativos.", nameof(request.ReturnedFuelLiters));
            }

            if (request.ReturnedOdometerKm < 0m)
            {
                throw new ArgumentException("El odómetro de retorno no puede ser negativo.", nameof(request.ReturnedOdometerKm));
            }

            if (request.EstimatedRepairCost < 0m)
            {
                throw new ArgumentException("El costo estimado de reparación no puede ser negativo.", nameof(request.EstimatedRepairCost));
            }

            int inspectionId = _returnRepo.ProcessReturnInspection(request);

            if (inspectionId <= 0)
            {
                throw new InvalidOperationException("No fue posible asentar la inspección de retorno en la base de datos.");
            }

            return inspectionId;
        }

        public DataTable GetReturnInspectionsGrid(
            int? branchId = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? searchText = null)
        {
            return _returnRepo.GetReturnInspectionsWithDamages(branchId, startDate, endDate, searchText);
        }
    }
}
