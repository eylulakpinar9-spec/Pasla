using System;
using System.Linq;
using System.Web.Mvc;
using Pasla.Models;
using System.Data.Entity;

namespace Pasla.Controllers
{
    public class EventsController : Controller
    {
        private PaslaDBEntities db = new PaslaDBEntities();

        // GET: Events/Details/5
        public ActionResult Details(int id)
        {
            // Filter by IsActive
            Event evt = db.Events.Include(e => e.Venue).Include(e => e.Organizer)
                                 .FirstOrDefault(e => e.EventID == id && e.IsActive);
            if (evt == null)
            {
                return HttpNotFound();
            }
            return View(evt);
        }

        // GET: Events/Payment/5
        [Authorize] // Requires Login
        public ActionResult Payment(int id)
        {
            var evt = db.Events.FirstOrDefault(e => e.EventID == id && e.IsActive);
            if (evt == null) return HttpNotFound();
            
            // Pass event to view for confirmation
            return View(evt);
        }

        // POST: Events/ConfirmPurchase
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmPurchase(int eventId)
        {
            var evt = db.Events.FirstOrDefault(e => e.EventID == eventId && e.IsActive);
            var userEmail = User.Identity.Name;
            var user = db.Users.FirstOrDefault(u => u.Email == userEmail);

            if (evt != null && user != null)
            {
                // Create Ticket
                var ticket = new Ticket
                {
                    EventID = evt.EventID,
                    UserID = user.UserID,
                    Code = "TKT-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper(),
                    Status = "Active",
                    IsActive = true,
                    LastModifiedAt = DateTime.Now
                };
                db.Tickets.Add(ticket);
                db.SaveChanges(); // Save to get TicketID

                // Log Payment
                var payment = new Payment
                {
                    TicketID = ticket.TicketID,
                    UserID = user.UserID,
                    Amount = evt.Price, 
                    PaymentDate = DateTime.Now,
                    PaymentMethod = "CreditCard", // Default
                    TransactionID = "TXN-" + Guid.NewGuid().ToString().ToUpper() // Simulated Bank Transaction ID
                };
                db.Payments.Add(payment);

                // Send Notification
                var notif = new Notification
                {
                    UserID = user.UserID,
                    Message = "Successfully purchased ticket for " + evt.Title,
                    NotificationDate = DateTime.Now,
                    IsRead = false
                };
                db.Notifications.Add(notif);

                // Audit Log
                var log = new AuditLog 
                {
                    UserID = user.UserID,
                    Action = "TicketPurchase",
                    TableName = "Tickets",
                    RecordID = ticket.TicketID,
                    Details = $"Purchased ticket {ticket.Code} for event {evt.Title}",
                    IPAddress = Request.UserHostAddress,
                    LogDate = DateTime.Now
                };
                db.AuditLogs.Add(log);

                // Update SoldTicketCount (Trigger handles this but we can also do it here if trigger not relied on)
                // db.SaveChanges will trigger the DB trigger.

                db.SaveChanges();
                return RedirectToAction("Index", "Tickets"); // Redirect to My Tickets
            }

            return RedirectToAction("Index", "Home");
        }
        // GET: Events/Create
        [Authorize]
        public ActionResult Create()
        {
            var userEmail = User.Identity.Name;
            var user = db.Users.FirstOrDefault(u => u.Email == userEmail);
            
            if (user == null || user.Role != "organizer")
            {
                return RedirectToAction("Index", "Home");
            }

            // Filter Venues by IsActive
            ViewBag.VenueID = new SelectList(db.Venues.Where(v => v.IsActive), "VenueID", "VenueName");
            return View();
        }

        // POST: Events/Create
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Event evt)
        {
            var userEmail = User.Identity.Name;
            var user = db.Users.FirstOrDefault(u => u.Email == userEmail);

            if (user == null || user.Role != "organizer")
            {
                return RedirectToAction("Index", "Home");
            }

            if (ModelState.IsValid)
            {
                evt.OrganizerUserID = user.UserID;
                evt.CreatedAt = DateTime.Now;
                evt.SoldTicketCount = 0;
                evt.IsActive = true;
                evt.Status = "Published"; // Default status
                
                db.Events.Add(evt);
                db.SaveChanges(); // Get EventID

                // Audit Log
                var log = new AuditLog 
                {
                    UserID = user.UserID,
                    Action = "CreateEvent",
                    TableName = "Events",
                    RecordID = evt.EventID,
                    Details = $"Created event: {evt.Title}",
                    IPAddress = Request.UserHostAddress,
                    LogDate = DateTime.Now
                };
                db.AuditLogs.Add(log);
                db.SaveChanges();

                return RedirectToAction("Index", "Home");
            }

            ViewBag.VenueID = new SelectList(db.Venues.Where(v => v.IsActive), "VenueID", "VenueName", evt.VenueID);
            return View(evt);
        }

        // POST: Events/Delete/5
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var userEmail = User.Identity.Name;
            var user = db.Users.FirstOrDefault(u => u.Email == userEmail);
            var evt = db.Events.Find(id);

            if (evt == null) return HttpNotFound();

            // Only Organizer (owner) or Admin can delete
            if (user != null && (user.UserID == evt.OrganizerUserID || user.Role == "admin"))
            {
                // Soft Delete
                evt.IsActive = false;
                evt.Status = "Cancelled";
                
                // Audit Log
                var log = new AuditLog 
                {
                    UserID = user.UserID,
                    Action = "DeleteEvent",
                    TableName = "Events",
                    RecordID = evt.EventID,
                    Details = $"Soft deleted event: {evt.Title}",
                    IPAddress = Request.UserHostAddress,
                    LogDate = DateTime.Now
                };
                db.AuditLogs.Add(log);
                
                db.SaveChanges();
            }

            return RedirectToAction("Index", "Home");
        }
    }
}
