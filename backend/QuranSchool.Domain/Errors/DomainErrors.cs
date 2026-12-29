using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Domain.Errors;

public static class DomainErrors
{
    public static class User
    {
        public static readonly Error NotFound = Error.NotFound("User.NotFound", "User not found.");
        public static readonly Error DuplicateUsername = Error.Conflict("User.DuplicateUsername", "Username is already taken.");
        public static readonly Error AlreadyLinked = Error.Conflict("User.AlreadyLinked", "Student is already linked to this parent.");
        public static readonly Error NotLinked = Error.NotFound("User.NotLinked", "Student is not linked to this parent.");
        public static readonly Error ParentNotFound = Error.NotFound("User.ParentNotFound", "Parent not found.");
        public static readonly Error StudentNotFound = Error.NotFound("User.StudentNotFound", "Student not found.");
        public static readonly Error TeacherNotFound = Error.NotFound("User.TeacherNotFound", "Teacher not found.");
        public static readonly Error NotAuthorized = Error.Forbidden("User.NotAuthorized", "You are not authorized to perform this action.");
        public static readonly Error NoDeletionRequest = Error.NotFound("User.NoDeletionRequest", "This user has not asked to delete their account.");
        public static readonly Error InvalidPhoto = Error.Validation("User.InvalidPhoto", "The photo does not exist or cannot be used for this profile.");
        // Not Unauthorized: the login is still valid.
        public static readonly Error WrongPassword = Error.Validation("User.WrongPassword", "The current password is wrong.");
        public static readonly Error EmptyUsername = Error.Validation("User.EmptyUsername", "Username cannot be empty.");
        public static readonly Error EmptyPassword = Error.Validation("User.EmptyPassword", "Password cannot be empty.");
        public static readonly Error ShortPassword = Error.Validation("User.ShortPassword", "The password needs at least 8 characters.");
        public static readonly Error ShortAdminPassword = Error.Validation("User.ShortAdminPassword", "The password of an admin needs at least 12 characters.");
        public static readonly Error EasyPassword = Error.Validation("User.EasyPassword", "This password is too easy to guess. Choose another one, without the name of the person.");
        public static readonly Error EmptyFullName = Error.Validation("User.EmptyFullName", "Full name cannot be empty.");
        public static readonly Error EmptyParentId = Error.Validation("User.EmptyParentId", "Parent ID cannot be empty.");
        public static readonly Error EmptyStudentIdForLink = Error.Validation("User.EmptyStudentIdForLink", "Student ID for linking cannot be empty.");
    }

    public static class Auth
    {
        public static readonly Error InvalidCredentials = Error.Unauthorized("Auth.InvalidCredentials", "Invalid username or password.");
        public static readonly Error TooManyAttempts = Error.TooManyRequests("Auth.TooManyAttempts", "Too many wrong passwords. Wait 15 minutes and try again.");
        public static readonly Error SessionEnded = Error.Unauthorized("Auth.SessionEnded", "The session has ended. Log in again.");
        // Only after the right password, so nobody else learns it.
        public static readonly Error NoAgreement = Error.Unauthorized("Auth.NoAgreement", "This student can no longer log in, because a parent does not agree. Ask a parent or the school.");
    }

    public static class Agreement
    {
        // The same answer for a child of somebody else, so nobody learns that the child exists.
        public static readonly Error NotFound = Error.NotFound("Agreement.NotFound", "This child is not one of your children.");
        public static readonly Error OldText = Error.Conflict("Agreement.OldText", "The text has changed. Update the app and read it again.");
        public static readonly Error UnknownLanguage = Error.Validation("Agreement.UnknownLanguage", "The language of the text must be English or French.");
        public static readonly Error NotTicked = Error.Validation("Agreement.NotTicked", "The parent has to agree for each child.");
        public static readonly Error InvalidChild = Error.Validation("Agreement.InvalidChild", "Give the full name of each child, up to 100 characters.");
        public static readonly Error InvalidCount = Error.Validation("Agreement.InvalidCount", "Agree for 1 to 10 children at a time.");
        public static readonly Error AlreadyAgreed = Error.Conflict("Agreement.AlreadyAgreed", "You already agreed for this child.");
        public static readonly Error NotAgreed = Error.Conflict("Agreement.NotAgreed", "There is no agreement for this child to withdraw.");
        public static readonly Error Required = Error.Validation("Agreement.Required", "A parent must agree in the app before this student gets an account.");
        public static readonly Error AccountExists = Error.Conflict("Agreement.AccountExists", "This child already has an account.");
    }

    public static class Class
    {
        public static readonly Error NotFound = Error.NotFound("Class.NotFound", "Class not found.");
        public static readonly Error DuplicateName = Error.Conflict("Class.DuplicateName", "A class with this name already exists.");
        public static readonly Error EmptyName = Error.Validation("Class.EmptyName", "Class name cannot be empty.");
    }

    public static class Subject
    {
        public static readonly Error NotFound = Error.NotFound("Subject.NotFound", "Subject not found.");
        public static readonly Error DuplicateName = Error.Conflict("Subject.DuplicateName", "A subject with this name already exists.");
        public static readonly Error EmptyName = Error.Validation("Subject.EmptyName", "Subject name cannot be empty.");
    }

