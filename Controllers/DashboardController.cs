using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;

namespace StudentAttendanceSystem.Controllers
{
    using StudentAttendanceSystem.Models;
    using StudentAttendanceSystem.Services;

    public class DashboardController : Controller
    {
        private readonly IAttendanceStore _attendanceStore;

        public DashboardController(IAttendanceStore attendanceStore)
        {
            _attendanceStore = attendanceStore;
        }

        // Simple in-memory collections for demo purposes
        private static readonly object _groupsLock;
        private static readonly object _subjectsLock;
        private static readonly object _studentsLock;
        private static readonly object _groupMembershipLock = new object();
        private static readonly List<(int id, string name)> _groups;
        private static readonly List<(int id, string name)> _subjects;
        private static readonly List<(int id, string name, string? email, string? avatar)> _students;
        private static readonly Dictionary<int, HashSet<int>> _groupMemberships = new Dictionary<int, HashSet<int>>();
        private static int _nextGroupId;
        private static int _nextSubjectId;
        private static int _nextStudentId;

        // Static constructor to properly initialize all static fields
        static DashboardController()
        {
            _groupsLock = new object();
            _subjectsLock = new object();
            _studentsLock = new object();
            _groupMembershipLock = new object();
            
            _groups = new List<(int id, string name)> { (1, "Group A"), (2, "Group B") };
            _subjects = new List<(int id, string name)> { (1, "Mathematics"), (2, "Physics") };
            _students = new List<(int id, string name, string? email, string? avatar)>
            {
                (1, "Alice Johnson", "alice@example.com", "/images/avatar-placeholder.png"),
                (2, "Bob Smith", "bob@example.com", "/images/avatar-placeholder.png"),
                (3, "Carlos Ruiz", "carlos@example.com", "/images/avatar-placeholder.png")
            };
            
            // Initialize group memberships with empty sets
            _groupMemberships = new Dictionary<int, HashSet<int>>();
            foreach (var group in _groups)
            {
                _groupMemberships[group.id] = new HashSet<int>();
            }
            
            _nextGroupId = 3;
            _nextSubjectId = 3;
            _nextStudentId = 4;
        }
        // GET: /Dashboard
        public IActionResult Index()
        {
            return View();
        }

        // Simple API stubs returning demo data for the UI. In a real app these would call a service or remote API.
        [HttpGet]
        public IActionResult GetSubjects()
        {
            try
            {
                lock (_subjectsLock)
                {
                    var list = _subjects.Select(s => new { id = s.id, name = s.name }).ToArray();
                    return Json(list);
                }
            }
            catch (Exception)
            {
                // Return empty list in case of error to prevent client-side failures
                return Json(Array.Empty<object>());
            }
        }

        [HttpGet]
        public IActionResult GetGroups()
        {
            lock (_groupsLock)
            {
                var list = _groups.Select(g => new { id = g.id, name = g.name }).ToArray();
                return Json(list);
            }
        }

        [HttpGet]
        public IActionResult GetStudentsForGroup(int groupId)
        {
            try
            {
                // First validate the group exists
                lock (_groupsLock)
                {
                    if (!_groups.Any(g => g.id == groupId))
                    {
                        return Json(new { error = "Group not found" });
                    }
                }

                List<int> memberIds;
                lock (_groupMembershipLock)
                {
                    // Get the set of student IDs in this group
                    memberIds = _groupMemberships.TryGetValue(groupId, out var members)
                        ? members.ToList()
                        : new List<int>();
                }

                lock (_studentsLock)
                {
                    var students = _students
                        .Where(s => memberIds.Contains(s.id))
                        .Select(s => new {
                            id = s.id,
                            name = s.name,
                            email = s.email,
                            avatar = s.avatar ?? "/images/avatar-placeholder.png"
                        })
                        .ToList();

                    return Json(new {
                        success = true,
                        groupId = groupId,
                        studentCount = students.Count,
                        students = students
                    });
                }
            }
            catch (Exception)
            {
                return Json(new {
                    success = false,
                    error = "Failed to retrieve students for group"
                });
            }
        }

