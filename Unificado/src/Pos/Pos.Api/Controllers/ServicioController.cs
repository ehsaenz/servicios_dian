using DIAN.Tenants;
using Microsoft.AspNetCore.Mvc;

namespace DIAN.Pos.Api.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class ServicioController : ControllerBase
    {
        /// <summary>True si los envíos de este cliente van a habilitación (es lo que ocurre mientras no tenga producción autorizada).</summary>
        [HttpGet]
        public ActionResult<bool> GetAmbientePruebas()
        {
            var tenant = HttpContext.ObtenerTenant();
            var tipo = tenant.ObtenerSoftware(TipoSoftware.DocumentoSoporte) != null ? TipoSoftware.DocumentoSoporte : TipoSoftware.DocumentoEquivalente;
            return tenant.ObtenerSoftware(tipo) == null ? true : tenant.EsHabilitacion(tipo);
        }

        /// <summary>Ambiente DIAN (HABILITACION o PRODUCCION) de cada tipo de software del cliente, con el NIT y si tiene producción autorizada.</summary>
        [HttpGet]
        public IActionResult GetAmbienteTenant()
        {
            var tenant = HttpContext.ObtenerTenant();
            return Ok(new
            {
                TenantId = tenant.Id,
                Nit = tenant.Emisor.Nit,
                PermiteProduccion = tenant.PermiteProduccion,
                Softwares = tenant.ObtenerAmbientesPorTipo()
            });
        }

        /// <summary>Diagnóstico: con qué cliente identificó la clave de API.</summary>
        [HttpGet]
        public IActionResult Quien()
        {
            var tenant = HttpContext.ObtenerTenant();
            return Ok(new { tenant.Id, tenant.Emisor.Nit, tenant.Emisor.RazonSocial });
        }
    }
}
