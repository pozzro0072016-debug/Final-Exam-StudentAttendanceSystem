using System;
using System.Collections.Generic;
using StudentAttendanceSystem.Models;

namespace StudentAttendanceSystem.Services
{
    public interface IAttendanceStore
    {
        void AddOrUpdate(AttendanceRecord record);
        IEnumerable<AttendanceRecord> GetAll();
        IEnumerable<AttendanceRecord> Query(DateTime date, int session, int groupId, int subjectId);
    }
}
