using System.Collections.Generic;
using LabReserve.Models;

namespace LabReserve.Models
{
    public class DashboardViewModel
    {
        public int ReservasActivasCount { get; set; }
        public int RecursosMantenimientoCount { get; set; }
        public string LaboratoriosOcupados { get; set; } = "0/0"; // e.g., "8/15"
        public int ReservasPendientesCount { get; set; }
        
        public IEnumerable<Reserva> ReservasRecientes { get; set; } = new List<Reserva>();
        public IEnumerable<Mantenimiento> ProximosMantenimientos { get; set; } = new List<Mantenimiento>();
    }
}
