using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TechNova.Data;
using TechNova.Models;

namespace TechNova.Controllers
{
    public class VentasController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VentasController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Ventas
        public async Task<IActionResult> Index(string buscar)
        {
            var query = _context.Ventas
                .Include(v => v.Cliente)
                .AsQueryable();

            if (!string.IsNullOrEmpty(buscar))
            {
                query = query.Where(v =>
                    v.Cliente.NombreCompleto.Contains(buscar) ||
                    v.Fecha.ToString().Contains(buscar)
                );
            }

            return View(await query.ToListAsync());
        }

        // GET: Ventas/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venta = await _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Detalles)
                .ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (venta == null)
            {
                return NotFound();
            }

            return View(venta);
        }

        // GET: Ventas/Create
        public IActionResult Create()
        {
            ViewBag.Clientes = new SelectList(_context.Clientes, "Id", "NombreCompleto");
            ViewBag.Productos = _context.Productos.ToList();

            // Aseguramos que ViewBag.DetallesEnError siempre exista para evitar errores en la vista.
            ViewBag.DetallesEnError = new List<object>();
            return View();
        }

        // POST: Ventas/Create (MÉTODO MODIFICADO)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int ClienteId, List<int> ProductoId, List<int> Cantidad)
        {
            // --- 1. CONFIGURACIÓN INICIAL PARA REPOBLAR LA VISTA EN CASO DE ERROR ---
            // Mantiene el cliente seleccionado en el DropDown
            ViewBag.Clientes = new SelectList(_context.Clientes, "Id", "NombreCompleto", ClienteId);
            ViewBag.Productos = _context.Productos.ToList();

            // Lista temporal para guardar lo que el usuario seleccionó (para repoblar)
            var detallesIngresados = new List<object>();

            if (ProductoId == null || ProductoId.Count == 0)
            {
                ModelState.AddModelError("", "Debe seleccionar al menos un producto.");
                ViewBag.DetallesEnError = detallesIngresados;
                return View();
            }

            // --- 2. VALIDACIÓN DE STOCK Y CREACIÓN DE LISTA DE REPOBLACIÓN ---
            bool hayErrorStock = false;

            for (int i = 0; i < ProductoId.Count; i++)
            {
                var producto = await _context.Productos.FindAsync(ProductoId[i]);

                if (producto == null)
                    continue;

                // 💡 CLAVE: Guardamos los datos seleccionados para repoblar la tabla
                detallesIngresados.Add(new
                {
                    ProductoId = ProductoId[i],
                    Cantidad = Cantidad[i],
                    Nombre = producto.Nombre,
                    Precio = producto.Precio,
                    Subtotal = producto.Precio * Cantidad[i]
                });

                // Si detectamos un error de stock:
                if (producto.Stock < Cantidad[i])
                {
                    ModelState.AddModelError("", $"El producto {producto.Nombre} no tiene suficiente stock. Disponible: {producto.Stock}.");
                    hayErrorStock = true;
                }
            }

            // Si hubo algún error de stock, devolvemos la lista de productos ingresados
            if (hayErrorStock)
            {
                ViewBag.DetallesEnError = detallesIngresados;
                return View();
            }

            // --- 3. PROCESO DE GUARDADO (SI NO HAY ERRORES) ---

            var venta = new Venta
            {
                ClienteId = ClienteId,
                Fecha = DateTime.Now,
                Total = 0,
                Detalles = new List<DetalleVenta>()
            };

            for (int i = 0; i < ProductoId.Count; i++)
            {
                var producto = await _context.Productos.FindAsync(ProductoId[i]);
                if (producto == null)
                    continue;

                var detalle = new DetalleVenta
                {
                    ProductoId = ProductoId[i],
                    Cantidad = Cantidad[i],
                    PrecioUnitario = producto.Precio,
                    Subtotal = producto.Precio * Cantidad[i]
                };

                venta.Total += detalle.Subtotal;

                // Descontar stock
                producto.Stock -= Cantidad[i];
                _context.Productos.Update(producto);

                venta.Detalles.Add(detalle);
            }

            _context.Ventas.Add(venta);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: Ventas/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venta = await _context.Ventas.FindAsync(id);
            if (venta == null)
            {
                return NotFound();
            }
            ViewData["ClienteId"] = new SelectList(_context.Clientes, "Id", "NombreCompleto", venta.ClienteId);
            return View(venta);
        }

        // POST: Ventas/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,ClienteId,Fecha,Total")] Venta venta)
        {
            if (id != venta.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(venta);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!VentaExists(venta.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["ClienteId"] = new SelectList(_context.Clientes, "Id", "NombreCompleto", venta.ClienteId);
            return View(venta);
        }

        // GET: Ventas/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venta = await _context.Ventas
                .Include(v => v.Cliente)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (venta == null)
            {
                return NotFound();
            }

            return View(venta);
        }

        // POST: Ventas/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var venta = await _context.Ventas
                .Include(v => v.Detalles)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (venta == null)
            {
                return NotFound();
            }

            if (venta.Detalles != null && venta.Detalles.Any())
            {
                TempData["Error"] = "No se puede eliminar esta venta porque tiene detalles registrados.";
                return RedirectToAction(nameof(Index));
            }

            _context.Ventas.Remove(venta);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool VentaExists(int id)
        {
            return _context.Ventas.Any(e => e.Id == id);
        }
    }
}