using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using StudentAttendanceSystem.Models;

namespace StudentAttendanceSystem.Services
{
    // Simple thread-safe in-memory attendance store. Not durable across restarts.
    public class AttendanceStore : IAttendanceStore
    {
        // key: composite tuple (date, session, group, subject, student)
        private readonly ConcurrentDictionary<string, AttendanceRecord> _store = new();

        private static string Key(DateTime date, int session, int groupId, int subjectId, int studentId)
            => $"{date:yyyy-MM-dd}|{session}|{groupId}|{subjectId}|{studentId}";

        public void AddOrUpdate(AttendanceRecord record)
        {
            var key = Key(record.Date.Date, record.Session, record.GroupId, record.SubjectId, record.StudentId);
            record.UpdatedAt = DateTime.UtcNow;
            _store.AddOrUpdate(key, record, (k, old) => record);
        }

        public IEnumerable<AttendanceRecord> GetAll() => _store.Values.ToList();

        public IEnumerable<AttendanceRecord> Query(DateTime date, int session, int groupId, int subjectId)
        {
            return _store.Values.Where(r => r.Date.Date == date.Date && r.Session == session && r.GroupId == groupId && r.SubjectId == subjectId).ToList();
        }
    }
}
