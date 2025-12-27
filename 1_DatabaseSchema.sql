------------------------------------------------------------
-- 0) DATABASE RESET
------------------------------------------------------------
IF DB_ID('PaslaDb') IS NOT NULL
BEGIN
    ALTER DATABASE PaslaDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE PaslaDb;
END;
GO

CREATE DATABASE PaslaDb;
GO

USE PaslaDb;
GO

------------------------------------------------------------
-- 1) TABLES (PK, FK, CHECK, Identity, Default Dates)
------------------------------------------------------------

-- 1.1 USERS
CREATE TABLE Users (
    UserID           INT IDENTITY(1,1) PRIMARY KEY,
    Name             NVARCHAR(100) NOT NULL,
    Email            NVARCHAR(255) NOT NULL UNIQUE,
    PasswordHash     NVARCHAR(255) NOT NULL,
    Role             NVARCHAR(20)  NOT NULL CHECK (Role IN ('admin','organizer','user')),
    PhoneNumber      NVARCHAR(20)  NULL, -- New: Contact info
    ProfileImageURL  NVARCHAR(500) NULL, -- New: Profile picture
    IsActive         BIT           NOT NULL DEFAULT 1, -- New: Soft delete
    RegistrationDate DATETIME2     NOT NULL DEFAULT SYSDATETIME()
);
GO

