using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Calculon.Controllers.Data
{
    public record NoMaisProximoResponse(
        long idVertice,
        double longitude,
        double latitude
        );
}