        [HttpGet]
        public IActionResult GetAvailableStudents()
        {
            lock (_studentsLock)
            {
                var students = _students.Select(s => new { 
                    id = s.id, 
                    name = s.name,
                    email = s.email 
                }).ToArray();
                return Json(students);
            }
        }

        [HttpPost]
        public IActionResult UpdateAttendance([FromBody] AttendanceUpdateDto update)
        {
            // Persist to in-memory attendance store
            var rec = new AttendanceRecord
            {
                StudentId = update.StudentId,
                SubjectId = update.SubjectId,
                GroupId = update.GroupId,
                Date = update.Date.Date,
                Session = update.Session,
                Status = update.Status
            };
            _attendanceStore.AddOrUpdate(rec);
            return Json(new { success = true, record = rec });
        }

        [HttpGet]
        public IActionResult GetAttendance(DateTime date, int session, int groupId, int subjectId)
        {
            var list = _attendanceStore.Query(date, session, groupId, subjectId)
                .Select(r => new { r.StudentId, r.Status, r.UpdatedAt });
            return Json(list);
        }

        [HttpPost]
        public IActionResult AddSubject([FromBody] NewNameDto dto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dto?.Name)) 
                {
                    return Json(new { success = false, error = "Subject name is required" });
                }
                
                int id;
                lock (_subjectsLock)
                {
                    // Check for duplicates
                    if (_subjects.Any(s => s.name.Equals(dto.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        return Json(new { success = false, error = "Subject already exists" });
                    }
                    
                    id = _nextSubjectId++;
                    _subjects.Add((id, dto.Name.Trim()));
                }
                
                // Return full subject details
                return Json(new { 
                    success = true, 
                    id = id, 
                    name = dto.Name.Trim()
                });
            }
            catch (Exception)
            {
                return Json(new { 
                    success = false, 
                    error = "An error occurred while adding the subject"
                });
            }
        }

        [HttpPost]
        public IActionResult AddGroup([FromBody] NewNameDto dto)
        {
            if (dto?.Name == null) return Json(new { success = false, error = "Group name is required" });
            
            int id;
            lock (_groupsLock)
            {
                id = _nextGroupId++;
                _groups.Add((id, dto.Name));

                // Initialize group membership set
                lock (_groupMembershipLock)
                {
                    _groupMemberships[id] = new HashSet<int>();
                }
            }
            return Json(new { success = true, id = id, name = dto.Name });
        }

        [HttpPost]
        public IActionResult AddStudentToGroup([FromBody] AddStudentToGroupDto dto)
        {
            try
            {
                if (dto == null)
                {
                    return Json(new { success = false, error = "Invalid request data" });
                }

                if (dto.StudentIds == null || !dto.StudentIds.Any())
                {
                    return Json(new { success = false, error = "No students selected" });
                }

                // Validate group exists
                bool groupExists;
                lock (_groupsLock)
                {
                    groupExists = _groups.Any(g => g.id == dto.GroupId);
                }

                if (!groupExists)
                {
                    return Json(new { success = false, error = "Selected group does not exist" });
                }

                // Validate all students exist
                List<(int id, string name)> studentsToAdd;
                lock (_studentsLock)
                {
                    studentsToAdd = _students
                        .Where(s => dto.StudentIds.Contains(s.id))
                        .Select(s => (s.id, s.name))
                        .ToList();

                    if (studentsToAdd.Count != dto.StudentIds.Length)
                    {
                        return Json(new { success = false, error = "One or more selected students do not exist" });
                    }
                }

                lock (_groupMembershipLock)
                {
                    try
                    {
                        // Initialize group's student set if it doesn't exist
                        if (!_groupMemberships.ContainsKey(dto.GroupId))
                        {
                            _groupMemberships[dto.GroupId] = new HashSet<int>();
                        }

                        // Add all selected students to the group
                        foreach (var student in studentsToAdd)
                        {
                            _groupMemberships[dto.GroupId].Add(student.id);
                        }

                        return Json(new { 
                            success = true,
                            groupId = dto.GroupId,
                            addedStudents = studentsToAdd.Select(s => new { id = s.id, name = s.name }).ToList(),
                            totalStudentsInGroup = _groupMemberships[dto.GroupId].Count
                        });
                    }
                    catch (Exception)
                    {
                        // On error, ensure the group membership is in a valid state
                        if (_groupMemberships.ContainsKey(dto.GroupId) && !_groupMemberships[dto.GroupId].Any())
                        {
                            _groupMemberships.Remove(dto.GroupId);
                        }
                        throw;
                    }
                }
            }
            catch (Exception)
            {
                return Json(new { 
                    success = false, 
                    error = "Failed to add students to group. Please try again." 
                });
            }
        }

