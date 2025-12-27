using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;

namespace Pasla.Models
{
    // 1.1 USERS
    [Table("Users")]
    public class User
    {
        [Key]
        public int UserID { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [Required]
        [StringLength(255)]
        public string Email { get; set; }

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; }

        [Required]
        [StringLength(20)]
        public string Role { get; set; } // 'admin','organizer','user'

        [StringLength(20)]
        public string PhoneNumber { get; set; }

        [StringLength(500)]
        public string ProfileImageURL { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime RegistrationDate { get; set; } = DateTime.Now;

        // Navigation Properties
        public virtual ICollection<Event> OrganizedEvents { get; set; }
        public virtual ICollection<Ticket> Tickets { get; set; }
    }

    // 1.2 VENUES
    [Table("Venues")]
    public class Venue
    {
        [Key]
        public int VenueID { get; set; }

        [Required]
        [StringLength(200)]
        public string VenueName { get; set; }

        [Required]
        [StringLength(100)]
        public string City { get; set; }

        [StringLength(300)]
        public string AddressLine { get; set; }

        public int MaxCapacity { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime LastModifiedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        public virtual ICollection<Event> Events { get; set; }
    }

    // 1.3 EVENTS
    [Table("Events")]
    public class Event
    {
        [Key]
        public int EventID { get; set; }

        public int OrganizerUserID { get; set; }

        public int VenueID { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; }

        public string Description { get; set; } // Optional description

        [StringLength(50)]
        public string Category { get; set; }

        public DateTime EventDate { get; set; }

        public int TicketCapacity { get; set; }

        public decimal Price { get; set; }
        
        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Published"; // 'Draft','Published','Cancelled','Completed'

        [StringLength(500)]
        public string ImageURL { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int SoldTicketCount { get; set; }

        // Navigation Properties
        [ForeignKey("OrganizerUserID")]
        public virtual User Organizer { get; set; }

        [ForeignKey("VenueID")]
        public virtual Venue Venue { get; set; }

        public virtual ICollection<Ticket> Tickets { get; set; }
    }

    // 1.4 TICKETS
    [Table("Tickets")]
    public class Ticket
    {
        [Key]
        public int TicketID { get; set; }

        public int EventID { get; set; }

        public int UserID { get; set; } // Owner

        [Required]
        [StringLength(50)]
        public string Code { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } // 'Active','PendingTransfer','Transferred','Canceled'

        public bool IsActive { get; set; } = true;

        public DateTime LastModifiedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        [ForeignKey("EventID")]
        public virtual Event Event { get; set; }

        [ForeignKey("UserID")]
        public virtual User Owner { get; set; }

        public virtual ICollection<Transfer> Transfers { get; set; }
        public virtual ICollection<Payment> Payments { get; set; }
    }

    // 1.5 TRANSFERS
    [Table("Transfers")]
    public class Transfer
    {
        [Key]
        public int TransferID { get; set; }

        public int TicketID { get; set; }

        public int SenderID { get; set; }

        public int ReceiverID { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } // 'Pending','Accepted','Rejected','Expired'

        public DateTime TransferDate { get; set; } = DateTime.Now;

        // Navigation Properties
        [ForeignKey("TicketID")]
        public virtual Ticket Ticket { get; set; }

        [ForeignKey("SenderID")]
        public virtual User Sender { get; set; }

        [ForeignKey("ReceiverID")]
        public virtual User Receiver { get; set; }
    }

    // 1.6 PAYMENTS
    [Table("Payments")]
    public class Payment
    {
        [Key]
        public int PaymentID { get; set; }

        public int TicketID { get; set; }

        public int UserID { get; set; } // Payer

        public decimal Amount { get; set; }

        [StringLength(100)]
        public string TransactionID { get; set; }

        [Required]
        [StringLength(50)]
        public string PaymentMethod { get; set; } = "CreditCard";

        public DateTime PaymentDate { get; set; } = DateTime.Now;

        // Navigation Properties
        [ForeignKey("TicketID")]
        public virtual Ticket Ticket { get; set; }

        [ForeignKey("UserID")]
        public virtual User Payer { get; set; }
    }

    // 1.7 NOTIFICATIONS
    [Table("Notifications")]
    public class Notification
    {
        [Key]
        public int NotificationID { get; set; }

        public int UserID { get; set; }

        [Required]
        [StringLength(400)]
        public string Message { get; set; }

        public DateTime NotificationDate { get; set; } = DateTime.Now;

        public bool IsRead { get; set; }

        // Navigation Properties
        [ForeignKey("UserID")]
        public virtual User User { get; set; }
    }

    // 1.8 AUDIT LOGS
    [Table("AuditLogs")]
    public class AuditLog
    {
        [Key]
        public int LogID { get; set; }

        public int? UserID { get; set; }

        [Required]
        [StringLength(100)]
        public string Action { get; set; }

        [StringLength(100)]
        public string TableName { get; set; }

        public int? RecordID { get; set; }

        public string Details { get; set; }

        [StringLength(50)]
        public string IPAddress { get; set; }

        public DateTime LogDate { get; set; } = DateTime.Now;

        [ForeignKey("UserID")]
        public virtual User User { get; set; }
    }

    // DbContext
    public class PaslaDBEntities : DbContext
    {
        public PaslaDBEntities() : base("name=PaslaDBConnection")
        {
        }

        public virtual DbSet<User> Users { get; set; }
        public virtual DbSet<Venue> Venues { get; set; }
        public virtual DbSet<Event> Events { get; set; }
        public virtual DbSet<Ticket> Tickets { get; set; }
        public virtual DbSet<Transfer> Transfers { get; set; }
        public virtual DbSet<Payment> Payments { get; set; }
        public virtual DbSet<Notification> Notifications { get; set; }
        public virtual DbSet<AuditLog> AuditLogs { get; set; }
    }
}
