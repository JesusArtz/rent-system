using System;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace MachineryRentalSystem.Utils.Helpers
{
    /// <summary>
    /// Manejador centralizado de errores SQL (THROW 50001..50090, violaciones CK_/UQ_/FK_) y excepciones de aplicación.
    /// </summary>
    public static class ErrorHandler
    {
        public static void HandleException(Exception ex, string operationContext = "Operación del Sistema")
        {
            if (ex is SqlException sqlEx)
            {
                string title = $"Regla de Negocio SQL Server (Código {sqlEx.Number}) — {operationContext}";
                string message = sqlEx.Number switch
                {
                    >= 50000 => $"Validación de Regla de Negocio en Base de Datos:\n\n{sqlEx.Message}",
                    2601 or 2627 => $"Violación de Unicidad (UQ_):\nEl código, RFC, serie, correo o folio ya existe en el sistema.\nDetalle: {sqlEx.Message}",
                    547 => $"Violación de Integridad o Restricción (CK_ / FK_):\nEl registro viola una regla de dominio métrico o tiene movimientos dependientes.\nDetalle: {sqlEx.Message}",
                    229 or 230 => $"Acceso Denegado por Seguridad SQL Server (GRANT / DENY):\nSu rol actual no cuenta con privilegios para ejecutar esta operación.\nDetalle: {sqlEx.Message}",
                    _ => $"Error en el Motor SQL Server ({sqlEx.Number}):\n{sqlEx.Message}"
                };

                MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show(
                $"Se produjo un error durante '{operationContext}':\n\n{ex.Message}",
                "Aviso del Sistema — MachineryRentalDB",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        public static void ShowInfo(string message, string title = "Operación Exitosa")
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void ShowWarning(string message, string title = "Validación de Datos")
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static bool ConfirmAction(string question, string title = "Confirmar Operación")
        {
            return MessageBox.Show(question, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }
    }
}
