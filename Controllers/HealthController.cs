using Microsoft.AspNetCore.Mvc;

namespace gke_app.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class HealthController : Controller
    {
        public IActionResult Index()
        {
            return StatusCode(200, "Healthy");
        }
    }
}
