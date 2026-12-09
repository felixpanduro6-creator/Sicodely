using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Sicodely.Controllers
{
    public class HomeController : Controller
    {
        // Panel principal del Mesero
        [Authorize(Roles = "Mesero")]
        public IActionResult PanelMesero()
        {
            return View();
        }

        // Panel principal de Cocina (lo haremos después)
        [Authorize(Roles = "Cocina")]
        public IActionResult PanelCocina()
        {
            return View();
        }
    }
}