        [HttpPost]
        public IActionResult AddTimeslot([FromBody] AddTimeslotDto dto)
        {
            return Json(new { success = true });
        }

        [HttpPost]
        public IActionResult AddTeacher([FromBody] AddTeacherDto dto)
        {
            // TODO: persist teacher to remote API
            return Json(new { success = true, id = 123, name = dto.Name });
        }

        [HttpPost]
        public IActionResult Export([FromBody] ExportDto dto)
        {
            // TODO: generate and return a file / trigger export. For now return success.
            return Json(new { success = true });
        }

        [HttpGet]
        public IActionResult Statistics(int? groupId, int? subjectId)
        {
            // Use demo lists to map student names
            var gId = groupId ?? 1;
            var sId = subjectId ?? 1;

            // Get all attendance records filtered by group/subject if provided
            var all = _attendanceStore.GetAll();
            var filtered = all.Where(r => (groupId == null || r.GroupId == gId) && (subjectId == null || r.SubjectId == sId)).ToList();

            // Get students for group to resolve names
            var studentsObj = GetStudentsForGroup(gId) as JsonResult;
            var students = new List<dynamic>();
            if (studentsObj?.Value is IEnumerable<object> sv)
            {
                foreach (var s in sv) students.Add(s);
            }

            // Build stats per student
            var stats = new AttendanceStatisticsViewModel { GroupId = gId, SubjectId = sId };

            // If we have student list, use it; otherwise aggregate by student id in records
            var studentIds = new HashSet<int>(filtered.Select(r => r.StudentId));
            if (students.Count > 0)
            {
                foreach (var st in students)
                {
                    try
                    {
                        int sid = (int)st.id;
                        
                        // Get all group IDs this student has records for in the filtered set
                        var studentGroups = filtered.Where(r => r.StudentId == sid)
                                                  .Select(r => r.GroupId)
                                                  .Distinct()
                                                  .ToList();
                        
                        // Get group names
                        string groupNames;
                        lock (_groupsLock)
                        {
                            groupNames = string.Join(", ", studentGroups
                                .Select(gid => _groups.FirstOrDefault(g => g.id == gid).name));
                        }

                        var item = new AttendanceStatItem { 
                            StudentId = sid, 
                            StudentName = (string)st.name,
                            GroupName = groupNames
                        };
                        item.PresentCount = filtered.Count(r => r.StudentId == sid && string.Equals(r.Status, "present", StringComparison.OrdinalIgnoreCase));
                        item.LateCount = filtered.Count(r => r.StudentId == sid && string.Equals(r.Status, "late", StringComparison.OrdinalIgnoreCase));
                        item.AbsentCount = filtered.Count(r => r.StudentId == sid && string.Equals(r.Status, "absent", StringComparison.OrdinalIgnoreCase));
                        stats.Items.Add(item);
                    }
                    catch {
                        // ignore unexpected shapes
                    }
                }
            }
            else
            {
                foreach (var sid in studentIds)
                {
                    // Look up student name from _students collection
                    string? studentName;
                    lock (_studentsLock)
                    {
                        studentName = _students.FirstOrDefault(s => s.id == sid).name;
                    }

                    // Get all group IDs this student has records for in the filtered set
                    var studentGroups = filtered.Where(r => r.StudentId == sid)
                                              .Select(r => r.GroupId)
                                              .Distinct()
                                              .ToList();
                    
                    // Get group names
                    string groupNames;
                    lock (_groupsLock)
                    {
                        groupNames = string.Join(", ", studentGroups
                            .Select(gid => _groups.FirstOrDefault(g => g.id == gid).name));
                    }

                    var item = new AttendanceStatItem { 
                        StudentId = sid,
                        StudentName = studentName,
                        GroupName = groupNames
                    };
                    item.PresentCount = filtered.Count(r => r.StudentId == sid && string.Equals(r.Status, "present", StringComparison.OrdinalIgnoreCase));
                    item.LateCount = filtered.Count(r => r.StudentId == sid && string.Equals(r.Status, "late", StringComparison.OrdinalIgnoreCase));
                    item.AbsentCount = filtered.Count(r => r.StudentId == sid && string.Equals(r.Status, "absent", StringComparison.OrdinalIgnoreCase));
                    stats.Items.Add(item);
                }
            }

            return View(stats);
        }

