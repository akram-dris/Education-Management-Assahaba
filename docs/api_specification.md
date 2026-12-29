# API Specification

## Quran & Islamic Education Management App (MVP)

**Base URL:** `/api`  
**Authentication:** JWT (Bearer Token)

All endpoints except login require:

```
Authorization: Bearer <token>
```

---

## 1. Authentication

### Login

**POST** `/auth/login`

**Body**

```json
{
  "username": "string",
  "password": "string",
  "staySignedIn": false
}
```

**Response**

```json
{
  "token": "jwt",
  "username": "string",
  "fullName": "string",
  "role": "Admin | Teacher | Student | Parent",
  "refreshToken": "string | null"
}
```

The token works for 8 hours. With `staySignedIn` the answer has a refresh token too, but never for admins.
After 5 wrong passwords the answer is `429` with the type `Auth.TooManyAttempts` for 15 minutes.

### Continue a session

**POST** `/auth/refresh` with `{ "refreshToken": "string" }` answers like the login, with a new token and the same
refresh token. It works until 60 days without use, and at most one year. `401` means that the user must log in again.

### Log out

**POST** `/auth/logout` with `{ "refreshToken": "string" }` makes the refresh token useless.

### When sessions end

A new password and a deleted account end all sessions of the user at once. `PUT /profile/password` therefore answers
with a new session, like the login, and also takes `staySignedIn`.

---

## 2. Users (Admin Only)

### Register User

**POST** `/users/register`

```json
{
  "username": "string",
  "password": "string",
  "fullName": "string",
  "role": "Admin | Teacher | Student | Parent"
}
```

---

### Rules for new passwords

They count when an account is made, when an admin sets a password and when people change their own. Older passwords
keep working. The answer is `400` with one of these types:

- `User.ShortPassword`: fewer than 8 characters
- `User.ShortAdminPassword`: fewer than 12 characters, for an admin
- `User.EasyPassword`: a common word with only numbers and signs around it, only numbers, fewer than 4 different
  characters, or one with the username or a name of the person in it

---

### Activity

**GET** `/activity?page=1&pageSize=20` (at most 100)

What the admins added, changed and deleted, the newest first. Each entry has `at`, `adminName`, `action`
(`Added | Changed | Deleted`), `kind` (for example `Person`), `itemId`, `name` and `fields` (the names of the changed
fields, never their values). Entries are saved together with the change, cannot be edited, and are removed after a year.

---

### Get Users

**GET** `/users?role=&searchTerm=&page=1&pageSize=10`

Each user has their `classes` (students), `subjects` (teachers) and `childrenCount` (parents).
The search ignores upper and lower case.

---

### Get User

**GET** `/users/{userId}`

One user with their contact details, `classes`, `groups` (what a teacher gives), `parents` and `children`.

---

### Unlink Student from Parent

**DELETE** `/users/{parentId}/students/{studentId}`

---

### Dashboard (Admin)

**GET** `/dashboard`

