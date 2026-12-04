using Calculon.Controllers.Data;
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
        private readonly ILogger<ControladorRotas> _logger;

        public ControladorRotas(ILogger<ControladorRotas> logger, Util util)
        {
            _util = util;
            _logger = logger;
        }

        [HttpGet("ping")]
        public string Get()
        {
            var res = _util.Ping();
            _logger.LogInformation("Ping: {PingResult}", res);
            return res;
        }

        [HttpGet("no-mais-proximo")]
        public NoMaisProximoResponse NoProximo(NoMaisProximoRequest request)
        {
            return new NoMaisProximoResponse(
                1,
                -19.8594055,
                -43.9189307
                );
        }
    }
}
