using System.ComponentModel.DataAnnotations;

namespace TechNova.Models
{
    public class Producto
    {
        public int Id { get; set; }

        [Required]
        public string Nombre { get; set; }

        public string Descripcion { get; set; }

        [Required]
        [Range(1, double.MaxValue)]
        public decimal Precio { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Stock { get; set; }

        [Required]
        public string Codigo { get; set; } 
    }
}