-- 1.2 VENUES
CREATE TABLE Venues (
    VenueID        INT IDENTITY(1,1) PRIMARY KEY,
    VenueName      NVARCHAR(200) NOT NULL,
    City           NVARCHAR(100) NOT NULL,
    AddressLine    NVARCHAR(300) NULL,
    MaxCapacity    INT NOT NULL CHECK (MaxCapacity >= 0),
    IsActive       BIT NOT NULL DEFAULT 1, -- New: Soft delete
    CreatedAt      DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    LastModifiedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
GO

-- 1.3 EVENTS
CREATE TABLE Events (
    EventID         INT IDENTITY(1,1) PRIMARY KEY,
    OrganizerUserID INT NOT NULL,
    VenueID         INT NOT NULL,
    Title           NVARCHAR(200) NOT NULL,
    Description     NVARCHAR(MAX) NULL,
    Category        NVARCHAR(50)  NULL,
    EventDate       DATETIME2     NOT NULL,
    TicketCapacity  INT           NOT NULL CHECK (TicketCapacity >= 0),
    Price           DECIMAL(10,2) NOT NULL DEFAULT 0,
    Status          NVARCHAR(20)  NOT NULL DEFAULT 'Published' CHECK (Status IN ('Draft','Published','Cancelled','Completed')), -- New: Event workflow
    ImageURL        NVARCHAR(500) NULL, -- New: Event banner
    IsActive        BIT           NOT NULL DEFAULT 1, -- New: Soft delete
    CreatedAt       DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    SoldTicketCount INT           NOT NULL DEFAULT 0,
    CONSTRAINT FK_Events_OrganizerUser FOREIGN KEY (OrganizerUserID) REFERENCES Users(UserID),
    CONSTRAINT FK_Events_Venues        FOREIGN KEY (VenueID) REFERENCES Venues(VenueID)
);
GO

-- 1.4 TICKETS
CREATE TABLE Tickets (
    TicketID       INT IDENTITY(1,1) PRIMARY KEY,
    EventID        INT NOT NULL,
    UserID         INT NOT NULL,
    Code           NVARCHAR(50) NOT NULL UNIQUE,
    Status         NVARCHAR(20) NOT NULL CHECK (Status IN ('Active','PendingTransfer','Transferred','Canceled')),
    IsActive       BIT          NOT NULL DEFAULT 1, -- New: Soft delete
    LastModifiedAt DATETIME2    NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Tickets_Events FOREIGN KEY (EventID) REFERENCES Events(EventID),
    CONSTRAINT FK_Tickets_Users  FOREIGN KEY (UserID) REFERENCES Users(UserID)
);
GO

-- 1.5 TRANSFERS
CREATE TABLE Transfers (
    TransferID   INT IDENTITY(1,1) PRIMARY KEY,
    TicketID     INT NOT NULL,
    SenderID     INT NOT NULL,
    ReceiverID   INT NOT NULL,
    Status       NVARCHAR(20) NOT NULL CHECK (Status IN ('Pending','Accepted','Rejected','Expired')),
    TransferDate DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Transfers_Tickets         FOREIGN KEY (TicketID) REFERENCES Tickets(TicketID),
    CONSTRAINT FK_Transfers_Sender          FOREIGN KEY (SenderID) REFERENCES Users(UserID),
    CONSTRAINT FK_Transfers_Receiver        FOREIGN KEY (ReceiverID) REFERENCES Users(UserID),
    CONSTRAINT CK_Transfers_SenderReceiver  CHECK (SenderID <> ReceiverID)
);
GO

-- 1.6 PAYMENTS
CREATE TABLE Payments (
    PaymentID     INT IDENTITY(1,1) PRIMARY KEY,
    TicketID      INT NOT NULL,
    UserID        INT NOT NULL,
    Amount        DECIMAL(10,2) NOT NULL CHECK (Amount >= 0),
    TransactionID NVARCHAR(100) NULL, -- New: Bank transaction ref
    PaymentMethod NVARCHAR(50)  NOT NULL DEFAULT 'CreditCard', -- New: Method
    PaymentDate   DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Payments_Tickets FOREIGN KEY (TicketID) REFERENCES Tickets(TicketID),
    CONSTRAINT FK_Payments_Users   FOREIGN KEY (UserID) REFERENCES Users(UserID)
);
GO

-- 1.7 NOTIFICATIONS
CREATE TABLE Notifications (
    NotificationID   INT IDENTITY(1,1) PRIMARY KEY,
    UserID           INT NOT NULL,
    Message          NVARCHAR(400) NOT NULL,
    NotificationDate DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    IsRead           BIT           NOT NULL DEFAULT 0,
    CONSTRAINT FK_Notifications_Users FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);
GO

-- 1.8 AUDIT LOGS (NEW TABLE)
CREATE TABLE AuditLogs (
    LogID        INT IDENTITY(1,1) PRIMARY KEY,
    UserID       INT NULL, -- Nullable if system action
    Action       NVARCHAR(100) NOT NULL, -- e.g., 'Login', 'UpdateEvent'
    TableName    NVARCHAR(100) NULL,
    RecordID     INT NULL, -- Affected record ID
    Details      NVARCHAR(MAX) NULL, -- JSON or text details
    IPAddress    NVARCHAR(50) NULL,
    LogDate      DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_AuditLogs_Users FOREIGN KEY (UserID) REFERENCES Users(UserID)
);
GO

------------------------------------------------------------
-- 2) INDEX / VIEW (en az 2 object şartı için iyi)
------------------------------------------------------------

-- 2.1 Aynı ticket için aynı anda sadece 1 Pending transfer (filtered unique index)
CREATE UNIQUE INDEX IX_Transfers_OnePendingPerTicket
    ON Transfers(TicketID)
    WHERE Status = 'Pending';
GO

-- 2.2 FK index’leri (performans için)
CREATE INDEX IX_Events_VenueID       ON Events(VenueID);
CREATE INDEX IX_Events_OrganizerUser ON Events(OrganizerUserID);
CREATE INDEX IX_Tickets_EventID      ON Tickets(EventID);
CREATE INDEX IX_Tickets_UserID       ON Tickets(UserID);
CREATE INDEX IX_Payments_UserID      ON Payments(UserID);
GO

-- 2.3 View: Kullanıcının aktif biletleri (Event + Venue bilgisi ile)
CREATE VIEW v_UserActiveTickets
AS
SELECT
    u.UserID,
    u.Name AS UserName,
    t.TicketID,
    t.Code AS TicketCode,
    e.EventID,
    e.Title AS EventTitle,
    e.EventDate,
    v.VenueName,
    v.City
