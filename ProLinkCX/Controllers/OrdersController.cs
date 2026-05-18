using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProLinkCX.Data;
using ProLinkCX.Models;
using ProLinkCX.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ProLinkCX.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AuditService _audit;

        public OrdersController(ApplicationDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        public async Task<IActionResult> Index()
        {
            string me = User.Identity?.Name ?? "Unknown_Node";

            // ✅ Fix: Include Product to ensure parity between Ledger and Dashboard totals
            var query = _context.Orders.Include(o => o.Product).AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Super Administrator") && !User.IsInRole("TL"))
            {
                query = query.Where(o => o.AgentEmail == me);
            }

            var ordersList = await query.OrderByDescending(o => o.OrderDate).ToListAsync();

            // ✅ SYNCHRONIZED CALCULATION: Sums only what is visible/valid in the ledger
            ViewBag.TotalRevenue = ordersList.Sum(o => o.TotalAmount);
            ViewBag.OrderCount = ordersList.Count;

            _audit.LogAction(me, "Accessed Sales Ledger", "Sales");
            return View(ordersList);
        }

        [HttpGet]
        [Route("Orders/AutoProvision")]
        public IActionResult AutoProvision(string email, int ticketId)
        {
            _audit.LogAction(User.Identity?.Name ?? "Agent", $"PROVISION_START: Ticket #{ticketId}", "Sales");
            return RedirectToAction("Create", new { customerName = email, ticketId = ticketId });
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var order = await _context.Orders
                .Include(o => o.Product)
                .FirstOrDefaultAsync(m => m.OrderID == id);

            if (order == null) return NotFound();

            if (order.TicketID.HasValue)
            {
                ViewBag.LinkedTicket = await _context.Tickets.FindAsync(order.TicketID.Value);
            }

            _audit.LogAction(User.Identity.Name, $"VIEW_ORDER_REPORT: #ORD-{id}", "Sales");
            return View(order);
        }

        public IActionResult Create(string? customerName, int? ticketId)
        {
            // ✅ DEEP RESET LOGIC: Ensures exactly 6 flowers with correct local PHP paths
            var currentProductCount = _context.Products.Count();
            if (currentProductCount != 6)
            {
                // Wipe old/mismatched product data
                var oldProducts = _context.Products.ToList();
                _context.Products.RemoveRange(oldProducts);
                _context.SaveChanges();

                // Insert Full Standardized Catalog with Philippine Local Paths
                _context.Products.AddRange(new List<Product> {
                    new Product { ProductName = "Midnight Rose", Price = 550, ImageUrl = "/images/flowers/rose.jpg" },
                    new Product { ProductName = "Royal Tulip", Price = 720, ImageUrl = "/images/flowers/tulip.jpg" },
                    new Product { ProductName = "Golden Sunflower", Price = 450, ImageUrl = "/images/flowers/sunflower.jpg" },
                    new Product { ProductName = "Imperial Orchid", Price = 1350, ImageUrl = "/images/flowers/orchid.jpg" },
                    new Product { ProductName = "Blush Peony", Price = 880, ImageUrl = "/images/flowers/peony.jpg" },
                    new Product { ProductName = "White Lily", Price = 950, ImageUrl = "/images/flowers/lily.jpg" }
                });
                _context.SaveChanges();
                _audit.LogAction("SYSTEM", "SALES_CATALOG_SYNC_COMPLETE", "Operations");
            }

            if (ticketId.HasValue) ViewBag.CustomerTicket = _context.Tickets.Find(ticketId.Value);

            ViewBag.Products = _context.Products.ToList();
            var model = new Order { CustomerName = customerName ?? "", TicketID = ticketId };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CustomerName,ProductID,Quantity,TicketID")] Order order)
        {
            var product = await _context.Products.FindAsync(order.ProductID);
            if (product != null)
            {
                order.TotalAmount = product.Price * order.Quantity;
                order.AgentEmail = User.Identity?.Name ?? "System";
                order.OrderDate = DateTime.Now;

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                _audit.LogAction(order.AgentEmail, $"TRANSACTION_AUTHORIZED: ₱{order.TotalAmount}", "Sales");
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Products = _context.Products.ToList();
            return View(order);
        }
    }
}