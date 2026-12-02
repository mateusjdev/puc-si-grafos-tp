using Calculon.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Calculon.Controllers
{
    [Route("api/rota")]
    [ApiController]
    public class ControladorRotas : ControllerBase
    {
        private readonly Util _util;

        public ControladorRotas(Util util)
        {
            _util = util;
        }

        [HttpGet("ping")]
        public string Get()
        {
            return _util.Ping();
        }
    }
}