How many people, classes, subjects, lessons and open deletion requests there are, and what an admin still has to
set up: `studentsWithoutClass`, `parentsWithoutChildren` and `groupsWithoutTeacher` (the teacher's account was deleted).

---

### Update User

**PUT** `/users/{userId}`

```json
{
  "fullName": "string",
  "password": "string (optional)",
  "email": "string (optional, max 254)",
  "phoneNumber": "string (optional, max 30)",
  "address": "string (optional, max 200)"
}
```

Without a password, the user keeps the current one. See the rules for passwords below.
A contact detail that is missing or `null` keeps its value, and an empty text removes it.

---

### Delete User (Soft Delete)

**DELETE** `/users/{userId}`

---

### Account Deletion Requests

A student, teacher or parent asks, and the account is only deleted when an admin accepts.

- **GET** `/users/deletion-requests`: the open requests, the oldest first
- **POST** `/users/{userId}/deletion-request/accept`: deletes the account (soft delete)
- **POST** `/users/{userId}/deletion-request/reject`: removes the request

---

### My Profile (Any Role)

**GET** `/profile`

The name and contact details of the authenticated user. A detail that is not set is `null`.

```json
{
  "username": "string",
  "fullName": "string",
  "email": "string | null",
  "phoneNumber": "string | null",
  "address": "string | null",
  "photoId": "uuid | null",
  "deletionRequestedAt": "datetime | null"
}
```

The photo itself is at **GET** `/files/{photoId}`.

**PUT** `/profile`

Replaces the contact details. An empty or missing value removes the detail.

```json
{
  "email": "string (optional, max 254)",
  "phoneNumber": "string (optional, max 30)",
  "address": "string (optional, max 200)"
}
```

**PUT** `/profile/photo`

Replaces the photo. Upload the JPG or PNG with `/files/upload` first. `null` removes the photo.

```json
{
  "fileId": "uuid | null"
}
```

- **POST** `/profile/deletion-request` (Student, Teacher or Parent): asks to delete the account
- **DELETE** `/profile/deletion-request` (Student, Teacher or Parent): takes the request back

---

## 3. Parent ↔ Student Relationship (Admin Only)

### Link Student to Parent

**POST** `/users/{parentId}/students`

```json
{
  "studentId": "uuid"
}
```

---

## 4. Academic Structure (Admin Only)

### Classes

**POST** `/classes`
**PUT** `/classes/{classId}`
**DELETE** `/classes/{classId}`

### Subjects

**POST** `/subjects`
**PUT** `/subjects/{subjectId}`
**DELETE** `/subjects/{subjectId}`

---

## 5. Teacher Allocation (Admin Only)

### Assign Teacher to Class & Subject

**POST** `/allocations`
**PUT** `/allocations/{allocationId}`
**DELETE** `/allocations/{allocationId}`

---

## 6. Student Enrollment (Admin Only)

### Enroll Student in Class

**GET** `/enrollments` (which students are in which class)
**POST** `/enrollments`
**DELETE** `/enrollments/{enrollmentId}`

---

## 7. Teacher API

### Get My Teaching Allocations

**GET** `/allocations` (Filtered by authenticated teacher)

---

### Assignments

**POST** `/assignments`
**PUT** `/assignments/{assignmentId}`
**DELETE** `/assignments/{assignmentId}`

---

### View Assignment Submissions

**GET** `/submissions/assignment/{assignmentId}`

Teachers only see submissions for their own assignments. Each item has the student (`studentId`,
`studentName`), the answer, `files`, `grade`, `remarks` and `submittedAt`.

---

### Grade Submission

**POST** `/submissions/{id}/grade`

```json
{
  "grade": 0,
  "remarks": "string (optional)"
}
```

---

### Delete Submission

**DELETE** `/submissions/{submissionId}`

For the student who sent it until it is graded (`409` with `Submission.AlreadyGraded` after that), the teacher of the
group, and admins.

---

### Record Attendance

**POST** `/attendance/mark`

```json
{
  "allocationId": "uuid",
  "date": "YYYY-MM-DD",
  "records": [
    {
      "studentId": "uuid",
      "status": "Present | Absent"
    }
  ]
}
```

**PUT** `/attendance/{sessionId}`
**DELETE** `/attendance/{sessionId}`

---

## 8. Student API

### Get My Assignments

**GET** `/assignments/my`

`submission` is `null` until the student submits. The assignment is graded once `grade` is set.

```json
[
  {
    "id": "uuid",
    "allocationId": "uuid",
    "title": "string",
    "description": "string (optional)",
    "dueDate": "YYYY-MM-DD",
    "createdAt": "timestamp",
    "subjectName": "string",
    "className": "string",
    "teacherName": "string",
    "submission": {
      "id": "uuid",
      "answerTitle": "string (optional)",
      "answerText": "string (optional)",
      "answerFormat": "JSON string (optional)",
      "files": [
        {
          "id": "uuid",
          "fileName": "Homework.pdf",
          "contentType": "application/pdf",
          "sizeInBytes": 4194304,
          "fileUrl": "/api/files/{id}"
        }
      ],
      "grade": 85,
      "remarks": "string (optional)",
      "submittedAt": "timestamp"
    }
  }
]
```

---

### Upload Assignment File

**POST** `/files/upload`  
`multipart/form-data`, field `file`

PDF, JPG or PNG, at most 10 MB. Returns the file (`id`, `fileName`, `contentType`, `sizeInBytes`,
`fileUrl`). Send its `id` with the submission.

---

### Download File

**GET** `/files/{id}`

Allowed for the owner, their parents, the teacher it was submitted to, and admins.

---

### Submit Assignment

**POST** `/submissions`

```json
{
  "assignmentId": "uuid",
  "answerTitle": "string (optional)",
  "answerText": "string (optional)",
  "answerFormat": "JSON string (optional)",
  "fileIds": ["uuid"]
}
```

Needs a written answer or at least one file (at most 20). The student must be enrolled in the class,
and the files must be their own and not submitted before.

---

### Get My Classes

**GET** `/classes/my`

The `id` of a course is its allocation ID.

```json
[
  {
    "id": "uuid",
    "name": "string",
    "courses": [
      {
        "id": "uuid",
        "subjectName": "string",
        "description": "string (optional)",
        "teacherName": "string"
      }
    ]
  }
]
```

---

### Get My Lessons

**GET** `/lessons/my`

Lessons take place every week. `day` is 0 for Sunday to 6 for Saturday.

```json
[
  {
    "id": "uuid",
    "day": 1,
    "startTime": "09:00:00",
    "endTime": "10:00:00",
    "className": "string",
    "subjectName": "string",
    "teacherName": "string"
  }
]
```

Admins see the lessons of every class with **GET** `/lessons`, add them with **POST** `/lessons` (`allocationId`, `day`,
`startTime`, `endTime`), change them with **PUT** `/lessons/{lessonId}` (the same fields) and remove them with
**DELETE** `/lessons/{lessonId}`.

---

### Get News

**GET** `/news`

For every logged in user, the newest first. Open an image with **GET** `/files/{imageId}`.

```json
[
  {
    "id": "uuid",
    "title": "string",
    "content": "string",
    "imageId": "uuid (optional)",
    "createdAt": "timestamp"
  }
]
```

Admins publish news with **POST** `/news` (`title`, `content`, optional `imageId` of an uploaded image), change it with
**PUT** `/news/{newsId}` (the same fields) and remove it with **DELETE** `/news/{newsId}`.

---

### Get My Attendance

**GET** `/attendance/my`

```json
[
  {
    "id": "uuid",
    "date": "YYYY-MM-DD",
    "className": "string",
    "subjectName": "string",
    "teacherName": "string",
    "status": "0 (Present) | 1 (Absent)"
  }
]
```

---

## 9. Parent API (Read-Only)

### Get My Children

**GET** `/parents/children`

---

### View Child Assignments

**GET** `/parents/children/{studentId}/assignments`

---

### View Child Attendance

**GET** `/parents/children/{studentId}/attendance`

---

## 10. Common Behavior

- **Soft Delete**: All entities use soft delete. `DELETE` requests mark `IsDeleted = true`.
- **Auditing**: All entities track `CreatedAt`, `CreatedBy`, `LastModifiedAt`, `LastModifiedBy`.
- **UUIDs**: All primary and foreign keys use UUIDs.