using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProLinkCX.Models
{
    public class Product
    {
        [Key]
        public int ProductID { get; set; }
        public string ProductName { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
    }

    public class Order
    {
        [Key]
        public int OrderID { get; set; }

        [Required(ErrorMessage = "Customer Name is required.")]
        [Display(Name = "Customer Node")]
        public string CustomerName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Product")]
        public int ProductID { get; set; }

        // ✅ NEW: NAVIGATION PROPERTY for easier data access
        [ForeignKey("ProductID")]
        public virtual Product? Product { get; set; }

        [Required]
        [Range(1, 100)]
        public int Quantity { get; set; } = 1;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        public string? AgentEmail { get; set; }

        public int? TicketID { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;
    }
}