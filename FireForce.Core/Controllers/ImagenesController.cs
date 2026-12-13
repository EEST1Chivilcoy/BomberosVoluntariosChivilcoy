using FireForce.Shared.Services;
﻿using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FireForce.Core.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ImagenesController : ControllerBase
    {
        private readonly IImagenService _imagenService;

        public ImagenesController(IImagenService imagenService)
        {
            _imagenService = imagenService;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> ObtenerImagen(int id)
        {
            var imagen = await _imagenService.ObtenerImagenAsync(id);
            if (imagen == null)
                return NotFound();

            return File(imagen.Datos, imagen.Formato);
        }

        /// <summary>Fotos de las personas que muestra el sitio público, sin iniciar sesión.</summary>
        [HttpGet("publica/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> ObtenerFotoPublica(int id)
        {
            var imagen = await _imagenService.ObtenerFotoDelSitioPublicoAsync(id);
            if (imagen == null)
                return NotFound();

            return File(imagen.Datos, imagen.Formato);
        }
    }
}
