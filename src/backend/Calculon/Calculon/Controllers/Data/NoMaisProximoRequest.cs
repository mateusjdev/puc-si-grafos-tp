using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Calculon.Controllers.Data
{
    public record NoMaisProximoRequest(
        [Required]
        double latitude,
        [Required]
        double longitude
    );
}
