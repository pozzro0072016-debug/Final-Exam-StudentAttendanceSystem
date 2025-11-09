using System;
using System.Collections.Generic;

namespace StudentAttendanceSystem.Models
{
    public class AttendanceRecord
    {
        public int StudentId { get; set; }
        public int SubjectId { get; set; }
        public int GroupId { get; set; }
        public DateTime Date { get; set; }
        public int Session { get; set; }
        public string? Status { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class AttendanceStatItem
    {
        public int StudentId { get; set; }
        public string? StudentName { get; set; }
        public string? GroupName { get; set; }
        public int PresentCount { get; set; }
        public int LateCount { get; set; }
        public int AbsentCount { get; set; }
    }

    public class AttendanceStatisticsViewModel
    {
        public int? GroupId { get; set; }
        public int? SubjectId { get; set; }
        public List<AttendanceStatItem> Items { get; set; } = new List<AttendanceStatItem>();
    }
}
