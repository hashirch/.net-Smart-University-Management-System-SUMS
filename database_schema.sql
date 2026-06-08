-- =========================================================================
-- Smart University Management System - Database Schema Script
-- Target Database Engine: SQL Server
-- =========================================================================

CREATE DATABASE SmartAttendanceDb;
GO

USE SmartAttendanceDb;
GO

-- 1. Create Roles Table
CREATE TABLE Roles (
    Id INT PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE
);

-- 2. Create Users Table
CREATE TABLE Users (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    FullName NVARCHAR(100) NOT NULL,
    Phone NVARCHAR(20) NULL,
    RoleId INT NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    RefreshToken NVARCHAR(500) NULL,
    RefreshTokenExpiry DATETIME NULL,
    CreatedAt DATETIME NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME NULL,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES Roles(Id) ON DELETE NO ACTION
);

-- 3. Create Departments Table
CREATE TABLE Departments (
    DepartmentId INT IDENTITY(1,1) PRIMARY KEY,
    DepartmentName NVARCHAR(100) NOT NULL,
    DepartmentCode NVARCHAR(20) NOT NULL UNIQUE,
    Description NVARCHAR(500) NULL
);

-- 4. Create Programs Table
CREATE TABLE Programs (
    ProgramId INT IDENTITY(1,1) PRIMARY KEY,
    ProgramName NVARCHAR(100) NOT NULL,
    Duration INT NOT NULL,
    DepartmentId INT NOT NULL,
    CONSTRAINT FK_Programs_Departments FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId) ON DELETE CASCADE
);

-- 5. Create Students Table
CREATE TABLE Students (
    StudentId INT PRIMARY KEY, -- Primary Key and Foreign Key linked to Users.Id
    RollNumber NVARCHAR(50) NOT NULL UNIQUE,
    Semester INT NOT NULL,
    ProgramId INT NOT NULL,
    DepartmentId INT NOT NULL,
    CONSTRAINT FK_Students_Users FOREIGN KEY (StudentId) REFERENCES Users(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Students_Programs FOREIGN KEY (ProgramId) REFERENCES Programs(ProgramId) ON DELETE NO ACTION,
    CONSTRAINT FK_Students_Departments FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId) ON DELETE NO ACTION
);

-- 6. Create Teachers Table
CREATE TABLE Teachers (
    TeacherId INT PRIMARY KEY, -- Primary Key and Foreign Key linked to Users.Id
    DepartmentId INT NOT NULL,
    CONSTRAINT FK_Teachers_Users FOREIGN KEY (TeacherId) REFERENCES Users(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Teachers_Departments FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId) ON DELETE NO ACTION
);

-- 7. Create Courses Table
CREATE TABLE Courses (
    CourseId INT IDENTITY(1,1) PRIMARY KEY,
    CourseCode NVARCHAR(20) NOT NULL UNIQUE,
    CourseName NVARCHAR(100) NOT NULL,
    CreditHours INT NOT NULL,
    TeacherId INT NULL,
    Semester INT NOT NULL,
    CONSTRAINT FK_Courses_Teachers FOREIGN KEY (TeacherId) REFERENCES Teachers(TeacherId) ON DELETE SET NULL
);

-- 8. Create Enrollments Table (Many-to-Many Student-Course)
CREATE TABLE Enrollments (
    EnrollmentId INT IDENTITY(1,1) PRIMARY KEY,
    StudentId INT NOT NULL,
    CourseId INT NOT NULL,
    EnrolledAt DATETIME NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_Student_Course UNIQUE (StudentId, CourseId),
    CONSTRAINT FK_Enrollments_Students FOREIGN KEY (StudentId) REFERENCES Students(StudentId) ON DELETE CASCADE,
    CONSTRAINT FK_Enrollments_Courses FOREIGN KEY (CourseId) REFERENCES Courses(CourseId) ON DELETE CASCADE
);

