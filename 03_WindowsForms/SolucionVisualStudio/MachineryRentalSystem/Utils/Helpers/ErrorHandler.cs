using System;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace MachineryRentalSystem.Utils.Helpers
{
    /// <summary>
    /// Manejador centralizado de errores con mensajes claros y accionables para el personal operativo.
    /// </summary>
    public static class ErrorHandler
    {
        public static void HandleException(Exception ex, string operationContext = "Operación del Sistema")
        {
            if (ex is SqlException sqlEx)
            {
                string title = $"No se pudo completar — {operationContext}";
                string message = sqlEx.Number switch
                {
                    >= 50000 => $"No es posible continuar por una regla operativa:\n\n{sqlEx.Message}",
                    2601 or 2627 => $"Ya existe un registro con el mismo código, RFC, serie, correo o folio.\nVerifica que no esté duplicado.\n\nDetalle técnico: {sqlEx.Message}",
                    547 => $"Este registro está vinculado a otros movimientos activos o no cumple una validación de datos.\n\nDetalle técnico: {sqlEx.Message}",
                    229 or 230 => $"Tu perfil actual no cuenta con permisos para realizar esta acción.\nSolicita apoyo a un Supervisor o Administrador.",
                    _ => $"Ocurrió un problema de conexión o consulta con la base de datos.\n\nDetalle técnico ({sqlEx.Number}): {sqlEx.Message}"
                };

                MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show(
                $"No se pudo completar '{operationContext}':\n\n{ex.Message}",
                "Aviso del Sistema",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        public static void ShowInfo(string message, string title = "Operación Exitosa")
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void ShowWarning(string message, string title = "Revisa la Información")
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static bool ConfirmAction(string question, string title = "Confirmar Acción")
        {
            return MessageBox.Show(question, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }
    }
}
