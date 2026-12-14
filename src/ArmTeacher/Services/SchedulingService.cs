using ArmTeacher.Data;
using ArmTeacher.Models;
using Microsoft.EntityFrameworkCore;

namespace ArmTeacher.Services;

public class SchedulingService(SchoolDbContext db)
{
    public async Task<string?> ValidateLessonAsync(Lesson lesson)
    {
        if (lesson.EndTime <= lesson.StartTime) return "Время окончания должно быть позже времени начала.";
        var enrolled = await db.Enrollments.CountAsync(x => x.GroupId == lesson.GroupId && x.Status == "Учится");
        var capacity = await db.Classrooms.Where(x => x.ClassroomId == lesson.ClassroomId)
            .Select(x => (int?)x.Capacity).FirstOrDefaultAsync();
        if (capacity is null) return "Кабинет не найден.";
        if (enrolled > capacity) return "Количество учеников превышает вместимость кабинета.";

        var conflict = await db.Lessons.AnyAsync(x =>
            x.LessonDate == lesson.LessonDate &&
            (x.TeacherId == lesson.TeacherId || x.ClassroomId == lesson.ClassroomId) &&
            x.StartTime < lesson.EndTime && lesson.StartTime < x.EndTime &&
            x.LessonId != lesson.LessonId);
        return conflict ? "Обнаружен конфликт времени преподавателя или кабинета." : null;
    }
}
