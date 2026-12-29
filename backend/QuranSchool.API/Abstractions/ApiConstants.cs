namespace QuranSchool.API.Abstractions;

public static class ApiRoutes
{
    private const string Base = "api";

    public static class Auth
    {
        public const string BaseRoute = $"{Base}/auth";
        public const string Login = "login";
        public const string Refresh = "refresh";
        public const string Logout = "logout";
    }

    public static class Users
    {
        public const string BaseRoute = $"{Base}/users";
        public const string Register = "register";
        public const string LinkStudent = "{parentId}/students";
        public const string UnlinkStudent = "{parentId}/students/{studentId}";
        public const string DeletionRequests = "deletion-requests";
        public const string AcceptDeletion = "{userId}/deletion-request/accept";
        public const string RejectDeletion = "{userId}/deletion-request/reject";
    }

    public static class Profile
    {
        public const string BaseRoute = $"{Base}/profile";
        public const string Photo = "photo";
        public const string Password = "password";
        public const string DeletionRequest = "deletion-request";
    }

    public static class Classes
    {
        public const string BaseRoute = $"{Base}/classes";
        public const string My = "my";
    }

    public static class Subjects
    {
        public const string BaseRoute = $"{Base}/subjects";
    }

    public static class Allocations
    {
        public const string BaseRoute = $"{Base}/allocations";
        public const string My = "my";
    }

    public static class Enrollments
    {
        public const string BaseRoute = $"{Base}/enrollments";
    }

    public static class Assignments
    {
        public const string BaseRoute = $"{Base}/assignments";
        public const string My = "my";
        public const string Teaching = "teaching";
    }

    public static class Submissions
    {
        public const string BaseRoute = $"{Base}/submissions";
        public const string Grade = "{id}/grade";
        public const string ByAssignment = "assignment/{assignmentId}";
        public const string ByGroup = "group/{allocationId}";
    }

    public static class Attendance
    {
        public const string BaseRoute = $"{Base}/attendance";
        public const string Mark = "mark";
        public const string ByGroup = "group/{allocationId}";
        public const string My = "my";
    }

    public static class Lessons
    {
        public const string BaseRoute = $"{Base}/lessons";
        public const string My = "my";
    }

    public static class Dashboard
    {
        public const string BaseRoute = $"{Base}/dashboard";
    }

    public static class Activity
    {
        public const string BaseRoute = $"{Base}/activity";
    }

    public static class News
    {
        public const string BaseRoute = $"{Base}/news";
    }

    public static class Parents
    {
        public const string BaseRoute = $"{Base}/parents";
        public const string Children = "children";
        public const string ChildAssignments = "children/{studentId}/assignments";
        public const string ChildAttendance = "children/{studentId}/attendance";
        public const string Agreements = "agreements";
        public const string RefuseAgreement = "agreements/refuse";
        public const string WithdrawAgreement = "agreements/{agreementId:guid}/withdraw";
    }

    public static class Agreements
    {
        public const string BaseRoute = $"{Base}/agreements";
    }

    public static class Files
    {
        public const string BaseRoute = $"{Base}/files";
        public const string Upload = "upload";
        public const string Download = "{fileId:guid}";
    }
}

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Teacher = "Teacher";
    public const string Student = "Student";
    public const string Parent = "Parent";
    public const string TeacherOrAdmin = "Teacher,Admin";
    public const string StudentOrTeacher = "Student,Teacher";
    public const string StudentTeacherOrParent = "Student,Teacher,Parent";
}