FROM Tickets t
JOIN Users  u ON t.UserID  = u.UserID
JOIN Events e ON t.EventID = e.EventID
JOIN Venues v ON e.VenueID = v.VenueID
WHERE t.Status = 'Active';
GO

------------------------------------------------------------
-- 3) TRIGGERS (Auto modification time + Derived attribute)
------------------------------------------------------------

-- 3.1 Ticket değişince LastModifiedAt güncelle
CREATE TRIGGER TR_Tickets_SetLastModified
ON Tickets
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE t
    SET LastModifiedAt = SYSDATETIME()
    FROM Tickets t
    INNER JOIN inserted i ON t.TicketID = i.TicketID;
END;
GO

-- 3.2 Venue değişince LastModifiedAt güncelle (auto-set modification time)
CREATE TRIGGER TR_Venues_SetLastModified
ON Venues
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE v
    SET LastModifiedAt = SYSDATETIME()
    FROM Venues v
    INNER JOIN inserted i ON v.VenueID = i.VenueID;
END;
GO

-- 3.3 Payment insert olunca Events.SoldTicketCount artır (derived attribute)
CREATE TRIGGER TR_Payments_UpdateSoldTickets
ON Payments
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH cte AS (
        SELECT t.EventID, COUNT(*) AS Cnt
        FROM inserted p
        JOIN Tickets t ON p.TicketID = t.TicketID
        GROUP BY t.EventID
    )
    UPDATE e
    SET SoldTicketCount = e.SoldTicketCount + c.Cnt
    FROM Events e
    JOIN cte c ON e.EventID = c.EventID;
END;
GO

------------------------------------------------------------
-- 4) SAMPLE DATA (>=10 rows per main table)
------------------------------------------------------------

-- 4.1 Users (10)
INSERT INTO Users (Name, Email, PasswordHash, Role) VALUES
(N'Ali Yilmaz',    N'ali@example.com',    N'hash1',  'user'),
(N'Ayse Demir',    N'ayse@example.com',   N'hash2',  'user'),
(N'Mehmet Kaya',   N'mehmet@example.com', N'hash3',  'organizer'),
(N'Zeynep Arslan', N'zeynep@example.com', N'hash4',  'organizer'),
(N'Can Yildiz',    N'can@example.com',    N'hash5',  'user'),
(N'Elif Kurt',     N'elif@example.com',   N'hash6',  'user'),
(N'Burak Acar',    N'burak@example.com',  N'hash7',  'user'),
(N'Deniz Polat',   N'deniz@example.com',  N'hash8',  'user'),
(N'Derya Sari',    N'derya@example.com',  N'hash9',  'admin'),
(N'Mert Gunes',    N'mert@example.com',   N'hash10', 'user');
GO

-- 4.2 Venues (10)
INSERT INTO Venues (VenueName, City, AddressLine, MaxCapacity) VALUES
(N'Ankara Arena',        N'Ankara',   N'Yenimahalle', 20000),
(N'19 Mayis Stadium',    N'Samsun',   N'İlkadım',     33000),
(N'Jazz Club Ankara',    N'Ankara',   N'Çankaya',     250),
(N'City Theater',        N'Ankara',   N'Kızılay',     800),
(N'TEDU Main Hall',      N'Ankara',   N'TEDU Campus', 1200),
(N'Sports Hall',         N'Ankara',   N'Keçiören',    5000),
(N'Comedy Club',         N'Ankara',   N'Tunalı',      300),
(N'Opera House',         N'Ankara',   N'Ulus',        1500),
(N'Open Air Stage',      N'Istanbul', N'Harbiye',     5000),
(N'E-Sports Arena',      N'Istanbul', N'Kadıköy',     2000);
GO

