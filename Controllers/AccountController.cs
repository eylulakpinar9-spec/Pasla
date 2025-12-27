using System;
using System.Linq;
using System.Web.Mvc;
using System.Web.Security;
using Pasla.Models;
using System.Data.Entity;

namespace Pasla.Controllers
{
    public class AccountController : Controller
    {
        private PaslaDBEntities db = new PaslaDBEntities();

        // GET: Account/Login
        public ActionResult Login()
        {
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string email, string password)
        {
            // Note: In a real app, use hashed password comparison!
            var user = db.Users.FirstOrDefault(u => u.Email == email && u.PasswordHash == password && u.IsActive);
            
            if (user != null)
            {
                FormsAuthentication.SetAuthCookie(user.Email, false);

                // Audit Log
                var log = new AuditLog 
                {
                    UserID = user.UserID,
                    Action = "Login",
                    TableName = "Users",
                    RecordID = user.UserID,
                    Details = "User logged in",
                    IPAddress = Request.UserHostAddress,
                    LogDate = DateTime.Now
                };
                db.AuditLogs.Add(log);
                db.SaveChanges();

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Invalid email or password.");
            return View();
        }

        // GET: Account/Register
        public ActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(string name, string email, string password, string role)
        {
            if (db.Users.Any(u => u.Email == email))
            {
                ModelState.AddModelError("", "Email already exists.");
                return View();
            }

            var newUser = new User
            {
                Name = name,
                Email = email,
                PasswordHash = password, // In production, hash this!
                Role = string.IsNullOrEmpty(role) ? "user" : role, // Default to user
                RegistrationDate = DateTime.Now,
                IsActive = true,
                ProfileImageURL = "https://via.placeholder.com/150" // Default profile image
            };

            db.Users.Add(newUser);
            db.SaveChanges();

            // Audit Log
            var log = new AuditLog 
            {
                UserID = newUser.UserID,
                Action = "Register",
                TableName = "Users",
                RecordID = newUser.UserID,
                Details = "New user registered",
                IPAddress = Request.UserHostAddress,
                LogDate = DateTime.Now
            };
            db.AuditLogs.Add(log);
            db.SaveChanges();

            // Auto login after register
            FormsAuthentication.SetAuthCookie(newUser.Email, false);
            return RedirectToAction("Index", "Home");
        }

        // GET: Account/Logout
        public ActionResult Logout()
        {
            // Optional: Log logout if we can identify user before signout
            var email = User.Identity.Name;
            var user = db.Users.FirstOrDefault(u => u.Email == email);
            if(user != null) {
                var log = new AuditLog {
                    UserID = user.UserID,
                    Action = "Logout",
                    Details = "User logged out",
                    LogDate = DateTime.Now,
                    IPAddress = Request.UserHostAddress
                };
                db.AuditLogs.Add(log);
                db.SaveChanges();
            }

            FormsAuthentication.SignOut();
            return RedirectToAction("Index", "Home");
        }

        // GET: Account/Profile
        [Authorize]
        public ActionResult Profile()
        {
            var userEmail = User.Identity.Name;
            // Include related data
            var user = db.Users.Include(u => u.Tickets.Select(t => t.Event))
                               .FirstOrDefault(u => u.Email == userEmail);
            return View(user);
        }
    }
}
