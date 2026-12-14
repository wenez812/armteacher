using ArmTeacher.Data;
using Microsoft.EntityFrameworkCore;

namespace ArmTeacher.Services;

public class CalculationService(SchoolDbContext db)
{
    // Итоговая оценка — средневзвешенное значение; сначала проверяется доля пропусков без уважительной причины.
    public async Task<string> CalculateFinalGradeAsync(long enrollmentId)
    {
        var threshold = await db.GradingSettings.OrderByDescending(x => x.ValidFrom)
            .Select(x => (decimal?)x.AbsenceThreshold).FirstOrDefaultAsync() ?? 0.30m;
        var attendance = await db.Attendances.Where(x => x.EnrollmentId == enrollmentId)
            .Select(x => x.Status).ToListAsync();
        var total = attendance.Count;
        var unjustified = attendance.Count(x => x == "Пропуск без причины");
        if (total > 0 && (decimal)unjustified / total > threshold) return "н/а";

        var grades = await db.Grades.Where(x => x.EnrollmentId == enrollmentId)
            .Select(x => new { x.GradeValue, x.WorkType.Weight }).ToListAsync();
        if (grades.Count == 0) return "Нет оценок";
        var weightedSum = grades.Sum(x => x.GradeValue * x.Weight);
        var weightSum = grades.Sum(x => x.Weight);
        return Math.Round(weightedSum / weightSum, MidpointRounding.AwayFromZero).ToString();
    }

    public static int RecommendedWeeks(int totalHours, decimal hoursPerWeek)
    {
        if (totalHours <= 0 || hoursPerWeek <= 0) throw new ArgumentOutOfRangeException();
        return (int)Math.Ceiling(totalHours / hoursPerWeek);
    }
}