-- 4.3 Events (10)  OrganizerUserID: (3,4) organizer; VenueID: 1..10
INSERT INTO Events (OrganizerUserID, VenueID, Title, EventDate, TicketCapacity) VALUES
(3, 1,  N'Rock Concert Ankara',  '2025-12-10 20:00', 100),
(4, 2,  N'Football Match Derby', '2025-12-20 19:00', 500),
(3, 3,  N'Jazz Night',           '2025-11-30 21:00', 60),
(4, 4,  N'Theater Play',         '2025-12-05 20:30', 120),
(3, 5,  N'Tech Conference',      '2026-03-01 09:00', 300),
(4, 6,  N'Basketball Game',      '2025-12-15 18:30', 200),
(3, 7,  N'Stand-up Show',        '2025-12-22 21:00', 80),
(4, 8,  N'Classical Concert',    '2025-12-18 20:00', 150),
(3, 9,  N'Indie Festival',       '2025-08-01 16:00', 400),
(4, 10, N'Esports Tournament',   '2026-01-10 10:00', 250);
GO

-- 4.4 Tickets (12)
INSERT INTO Tickets (EventID, UserID, Code, Status) VALUES
(1, 2,  N'E1-T1-U2',  'Active'),
(1, 3,  N'E1-T2-U3',  'Active'),
(1, 4,  N'E1-T3-U4',  'Active'),
(2, 2,  N'E2-T1-U2',  'Active'),
(2, 5,  N'E2-T2-U5',  'PendingTransfer'),
(3, 6,  N'E3-T1-U6',  'Active'),
(3, 7,  N'E3-T2-U7',  'Active'),
(4, 8,  N'E4-T1-U8',  'Active'),
(5, 9,  N'E5-T1-U9',  'Active'),
(6, 10, N'E6-T1-U10', 'Active'),
(7, 2,  N'E7-T1-U2',  'Active'),
(8, 3,  N'E8-T1-U3',  'Active');
GO

-- 4.5 Payments (10)  (initial purchase)
INSERT INTO Payments (TicketID, UserID, Amount) VALUES
(1, 2,  150.00),
(2, 3,  150.00),
(3, 4,  150.00),
(4, 2,  200.00),
(5, 5,  200.00),
(6, 6,  120.00),
(7, 7,  120.00),
(8, 8,  80.00),
(9, 9,  300.00),
(10,10, 180.00);
GO

-- 4.6 Transfers (10)
INSERT INTO Transfers (TicketID, SenderID, ReceiverID, Status) VALUES
(1, 2, 3, 'Accepted'),
(2, 3, 4, 'Pending'),
(3, 4, 5, 'Rejected'),
(4, 2, 6, 'Accepted'),
(5, 5, 7, 'Expired'),
(6, 6, 2, 'Accepted'),
(7, 7, 3, 'Pending'),
(8, 8, 9, 'Accepted'),
(9, 9, 1, 'Rejected'),
(10,10,2, 'Accepted');
GO

-- 4.7 Notifications (10+)  (weak entity)
INSERT INTO Notifications (UserID, Message, IsRead) VALUES
(2,  N'Your ticket purchase was successful.', 1),
(3,  N'You received a transfer request.', 0),
(4,  N'Your transfer was rejected.', 0),
(5,  N'Ticket transfer expired.', 1),
(6,  N'Event reminder: Jazz Night is tomorrow.', 0),
(7,  N'Event reminder: Jazz Night is tomorrow.', 0),
(8,  N'Reminder: Theater Play starts soon.', 0),
(9,  N'Registration confirmed for Tech Conference.', 1),
(10, N'Reminder: Basketball Game tip-off soon.', 0),
(1,  N'Event reminder: Esports Tournament is coming.', 0),
(2,  N'Transfer accepted notification.', 0);
GO

------------------------------------------------------------
-- 5) QUICK DEMO QUERIES
------------------------------------------------------------

-- View demo
SELECT TOP 20 * FROM v_UserActiveTickets;

-- Derived attribute demo
SELECT EventID, Title, TicketCapacity, SoldTicketCount
FROM Events
ORDER BY EventID;

-- Relationship demo: Event + Venue + Organizer
SELECT TOP 10
    e.EventID, e.Title, e.EventDate,
    u.Name AS OrganizerName,
    v.VenueName, v.City
FROM Events e
JOIN Users u  ON e.OrganizerUserID = u.UserID
JOIN Venues v ON e.VenueID = v.VenueID
ORDER BY e.EventID;
GO
