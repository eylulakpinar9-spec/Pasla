using System;
using System.Linq;
using System.Web.Mvc;
using Pasla.Models;

namespace Pasla.Controllers
{
    public class VenuesController : Controller
    {
        private PaslaDBEntities db = new PaslaDBEntities();

        // GET: Venues/Create
        [Authorize]
        public ActionResult Create()
        {
            var userEmail = User.Identity.Name;
            var user = db.Users.FirstOrDefault(u => u.Email == userEmail);

            if (user == null || user.Role != "organizer")
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // POST: Venues/Create
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Venue venue)
        {
            var userEmail = User.Identity.Name;
            var user = db.Users.FirstOrDefault(u => u.Email == userEmail);

            if (user == null || user.Role != "organizer")
            {
                return RedirectToAction("Index", "Home");
            }

            if (ModelState.IsValid)
            {
                venue.CreatedAt = DateTime.Now;
                venue.LastModifiedAt = DateTime.Now;
                venue.IsActive = true; 

                db.Venues.Add(venue);
                db.SaveChanges(); // Get VenueID

                // Audit Log
                var log = new AuditLog 
                {
                    UserID = user.UserID,
                    Action = "CreateVenue",
                    TableName = "Venues",
                    RecordID = venue.VenueID,
                    Details = $"Created venue: {venue.VenueName}",
                    IPAddress = Request.UserHostAddress,
                    LogDate = DateTime.Now
                };
                db.AuditLogs.Add(log);
                db.SaveChanges();

                return RedirectToAction("Create", "Events"); // Redirect to Create Event after venue
            }

            return View(venue);
        }
    }
}