-- 9. Create AttendanceSessions Table
CREATE TABLE AttendanceSessions (
    SessionId INT IDENTITY(1,1) PRIMARY KEY,
    CourseId INT NOT NULL,
    TeacherId INT NOT NULL,
    SessionDate DATE NOT NULL DEFAULT CAST(GETUTCDATE() AS DATE),
    StartTime TIME NOT NULL,
    EndTime TIME NOT NULL,
    QRToken NVARCHAR(500) NOT NULL UNIQUE,
    ExpiryTime DATETIME NOT NULL,
    Status NVARCHAR(50) NOT NULL DEFAULT 'Active',
    CONSTRAINT FK_AttendanceSessions_Courses FOREIGN KEY (CourseId) REFERENCES Courses(CourseId) ON DELETE CASCADE,
    CONSTRAINT FK_AttendanceSessions_Teachers FOREIGN KEY (TeacherId) REFERENCES Teachers(TeacherId) ON DELETE NO ACTION
);

-- 10. Create AttendanceRecords Table
CREATE TABLE AttendanceRecords (
    AttendanceId INT IDENTITY(1,1) PRIMARY KEY,
    StudentId INT NOT NULL,
    SessionId INT NOT NULL,
    AttendanceDate DATETIME NOT NULL DEFAULT GETUTCDATE(),
    Status NVARCHAR(50) NOT NULL DEFAULT 'Absent',
    CONSTRAINT UQ_Student_Session UNIQUE (StudentId, SessionId),
    CONSTRAINT FK_AttendanceRecords_Students FOREIGN KEY (StudentId) REFERENCES Students(StudentId) ON DELETE CASCADE,
    CONSTRAINT FK_AttendanceRecords_Sessions FOREIGN KEY (SessionId) REFERENCES AttendanceSessions(SessionId) ON DELETE CASCADE
);

-- 11. Create EmailLogs Table
CREATE TABLE EmailLogs (
    EmailLogId INT IDENTITY(1,1) PRIMARY KEY,
    RecipientEmail NVARCHAR(150) NOT NULL,
    Subject NVARCHAR(250) NOT NULL,
    Body NVARCHAR(MAX) NOT NULL,
    SentDate DATETIME NOT NULL DEFAULT GETUTCDATE(),
    Status NVARCHAR(50) NOT NULL,
    ErrorMessage NVARCHAR(MAX) NULL
);

-- 12. Create AuditLogs Table
CREATE TABLE AuditLogs (
    AuditLogId INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NULL,
    Action NVARCHAR(50) NOT NULL,
    TableName NVARCHAR(100) NOT NULL,
    Timestamp DATETIME NOT NULL DEFAULT GETUTCDATE(),
    OldValues NVARCHAR(MAX) NULL,
    NewValues NVARCHAR(MAX) NULL,
    AffectedColumns NVARCHAR(MAX) NULL
);

-- 13. Create SmtpSettings Table
CREATE TABLE SmtpSettings (
    SettingId INT IDENTITY(1,1) PRIMARY KEY,
    Server NVARCHAR(150) NOT NULL,
    Port INT NOT NULL,
    SenderName NVARCHAR(100) NOT NULL,
    SenderEmail NVARCHAR(150) NOT NULL,
    Username NVARCHAR(150) NOT NULL,
    Password NVARCHAR(150) NOT NULL,
    EnableSsl BIT NOT NULL DEFAULT 1
);
GO

-- =========================================================================
-- Create Database Optimization Indexes
-- =========================================================================

CREATE INDEX IX_Users_Role ON Users(RoleId);
CREATE INDEX IX_Students_Program ON Students(ProgramId);
CREATE INDEX IX_Courses_Teacher ON Courses(TeacherId);
CREATE INDEX IX_Enrollments_Course ON Enrollments(CourseId);
CREATE INDEX IX_AttendanceSessions_Course ON AttendanceSessions(CourseId);
CREATE INDEX IX_AttendanceRecords_Session ON AttendanceRecords(SessionId);
CREATE INDEX IX_AttendanceRecords_Student ON AttendanceRecords(StudentId);
GO

-- =========================================================================
-- Seed Essential Roles and Smtp Settings
-- =========================================================================

INSERT INTO Roles (Id, Name) VALUES (1, 'Admin');
INSERT INTO Roles (Id, Name) VALUES (2, 'Teacher');
INSERT INTO Roles (Id, Name) VALUES (3, 'Student');

INSERT INTO SmtpSettings (Server, Port, SenderName, SenderEmail, Username, Password, EnableSsl)
VALUES ('smtp.gmail.com', 587, 'Smart University Management System', 'noreply@smartattendance.com', '', '', 1);
GO