        // DTOs (simple) for demo purposes
        public class AttendanceUpdateDto
        {
            public int StudentId { get; set; }
            public int SubjectId { get; set; }
            public int GroupId { get; set; }
            public DateTime Date { get; set; }
            public int Session { get; set; }
            public string? Status { get; set; }
        }

        public class NewNameDto { public string? Name { get; set; } }

        public class AddStudentToGroupDto { public int GroupId { get; set; } public int[]? StudentIds { get; set; } }

        public class AddTimeslotDto
        {
            public int GroupId { get; set; }
            public int SubjectId { get; set; }
            public DateTime Date { get; set; }
            public int[]? Sessions { get; set; }
            public string? Room { get; set; }
        }

        public class AddTeacherDto { public string? Name { get; set; } public string? Description { get; set; } public string? Email { get; set; } public string? Phone { get; set; } public string? Avatar { get; set; } public string? Password { get; set; } }

        public class ExportDto { public string? Type { get; set; } public int? GroupId { get; set; } public int? SubjectId { get; set; } }

        // Debug endpoint to check state
        [HttpGet]
        public IActionResult GetDebugState()
        {
            var state = new
            {
                Groups = _groups.Select(g => new { g.id, g.name }).ToList(),
                Students = _students.Select(s => new { s.id, s.name, s.email }).ToList(),
                GroupMemberships = _groupMemberships.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value.ToList()
                )
            };
            return Json(state);
        }

        public class AddNewStudentDto 
        { 
            public string? Name { get; set; }
            public string? Email { get; set; }
            public string? Avatar { get; set; }
        }



        [HttpPost]
        public IActionResult AddNewStudent([FromBody] AddNewStudentDto dto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dto?.Name))
                {
                    return Json(new { success = false, error = "Student name is required" });
                }

                int id;
                string name = dto.Name.Trim();
                string? email = !string.IsNullOrWhiteSpace(dto.Email) ? dto.Email.Trim() : null;
                string? avatar = !string.IsNullOrWhiteSpace(dto.Avatar) ? dto.Avatar.Trim() : "/images/avatar-placeholder.png";

                lock (_studentsLock)
                {
                    // Check for duplicate email if provided
                    if (!string.IsNullOrWhiteSpace(email) && _students.Any(s => s.email != null && s.email.Equals(email, StringComparison.OrdinalIgnoreCase)))
                    {
                        return Json(new { success = false, error = "A student with this email already exists" });
                    }

                    id = _nextStudentId++;
                    _students.Add((id, name, email, avatar));
                }

                return Json(new
                {
                    success = true,
                    student = new { id, name, email, avatar }
                });
            }
            catch (Exception)
            {
                return Json(new
                {
                    success = false,
                    error = "An error occurred while adding the student. Please try again."
                });
            }
        }
    }
}