    public static class Allocation
    {
        public static readonly Error NotFound = Error.NotFound("Allocation.NotFound", "Allocation not found.");
        public static readonly Error Duplicate = Error.Conflict("Allocation.Duplicate", "This teacher is already allocated to this class and subject.");
        public static readonly Error EmptyTeacherId = Error.Validation("Allocation.EmptyTeacherId", "Teacher ID cannot be empty.");
        public static readonly Error EmptyClassId = Error.Validation("Allocation.EmptyClassId", "Class ID cannot be empty.");
        public static readonly Error EmptySubjectId = Error.Validation("Allocation.EmptySubjectId", "Subject ID cannot be empty.");
    }

    public static class Enrollment
    {
        public static readonly Error NotFound = Error.NotFound("Enrollment.NotFound", "Enrollment not found.");
        public static readonly Error Duplicate = Error.Conflict("Enrollment.Duplicate", "Student is already enrolled in this class.");
        public static readonly Error EmptyStudentId = Error.Validation("Enrollment.EmptyStudentId", "Student ID cannot be empty.");
        public static readonly Error EmptyClassId = Error.Validation("Enrollment.EmptyClassId", "Class ID cannot be empty.");
    }

    public static class Assignment
    {
        public static readonly Error NotFound = Error.NotFound("Assignment.NotFound", "Assignment not found.");
        public static readonly Error PastDueDate = Error.Validation("Assignment.PastDueDate", "The submission deadline has passed.");
        public static readonly Error EmptyTitle = Error.Validation("Assignment.EmptyTitle", "Assignment title cannot be empty.");
        public static readonly Error EmptyAllocationId = Error.Validation("Assignment.EmptyAllocationId", "Allocation ID cannot be empty.");
        public static readonly Error InvalidFiles = Error.Validation("Assignment.InvalidFiles", "A file does not exist or was already used.");
    }

    public static class Submission
    {
        public static readonly Error NotFound = Error.NotFound("Submission.NotFound", "Submission not found.");
        public static readonly Error AlreadySubmitted = Error.Conflict("Submission.AlreadySubmitted", "You have already submitted this assignment.");
        public static readonly Error AlreadyGraded = Error.Conflict("Submission.AlreadyGraded", "A graded answer can no longer be deleted.");
        public static readonly Error EmptyAssignmentId = Error.Validation("Submission.EmptyAssignmentId", "Assignment ID cannot be empty.");
        public static readonly Error EmptyStudentId = Error.Validation("Submission.EmptyStudentId", "Student ID cannot be empty.");
        public static readonly Error EmptyAnswer = Error.Validation("Submission.EmptyAnswer", "Add a written answer or at least one file.");
        public static readonly Error NotEnrolled = Error.Forbidden("Submission.NotEnrolled", "You are not enrolled in the class of this assignment.");
        public static readonly Error InvalidFiles = Error.Validation("Submission.InvalidFiles", "One or more files do not exist, are not yours, or were already submitted.");
        public static readonly Error InvalidGrade = Error.Validation("Submission.InvalidGrade", "Grade must be between 0 and 100.");
    }

    public static class File
    {
        public static readonly Error NotFound = Error.NotFound("File.NotFound", "File not found.");
        public static readonly Error Empty = Error.Validation("File.Empty", "The file is empty.");
        public static readonly Error TooLarge = Error.Validation("File.TooLarge", "The file is larger than 10 MB.");
        public static readonly Error QuotaExceeded = Error.Validation("File.QuotaExceeded", "You have used all your space for files.");
        public static readonly Error StorageFull = Error.Validation("File.StorageFull", "The school has no space left for files. Tell the school office.");
        public static readonly Error InvalidType = Error.Validation("File.InvalidType", "Only PDF, JPG and PNG files are allowed.");
        public static readonly Error EmptyOwnerId = Error.Validation("File.EmptyOwnerId", "Owner ID cannot be empty.");
        public static readonly Error EmptyName = Error.Validation("File.EmptyName", "File name cannot be empty.");
    }

    public static class Lesson
    {
        public static readonly Error NotFound = Error.NotFound("Lesson.NotFound", "Lesson not found.");
        public static readonly Error EmptyAllocationId = Error.Validation("Lesson.EmptyAllocationId", "Allocation ID cannot be empty.");
        public static readonly Error InvalidTime = Error.Validation("Lesson.InvalidTime", "A lesson must end after it starts.");
    }

    public static class News
    {
        public static readonly Error NotFound = Error.NotFound("News.NotFound", "News not found.");
        public static readonly Error EmptyTitle = Error.Validation("News.EmptyTitle", "News title cannot be empty.");
        public static readonly Error EmptyContent = Error.Validation("News.EmptyContent", "News content cannot be empty.");
        public static readonly Error InvalidImage = Error.Validation("News.InvalidImage", "The image does not exist or cannot be used for news.");
    }

    public static class AttendanceSession
    {
        public static readonly Error NotFound = Error.NotFound("AttendanceSession.NotFound", "Attendance session not found.");
        public static readonly Error EmptyAllocationId = Error.Validation("AttendanceSession.EmptyAllocationId", "Allocation ID cannot be empty.");
        public static readonly Error InvalidDate = Error.Validation("AttendanceSession.InvalidDate", "Invalid session date.");
    }

    public static class AttendanceRecord
    {
        public static readonly Error NotFound = Error.NotFound("AttendanceRecord.NotFound", "Attendance record not found.");
        public static readonly Error EmptySessionId = Error.Validation("AttendanceRecord.EmptySessionId", "Attendance session ID cannot be empty.");
        public static readonly Error EmptyStudentId = Error.Validation("AttendanceRecord.EmptyStudentId", "Student ID cannot be empty.");
        public static readonly Error NotEnrolled = Error.Validation("AttendanceRecord.NotEnrolled", "A student is not in the class of this group.");
    }
}
